using Microsoft.AspNetCore.Mvc.Rendering;

namespace RoyaClinic.Website.Models
{
    public sealed record CalendarItem(long Id, DateTime Start, DateTime End, int Status, string Patient, string Service, string Employee, string Room);

    public class CalendarViewModel
    {
        public DateTime Date { get; init; }
        public bool Monthly { get; init; }
        public long? EmployeeId { get; init; }
        public DateTime From { get; set; }
        /// <summary>The day after the last one.</summary>
        public DateTime To { get; set; }
        public List<SelectListItem> Employees { get; set; } = new();
        public ILookup<DateTime, CalendarItem> Days { get; set; } = null!;
    }
}
