using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;

namespace RoyaClinic.Website.Services
{
    public enum RegistryStatus
    {
        Ok,
        /// <summary>The number is not a valid national code or passport number.</summary>
        InvalidNumber,
        /// <summary>Nobody on the platform has this number.</summary>
        NotFound,
        /// <summary>This clinic already has this patient.</summary>
        AlreadyHere,
        /// <summary>The patient is known on the platform. Show the stored information before saving.</summary>
        Review,
        /// <summary>Too many lookups. Somebody may be guessing numbers.</summary>
        TooMany
    }

    public record RegistryResult(RegistryStatus Status, Person? Person = null, Patient? Patient = null)
    {
        public string Message => Status switch
        {
            RegistryStatus.InvalidNumber => "کد ملی یا شماره گذرنامه معتبر نیست",
            RegistryStatus.NotFound => "بیماری با این شماره در سامانه ثبت نشده است. اطلاعات او را وارد کنید",
            RegistryStatus.AlreadyHere => "این بیمار قبلاً در کلینیک شما ثبت شده است",
            RegistryStatus.Review => "این بیمار در سامانه ثبت شده است. اطلاعات پایه را بررسی و سپس ذخیره کنید",
            RegistryStatus.TooMany => "تعداد جستجوها بیش از حد مجاز است. بعداً دوباره تلاش کنید",
            _ => ""
        };
    }

    /// <summary>
    /// Links a clinic's patient to their one registration on the platform. Basic information is
    /// shared and only shown for a complete identity number. Everything else stays in the clinic.
    /// </summary>
    public class PatientRegistry
    {
        public const int LookupsPerUserPerHour = 30;
        public const int LookupsPerClinicPerDay = 300;

        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly IHttpContextAccessor _http;

        public PatientRegistry(ClinicDataContext context, ClinicScope scope, IHttpContextAccessor http)
        {
            _context = context;
            _scope = scope;
            _http = http;
        }

        public async Task<RegistryResult> Lookup(IdentityType type, string? number)
        {
            number = Normalize(number);
            if (!IsValid(type, number))
            {
                return new(RegistryStatus.InvalidNumber);
            }
            var here = await FindHere(type, number, null);
            return here != null ? new(RegistryStatus.AlreadyHere, Patient: here) : await LookupElsewhere(type, number);
        }

        /// <summary>
        /// Saves a new or changed patient. Without a number, the patient is registered in this
        /// clinic only.
        /// </summary>
        public async Task<RegistryResult> Save(Patient patient, IdentityType? type, bool reviewed)
        {
            var entry = _context.Entry(patient);
            var isNew = entry.State == EntityState.Detached;
            var current = patient.PersonId == null ? null : await _context.People.FindAsync(patient.PersonId);
            var number = Normalize(patient.NationalCode);
            var kind = type ?? current?.IdentityType ?? IdentityType.NationalCode;

            patient.NationalCode = number;
            patient.PatientCode ??= "";
            patient.Email ??= "";
            patient.Phone ??= "";
            patient.DateOfBirthShamsi ??= "";
            patient.Notes ??= "";
            patient.EmergencyContact ??= "";
            patient.EmergencyPhone ??= "";

            Person? person = null;
            if (number != "" && IsValid(kind, number))
            {
                var here = await FindHere(kind, number, patient.PatientId);
                if (here != null)
                {
                    return new(RegistryStatus.AlreadyHere, Patient: here);
                }
                person = current?.IdentityType == kind && current.IdentityNumber == number
                    ? current
                    : await _context.People.FirstOrDefaultAsync(p => p.IdentityType == kind && p.IdentityNumber == number);

                // Nobody may overwrite, or see, a registration without having looked it up.
                if (person != null && person != current && !(reviewed && await WasLookedUp(number)))
                {
                    return await LookupElsewhere(kind, number);
                }
            }
            else if (number != "" && (isNew || entry.Property(p => p.NationalCode).OriginalValue != number))
            {
                // Numbers from before this check may stay until somebody corrects them.
                return new(RegistryStatus.InvalidNumber);
            }

            await using var transaction = _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null;
            if (number != "" && IsValid(kind, number) && person == null)
            {
                person = new Person { IdentityType = kind, IdentityNumber = number, CreatedAt = DateTime.UtcNow };
                _context.People.Add(person);
            }
            if (person != null && CopyBasics(patient, person) && person.PersonId != 0)
            {
                person.UpdatedAt = DateTime.UtcNow;
            }
            patient.Person = person;
            patient.PersonId = person?.PersonId is > 0 ? person.PersonId : null;
            if (isNew)
            {
                _context.Patients.Add(patient);
            }
            await _context.SaveChangesAsync();

            if (person != null)
            {
                await _context.SaveSharedPatients(person.PersonId, other => CopyBasics(person, other));
            }
            // The change log is added after each save, and needs one more to be stored.
            await _context.SaveChangesAsync();
            if (transaction != null)
            {
                await transaction.CommitAsync();
            }
            return new(RegistryStatus.Ok, person, patient);
        }

