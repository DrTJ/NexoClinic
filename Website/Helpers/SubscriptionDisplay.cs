using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Helpers
{
    public static class SubscriptionDisplay
    {
        public static string Until(DateTime? utc) => utc == null ? "—"
            : utc.Value.Year > 2100 ? "بدون پایان" : PersianDateHelper.GregorianToPersian(utc.Value.ToLocalTime());

        public static int DaysLeft(DateTime? utc) => utc == null ? 0 : (int)Math.Ceiling((utc.Value - DateTime.UtcNow).TotalDays);

        public static string Services(int? limit) => limit == null ? "خدمت نامحدود" : $"{limit} خدمت";

        public static string Storage(int? mb) => mb == null ? "فضای فایل نامحدود"
            : mb >= 1024 ? $"{mb / 1024m:0.#} گیگابایت فایل" : $"{mb} مگابایت فایل";

        public static string Length(int days) => days switch { 30 or 31 => "یک ماه", 365 or 366 => "یک سال", _ => $"{days} روز" };
    }
}
