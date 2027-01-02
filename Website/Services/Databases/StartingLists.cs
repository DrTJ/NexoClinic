using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Databases
{
    /// <summary>
    /// The lists of a new installation, as the SQL Server scripts fill them. The order matters:
    /// the code relies on some of the numbers, such as 1 for a pending bill and 4 for a cancelled
    /// appointment. Insurances are left to the super admin.
    /// </summary>
    public static class StartingLists
    {
        public static async Task AddTo(ClinicDataContext db)
        {
            var now = DateTime.UtcNow;

            // One at a time, so that the numbers follow the order below. Some of these tables are
            // numbered by the database and some by the app.
            async Task Add<T>(params T[] rows) where T : class
            {
                var key = db.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties[0];
                for (var i = 0; i < rows.Length; i++)
                {
                    if (key.ValueGenerated == ValueGenerated.Never)
                    {
                        key.PropertyInfo!.SetValue(rows[i], i + 1);
                    }
                    db.Add(rows[i]);
                    await db.SaveChangesAsync();
                }
            }

            // In this order, because the code knows them by number: see AppointmentStatus in HomeController.cs.
            await Add(new[]
            {
                ("در حال انجام", "InProgress"), ("تکمیل شده", "Completed"), ("زمان‌بندی شده", "Scheduled"), ("لغو شده", "Cancelled"), ("عدم حضور", "NoShow"), ("تأیید شده", "Confirmed")
            }.Select(x => new AppointmentStatus { AppointmentStatusTitle = x.Item1, AppointmentStatusTitle_En = x.Item2 }).ToArray());

            await Add(new[] { "Pending", "Sent", "Partial", "Paid", "Cancelled", "Refunded", "Overdue" }.Select(name => new BillStatus { StatusName = name, IsActive = true, CreatedAt = now }).ToArray());

            await Add(new[] { "Cash", "Card", "BankTransfer", "Insurance", "Check", "Online" }.Select(name => new PaymentMethod { MethodName = name, IsActive = true, RequiresBankAccount = name == "BankTransfer", CreatedAt = now }).ToArray());

            await Add(new[]
            {
                ("ویزیت اول", 60, true), ("ویزیت پیگیری", 45, true), ("ویزیت اورژانسی", 30, false), ("مشاوره", 30, false),
                ("معاینه دوره‌ای", 30, true), ("جلسه درمان", 60, true), ("ارزیابی", 45, true), ("ارزیابی دوباره", 30, true)
            }.Select(x => new VisitType { TypeName = x.Item1, IsActive = true, DefaultDuration = x.Item2, RequiresAppointment = x.Item3, CreatedAt = now }).ToArray());

            await Add(new[]
            {
                "Forgot Appointment", "Transportation Issues", "Family Emergency", "Work Conflict", "Weather Conditions", "Illness", "Double Booking", "Other"
            }.Select(name => new NoShowReason { ReasonName = name, IsActive = true, CreatedAt = now }).ToArray());

            await Add(new[] { "نسخه", "نتیجه آزمایش", "تصویربرداری", "گزارش پزشکی", "سایر" }.Select(name => new DocumentType { TypeName = name, IsActive = true, MaxFileSizeMB = 10, CreatedAt = now }).ToArray());

            await Add(new Gender { GenderName = "زن" }, new Gender { GenderName = "مرد" });
            await Add(new RoomType { RoomTypeTitle = "اتاق معاینه" }, new RoomType { RoomTypeTitle = "اتاق درمان" });

            // The patient page expects basic insurances under 1 and complementary ones under 2.
            await Add(
                new InsuranceType { InsuranceTypeTitle = "بیمه پایه", CreatedAt = now, CreatedBy = 1 },
                new InsuranceType { InsuranceTypeTitle = "بیمه تکمیلی", CreatedAt = now, CreatedBy = 1 });

            // Every province with its capital. The super admin adds other cities.
            await Add(new[]
            {
                ("آذربایجان شرقی", "AZE", "تبریز"),
                ("آذربایجان غربی", "AZW", "ارومیه"),
                ("اردبیل", "ARD", "اردبیل"),
                ("اصفهان", "ISF", "اصفهان"),
                ("البرز", "ALB", "کرج"),
                ("ایلام", "ILM", "ایلام"),
                ("بوشهر", "BUS", "بوشهر"),
                ("تهران", "TEH", "تهران"),
                ("چهارمحال و بختیاری", "CHB", "شهرکرد"),
                ("خراسان جنوبی", "KHS", "بیرجند"),
                ("خراسان رضوی", "KHR", "مشهد"),
                ("خراسان شمالی", "KHN", "بجنورد"),
                ("خوزستان", "KHU", "اهواز"),
                ("زنجان", "ZAN", "زنجان"),
                ("سمنان", "SEM", "سمنان"),
                ("سیستان و بلوچستان", "SIB", "زاهدان"),
                ("فارس", "FAR", "شیراز"),
                ("قزوین", "QAZ", "قزوین"),
                ("قم", "QOM", "قم"),
                ("کردستان", "KUR", "سنندج"),
                ("کرمان", "KER", "کرمان"),
                ("کرمانشاه", "KSH", "کرمانشاه"),
                ("کهگیلویه و بویراحمد", "KOH", "یاسوج"),
                ("گلستان", "GOL", "گرگان"),
                ("گیلان", "GIL", "رشت"),
                ("لرستان", "LOR", "خرم‌آباد"),
                ("مازندران", "MAZ", "ساری"),
                ("مرکزی", "MAR", "اراک"),
                ("هرمزگان", "HOR", "بندرعباس"),
                ("همدان", "HAM", "همدان"),
                ("یزد", "YAZ", "یزد")
            }.Select(x => new State
            {
                StateName = x.Item1, StateCode = x.Item2, Country = "Iran", CreatedAt = now, CreatedBy = 1,
                Cities = { new City { CityName = x.Item3, CreatedAt = now, CreatedBy = 1 } }
            }).ToArray());

            // Examples, so that the super admin sees how plans work. They can be changed or deleted on the website.
            await Add(
                new Plan { Name = "کوچک (نمونه)", Description = "برای یک درمانگر", Price = 500_000, Days = 30, MaxServices = 5, StorageMb = 1024, SortOrder = 1, IsActive = true, CreatedAt = now },
                new Plan { Name = "متوسط (نمونه)", Description = "برای یک کلینیک با چند خدمت", Price = 1_200_000, Days = 30, MaxServices = 20, StorageMb = 10240, SortOrder = 2, IsActive = true, CreatedAt = now },
                new Plan { Name = "بزرگ (نمونه)", Description = "برای کلینیک‌های بزرگ و تصویربرداری", Price = 2_500_000, Days = 30, StorageMb = 51200, SortOrder = 3, IsActive = true, CreatedAt = now });

            // The messages to patients. The super admin edits them on the website. Names start with what they are for.
            NotificationTemplate Template(string name, string type, string subject, string body) => new()
            {
                TemplateName = name, NotificationType = type, Subject = subject, Body = body, Language = "fa", IsActive = true, CreatedAt = now
            };
            await Add(
                Template("AppointmentReminder24h", "Email", "یادآوری نوبت {{AppointmentDate}}، {{ClinicName}}", "سلام {{PatientName}}\nنوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}\nپزشک: {{DoctorName}}\nنشانی: {{ClinicAddress}}\nاگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}"),
                Template("AppointmentReminderSMS24h", "SMS", "یادآوری نوبت", "{{PatientName}}، نوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}\nنشانی: {{ClinicAddress}}\nتلفن: {{ClinicPhone}}"),
                Template("VisitReminder", "Email", "یادآوری ویزیت {{VisitDate}}، {{ClinicName}}", "سلام {{PatientName}}\nویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}\nپزشک: {{DoctorName}}\nنشانی: {{ClinicAddress}}\nاگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}"),
                Template("VisitReminderSMS", "SMS", "یادآوری ویزیت", "{{PatientName}}، ویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}\nتلفن: {{ClinicPhone}}"),
                Template("PaymentReminder", "Email", "یادآوری پرداخت، {{ClinicName}}", "سلام {{PatientName}}\nمانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}\nسررسید: {{DueDate}}\nاگر پرداخت کرده‌اید، این پیام را نادیده بگیرید. تلفن: {{ClinicPhone}}"),
                Template("PaymentReminderSMS", "SMS", "یادآوری پرداخت", "{{PatientName}}، مانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}\nتلفن: {{ClinicPhone}}"));

            await Add(new Currency { Title = "تومان", ValueInToman = 1, DecimalPlaces = 0, StartsAt = new DateTime(2000, 1, 1), CreatedAt = now });
        }
    }
}
