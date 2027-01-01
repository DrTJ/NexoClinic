using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Tests.TestHelpers;

/// <summary>
/// Factory for creating in-memory test database contexts
/// </summary>
public static class DbContextFactory
{
    /// <summary>
    /// Creates a new in-memory database context with a unique database name
    /// </summary>
    public static ClinicDataContext CreateInMemoryContext(string? databaseName = null)
    {
        databaseName ??= Guid.NewGuid().ToString();
        
        var options = new DbContextOptionsBuilder<ClinicDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ClinicDataContext(options);
    }

    /// <summary>
    /// Creates a new in-memory database context and seeds it with basic test data
    /// </summary>
    public static ClinicDataContext CreateSeededContext(string? databaseName = null)
    {
        var context = CreateInMemoryContext(databaseName);
        SeedBasicData(context);
        return context;
    }

    /// <summary>
    /// Seeds the context with basic reference data needed for most tests
    /// </summary>
    public static void SeedBasicData(ClinicDataContext context)
    {
        // Seed AppointmentStatus
        if (!context.AppointmentStatuses.Any())
        {
            context.AppointmentStatuses.AddRange(
                new AppointmentStatus
                {
                    AppointmentStatusId = 1,
                    AppointmentStatusTitle_En = "Scheduled",
                    AppointmentStatusTitle_Fa = "رزرو شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new AppointmentStatus
                {
                    AppointmentStatusId = 2,
                    AppointmentStatusTitle_En = "Completed",
                    AppointmentStatusTitle_Fa = "تکمیل شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new AppointmentStatus
                {
                    AppointmentStatusId = 3,
                    AppointmentStatusTitle_En = "Cancelled",
                    AppointmentStatusTitle_Fa = "لغو شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new AppointmentStatus
                {
                    AppointmentStatusId = 4,
                    AppointmentStatusTitle_En = "NoShow",
                    AppointmentStatusTitle_Fa = "عدم حضور",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                }
            );
        }

        // Seed BillStatus
        if (!context.BillStatuses.Any())
        {
            context.BillStatuses.AddRange(
                new BillStatus
                {
                    BillStatusId = 1,
                    BillStatusTitle_En = "Pending",
                    BillStatusTitle_Fa = "در انتظار پرداخت",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new BillStatus
                {
                    BillStatusId = 2,
                    BillStatusTitle_En = "Paid",
                    BillStatusTitle_Fa = "پرداخت شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new BillStatus
                {
                    BillStatusId = 3,
                    BillStatusTitle_En = "PartiallyPaid",
                    BillStatusTitle_Fa = "نیمه پرداخت شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new BillStatus
                {
                    BillStatusId = 4,
                    BillStatusTitle_En = "Paid",
                    BillStatusTitle_Fa = "پرداخت شده",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new BillStatus
                {
                    BillStatusId = 7,
                    BillStatusTitle_En = "Overdue",
                    BillStatusTitle_Fa = "پس از موعد",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                }
            );
        }

        // Seed Gender
        if (!context.Genders.Any())
        {
            context.Genders.AddRange(
                new Gender
                {
                    GenderId = 1,
                    GenderName = "Male",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Gender
                {
                    GenderId = 2,
                    GenderName = "Female",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                }
            );
        }

        // Seed State
        if (!context.States.Any())
        {
            context.States.Add(new State
            {
                StateId = 1,
                StateName = "Test State",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }

        // Seed City
        if (!context.Cities.Any())
        {
            context.Cities.Add(new City
            {
                CityId = 1,
                CityName = "Test City",
                StateId = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }

        // Seed Clinic
        if (!context.Clinics.Any())
        {
            context.Clinics.Add(new Clinic
            {
                ClinicId = 1,
                ClinicName = "Test Clinic",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }

        // Seed ClinicBranch
        if (!context.ClinicBranches.Any())
        {
            context.ClinicBranches.Add(new ClinicBranch
            {
                ClinicBranchId = 1,
                BranchName = "Test Branch",
                ClinicId = 1,
                Address = "Test Address",
                Phone = "02112345678",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                IsDeleted = false
            });
        }

        // Seed Department
        if (!context.Departments.Any())
        {
            context.Departments.Add(new Department
            {
                DepartmentId = 1,
                DepartmentName = "Test Department",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                IsDeleted = false
            });
        }

        // Seed InsuranceType
        if (!context.InsuranceTypes.Any())
        {
            context.InsuranceTypes.AddRange(
                new InsuranceType
                {
                    InsuranceTypeId = 1,
                    InsuranceTypeTitle = "Primary Insurance",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new InsuranceType
                {
                    InsuranceTypeId = 2,
                    InsuranceTypeTitle = "Complementary Insurance",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                }
            );
        }

        // Seed Insurance
        if (!context.Insurances.Any())
        {
            context.Insurances.Add(new Insurance
            {
                InsuranceId = 1,
                InsuranceName = "Test Insurance",
                InsuranceTypeId = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                IsDeleted = false
            });
        }

        // Seed RoomType
        if (!context.RoomTypes.Any())
        {
            context.RoomTypes.Add(new RoomType
            {
                RoomTypeId = 1,
                RoomTypeName = "Standard",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }

        // Seed Room
        if (!context.Rooms.Any())
        {
            context.Rooms.Add(new Room
            {
                RoomId = 1,
                RoomName = "Room 1",
                RoomNumber = "R001",
                RoomTypeId = 1,
                ClinicBranchId = 1,
                IsActive = true,
                Capacity = 1,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                IsDeleted = false
            });
        }

        // Seed Service
        if (!context.Services.Any())
        {
            context.Services.Add(new Service
            {
                ServiceId = 1,
                ServiceName = "Test Service",
                DepartmentId = 1,
                Price = 100000m,
                Duration = 60,
                Category = "General",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1,
                IsDeleted = false
            });
        }

        // Seed VisitType
        if (!context.VisitTypes.Any())
        {
            context.VisitTypes.Add(new VisitType
            {
                VisitTypeId = 1,
                VisitTypeName = "Regular",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }

        // Seed PaymentMethod
        if (!context.PaymentMethods.Any())
        {
            context.PaymentMethods.AddRange(
                new PaymentMethod
                {
                    PaymentMethodId = 1,
                    PaymentMethodName = "Cash",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new PaymentMethod
                {
                    PaymentMethodId = 2,
                    PaymentMethodName = "Card",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = 1
                }
            );
        }

        context.SaveChanges();
    }

    /// <summary>
    /// Cleans up the context by disposing it
    /// </summary>
    public static void DisposeContext(ClinicDataContext context)
    {
        context?.Dispose();
    }
}

