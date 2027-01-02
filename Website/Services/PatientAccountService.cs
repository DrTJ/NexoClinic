using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Services.Gateways;
using AppointmentState = RoyaClinic.Website.Controllers.AppointmentStatus;

namespace RoyaClinic.Website.Services
{
    public enum RecordKind { Visit, File, Medication, Allergy }

    public sealed record MyClinic(int ClinicId, string Title);

    public sealed record MyRecord(RecordKind Kind, long Id, DateTime Date, string Title, string? Detail, MyClinic Clinic);

    /// <summary>What one clinic sent to another about this patient.</summary>
    public sealed record MyReferral(string From, string To, DateTime SentAt, ReferralStatus Status, int Files, List<string> OpenedBy);

    public sealed record MyAppointment(DateTime Start, bool Confirmed, string Service, string Practitioner, string Clinic);

    /// <summary>What a patient account may see. Nothing, until the phone is confirmed and a clinic knows the person with it.</summary>
    public sealed record PatientAccess(PatientAccount? Account, AspNetUser User, IReadOnlyDictionary<long, MyClinic> Records)
    {
        public bool IsOpen => Records.Count > 0;
        public List<MyClinic> Clinics => Records.Values.DistinctBy(c => c.ClinicId).OrderBy(c => c.Title).ToList();
    }

    /// <summary>
    /// The only place that reads records of several clinics for one person. Every query here is limited to the patient
    /// records that <see cref="Access"/> has found.
    /// </summary>
    public class PatientAccountService
    {
        public const int CodesPerDay = 5, AttemptsPerCode = 5;

        private readonly ClinicDataContext _context;
        private readonly UserManager<AspNetUser> _users;
        private readonly GatewayService _gateways;
        private readonly ILogger<PatientAccountService> _logger;

        public PatientAccountService(ClinicDataContext context, UserManager<AspNetUser> users, GatewayService gateways, ILogger<PatientAccountService> logger)
        {
            _context = context;
            _users = users;
            _gateways = gateways;
            _logger = logger;
        }

        /// <summary>An Iranian mobile number as 09xxxxxxxxx, or null.</summary>
        public static string? Mobile(string? text)
        {
            var number = PatientRegistry.Normalize(text);
            number = number.StartsWith("+98") ? "0" + number[3..]
                : number.StartsWith("0098") ? "0" + number[4..]
                : number.Length == 12 && number.StartsWith("98") ? "0" + number[2..]
                : number.Length == 10 && number.StartsWith('9') ? "0" + number
                : number;
            return number.Length == 11 && number.StartsWith("09") && number.All(char.IsAsciiDigit) ? number : null;
        }

        // ---- The phone

        public async Task<bool> CanSendCodes() => await _gateways.Active(GatewayKind.Sms) != null;

        /// <summary>Sends a code to the account's phone, or returns why not.</summary>
        public async Task<string?> SendCode(AspNetUser user)
        {
            if (Mobile(user.PhoneNumber) is not string phone)
            {
                return "شماره موبایل درست نیست";
            }
            if (!await CanSendCodes())
            {
                return "ارسال پیامک هنوز فعال نیست. حساب شما آماده است و بعداً می‌توانید شماره را تأیید کنید";
            }
            // Counted for the phone, so that many accounts cannot be used to disturb one person.
            var now = DateTime.UtcNow;
            var sent = await _context.PhoneCodes.Where(c => c.Phone == phone && c.SentAt > now.AddDays(-1)).Select(c => c.SentAt).ToListAsync();
            if (sent.Count >= CodesPerDay)
            {
                return "امروز کدهای زیادی به این شماره فرستاده شده است. فردا دوباره امتحان کنید";
            }
            if (sent.Any(t => t > now.AddMinutes(-1)))
            {
                return "یک دقیقه صبر کنید و بعد کد تازه بخواهید";
            }
            _context.PhoneCodes.Add(new PhoneCode { UserId = user.Id, Phone = phone, SentAt = now });
            await _context.SaveChangesAsync();
            try
            {
                await _gateways.SendSms(phone, $"کد تأیید نکسو کلینیک: {await _users.GenerateChangePhoneNumberTokenAsync(user, phone)}");
                return null;
            }
            catch (GatewayException ex)
            {
                _logger.LogWarning("A phone code was not sent: {Reason}", ex.Message);
                return "پیامک فرستاده نشد. کمی بعد دوباره امتحان کنید";
            }
        }