        /// <summary>
        /// The record of a patient whom another clinic sent here, added if this clinic does not have one yet. Being sent takes
        /// the place of looking up the number. The history starts empty, as for every other patient.
        /// </summary>
        public async Task<Patient> Receive(Patient sent)
        {
            var person = sent.PersonId == null ? null : await _context.People.FindAsync(sent.PersonId);
            if (person != null && await _context.Patients.FirstOrDefaultAsync(p => !p.IsDeleted && p.PersonId == person.PersonId) is { } here)
            {
                return here;
            }
            var basics = person ?? new Person();
            if (person == null)
            {
                CopyBasics(sent, basics);
            }
            var patient = new Patient
            {
                PersonId = person?.PersonId, NationalCode = sent.NationalCode, PatientCode = "", Notes = "", EmergencyContact = "", EmergencyPhone = "",
                FirstVisitDate = DateTime.Now, CreatedAt = DateTime.UtcNow, CreatedBy = UserId
            };
            CopyBasics(basics, patient);
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();
            return patient;
        }

        /// <summary>Shows what the platform knows in a clinic's form.</summary>
        public static void Fill(Patient form, Person person) => CopyBasics(person, form);

        private async Task<Patient?> FindHere(IdentityType type, string number, long? except) =>
            await _context.Patients.FirstOrDefaultAsync(p => !p.IsDeleted && p.PatientId != (except ?? 0)
                && p.Person != null && p.Person.IdentityType == type && p.Person.IdentityNumber == number);

        private async Task<RegistryResult> LookupElsewhere(IdentityType type, string number)
        {
            var now = DateTime.UtcNow;
            var userId = UserId;
            if (_scope.ClinicId is not int clinicId)
            {
                throw new ClinicBoundaryException("A lookup needs a clinic");
            }
            if (await _context.PersonLookups.CountAsync(l => l.UserId == userId && l.LookedUpAt > now.AddHours(-1)) >= LookupsPerUserPerHour
                || await _context.PersonLookups.CountAsync(l => l.ClinicId == clinicId && l.LookedUpAt > now.AddDays(-1)) >= LookupsPerClinicPerDay)
            {
                return new(RegistryStatus.TooMany);
            }
            var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.IdentityType == type && p.IdentityNumber == number);
            _context.PersonLookups.Add(new PersonLookup
            {
                ClinicId = clinicId, UserId = userId, IdentityNumber = number, Found = person != null, LookedUpAt = now
            });
            await _context.SaveChangesAsync();
            return new(person == null ? RegistryStatus.NotFound : RegistryStatus.Review, person);
        }

        private async Task<bool> WasLookedUp(string number)
        {
            var since = DateTime.UtcNow.AddHours(-2);
            return await _context.PersonLookups.AnyAsync(l => l.UserId == UserId && l.IdentityNumber == number && l.Found && l.LookedUpAt > since);
        }

        private int UserId => int.TryParse(_http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        public static string Normalize(string? number) =>
            Regex.Replace(PersianDateHelper.ConvertPersianToEnglishNumbers(number ?? ""), @"[\s\-]", "")
                .ToUpperInvariant()
                // Arabic keyboards type other digits than Persian ones.
                .Select(c => c is >= '\u0660' and <= '\u0669' ? (char)('0' + (c - '\u0660')) : c)
                .Aggregate("", (text, c) => text + c);

        public static bool IsValid(IdentityType type, string number)
        {
            if (type == IdentityType.Passport)
            {
                return Regex.IsMatch(number, "^[A-Z0-9]{5,20}$");
            }
            // An Iranian national code is ten digits, and the last one checks the others.
            if (!Regex.IsMatch(number, "^[0-9]{10}$") || number.Distinct().Count() == 1)
            {
                return false;
            }
            var rest = Enumerable.Range(0, 9).Sum(i => (number[i] - '0') * (10 - i)) % 11;
            return number[9] - '0' == (rest < 2 ? rest : 11 - rest);
        }

        private static bool CopyBasics(Patient from, Person to)
        {
            var before = (to.FirstName, to.LastName, to.FatherName, to.DateOfBirth, to.DateOfBirthShamsi, to.GenderId, to.Email);
            var beforeContact = (to.Phone, to.Address, to.Address2, to.CityId, to.StateId, to.PostalCode);
            to.FirstName = from.FirstName;
            to.LastName = from.LastName;
            to.FatherName = from.FatherName;
            to.DateOfBirth = from.DateOfBirth;
            to.DateOfBirthShamsi = from.DateOfBirthShamsi;
            to.GenderId = from.GenderId;
            to.Email = from.Email;
            to.Phone = from.Phone;
            to.Address = from.Address;
            to.Address2 = from.Address2;
            to.CityId = from.CityId;
            to.StateId = from.StateId;
            to.PostalCode = from.PostalCode;
            return before != (to.FirstName, to.LastName, to.FatherName, to.DateOfBirth, to.DateOfBirthShamsi, to.GenderId, to.Email)
                || beforeContact != (to.Phone, to.Address, to.Address2, to.CityId, to.StateId, to.PostalCode);
        }

        private static void CopyBasics(Person from, Patient to)
        {
            to.FirstName = from.FirstName;
            to.LastName = from.LastName;
            to.FatherName = from.FatherName;
            to.DateOfBirth = from.DateOfBirth;
            to.DateOfBirthShamsi = from.DateOfBirthShamsi;
            to.GenderId = from.GenderId;
            to.Email = from.Email;
            to.Phone = from.Phone;
            to.Address = from.Address;
            to.Address2 = from.Address2;
            to.CityId = from.CityId;
            to.StateId = from.StateId;
            to.PostalCode = from.PostalCode;
        }
    }
}
