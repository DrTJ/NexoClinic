namespace RoyaClinic.Website
{
    /// <summary>The values that the database accepts in the medical history, with what the person reads.</summary>
    public static class HistoryLists
    {
        public static readonly IReadOnlyDictionary<string, string> Severities = new Dictionary<string, string>
        {
            ["Severe"] = "شدید", ["Moderate"] = "متوسط", ["Mild"] = "خفیف"
        };

        public static readonly IReadOnlyDictionary<string, string> AllergenTypes = new Dictionary<string, string>
        {
            ["Drug"] = "دارو", ["Food"] = "غذا", ["Environmental"] = "محیطی", ["Other"] = "سایر"
        };

        // Persian has separate words for the mother's and the father's side, which the database does not store.
        public static readonly IReadOnlyDictionary<string, string> Relationships = new Dictionary<string, string>
        {
            ["Father"] = "پدر", ["Mother"] = "مادر", ["Brother"] = "برادر", ["Sister"] = "خواهر", ["Grandfather"] = "پدربزرگ",
            ["Grandmother"] = "مادربزرگ", ["Uncle"] = "عمو یا دایی", ["Aunt"] = "عمه یا خاله", ["Cousin"] = "فرزند عمو، عمه، دایی یا خاله", ["Other"] = "سایر"
        };

        public static readonly IReadOnlyDictionary<string, string> ConditionTypes = new Dictionary<string, string>
        {
            ["Genetic"] = "ژنتیکی", ["Environmental"] = "محیطی", ["Unknown"] = "نامشخص"
        };

        public static string Text(this IReadOnlyDictionary<string, string> list, string? value) =>
            string.IsNullOrEmpty(value) ? "—" : list.GetValueOrDefault(value, value);

        public static string Date(DateOnly? date) => date == null ? "—" : Helpers.PersianDateHelper.GregorianToPersian(date.Value.ToDateTime(TimeOnly.MinValue));
    }
}