        /// <summary>Confirms the phone with the code that was sent to it, or returns why not.</summary>
        public async Task<string?> ConfirmPhone(AspNetUser user, string? code)
        {
            var phone = Mobile(user.PhoneNumber);
            var since = DateTime.UtcNow.AddMinutes(-10);
            var last = await _context.PhoneCodes.Where(c => c.UserId == user.Id && c.Phone == phone && c.SentAt > since).OrderByDescending(c => c.SentAt).FirstOrDefaultAsync();
            if (phone == null || last == null || last.Attempts >= AttemptsPerCode)
            {
                return "این کد دیگر معتبر نیست. کد تازه بخواهید";
            }
            last.Attempts++;
            await _context.SaveChangesAsync();
            var result = await _users.ChangePhoneNumberAsync(user, phone, PatientRegistry.Normalize(code));
            return result.Succeeded ? null : "کد درست نیست";
        }

        // ---- The records

        public async Task<PatientAccess> Access(AspNetUser user)
        {
            var account = await _context.PatientAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == user.Id);
            var phone = Mobile(user.PhoneNumber);
            var records = new Dictionary<long, MyClinic>();
            if (account != null && phone != null && user.PhoneNumberConfirmed)
            {
                var found = await _context.Patients.IgnoreQueryFilters().AsNoTracking()
                    .Where(p => !p.IsDeleted && p.Person != null && p.Person.IdentityType == account.IdentityType && p.Person.IdentityNumber == account.IdentityNumber)
                    .Select(p => new { p.PatientId, p.ClinicId, p.CheckedPhone }).ToListAsync();
                var mine = found.Where(p => Mobile(p.CheckedPhone) == phone).ToList();
                var ids = mine.Select(p => p.ClinicId).Distinct().ToList();
                var clinics = await _context.Clinics.IgnoreQueryFilters().AsNoTracking().Where(c => ids.Contains(c.ClinicId))
                    .Select(c => new MyClinic(c.ClinicId, c.ClinicTitle)).ToDictionaryAsync(c => c.ClinicId);
                records = mine.ToDictionary(p => p.PatientId, p => clinics[p.ClinicId]);
            }
            return new PatientAccess(account, user, records);
        }

        public async Task<List<MyAppointment>> Upcoming(PatientAccess access)
        {
            var ids = access.Records.Keys.ToList();
            var now = DateTime.Now;
            var found = await _context.Appointments.IgnoreQueryFilters().AsNoTracking()
                .Where(a => ids.Contains(a.PatientId) && a.StartTime >= now && (a.AppointmentStatusId == AppointmentState.Scheduled_3 || a.AppointmentStatusId == AppointmentState.Confirmed_6))
                .OrderBy(a => a.StartTime).Take(10)
                .Select(a => new { a.StartTime, a.AppointmentStatusId, a.PatientId, Service = a.Service.Name, a.Employee.FirstName, a.Employee.LastName }).ToListAsync();
            return found.Select(a => new MyAppointment(a.StartTime, a.AppointmentStatusId == AppointmentState.Confirmed_6, a.Service, $"{a.FirstName} {a.LastName}", access.Records[a.PatientId].Title)).ToList();
        }

