using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.RegressionTests;

internal static class TestData
{
    public static Employee Employee(long id) => new()
    {
        EmployeeId = id, ClinicId = 1, ClinicBranchId = 7, FirstName = "Doctor", LastName = "Test",
        Email = "", Phone = "", Specialization = "Therapy", LicenseNumber = "", Education = "",
        Availability = "", IsActive = true
    };

    public static Patient Patient(long id) => new()
    {
        PatientId = id, FirstName = "Patient", LastName = "Test", NationalCode = $"{id}", PatientCode = $"P{id}",
        Email = $"p{id}@example.test", Phone = $"{id}", DateOfBirth = new DateOnly(1990, 1, 1), DateOfBirthShamsi = "",
        Notes = "", EmergencyContact = "", EmergencyPhone = ""
    };

    public static ClinicSubscription Unlimited(int clinicId) => new()
    {
        ClinicId = clinicId, PlanName = "Test", Kind = SubscriptionKind.Trial, Status = SubscriptionStatus.Active,
        StartsAt = DateTime.UtcNow.AddDays(-1), EndsAt = DateTime.UtcNow.AddYears(1)
    };

    public static Bill Bill(long id, decimal amount) => new()
    {
        Id = id, PatientId = 1, TotalCost = amount, PatientPayAmount = amount, BillStatusId = 1,
        Notes = "", DueDate = DateTime.UtcNow.AddDays(30), CreatedAt = DateTime.UtcNow
    };
}
