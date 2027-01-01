using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Tests.TestHelpers;

/// <summary>
/// Builder pattern for creating test data entities with sensible defaults
/// </summary>
public static class TestDataBuilder
{
    private static int _patientCounter = 1;
    private static int _appointmentCounter = 1;
    private static int _billCounter = 1;
    private static int _visitCounter = 1;
    private static int _employeeCounter = 1;
    private static int _roomCounter = 1;
    private static int _serviceCounter = 1;

    #region Patient Builder

    public static Patient CreatePatient(Action<Patient>? configure = null)
    {
        var patient = new Patient
        {
            PatientId = _patientCounter++,
            PatientCode = $"P{_patientCounter:0000}",
            FirstName = "Test",
            LastName = "Patient",
            NationalCode = $"123456789{_patientCounter:000}",
            Email = $"patient{_patientCounter}@test.com",
            Phone = $"0912345678{_patientCounter % 10}",
            DateOfBirth = DateOnly.FromDateTime(DateTime.Today.AddYears(-30)),
            DateOfBirthShamsi = "1370/01/01",
            Address = "Test Address",
            Address2 = null,
            CityId = null,
            StateId = null,
            PostalCode = "1234567890",
            Notes = "",
            MedicalHistory = null,
            EmergencyContact = "Emergency Contact",
            EmergencyPhone = "09123456789",
            FatherName = null,
            InsuranceNumber = null,
            GenderId = null,
            InsuranceId = null,
            ComplementaryInsuranceId = null,
            FirstVisitDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            IsDeleted = false
        };

        configure?.Invoke(patient);
        return patient;
    }

    #endregion

    #region Appointment Builder

    public static Appointment CreateAppointment(Action<Appointment>? configure = null)
    {
        var startTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var appointment = new Appointment
        {
            AppointmentId = _appointmentCounter++,
            RoomId = 1,
            ServiceId = 1,
            PatientId = 1,
            EmployeeId = 1,
            StartTime = startTime,
            EndTime = startTime.AddHours(1),
            CheckInTime = null,
            CheckOutTime = null,
            AppointmentStatusId = 1, // Assuming 1 is "Scheduled"
            ClinicalNotes = null,
            TreatmentNotes = null,
            PatientNotes = null,
            CancellationReason = null,
            ReminderSent = false,
            ReminderSentAt = null,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            NoShowReasonId = null,
            RecurrenceParentId = null,
            WaitlistId = null,
            ClinicBranchId = 1
        };

        configure?.Invoke(appointment);
        return appointment;
    }

    #endregion

    #region Bill Builder

    public static Bill CreateBill(Action<Bill>? configure = null)
    {
        var bill = new Bill
        {
            Id = _billCounter++,
            PatientId = 1,
            ServiceId = null,
            Notes = "Test bill notes",
            IsPaid = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            TotalCost = 100000m,
            BillStatusId = 1, // Assuming 1 is "Pending"
            BillNumber = $"BILL-{_billCounter:0000}",
            DueDate = DateTime.UtcNow.AddDays(30),
            InsuranceCoverageAmount = 0m,
            PatientPayAmount = 100000m,
            PaymentMethodId = null,
            VisitId = null,
            AppointmentId = null,
            WorkflowSource = null,
            GeneratedBy = null,
            GeneratedAt = null,
            ClinicBranchId = 1
        };

        configure?.Invoke(bill);
        return bill;
    }

    #endregion

    #region Visit Builder

    public static Visit CreateVisit(Action<Visit>? configure = null)
    {
        var visitDateTime = DateTime.UtcNow.AddDays(1);
        var visit = new Visit
        {
            VisitId = _visitCounter++,
            PatientId = 1,
            MainPractitionerId = 1,
            VisitDateTime = visitDateTime,
            Description = "Test visit description",
            PrescriptionCode = null,
            PrescriptionDetails = "",
            AdditionalNotes = "",
            ServicesReceivedSummary = "",
            AppointmentId = null,
            VisitTypeId = 1,
            ActualStartTime = null,
            ActualEndTime = null,
            VisitDuration = null,
            VisitStatus = "Scheduled",
            RoomId = null,
            CreatedBy = 1,
            UpdatedBy = null,
            UpdatedAt = null,
            ClinicBranchId = 1,
            CreatedAt = DateTime.UtcNow,
            Diagnosis = "",
            Treatment = ""
        };

        configure?.Invoke(visit);
        return visit;
    }

