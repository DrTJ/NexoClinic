namespace RoyaClinic.DAL.Models;

public partial class Clinic
{
    /// <summary>How many hours before an appointment the patient gets a reminder. Empty means no reminders.</summary>
    public int? ReminderHours { get; set; } = 24;

    /// <summary>Whether patients are reminded of overdue bills. Off until the clinic chooses it.</summary>
    public bool RemindPayments { get; set; }
}
