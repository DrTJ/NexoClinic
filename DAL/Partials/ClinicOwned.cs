namespace RoyaClinic.DAL.Models;

/// <summary>
/// A record that belongs to one clinic. ClinicDataContext only returns records of the signed-in
/// person's clinic, and refuses to save anything that crosses into another one.
/// </summary>
public interface IClinicOwned
{
    int ClinicId { get; set; }
}

public partial class Appointment : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class AppointmentRecurrence : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class AvailabilityPattern : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class BankAccount : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Bill : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class BillPayment : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Department : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class EmployeePosition : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class NotificationLog : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Patient : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientAllergy : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientDocument : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientFamilyHistory : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientMedication : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientNotificationPreference : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class PatientVisitService : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class RecurringAvailability : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Room : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class SavedSearchFilter : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Service : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Visit : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class Waitlist : IClinicOwned
{
    public int ClinicId { get; set; }
}

public partial class ClinicBranch : IClinicOwned
{
}

public partial class Employee : IClinicOwned
{
}

public partial class Position : IClinicOwned
{
}

public partial class SalaryPayment : IClinicOwned
{
}
