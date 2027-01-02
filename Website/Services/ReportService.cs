using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using AppointmentState = RoyaClinic.Website.Controllers.AppointmentStatus;

namespace RoyaClinic.Website.Services
{
    /// <summary>What a report covers. The dates are whole days in the clinic's own time.</summary>
    public class ReportFilter
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? GroupBy { get; set; }
        public int MinVisits { get; set; } = 1;
    }

    public enum ReportValue { Text, Number, Money, Percent, Date }

    public sealed record ReportColumn(string Title, ReportValue Kind = ReportValue.Number);

    public sealed record ReportCard(string Title, object? Value, ReportValue Kind = ReportValue.Number);

    /// <summary>A report as plain values, so the page, the printout and the Excel file always agree.</summary>
    public class ReportTable
    {
        public string Name { get; init; } = "";
        public string Title { get; init; } = "";
        public ReportFilter Filter { get; init; } = new();
        /// <summary>The values that GroupBy may have, with what the person reads.</summary>
        public IReadOnlyList<(string Value, string Title)> Groups { get; init; } = Array.Empty<(string, string)>();
        public List<ReportCard> Cards { get; } = new();
        public List<ReportColumn> Columns { get; } = new();
        public List<object?[]> Rows { get; } = new();
        /// <summary>How the numbers are counted, where that is not obvious.</summary>
        public string Note { get; init; } = "";
        public string ClinicTitle { get; set; } = "";
    }

    /// <summary>
    /// The reports of one clinic, or of the branch that is selected at the top of the page. They are
    /// counted from the records themselves, so they need no database views.
    /// </summary>
    public class ReportService
    {
        public static readonly IReadOnlyDictionary<string, string> Titles = new Dictionary<string, string>
        {
            ["Financial"] = "گزارش مالی",
            ["AppointmentAnalytics"] = "گزارش نوبت‌ها",
            ["EmployeeProductivity"] = "گزارش عملکرد کارکنان",
            ["ServicePerformance"] = "گزارش عملکرد خدمات",
            ["PatientStatistics"] = "آمار بیماران"
        };

        private static readonly PersianCalendar Persian = new();
        private static readonly string[] Months =
            { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
        private static readonly string[] Days = { "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };

        private readonly ClinicDataContext _context;
        private readonly ClinicBranchService _branches;
        private readonly MoneyService _money;

        public ReportService(ClinicDataContext context, ClinicBranchService branches, MoneyService money)
        {
            _context = context;
            _branches = branches;
            _money = money;
        }

        public async Task<ReportTable?> Create(string name, ReportFilter filter)
        {
            if (!Titles.ContainsKey(name))
            {
                return null;
            }
            // Patients are counted over all time unless the person chooses dates.
            if (name != "PatientStatistics")
            {
                filter.EndDate ??= DateTime.Today;
                filter.StartDate ??= filter.EndDate.Value.AddMonths(name == "Financial" ? -3 : -1);
            }
            if (filter.StartDate > filter.EndDate)
            {
                (filter.StartDate, filter.EndDate) = (filter.EndDate, filter.StartDate);
            }
            var report = name switch
            {
                "Financial" => await Financial(filter),
                "AppointmentAnalytics" => await Appointments(filter),
                "EmployeeProductivity" => await Employees(filter),
                "ServicePerformance" => await Services(filter),
                _ => await Patients(filter)
            };
            var branch = await _branches.GetCurrentClinicBranch();
            report.ClinicTitle = await _context.Clinics.Select(c => c.ClinicTitle).FirstOrDefaultAsync() ?? "";
            if (branch != null)
            {
                report.ClinicTitle += $"، {branch.BranchTitle}";
            }
            return report;
        }

        // ---- What the reports count

        private sealed record BillRow(long Id, long PatientId, long? ServiceId, long? VisitId, long? EmployeeId, DateTime CreatedAt,
            decimal Total, decimal Insurance, decimal PatientShare, int StatusId, decimal Paid);

        // Bills and payments are stored in UTC, and appointments and visits in the clinic's own time.
        private static DateTime? Utc(DateTime? local) => local == null ? null : DateTime.SpecifyKind(local.Value.Date, DateTimeKind.Local).ToUniversalTime();

        private static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();

        private async Task<List<BillRow>> Bills(ReportFilter filter)
        {
            var (from, to) = (Utc(filter.StartDate), Utc(filter.EndDate?.AddDays(1)));
            return await _branches.ApplyClinicBranchFilter(_context.Bills)
                .Where(b => b.BillStatusId != BillingStatus.Cancelled && (from == null || b.CreatedAt >= from) && (to == null || b.CreatedAt < to))
                .Select(b => new BillRow(b.Id, b.PatientId, b.ServiceId, b.VisitId,
                    b.Visit != null ? b.Visit.MainPractitionerId : b.Appointment != null ? b.Appointment.EmployeeId : null, b.CreatedAt,
                    b.TotalCost, b.InsuranceCoverageAmount, b.PatientPayAmount, b.BillStatusId, b.BillPayments.Sum(p => (decimal?)p.TotalPaid) ?? 0))
                .ToListAsync();
        }

        private static decimal Owed(BillRow bill) => bill.StatusId == BillingStatus.Refunded ? 0 : Math.Max(0, bill.PatientShare - bill.Paid);

        private sealed record AppointmentRow(long PatientId, long EmployeeId, long ServiceId, DateTime StartTime, int StatusId);

        private async Task<List<AppointmentRow>> AppointmentRows(ReportFilter filter)
        {
            var (from, to) = (filter.StartDate?.Date, filter.EndDate?.Date.AddDays(1));
            return await _branches.ApplyClinicBranchFilter(_context.Appointments)
                .Where(a => (from == null || a.StartTime >= from) && (to == null || a.StartTime < to))
                .Select(a => new AppointmentRow(a.PatientId, a.EmployeeId, a.ServiceId, a.StartTime, a.AppointmentStatusId))
                .ToListAsync();
        }

        private IQueryable<Visit> VisitsOf(ReportFilter filter)
        {
            var (from, to) = (filter.StartDate?.Date, filter.EndDate?.Date.AddDays(1));
            return _branches.ApplyClinicBranchFilter(_context.Visits)
                .Where(v => (from == null || v.VisitDateTime >= from) && (to == null || v.VisitDateTime < to));
        }

        private static int Count(IEnumerable<AppointmentRow> rows, int status) => rows.Count(a => a.StatusId == status);

        /// <summary>Of the appointments that are over, how many took place. Empty if none is over.</summary>
        private static object? CompletedShare(IReadOnlyCollection<AppointmentRow> rows)
        {
            var completed = Count(rows, AppointmentState.Completed_2);
            var over = completed + Count(rows, AppointmentState.Cancelled_4) + Count(rows, AppointmentState.NoShow_5);
            return over == 0 ? null : (decimal)completed / over;
        }

        private static string Name(string first, string last) => $"{first} {last}".Trim();

        // ---- The reports

        private async Task<ReportTable> Financial(ReportFilter filter)
        {
            filter.GroupBy = filter.GroupBy is "Daily" or "Weekly" ? filter.GroupBy : "Monthly";
            var report = new ReportTable
            {
                Name = "Financial", Title = Titles["Financial"], Filter = filter,
                Groups = new[] { ("Monthly", "ماهانه"), ("Weekly", "هفتگی"), ("Daily", "روزانه") },
                Note = "صورتحساب‌ها بر اساس تاریخ صدور و دریافتی‌ها بر اساس تاریخ پرداخت شمرده می‌شوند. صورتحساب‌های لغوشده حساب نمی‌شوند و صورتحساب‌های بازپرداخت‌شده بدهی ندارند."
            };
            var bills = await Bills(filter);
            var (from, to) = (Utc(filter.StartDate), Utc(filter.EndDate?.AddDays(1)));
            var branch = _branches.GetCurrentClinicBranchId();
            var payments = (await _context.BillPayments
                .Where(p => p.PaidAt >= from && p.PaidAt < to && (branch == null || p.Bill.ClinicBranchId == branch))
                .Select(p => new { p.PaidAt, p.TotalPaid, Method = p.PaymentMethod == null ? null : p.PaymentMethod.MethodName })
                .ToListAsync());

            (int Order, string Title) Period(DateTime utc)
            {
                var day = Local(utc).Date;
                if (filter.GroupBy == "Weekly")
                {
                    day = day.AddDays(-(((int)day.DayOfWeek + 1) % 7)); // weeks start on Saturday
                }
                return filter.GroupBy == "Monthly"
                    ? (Persian.GetYear(day) * 12 + Persian.GetMonth(day), $"{Months[Persian.GetMonth(day) - 1]} {Persian.GetYear(day)}")
                    : ((int)(day - DateTime.UnixEpoch).TotalDays, (filter.GroupBy == "Weekly" ? "هفته " : "") + PersianDateHelper.GregorianToPersian(day));
            }

            report.Columns.AddRange(new ReportColumn[]
            {
                new("دوره", ReportValue.Text), new("تعداد صورتحساب"), new("مبلغ صورتحساب‌ها", ReportValue.Money), new("سهم بیمه", ReportValue.Money),
                new("سهم بیمار", ReportValue.Money), new("دریافتی", ReportValue.Money), new("بازپرداخت", ReportValue.Money), new("مانده بدهی", ReportValue.Money)
            });
            var billsIn = bills.ToLookup(b => Period(b.CreatedAt));
            var paymentsIn = payments.ToLookup(p => Period(p.PaidAt));
            foreach (var period in billsIn.Select(g => g.Key).Union(paymentsIn.Select(g => g.Key)).OrderByDescending(k => k.Order))
            {
                var (b, p) = (billsIn[period].ToList(), paymentsIn[period].ToList());
                report.Rows.Add(new object?[]
                {
                    period.Title, b.Count, b.Sum(x => x.Total), b.Sum(x => x.Insurance), b.Sum(x => x.PatientShare),
                    p.Where(x => x.TotalPaid > 0).Sum(x => x.TotalPaid), -p.Where(x => x.TotalPaid < 0).Sum(x => x.TotalPaid), b.Sum(Owed)
                });
            }
            report.Cards.Add(new("مبلغ صورتحساب‌ها", bills.Sum(b => b.Total), ReportValue.Money));
            report.Cards.Add(new("دریافتی پس از بازپرداخت", payments.Sum(p => p.TotalPaid), ReportValue.Money));
            report.Cards.Add(new("مانده بدهی بیماران", bills.Sum(Owed), ReportValue.Money));
            foreach (var method in payments.GroupBy(p => p.Method).OrderByDescending(g => g.Sum(p => p.TotalPaid)))
            {
                var title = BillingDisplay.Method(method.Key == null ? null : new PaymentMethod { MethodName = method.Key });
                report.Cards.Add(new($"دریافتی {(method.Key == null ? "بدون روش" : title)}", method.Sum(p => p.TotalPaid), ReportValue.Money));
            }
            return report;
        }

        private async Task<ReportTable> Appointments(ReportFilter filter)
        {
            filter.GroupBy = filter.GroupBy is "Service" or "Daily" ? filter.GroupBy : "Employee";
            var report = new ReportTable
            {
                Name = "AppointmentAnalytics", Title = Titles["AppointmentAnalytics"], Filter = filter,
                Groups = new[] { ("Employee", "کارمند"), ("Service", "خدمت"), ("Daily", "روز") },
                Note = "نرخ انجام از میان نوبت‌هایی است که انجام، لغو یا با غیبت تمام شده‌اند."
            };
            var rows = await AppointmentRows(filter);
            var names = filter.GroupBy switch
            {
                "Employee" => await _context.Employees.ToDictionaryAsync(e => e.EmployeeId, e => Name(e.FirstName, e.LastName)),
                "Service" => await _context.Services.ToDictionaryAsync(s => s.ServiceId, s => s.Name),
                _ => new()
            };
            report.Columns.AddRange(new ReportColumn[]
            {
                new(report.Groups.Single(g => g.Value == filter.GroupBy).Title, ReportValue.Text), new("کل نوبت‌ها"), new("انجام‌شده"), new("لغوشده"),
                new("غیبت"), new("سایر وضعیت‌ها"), new("نرخ انجام", ReportValue.Percent)
            });
            var groups = rows.GroupBy(a => filter.GroupBy switch { "Employee" => a.EmployeeId, "Service" => a.ServiceId, _ => a.StartTime.Date.Ticks });
            foreach (var g in filter.GroupBy == "Daily" ? groups.OrderByDescending(g => g.Key) : groups.OrderByDescending(g => g.Count()))
            {
                var list = g.ToList();
                var (done, cancelled, missed) = (Count(list, AppointmentState.Completed_2), Count(list, AppointmentState.Cancelled_4), Count(list, AppointmentState.NoShow_5));
                report.Rows.Add(new object?[]
                {
                    filter.GroupBy == "Daily" ? PersianDateHelper.GregorianToPersian(new DateTime(g.Key)) : names.GetValueOrDefault(g.Key, "حذف‌شده"),
                    list.Count, done, cancelled, missed, list.Count - done - cancelled - missed, CompletedShare(list)
                });
            }
            report.Cards.Add(new("کل نوبت‌ها", rows.Count));
            report.Cards.Add(new("نرخ انجام", CompletedShare(rows), ReportValue.Percent));
            report.Cards.Add(new("لغوشده", Count(rows, AppointmentState.Cancelled_4)));
            report.Cards.Add(new("غیبت", Count(rows, AppointmentState.NoShow_5)));
            if (rows.Count > 0)
            {
                report.Cards.Add(new("شلوغ‌ترین روز هفته", Days[(int)rows.GroupBy(a => a.StartTime.DayOfWeek).MaxBy(g => g.Count())!.Key], ReportValue.Text));
                report.Cards.Add(new("شلوغ‌ترین ساعت", $"{rows.GroupBy(a => a.StartTime.Hour).MaxBy(g => g.Count())!.Key}:00", ReportValue.Text));
            }
            return report;
        }

        private async Task<ReportTable> Employees(ReportFilter filter)
        {
            var report = new ReportTable
            {
                Name = "EmployeeProductivity", Title = Titles["EmployeeProductivity"], Filter = filter,
                Note = "مبلغ صورتحساب‌ها از ویزیت یا نوبتی می‌آید که کارمند انجام داده است. صورتحساب‌های بدون ویزیت و نوبت در این گزارش نیستند."
            };
            var appointments = (await AppointmentRows(filter)).ToLookup(a => a.EmployeeId);
            var visits = (await VisitsOf(filter).Select(v => new { v.MainPractitionerId, v.PatientId }).ToListAsync()).ToLookup(v => v.MainPractitionerId, v => v.PatientId);
            var bills = (await Bills(filter)).Where(b => b.EmployeeId != null).ToLookup(b => b.EmployeeId!.Value);
            report.Columns.AddRange(new ReportColumn[]
            {
                new("کارمند", ReportValue.Text), new("تخصص", ReportValue.Text), new("کل نوبت‌ها"), new("انجام‌شده"), new("غیبت بیمار"),
                new("نرخ انجام", ReportValue.Percent), new("ویزیت‌ها"), new("بیماران"), new("مبلغ صورتحساب‌ها", ReportValue.Money)
            });
            foreach (var e in await _context.Employees.Select(e => new { e.EmployeeId, e.FirstName, e.LastName, e.Specialization, e.IsActive, e.IsDeleted }).ToListAsync())
            {
                var (own, seen, billed) = (appointments[e.EmployeeId].ToList(), visits[e.EmployeeId].ToList(), bills[e.EmployeeId].Sum(b => b.Total));
                if (own.Count > 0 || seen.Count > 0 || billed > 0 || (e.IsActive && !e.IsDeleted))
                {
                    report.Rows.Add(new object?[]
                    {
                        Name(e.FirstName, e.LastName), e.Specialization, own.Count, Count(own, AppointmentState.Completed_2), Count(own, AppointmentState.NoShow_5),
                        CompletedShare(own), seen.Count, seen.Distinct().Count(), billed
                    });
                }
            }
            Sort(report, 8, 2);
            report.Cards.Add(new("ویزیت‌ها", visits.Sum(g => g.Count())));
            report.Cards.Add(new("مبلغ صورتحساب‌ها", bills.Sum(g => g.Sum(b => b.Total)), ReportValue.Money));
            return report;
        }

        private async Task<ReportTable> Services(ReportFilter filter)
        {
            var report = new ReportTable
            {
                Name = "ServicePerformance", Title = Titles["ServicePerformance"], Filter = filter,
                Note = "مبلغ صورتحسابی که چند خدمت دارد قابل تقسیم نیست و در ردیف جدا می‌آید."
            };
            var appointments = (await AppointmentRows(filter)).ToLookup(a => a.ServiceId);
            var inVisits = (await VisitsOf(filter).SelectMany(v => v.PatientVisitServices).Select(s => s.ServiceId).ToListAsync())
                .GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
            var bills = await Bills(filter);
            // The visit of a bill can be older than the report.
            var billedVisits = bills.Where(b => b.ServiceId == null && b.VisitId != null).Select(b => b.VisitId!.Value).ToHashSet();
            var (from, to) = (Utc(filter.StartDate), Utc(filter.EndDate?.AddDays(1)));
            var servicesOf = (await _branches.ApplyClinicBranchFilter(_context.Bills)
                    .Where(b => b.ServiceId == null && b.Visit != null && b.CreatedAt >= from && b.CreatedAt < to)
                    .SelectMany(b => b.Visit!.PatientVisitServices).Select(s => new { s.VisitId, s.ServiceId }).Distinct().ToListAsync())
                .Where(s => billedVisits.Contains(s.VisitId)).ToLookup(s => s.VisitId, s => s.ServiceId);
            long? ServiceOf(BillRow b) => b.ServiceId ?? (b.VisitId is long visit && servicesOf[visit].Count() == 1 ? servicesOf[visit].Single() : null);
            var billed = bills.ToLookup(ServiceOf);

            report.Columns.AddRange(new ReportColumn[]
            {
                new("خدمت", ReportValue.Text), new("قیمت", ReportValue.Money), new("کل نوبت‌ها"), new("نوبت‌های انجام‌شده"),
                new("نرخ انجام", ReportValue.Percent), new("انجام در ویزیت"), new("مبلغ صورتحساب‌ها", ReportValue.Money)
            });
            foreach (var s in await _context.Services.Select(s => new { s.ServiceId, s.Name, s.Price, s.IsActive, s.IsDeleted }).ToListAsync())
            {
                var (own, performed, total) = (appointments[s.ServiceId].ToList(), inVisits.GetValueOrDefault(s.ServiceId), billed[s.ServiceId].Sum(b => b.Total));
                if (own.Count > 0 || performed > 0 || total > 0 || (s.IsActive && !s.IsDeleted))
                {
                    report.Rows.Add(new object?[] { s.Name, s.Price, own.Count, Count(own, AppointmentState.Completed_2), CompletedShare(own), performed, total });
                }
            }
            Sort(report, 6, 2);
            if (billed[null].Any())
            {
                report.Rows.Add(new object?[] { "چند خدمت یا بدون خدمت", null, null, null, null, null, billed[null].Sum(b => b.Total) });
            }
            report.Cards.Add(new("کل نوبت‌ها", appointments.Sum(g => g.Count())));
            report.Cards.Add(new("مبلغ صورتحساب‌ها", bills.Sum(b => b.Total), ReportValue.Money));
            return report;
        }

        private async Task<ReportTable> Patients(ReportFilter filter)
        {
            filter.MinVisits = Math.Max(0, filter.MinVisits);
            var report = new ReportTable
            {
                Name = "PatientStatistics", Title = Titles["PatientStatistics"], Filter = filter,
                Note = filter.StartDate == null && filter.EndDate == null ? "بدون انتخاب تاریخ، همه سابقه بیماران شمرده می‌شود." : ""
            };
            var visits = (await VisitsOf(filter).Select(v => new { v.PatientId, v.VisitDateTime }).ToListAsync()).ToLookup(v => v.PatientId, v => v.VisitDateTime);
            var appointments = (await AppointmentRows(filter)).ToLookup(a => a.PatientId);
            var bills = (await Bills(filter)).ToLookup(b => b.PatientId);
            report.Columns.AddRange(new ReportColumn[]
            {
                new("بیمار", ReportValue.Text), new("سن"), new("جنسیت", ReportValue.Text), new("ویزیت‌ها"), new("نوبت‌ها"), new("لغو و غیبت"),
                new("آخرین ویزیت", ReportValue.Date), new("مبلغ صورتحساب‌ها", ReportValue.Money), new("مانده بدهی", ReportValue.Money)
            });
            foreach (var p in await _context.Patients.Where(p => !p.IsDeleted)
                .Select(p => new { p.PatientId, p.FirstName, p.LastName, p.DateOfBirth, Gender = p.Gender == null ? null : p.Gender.GenderName }).ToListAsync())
            {
                var (seen, own, owed) = (visits[p.PatientId].ToList(), appointments[p.PatientId].ToList(), bills[p.PatientId].ToList());
                if (seen.Count >= filter.MinVisits)
                {
                    report.Rows.Add(new object?[]
                    {
                        Name(p.FirstName, p.LastName), PatientAge.Years(p.DateOfBirth), p.Gender, seen.Count, own.Count,
                        Count(own, AppointmentState.Cancelled_4) + Count(own, AppointmentState.NoShow_5), seen.Count == 0 ? null : seen.Max(),
                        owed.Sum(b => b.Total), owed.Sum(Owed)
                    });
                }
            }
            Sort(report, 3, 4);
            report.Cards.Add(new("بیماران", report.Rows.Count));
            report.Cards.Add(new("ویزیت‌ها", report.Rows.Sum(r => (int)r[3]!)));
            report.Cards.Add(new("مانده بدهی", report.Rows.Sum(r => (decimal)r[8]!), ReportValue.Money));
            return report;
        }

        private static void Sort(ReportTable report, int first, int then)
        {
            var sorted = report.Rows.OrderByDescending(r => r[first]).ThenByDescending(r => r[then]).ThenBy(r => r[0]).ToList();
            report.Rows.Clear();
            report.Rows.AddRange(sorted);
        }

        // ---- How values are written

        public string Format(object? value, ReportValue kind) => (value, kind) switch
        {
            (null, _) => "—",
            (decimal amount, ReportValue.Money) => _money.Format(amount),
            (decimal share, ReportValue.Percent) => share.ToString("0.#%", CultureInfo.InvariantCulture),
            (DateTime date, _) => PersianDateHelper.GregorianToPersian(date),
            (int number, _) => number.ToString("N0", CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };

        public static string Range(ReportFilter filter) => filter.StartDate == null && filter.EndDate == null ? "همه تاریخ‌ها"
            : $"{BillingDisplay.Date(filter.StartDate)} تا {BillingDisplay.Date(filter.EndDate)}";

        public byte[] ToExcel(ReportTable report)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(report.Title);
            sheet.RightToLeft = true;
            sheet.Cell(1, 1).SetValue($"{report.Title}، {report.ClinicTitle}").Style.Font.SetBold().Font.SetFontSize(14);
            sheet.Cell(2, 1).SetValue(Range(report.Filter));
            var row = 4;
            foreach (var card in report.Cards)
            {
                sheet.Cell(row, 1).SetValue(Header(card.Title, card.Kind));
                Write(sheet.Cell(row++, 2), card.Value, card.Kind);
            }
            row++;
            var header = row++;
            for (var c = 0; c < report.Columns.Count; c++)
            {
                sheet.Cell(header, c + 1).SetValue(Header(report.Columns[c].Title, report.Columns[c].Kind)).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.LightGray);
            }
            foreach (var values in report.Rows)
            {
                for (var c = 0; c < values.Length; c++)
                {
                    Write(sheet.Cell(row, c + 1), values[c], report.Columns[c].Kind);
                }
                row++;
            }
            if (report.Note != "")
            {
                sheet.Cell(row + 1, 1).SetValue(report.Note);
            }
            sheet.Columns().AdjustToContents(header, Math.Min(row, header + 500));
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private string Header(string title, ReportValue kind) => kind == ReportValue.Money ? $"{title} ({_money.Current.Title})" : title;

        private void Write(IXLCell cell, object? value, ReportValue kind)
        {
            switch (value)
            {
                case null:
                    break;
                case decimal amount when kind == ReportValue.Money:
                    cell.SetValue(_money.FromStored(amount)).Style.NumberFormat.Format = "#,##0.######";
                    break;
                case decimal share:
                    cell.SetValue(share).Style.NumberFormat.Format = "0.0%";
                    break;
                case int number:
                    cell.SetValue(number);
                    break;
                default:
                    cell.SetValue(Format(value, kind));
                    break;
            }
        }
    }
}