        /// <summary>Everything that the clinics recorded, newest first.</summary>
        public async Task<List<MyRecord>> History(PatientAccess access)
        {
            var ids = access.Records.Keys.ToList();
            var visits = await MyVisits(ids).OrderByDescending(v => v.VisitDateTime)
                .Select(v => new { v.VisitId, v.PatientId, v.VisitDateTime, Type = v.VisitType.TypeName, v.Diagnosis, v.MainPractitioner.FirstName, v.MainPractitioner.LastName }).ToListAsync();
            var files = await MyFiles(ids).Select(d => new { d.PatientDocumentId, d.PatientId, d.UploadedAt, Type = d.DocumentType.TypeName, d.OriginalFileName }).ToListAsync();
            var medications = await _context.PatientMedications.IgnoreQueryFilters().AsNoTracking().Where(m => ids.Contains(m.PatientId)).ToListAsync();
            var allergies = await _context.PatientAllergies.IgnoreQueryFilters().AsNoTracking().Where(a => ids.Contains(a.PatientId)).ToListAsync();
            static string? Join(params string?[] parts) => string.Join("، ", parts.Where(p => !string.IsNullOrWhiteSpace(p))) is { Length: > 0 } text ? text : null;

            return visits.Select(v => new MyRecord(RecordKind.Visit, v.VisitId, v.VisitDateTime, v.Type, Join($"{v.FirstName} {v.LastName}", v.Diagnosis), access.Records[v.PatientId]))
                .Concat(files.Select(d => new MyRecord(RecordKind.File, d.PatientDocumentId, d.UploadedAt, d.Type, d.OriginalFileName, access.Records[d.PatientId])))
                .Concat(medications.Select(m => new MyRecord(RecordKind.Medication, m.PatientMedicationId, m.StartDate?.ToDateTime(default) ?? m.CreatedAt, m.MedicationName,
                    Join(m.Dosage, m.Frequency, m.IsActive ? null : "پایان‌یافته"), access.Records[m.PatientId])))
                .Concat(allergies.Select(a => new MyRecord(RecordKind.Allergy, a.PatientAllergyId, a.DiagnosisDate?.ToDateTime(default) ?? a.CreatedAt, a.AllergenName,
                    Join("حساسیت", a.Reaction), access.Records[a.PatientId])))
                .OrderByDescending(r => r.Date).ToList();
        }

        /// <summary>Which clinic sent what to whom, and who opened it there. What was taken back is not shown unless somebody had opened it.</summary>
        public async Task<List<MyReferral>> Referrals(PatientAccess access)
        {
            var ids = access.Records.Keys.ToList();
            var found = await _context.Referrals.IgnoreQueryFilters().AsNoTracking().Include(r => r.Entries).ThenInclude(e => e.Files)
                .Where(r => (ids.Contains(r.PatientId) || r.ReceivedPatientId != null && ids.Contains(r.ReceivedPatientId.Value)) && (r.Status != ReferralStatus.Withdrawn || r.ToSeenAt != null))
                .OrderByDescending(r => r.SentAt).ToListAsync();
            var clinics = found.SelectMany(r => new[] { r.FromClinicId, r.ToClinicId }).Distinct().ToList();
            var titles = await _context.Clinics.IgnoreQueryFilters().Where(c => clinics.Contains(c.ClinicId)).ToDictionaryAsync(c => c.ClinicId, c => c.ClinicTitle);
            return found.Select(r => new MyReferral(titles[r.FromClinicId], titles[r.ToClinicId], r.SentAt, r.Status, r.Entries.Sum(e => e.Files.Count),
                r.Entries.Where(e => e.Kind == ReferralEntryKind.Opened).Select(e => e.UserName).Distinct().ToList())).ToList();
        }

        /// <summary>How many files the clinics have marked as confidential. Patients are told that they exist, and no more.</summary>
        public Task<int> ConfidentialFiles(PatientAccess access)
        {
            var ids = access.Records.Keys.ToList();
            return _context.PatientDocuments.IgnoreQueryFilters().CountAsync(d => ids.Contains(d.PatientId) && !d.IsDeleted && d.IsConfidential);
        }

        public Task<Visit?> FindVisit(PatientAccess access, long id) => MyVisits(access.Records.Keys.ToList())
            .Include(v => v.VisitType).Include(v => v.MainPractitioner).Include(v => v.PatientVisitServices).ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(v => v.VisitId == id);

        public Task<PatientDocument?> FindFile(PatientAccess access, long id) =>
            MyFiles(access.Records.Keys.ToList()).FirstOrDefaultAsync(d => d.PatientDocumentId == id);

        private IQueryable<Visit> MyVisits(List<long> patients) =>
            _context.Visits.IgnoreQueryFilters().AsNoTracking().Where(v => patients.Contains(v.PatientId) && v.VisitStatus == "Completed");

        private IQueryable<PatientDocument> MyFiles(List<long> patients) =>
            _context.PatientDocuments.IgnoreQueryFilters().AsNoTracking().Where(d => patients.Contains(d.PatientId) && !d.IsDeleted && !d.IsConfidential);
    }
}