    #endregion

    #region Employee Builder

    public static Employee CreateEmployee(Action<Employee>? configure = null)
    {
        var employee = new Employee
        {
            EmployeeId = _employeeCounter++,
            ClinicId = 1,
            ClinicBranchId = 1,
            DepartmentId = null,
            FirstName = "Test",
            LastName = "Employee",
            Email = $"employee{_employeeCounter}@test.com",
            Phone = $"0912345678{_employeeCounter % 10}",
            MainPositionId = null,
            Specialization = "General",
            LicenseNumber = $"LIC{_employeeCounter:0000}",
            Experience = 5,
            Education = "MD",
            Availability = "{}",
            ConsultationFee = 100000m,
            IsActive = true,
            HireDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-2)),
            Address = null,
            EmergencyContact = null,
            EmergencyPhone = null,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            IsDeleted = false
        };

        configure?.Invoke(employee);
        return employee;
    }

    #endregion

    #region Room Builder

    public static Room CreateRoom(Action<Room>? configure = null)
    {
        var room = new Room
        {
            RoomId = _roomCounter++,
            DepartmentId = 1,
            RoomCode = $"R{_roomCounter:000}",
            RoomTitle = $"Room {_roomCounter}",
            RoomTypeId = 1,
            Address = "Test Address",
            IsActive = true,
            DefaultServiceId = null,
            DefaultServiceUpdatedAt = null,
            DefaultServiceUpdatedBy = null,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            ResponsibleEmployeeId = null,
            ResponsibleEmployeeUpdatedAt = null,
            ResponsibleEmployeeUpdatedBy = null
        };

        configure?.Invoke(room);
        return room;
    }

    #endregion

    #region Service Builder

    public static Service CreateService(Action<Service>? configure = null)
    {
        var service = new Service
        {
            ServiceId = _serviceCounter++,
            Name = $"Test Service {_serviceCounter}",
            DepartmentId = 1,
            RoomId = 1,
            Price = 100000m,
            Duration = 60, // minutes
            Category = "General",
            Description = "",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            IsDeleted = false
        };

        configure?.Invoke(service);
        return service;
    }

    #endregion

    #region AppointmentStatus Builder

    public static AppointmentStatus CreateAppointmentStatus(Action<AppointmentStatus>? configure = null)
    {
        var status = new AppointmentStatus
        {
            AppointmentStatusId = 1,
            AppointmentStatusTitle_En = "Scheduled",
            AppointmentStatusTitle = "رزرو شده",
            // IsActive = true,
            // CreatedAt = DateTime.UtcNow,
            // CreatedBy = 1
        };

        configure?.Invoke(status);
        return status;
    }

    #endregion

    #region BillStatus Builder

    public static BillStatus CreateBillStatus(Action<BillStatus>? configure = null)
    {
        var status = new BillStatus
        {
            BillStatusId = 1,
            // StatusName_En = "Pending",
            StatusName = "در انتظار پرداخت",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            // CreatedBy = 1
        };

        configure?.Invoke(status);
        return status;
    }

    #endregion

    #region Gender Builder

    public static Gender CreateGender(Action<Gender>? configure = null)
    {
        var gender = new Gender
        {
            GenderId = 1,
            GenderName = "Male",
            // IsActive = true,
            // CreatedAt = DateTime.UtcNow,
            // CreatedBy = 1
        };

        configure?.Invoke(gender);
        return gender;
    }

    #endregion

    #region State Builder

    public static State CreateState(Action<State>? configure = null)
    {
        var state = new State
        {
            StateId = 1,
            StateName = "Test State",
            // IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        configure?.Invoke(state);
        return state;
    }

    #endregion

    #region City Builder

    public static City CreateCity(Action<City>? configure = null)
    {
        var city = new City
        {
            CityId = 1,
            CityName = "Test City",
            StateId = 1,
            // IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        configure?.Invoke(city);
        return city;
    }

    #endregion

    #region ClinicBranch Builder

    public static ClinicBranch CreateClinicBranch(Action<ClinicBranch>? configure = null)
    {
        var branch = new ClinicBranch
        {
            ClinicBranchId = 1, 
            BranchTitle = "Test Branch",
            ClinicId = 1,
            Address = "Test Address",
            Phone = "02112345678",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            IsDeleted = false
        };

        configure?.Invoke(branch);
        return branch;
    }

    #endregion

    #region AspNetUser Builder

    public static AspNetUser CreateAspNetUser(Action<AspNetUser>? configure = null)
    {
        var user = new AspNetUser
        {
            Id = _employeeCounter++,
            UserName = $"testuser{_employeeCounter}",
            Email = $"user{_employeeCounter}@test.com",
            EmailConfirmed = true,
            PhoneNumber = $"0912345678{_employeeCounter % 10}",
            PhoneNumberConfirmed = false,
            TwoFactorEnabled = false,
            LockoutEnabled = true,
            AccessFailedCount = 0
        };

        configure?.Invoke(user);
        return user;
    }

    #endregion

    #region Department Builder

    public static Department CreateDepartment(Action<Department>? configure = null)
    {
        var department = new Department
        {
            DepartmentId = 1,
            DepartmentTitle = "Test Department",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            IsDeleted = false
        };

        configure?.Invoke(department);
        return department;
    }

    #endregion

    #region Insurance Builder

    public static Insurance CreateInsurance(Action<Insurance>? configure = null)
    {
        var insurance = new Insurance
        {
            InsuranceId = 1,
            InsuranceName = "Test Insurance",
            InsuranceTypeId = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            IsDeleted = false
        };

        configure?.Invoke(insurance);
        return insurance;
    }

    #endregion

    #region Waitlist Builder

    public static Waitlist CreateWaitlist(Action<Waitlist>? configure = null)
    {
        var waitlist = new Waitlist
        {
            WaitlistId = 1,
            PatientId = 1,
            ServiceId = 1,
            PreferredDateFrom = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            PreferredDateTo = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            PreferredTimeFrom = TimeOnly.FromDateTime(DateTime.Today.AddHours(10)),
            PreferredTimeTo = TimeOnly.FromDateTime(DateTime.Today.AddHours(10)),
            Notes = null,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null,
            ClinicBranchId = 1
        };

        configure?.Invoke(waitlist);
        return waitlist;
    }

    #endregion

    #region PatientAllergy Builder

    public static PatientAllergy CreatePatientAllergy(Action<PatientAllergy>? configure = null)
    {
        var allergy = new PatientAllergy
        {
            PatientAllergyId = 1,
            PatientId = 1,
            AllergenName = "Test Allergy",
            AllergenType = "Food",
            Severity = "Mild",
            Notes = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null
        };

        configure?.Invoke(allergy);
        return allergy;
    }

    #endregion

    #region PatientMedication Builder

    public static PatientMedication CreatePatientMedication(Action<PatientMedication>? configure = null)
    {
        var medication = new PatientMedication
        {
            PatientMedicationId = 1,
            PatientId = 1,
            MedicationName = "Test Medication",
            Dosage = "10mg",
            Frequency = "Daily",
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            EndDate = null,
            Notes = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null
        };

        configure?.Invoke(medication);
        return medication;
    }

    #endregion

    #region PatientFamilyHistory Builder

    public static PatientFamilyHistory CreatePatientFamilyHistory(Action<PatientFamilyHistory>? configure = null)
    {
        var familyHistory = new PatientFamilyHistory
        {
            PatientFamilyHistoryId = 1,
            PatientId = 1,
            Relationship = "Father",
            Condition = "Test Condition",
            Notes = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1,
            UpdatedAt = null,
            UpdatedBy = null
        };

        configure?.Invoke(familyHistory);
        return familyHistory;
    }

    #endregion
}

