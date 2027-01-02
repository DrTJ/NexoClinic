using Microsoft.AspNetCore.Mvc.Rendering;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public class RescheduleViewModel
    {
        public Appointment Appointment { get; init; } = null!;
        public DateTime Date { get; init; }
        public TimeOnly? Time { get; init; }
        public long RoomId { get; init; }
        /// <summary>In minutes.</summary>
        public int Duration { get; init; }
        public List<TimeOnly> FreeTimes { get; init; } = new();
        public List<SelectListItem> Rooms { get; init; } = new();
    }
}
