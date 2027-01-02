using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Services
{
    public sealed record ClinicDoctor(long EmployeeId, string Name, string Specialization);

    /// <summary>What a clinic shows to the others, so that they can choose it.</summary>
    public sealed record ClinicCard(int ClinicId, string Title, string? Phone, List<string> Places, List<ClinicDoctor> Doctors);

    public sealed record ReferralRow(long Id, string Patient, string Clinic, string? ForWhom, ReferralStatus Status, bool Opened, bool IsNew, int Files, DateTime ChangedAt);

    /// <summary>The details of the patient that go along with the documents.</summary>
    public sealed record ReferredPatient(string Name, string NationalCode, string? FatherName, string? Gender, DateOnly DateOfBirth, string Phone, string Email, string? Address);

    public sealed record ReferredFile(long Id, string Name, string Type, long Size, string? Description, bool IsConfidential, bool IsAdded);

    public sealed record ReferralStep(ReferralEntry Entry, string Clinic, bool IsMine, List<ReferredFile> Files);

    public sealed record ReferralView(Referral Referral, bool IsSender, ClinicCard Other, ReferredPatient Patient, long? MyPatientId, List<ReferralStep> Steps)
    {
        /// <summary>Documents of the other clinic that are not in this clinic's records yet.</summary>
        public int FilesToAdd => MyPatientId == null ? 0 : Steps.Where(s => !s.IsMine).Sum(s => s.Files.Count(f => !f.IsAdded));
    }

    /// <summary>What goes along with a message: documents of the patient, and new files that become such documents.</summary>
    public sealed record Attachments(IReadOnlyCollection<long> Documents, IReadOnlyCollection<IFormFile> Files, int? DocumentTypeId);

    /// <summary>
    /// One process across two clinics. A clinic sends a patient with documents, and the other one receives, accepts and
    /// answers. What the other clinic may read of somebody's records is decided here and in the filters of ClinicDataContext.
    /// </summary>
    public class ReferralService
    {
        public const int MaxText = 2000, MaxRows = 200, MaxClinics = 50;
        private const string Gone = "این ارجاع دیگر باز نیست", Answered = "به این ارجاع قبلاً پاسخ داده شده است";

        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly FileStorageService _files;
        private readonly SubscriptionService _subscriptions;
        private readonly PatientRegistry _registry;
        private readonly PermissionService _permissions;
        private readonly IEmailService _email;
        private readonly IHttpContextAccessor _http;
        private readonly ILogger<ReferralService> _logger;

        public ReferralService(ClinicDataContext context, ClinicScope scope, FileStorageService files, SubscriptionService subscriptions, PatientRegistry registry,
            PermissionService permissions, IEmailService email, IHttpContextAccessor http, ILogger<ReferralService> logger)
        {
            _context = context;
            _scope = scope;
            _files = files;
            _subscriptions = subscriptions;
            _registry = registry;
            _permissions = permissions;
            _email = email;
            _http = http;
            _logger = logger;
        }

        private int Me => _scope.ClinicId ?? throw new ClinicBoundaryException("A referral needs a clinic");
        private ClaimsPrincipal User => _http.HttpContext!.User;
        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string UserName => $"{User.FindFirstValue(ClaimTypes.GivenName)} {User.FindFirstValue(ClaimTypes.Surname)}".Trim() is { Length: > 0 } name
            ? name : User.Identity?.Name ?? "";

        // ---- The clinics on the platform

        /// <summary>The clinics that want to be in the list, and that can work now.</summary>
        private IQueryable<Clinic> OpenClinics()
        {
            var (me, now) = (Me, DateTime.UtcNow);
            return _context.Clinics.IgnoreQueryFilters().AsNoTracking().Where(c => !c.IsDeleted && c.AcceptsReferrals && c.ClinicId != me
                && _context.ClinicSubscriptions.Any(s => s.ClinicId == c.ClinicId && s.Status == SubscriptionStatus.Active && s.StartsAt <= now && s.EndsAt > now));
        }

        /// <summary>Every word must be in the clinic's name, place, doctors or services.</summary>
        public async Task<List<ClinicCard>> FindClinics(string? text)
        {
            var clinics = OpenClinics();
            foreach (var word in (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
            {
                clinics = clinics.Where(c => c.ClinicTitle.Contains(word)
                    || _context.ClinicBranches.Any(b => b.ClinicId == c.ClinicId && !b.IsDeleted && (b.Address!.Contains(word) || b.Ciity!.Contains(word)))
                    || _context.Employees.Any(e => e.ClinicId == c.ClinicId && e.IsActive && !e.IsDeleted
                        && (e.FirstName.Contains(word) || e.LastName.Contains(word) || e.Specialization.Contains(word)))
                    || _context.Services.Any(s => s.ClinicId == c.ClinicId && s.IsActive && s.Name.Contains(word)));
            }
            return await Cards(await clinics.OrderBy(c => c.ClinicTitle).Take(MaxClinics).Select(c => c.ClinicId).ToListAsync());
        }

        public async Task<ClinicCard?> FindClinic(int id) =>
            await OpenClinics().AnyAsync(c => c.ClinicId == id) ? (await Cards(new() { id })).Single() : null;

        private async Task<List<ClinicCard>> Cards(List<int> ids)
        {
            var clinics = await _context.Clinics.IgnoreQueryFilters().AsNoTracking().Where(c => ids.Contains(c.ClinicId)).Select(c => new { c.ClinicId, c.ClinicTitle, c.Phone }).ToListAsync();
            var branches = await _context.ClinicBranches.IgnoreQueryFilters().AsNoTracking().Where(b => ids.Contains(b.ClinicId) && !b.IsDeleted)
                .Select(b => new { b.ClinicId, b.Ciity, b.Address }).ToListAsync();
            var doctors = await _context.Employees.IgnoreQueryFilters().AsNoTracking().Where(e => ids.Contains(e.ClinicId) && e.IsActive && !e.IsDeleted && e.Specialization != "")
                .OrderBy(e => e.LastName).Select(e => new { e.ClinicId, e.EmployeeId, e.FirstName, e.LastName, e.Specialization }).ToListAsync();
            return ids.Join(clinics, id => id, c => c.ClinicId, (_, c) => new ClinicCard(c.ClinicId, c.ClinicTitle, c.Phone,
                branches.Where(b => b.ClinicId == c.ClinicId).Select(b => string.Join("، ", new[] { b.Ciity, b.Address }.Where(t => !string.IsNullOrWhiteSpace(t)))).Where(t => t != "").ToList(),
                doctors.Where(d => d.ClinicId == c.ClinicId).Select(d => new ClinicDoctor(d.EmployeeId, $"{d.FirstName} {d.LastName}", d.Specialization)).ToList())).ToList();
        }

        // ---- The inbox

        public async Task<int> CountNew() => _scope.ClinicId is not int me ? 0 : await _context.Referrals.CountAsync(r =>
            r.ToClinicId == me && (r.ToSeenAt == null || r.ToSeenAt < r.ChangedAt) || r.FromClinicId == me && (r.FromSeenAt == null || r.FromSeenAt < r.ChangedAt));

        public async Task<List<ReferralRow>> List(bool sent)
        {
            if (_scope.ClinicId is not int me)
            {
                return new();
            }
            var found = await _context.Referrals.AsNoTracking().Where(r => sent ? r.FromClinicId == me : r.ToClinicId == me).OrderByDescending(r => r.ChangedAt).Take(MaxRows)
                .Select(r => new { Referral = r, Files = r.Entries.SelectMany(e => e.Files).Count() }).ToListAsync();
            var (clinics, patients) = (found.Select(r => sent ? r.Referral.ToClinicId : r.Referral.FromClinicId).Distinct().ToList(), found.Select(r => r.Referral.PatientId).Distinct().ToList());
            var titles = await _context.Clinics.IgnoreQueryFilters().Where(c => clinics.Contains(c.ClinicId)).ToDictionaryAsync(c => c.ClinicId, c => c.ClinicTitle);
            var names = await _context.Patients.IgnoreQueryFilters().Where(p => patients.Contains(p.PatientId)).ToDictionaryAsync(p => p.PatientId, p => $"{p.FirstName} {p.LastName}");
            return found.Select(f => new ReferralRow(f.Referral.ReferralId, names[f.Referral.PatientId], titles[sent ? f.Referral.ToClinicId : f.Referral.FromClinicId], f.Referral.ForWhom,
                f.Referral.Status, f.Referral.ToSeenAt != null, (sent ? f.Referral.FromSeenAt : f.Referral.ToSeenAt) is not { } seen || seen < f.Referral.ChangedAt, f.Files, f.Referral.ChangedAt)).ToList();
        }

        /// <summary>One referral with everything that happened. Looking at it is noted for the sender.</summary>
        public async Task<ReferralView?> Open(long id)
        {
            var referral = await _context.Referrals.Include(r => r.Entries).ThenInclude(e => e.Files).FirstOrDefaultAsync(r => r.ReferralId == id);
            if (referral == null)
            {
                return null;
            }
            var (me, isSender) = (Me, referral.FromClinicId == Me);
            if (!isSender && !referral.Entries.Any(e => e.Kind == ReferralEntryKind.Opened && e.UserId == UserId))
            {
                Note(referral, ReferralEntryKind.Opened);
            }
            Seen(referral);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // The other clinic answered at this very moment. Show that.
                _context.ChangeTracker.Clear();
                return await Open(id);
            }

            var ids = referral.Entries.SelectMany(e => e.Files).Select(f => f.PatientDocumentId).ToList();
            var documents = await _context.PatientDocuments.IgnoreQueryFilters().AsNoTracking().Include(d => d.DocumentType).Where(d => ids.Contains(d.PatientDocumentId)).ToDictionaryAsync(d => d.PatientDocumentId);
            var other = (await Cards(new() { isSender ? referral.ToClinicId : referral.FromClinicId })).Single();
            var mine = await _context.Clinics.Where(c => c.ClinicId == me).Select(c => c.ClinicTitle).SingleAsync();
            var patient = await _context.Patients.IgnoreQueryFilters().AsNoTracking().Where(p => p.PatientId == referral.PatientId)
                .Select(p => new ReferredPatient(p.FirstName + " " + p.LastName, p.NationalCode, p.FatherName, p.Gender!.GenderName, p.DateOfBirth, p.Phone, p.Email, p.Address)).SingleAsync();
            return new(referral, isSender, other, patient, MyPatient(referral), referral.Entries.OrderBy(e => e.CreatedAt).ThenBy(e => e.ReferralEntryId)
                .Select(e => new ReferralStep(e, e.ClinicId == me ? mine : other.Title, e.ClinicId == me, e.Files.Select(f => (File: f, Document: documents[f.PatientDocumentId]))
                    .Select(f => new ReferredFile(f.File.ReferralFileId, f.Document.OriginalFileName, f.Document.DocumentType.TypeName, f.Document.FileSize, f.Document.Description, f.Document.IsConfidential, f.File.ReceivedDocumentId != null))
                    .ToList())).ToList());
        }

        // ---- Sending and answering. Each returns why it was not possible, or null.

        /// <summary>What another clinic should always know. The sender can change it before sending.</summary>
        public async Task<string> Summary(long patientId)
        {
            var allergies = await _context.PatientAllergies.Where(a => a.PatientId == patientId && a.IsActive).Select(a => a.AllergenName).ToListAsync();
            var medications = await _context.PatientMedications.Where(m => m.PatientId == patientId && m.IsActive).Select(m => new { m.MedicationName, m.Dosage, m.Frequency }).ToListAsync();
            var lines = new List<string>();
            if (allergies.Count > 0)
            {
                lines.Add("حساسیت: " + string.Join("، ", allergies));
            }
            if (medications.Count > 0)
            {
                lines.Add("داروهای فعلی: " + string.Join("، ", medications.Select(m => string.Join(" ", new[] { m.MedicationName, m.Dosage, m.Frequency }.Where(t => !string.IsNullOrWhiteSpace(t))))));
            }
            return string.Join("\n", lines);
        }

        public async Task<(long Id, string? Problem)> Send(long patientId, int toClinicId, long? employeeId, string? text, bool patientAgreed, Attachments attachments)
        {
            if (!await _context.Patients.AnyAsync(p => p.PatientId == patientId && !p.IsDeleted))
            {
                return (0, "بیمار یافت نشد");
            }
            if (await FindClinic(toClinicId) is not { } clinic)
            {
                return (0, "این کلینیک اکنون ارجاع نمی‌پذیرد");
            }
            if (!patientAgreed)
            {
                return (0, "بدون موافقت بیمار چیزی فرستاده نمی‌شود");
            }
            if (BadText(text, required: true) is string bad)
            {
                return (0, bad);
            }
            await using var transaction = await Begin();
            var (files, problem) = await Attach(patientId, attachments);
            if (problem != null)
            {
                return (0, problem);
            }
            var now = DateTime.UtcNow;
            var referral = new Referral
            {
                FromClinicId = Me, ToClinicId = clinic.ClinicId, PatientId = patientId, PatientAgreed = true, Status = ReferralStatus.Sent, SentAt = now, ChangedAt = now, FromSeenAt = now,
                ForWhom = clinic.Doctors.FirstOrDefault(d => d.EmployeeId == employeeId)?.Name
            };
            Note(referral, ReferralEntryKind.Sent, text, files);
            _context.Referrals.Add(referral);
            await _context.SaveChangesAsync();
            await Commit(transaction);
            return (referral.ReferralId, null);
        }

        /// <summary>Adds the patient and the documents to this clinic's records.</summary>
        public async Task<string?> Accept(long id)
        {
            if (await Waiting(id) is not { } referral)
            {
                return Answered;
            }
            await using var transaction = await Begin();
            // The first answer counts. A second one waits for it here, and is then refused.
            if (!await Decide(referral, ReferralStatus.Accepted, ReferralEntryKind.Accepted))
            {
                return Answered;
            }
            var sent = await _context.Patients.IgnoreQueryFilters().AsNoTracking().SingleAsync(p => p.PatientId == referral.PatientId);
            referral.ReceivedPatientId = (await _registry.Receive(sent)).PatientId;
            await _context.SaveChangesAsync();
            var full = await AddFiles(referral);
            await Commit(transaction);
            return full == null ? null : $"بیمار به کلینیک شما اضافه شد، اما مدارک نه. {full}";
        }

        public async Task<string?> Decline(long id, string? reason)
        {
            if (BadText(reason, required: true) is string bad)
            {
                return bad;
            }
            return await Waiting(id) is { } referral && await Decide(referral, ReferralStatus.Declined, ReferralEntryKind.Declined, reason) ? null : Answered;
        }

        /// <summary>Takes it back, for example from the wrong clinic. That clinic cannot open it any more.</summary>
        public async Task<string?> Withdraw(long id) =>
            await _context.Referrals.FirstOrDefaultAsync(r => r.ReferralId == id && r.FromClinicId == Me && r.Status == ReferralStatus.Sent) is { } referral
                && await Decide(referral, ReferralStatus.Withdrawn, ReferralEntryKind.Withdrawn) ? null : Answered;

        public async Task<string?> Write(long id, string? text, Attachments attachments)
        {
            if (await _context.Referrals.FirstOrDefaultAsync(r => r.ReferralId == id && (r.Status == ReferralStatus.Sent || r.Status == ReferralStatus.Accepted)) is not { } referral)
            {
                return Gone;
            }
            var any = attachments.Documents.Count + attachments.Files.Count > 0;
            if (BadText(text, required: !any) is string bad)
            {
                return bad;
            }
            if (any && MyPatient(referral) == null)
            {
                return "برای فرستادن مدارک، اول ارجاع را بپذیرید";
            }
            await using var transaction = await Begin();
            var (files, problem) = any ? await Attach(MyPatient(referral)!.Value, attachments) : (new(), null);
            if (problem != null)
            {
                return problem;
            }
            Note(referral, ReferralEntryKind.Message, text, files);
            Changed(referral);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return "کلینیک دیگر همین حالا پاسخ داد. آن را ببینید و دوباره تلاش کنید";
            }
            await Commit(transaction);
            return null;
        }

        /// <summary>Adds the other clinic's documents to this clinic's record of the patient.</summary>
        public async Task<string?> AddFiles(long id)
        {
            if (await _context.Referrals.FirstOrDefaultAsync(r => r.ReferralId == id) is not { } referral || MyPatient(referral) == null)
            {
                return Gone;
            }
            await using var transaction = await Begin();
            try
            {
                var problem = await AddFiles(referral);
                await Commit(transaction);
                return problem;
            }
            catch (DbUpdateConcurrencyException)
            {
                // A colleague added them at the same moment.
                return null;
            }
        }

        /// <summary>A document of a referral. Opening one of the other clinic is noted for both.</summary>
        public async Task<(PatientDocument? Document, bool Refused)> OpenFile(long fileId)
        {
            var file = await _context.ReferralFiles.Include(f => f.Entry).ThenInclude(e => e.Referral).FirstOrDefaultAsync(f => f.ReferralFileId == fileId);
            var document = file == null ? null : await _context.PatientDocuments.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(d => d.PatientDocumentId == file.PatientDocumentId);
            if (document == null || document.IsConfidential && !await _permissions.IsMedicalStaffAsync())
            {
                return (null, document != null);
            }
            if (file!.Entry.ClinicId != Me)
            {
                Note(file.Entry.Referral, ReferralEntryKind.FileOpened, document.OriginalFileName);
                await _context.SaveChangesAsync();
            }
            return (document, false);
        }

        /// <summary>Tells the other clinic's administrators by email that something is waiting. It names no patient.</summary>
        public async Task Tell(long id, string link)
        {
            if (!_email.IsConfigured || await _context.Referrals.AsNoTracking().FirstOrDefaultAsync(r => r.ReferralId == id) is not { } referral)
            {
                return;
            }
            var (me, other) = (Me, referral.FromClinicId == Me ? referral.ToClinicId : referral.FromClinicId);
            var title = await _context.Clinics.Where(c => c.ClinicId == me).Select(c => c.ClinicTitle).SingleAsync();
            var people = await (from user in _context.Users
                                join link2 in _context.UserRoles on user.Id equals link2.UserId
                                join role in _context.Roles on link2.RoleId equals role.Id
                                where user.ClinicId == other && role.Name == AuthorizationConstants.AdminRole && user.Email != null
                                select user.Email).Distinct().ToListAsync();
            foreach (var address in people)
            {
                try
                {
                    await _email.SendEmailAsync(address, $"پیام تازه از {title}",
                        $"<div dir='rtl' style='font-family: Tahoma, Arial, sans-serif'><p>{HtmlEncoder.Default.Encode(title)} درباره یک بیمار برای کلینیک شما پیام یا مدارک فرستاده است.</p><p><a href='{HtmlEncoder.Default.Encode(link)}'>باز کردن در نکسو کلینیک</a></p></div>");
                }
                catch (EmailException ex)
                {
                    _logger.LogError("The email about referral {Id} was not sent: {Reason}", id, ex.Message);
                }
            }
        }

        // ---- Parts

        private long? MyPatient(Referral referral) => referral.FromClinicId == Me ? referral.PatientId : referral.ReceivedPatientId;

        private Task<Referral?> Waiting(long id) => _context.Referrals.FirstOrDefaultAsync(r => r.ReferralId == id && r.ToClinicId == Me && r.Status == ReferralStatus.Sent);

        private async Task<bool> Decide(Referral referral, ReferralStatus status, ReferralEntryKind kind, string? text = null)
        {
            referral.Status = status;
            Note(referral, kind, text);
            Changed(referral);
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
        }

        private void Note(Referral referral, ReferralEntryKind kind, string? text = null, List<PatientDocument>? files = null) => referral.Entries.Add(new ReferralEntry
        {
            Kind = kind, ClinicId = Me, UserId = UserId, UserName = UserName, Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim(), CreatedAt = DateTime.UtcNow,
            Files = (files ?? new()).Select(d => new ReferralFile { PatientDocumentId = d.PatientDocumentId }).ToList()
        });

        private void Changed(Referral referral)
        {
            referral.ChangedAt = DateTime.UtcNow;
            Seen(referral, referral.ChangedAt);
        }

        private void Seen(Referral referral, DateTime? at = null)
        {
            if (referral.FromClinicId == Me)
            {
                referral.FromSeenAt = at ?? DateTime.UtcNow;
            }
            else
            {
                referral.ToSeenAt = at ?? DateTime.UtcNow;
            }
        }

        private static string? BadText(string? text, bool required) => required && string.IsNullOrWhiteSpace(text) ? "متن را بنویسید"
            : text?.Trim().Length > MaxText ? $"متن حداکثر {MaxText} نویسه است" : null;

        private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> Begin() =>
            _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null;

        private static Task Commit(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction) => transaction?.CommitAsync() ?? Task.CompletedTask;

        /// <summary>The chosen documents of a patient of this clinic, with the new files added to them.</summary>
        private async Task<(List<PatientDocument> Documents, string? Problem)> Attach(long patientId, Attachments attachments)
        {
            var ids = attachments.Documents.Distinct().ToList();
            var documents = await _context.PatientDocuments.Where(d => ids.Contains(d.PatientDocumentId) && d.PatientId == patientId && !d.IsDeleted).ToListAsync();
            if (documents.Count != ids.Count)
            {
                return (new(), "یکی از مدارک دیگر در پرونده بیمار نیست");
            }
            if (documents.Any(d => d.IsConfidential) && !await _permissions.IsMedicalStaffAsync())
            {
                return (new(), "مدارک محرمانه را فقط کادر درمان می‌فرستد");
            }
            if (attachments.Files.Count == 0)
            {
                return (documents, null);
            }
            if (attachments.DocumentTypeId is not int type || !await _context.DocumentTypes.AnyAsync(t => t.DocumentTypeId == type && t.IsActive))
            {
                return (new(), "نوع مدارک تازه را انتخاب کنید");
            }
            if (await _subscriptions.RefuseFile(attachments.Files.Sum(f => f.Length)) is string full)
            {
                return (new(), full);
            }
            var added = new List<PatientDocument>();
            foreach (var file in attachments.Files)
            {
                var upload = await _files.UploadFileAsync(file, patientId, type);
                if (!upload.Succeeded)
                {
                    foreach (var earlier in added)
                    {
                        await _files.DeleteFileAsync(earlier.FileName);
                    }
                    return (new(), $"{file.FileName}: {upload.ErrorMessage}");
                }
                added.Add(new PatientDocument
                {
                    PatientId = patientId, DocumentTypeId = type, FileName = upload.FileName!, OriginalFileName = upload.OriginalFileName!, FilePath = upload.FilePath!, FileSize = upload.FileSize,
                    MimeType = upload.MimeType!, UploadedBy = UserId, UploadedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow, CreatedBy = UserId
                });
            }
            _context.PatientDocuments.AddRange(added);
            await _context.SaveChangesAsync();
            return (documents.Concat(added).ToList(), null);
        }

        private async Task<string?> AddFiles(Referral referral)
        {
            var me = Me;
            var files = await _context.ReferralFiles.Where(f => f.Entry.ReferralId == referral.ReferralId && f.Entry.ClinicId != me && f.ReceivedDocumentId == null).ToListAsync();
            if (files.Count == 0)
            {
                return null;
            }
            var ids = files.Select(f => f.PatientDocumentId).ToList();
            var sent = await _context.PatientDocuments.IgnoreQueryFilters().AsNoTracking().Where(d => ids.Contains(d.PatientDocumentId)).ToDictionaryAsync(d => d.PatientDocumentId);
            if (await _subscriptions.RefuseFile(sent.Values.Sum(d => d.FileSize)) is string full)
            {
                return full;
            }
            var other = referral.FromClinicId == me ? referral.ToClinicId : referral.FromClinicId;
            var title = await _context.Clinics.IgnoreQueryFilters().Where(c => c.ClinicId == other).Select(c => c.ClinicTitle).SingleAsync();
            var copies = new List<(ReferralFile File, PatientDocument Copy)>();
            foreach (var file in files)
            {
                // The file itself is stored once. Files are never changed, and deleting a document only hides it.
                var d = sent[file.PatientDocumentId];
                copies.Add((file, new PatientDocument
                {
                    PatientId = MyPatient(referral)!.Value, DocumentTypeId = d.DocumentTypeId, FileName = d.FileName, OriginalFileName = d.OriginalFileName, FilePath = d.FilePath, FileSize = d.FileSize,
                    MimeType = d.MimeType, Description = Shorten($"از {title}. {d.Description}".TrimEnd(' ', '.'), 500), Tags = d.Tags, IsConfidential = d.IsConfidential,
                    UploadedBy = UserId, UploadedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow, CreatedBy = UserId
                }));
            }
            _context.PatientDocuments.AddRange(copies.Select(c => c.Copy));
            await _context.SaveChangesAsync();
            copies.ForEach(c => c.File.ReceivedDocumentId = c.Copy.PatientDocumentId);
            await _context.SaveChangesAsync();
            return null;
        }

        private static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];
    }
}
