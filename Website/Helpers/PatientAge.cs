namespace RoyaClinic.Website.Helpers
{
    public static class PatientAge
    {
        /// <summary>Full years, or null if the birth date was never filled in.</summary>
        public static int? Years(DateOnly birth)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var years = today.Year - birth.Year - (birth.AddYears(today.Year - birth.Year) > today ? 1 : 0);
            return years is < 0 or > 130 ? null : years;
        }
    }
}
