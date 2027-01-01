using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext : IdentityDbContext<AspNetUser, AspNetRole, int>
{
    public ClinicDataContext()
    {
    }

    public ClinicDataContext(DbContextOptions<ClinicDataContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Appointment> Appointments { get; set; }

    public virtual DbSet<AppointmentRecurrence> AppointmentRecurrences { get; set; }

    public virtual DbSet<AppointmentStatus> AppointmentStatuses { get; set; }

    public virtual DbSet<AspNetRole> AspNetRoles { get; set; }

    public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<AvailabilityPattern> AvailabilityPatterns { get; set; }

    public virtual DbSet<BankAccount> BankAccounts { get; set; }

    public virtual DbSet<Bill> Bills { get; set; }

    public virtual DbSet<BillPayment> BillPayments { get; set; }

    public virtual DbSet<BillStatus> BillStatuses { get; set; }

    public virtual DbSet<City> Cities { get; set; }

    public virtual DbSet<Clinic> Clinics { get; set; }

    public virtual DbSet<ClinicBranch> ClinicBranches { get; set; }

    public virtual DbSet<CommonCancellationReason> CommonCancellationReasons { get; set; }

    public virtual DbSet<ComplementaryInsurance> ComplementaryInsurances { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<DocumentType> DocumentTypes { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<EmployeePosition> EmployeePositions { get; set; }

    public virtual DbSet<Gender> Genders { get; set; }

    public virtual DbSet<Insurance> Insurances { get; set; }

    public virtual DbSet<InsuranceType> InsuranceTypes { get; set; }

    public virtual DbSet<NoShowReason> NoShowReasons { get; set; }

    public virtual DbSet<NotificationLog> NotificationLogs { get; set; }

    public virtual DbSet<NotificationTemplate> NotificationTemplates { get; set; }

    public virtual DbSet<Patient> Patients { get; set; }

    public virtual DbSet<PatientAllergy> PatientAllergies { get; set; }

    public virtual DbSet<PatientDocument> PatientDocuments { get; set; }

    public virtual DbSet<PatientFamilyHistory> PatientFamilyHistories { get; set; }

    public virtual DbSet<PatientMedication> PatientMedications { get; set; }

    public virtual DbSet<PatientNotificationPreference> PatientNotificationPreferences { get; set; }

    public virtual DbSet<PatientVisitService> PatientVisitServices { get; set; }

    public virtual DbSet<PaymentMethod> PaymentMethods { get; set; }

    public virtual DbSet<Position> Positions { get; set; }

    public virtual DbSet<RecurringAvailability> RecurringAvailabilities { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<RoomType> RoomTypes { get; set; }

    public virtual DbSet<SalaryPayment> SalaryPayments { get; set; }

    public virtual DbSet<SavedSearchFilter> SavedSearchFilters { get; set; }

    public virtual DbSet<Service> Services { get; set; }

    public virtual DbSet<State> States { get; set; }

    public virtual DbSet<Visit> Visits { get; set; }

    public virtual DbSet<VisitType> VisitTypes { get; set; }

    public virtual DbSet<Waitlist> Waitlists { get; set; }

    public virtual DbSet<vw_ActivePatient> vw_ActivePatients { get; set; }

    public virtual DbSet<vw_ActiveWaitlist> vw_ActiveWaitlists { get; set; }

    public virtual DbSet<vw_AppointmentAnalytic> vw_AppointmentAnalytics { get; set; }

    public virtual DbSet<vw_AppointmentSearch> vw_AppointmentSearches { get; set; }

    public virtual DbSet<vw_AvailableSlotsSummary> vw_AvailableSlotsSummaries { get; set; }

    public virtual DbSet<vw_EmployeeProductivity> vw_EmployeeProductivities { get; set; }

    public virtual DbSet<vw_FinancialSummary> vw_FinancialSummaries { get; set; }

    public virtual DbSet<vw_MedicalPractitionerDailySchedule> vw_MedicalPractitionerDailySchedules { get; set; }

    public virtual DbSet<vw_PatientAppointmentsOverview> vw_PatientAppointmentsOverviews { get; set; }

    public virtual DbSet<vw_PatientContact> vw_PatientContacts { get; set; }

    public virtual DbSet<vw_PatientMedicalSummary> vw_PatientMedicalSummaries { get; set; }

    public virtual DbSet<vw_PatientStatistic> vw_PatientStatistics { get; set; }

    public virtual DbSet<vw_ServicePerformance> vw_ServicePerformances { get; set; }

    public virtual DbSet<vw_ServiceUtilization> vw_ServiceUtilizations { get; set; }

    public virtual DbSet<vw_UpcomingAppointment> vw_UpcomingAppointments { get; set; }

    public virtual DbSet<vw_WorkflowStatus> vw_WorkflowStatuses { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=ipv4.royapajoohesh.ir;Database=royapajo_ClinicData;User Id=royapajo_ClinicUser;Password=666666;TrustServerCertificate=true;Persist Security Info=False;MultipleActiveResultSets=True;Encrypt=True;App=EntityFramework");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // modelBuilder.HasDefaultSchema("royapajo_clinicuser");

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.AppointmentId).HasName("PK_ScheduledAppointments_1");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.AppointmentStatus).WithMany(p => p.Appointments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ScheduledAppointments_AppointmentStatus");

            entity.HasOne(d => d.Employee).WithMany(p => p.Appointments).HasConstraintName("FK_Appointments_Employees");

            entity.HasOne(d => d.NoShowReason).WithMany(p => p.Appointments).HasConstraintName("FK_Appointments_NoShowReasons");

            entity.HasOne(d => d.Patient).WithMany(p => p.Appointments).HasConstraintName("FK_ScheduledAppointments_Patients");

            entity.HasOne(d => d.RecurrenceParent).WithMany(p => p.InverseRecurrenceParent).HasConstraintName("FK_Appointments_RecurrenceParent");

            entity.HasOne(d => d.Room).WithMany(p => p.Appointments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Appointments_Rooms");

            entity.HasOne(d => d.Service).WithMany(p => p.Appointments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ScheduledAppointments_Services");

            entity.HasOne(d => d.Waitlist).WithMany(p => p.Appointments).HasConstraintName("FK_Appointments_Waitlist");
        });

        modelBuilder.Entity<AppointmentRecurrence>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Interval).HasDefaultValue(1);
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.BaseAppointment).WithMany(p => p.AppointmentRecurrences)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AppointmentRecurrences_Appointments");
        });

        modelBuilder.Entity<AppointmentStatus>(entity =>
        {
            entity.Property(e => e.AppointmentStatusId).ValueGeneratedNever();
        });

        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedName] IS NOT NULL)");
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles", "dbo");
                        j.HasIndex(new[] { "RoleId" }, "IX_AspNetUserRoles_RoleId");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Id).HasColumnName("Id").HasColumnType("int");
            entity.Property(e => e.UserId).HasColumnName("UserId").HasColumnType("int");
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Id).HasColumnName("Id").HasColumnType("int");
            entity.Property(e => e.RoleId).HasColumnName("RoleId").HasColumnType("int");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs", "dbo", tb => tb.HasComment("Centralized audit log table for tracking all entity changes. Populated by EF Core SaveChanges interceptor."));

            entity.Property(e => e.Action).HasComment("The type of action performed (Create, Update, Delete)");
            entity.Property(e => e.EntityId).HasComment("The primary key value of the entity being audited");
            entity.Property(e => e.EntityType).HasComment("The type of entity being audited (e.g., Patient, Appointment, Bill)");
            entity.Property(e => e.NewValues).HasComment("JSON representation of the entity values after the change (NULL for Delete actions)");
            entity.Property(e => e.OldValues).HasComment("JSON representation of the entity values before the change (NULL for Create actions)");
            entity.Property(e => e.Timestamp).HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<AvailabilityPattern>(entity =>
        {
            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.AvailabilityPatternCreatedByNavigations)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AvailabilityPatterns_CreatedBy_Employees");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.AvailabilityPatternUpdatedByNavigations).HasConstraintName("FK_AvailabilityPatterns_UpdatedBy_Employees");
        });

        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<Bill>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Appointment).WithMany(p => p.Bills).HasConstraintName("FK_Bills_Appointments_Workflow");

            entity.HasOne(d => d.BillStatus).WithMany(p => p.Bills)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bills_BillStatuses");

            entity.HasOne(d => d.Patient).WithMany(p => p.Bills).HasConstraintName("FK_Bills_Patients");

            entity.HasOne(d => d.PaymentMethod).WithMany(p => p.Bills).HasConstraintName("FK_Bills_PaymentMethods");

            entity.HasOne(d => d.Service).WithMany(p => p.Bills)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Bills_Services");

            entity.HasOne(d => d.Visit).WithMany(p => p.Bills).HasConstraintName("FK_Bills_Visits");
        });

        modelBuilder.Entity<BillPayment>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.PaidAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.BankAccount).WithMany(p => p.BillPayments)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_BillPayments_BankAccounts");

            entity.HasOne(d => d.Bill).WithMany(p => p.BillPayments).HasConstraintName("FK_BillPayments_Bills");

            entity.HasOne(d => d.PaymentMethod).WithMany(p => p.BillPayments).HasConstraintName("FK_BillPayments_PaymentMethods");
        });

        modelBuilder.Entity<BillStatus>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<City>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.State).WithMany(p => p.Cities)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cities_States");
        });

        modelBuilder.Entity<Clinic>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<ClinicBranch>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Clinic).WithMany(p => p.ClinicBranches).HasConstraintName("FK_ClinicBranches_Clinics");
        });

        modelBuilder.Entity<ComplementaryInsurance>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(e => e.DepartmentId).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.ClinicBranch).WithMany(p => p.Departments).HasConstraintName("FK_Departments_ClinicBranches");
        });

        modelBuilder.Entity<DocumentType>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MaxFileSizeMB).HasDefaultValue(10);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.EmployeeId).HasName("PK__Doctors__3214EC075286EA9B");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<EmployeePosition>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Employee).WithMany(p => p.EmployeePositions).HasConstraintName("FK_EmployeePositions_Employees");
        });

        modelBuilder.Entity<Gender>(entity =>
        {
            entity.HasKey(e => e.GenderId).HasName("PK__Genders__4E24E9F7E33E4DE9");

            entity.Property(e => e.GenderId).ValueGeneratedNever();
        });

        modelBuilder.Entity<Insurance>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.InsuranceType).WithMany(p => p.Insurances)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Insurances_InsuranceTypes");
        });

        modelBuilder.Entity<InsuranceType>(entity =>
        {
            entity.HasKey(e => e.InsuranceTypeId).HasName("PK__Insuranc__9D7E7CC5551762AC");

            entity.Property(e => e.InsuranceTypeId).ValueGeneratedNever();
        });

        modelBuilder.Entity<NoShowReason>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Appointment).WithMany(p => p.NotificationLogs).HasConstraintName("FK_NotificationLogs_Appointments");

            entity.HasOne(d => d.Patient).WithMany(p => p.NotificationLogs).HasConstraintName("FK_NotificationLogs_Patients");

            entity.HasOne(d => d.Template).WithMany(p => p.NotificationLogs)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_NotificationLogs_NotificationTemplates");

            entity.HasOne(d => d.Visit).WithMany(p => p.NotificationLogs).HasConstraintName("FK_NotificationLogs_Visits");
        });

        modelBuilder.Entity<NotificationTemplate>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Language).HasDefaultValue("fa");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.PatientId).HasName("PK__Patients__3214EC07E130203A");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.FirstVisitDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.NationalCode).HasDefaultValue("");
            entity.Property(e => e.PatientCode).HasDefaultValue("");

            entity.HasOne(d => d.City).WithMany(p => p.Patients)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Patients_Cities");

            entity.HasOne(d => d.ComplementaryInsurance).WithMany(p => p.Patients).HasConstraintName("FK_Patients_ComplementaryInsurances");

            entity.HasOne(d => d.Gender).WithMany(p => p.Patients).HasConstraintName("FK_Patients_Genders");

            entity.HasOne(d => d.Insurance).WithMany(p => p.Patients).HasConstraintName("FK_Patients_Insurances");

            entity.HasOne(d => d.State).WithMany(p => p.Patients)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Patients_States");
        });

        modelBuilder.Entity<PatientAllergy>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Severity).HasDefaultValue("Mild");

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientAllergies).HasConstraintName("FK_PatientAllergies_Patients");
        });

        modelBuilder.Entity<PatientDocument>(entity =>
        {
            entity.HasIndex(e => e.FileName, "IX_PatientDocuments_FileName").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.IsDeleted, "IX_PatientDocuments_IsDeleted").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.DocumentType).WithMany(p => p.PatientDocuments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PatientDocuments_DocumentTypes");

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientDocuments).HasConstraintName("FK_PatientDocuments_Patients");
        });

        modelBuilder.Entity<PatientFamilyHistory>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientFamilyHistories).HasConstraintName("FK_PatientFamilyHistory_Patients");
        });

        modelBuilder.Entity<PatientMedication>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientMedications).HasConstraintName("FK_PatientMedications_Patients");
        });

        modelBuilder.Entity<PatientNotificationPreference>(entity =>
        {
            entity.Property(e => e.AppointmentReminders).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.EmailEnabled).HasDefaultValue(true);
            entity.Property(e => e.PaymentReminders).HasDefaultValue(true);
            entity.Property(e => e.PreferredLanguage).HasDefaultValue("fa");
            entity.Property(e => e.SmsEnabled).HasDefaultValue(true);
            entity.Property(e => e.VisitReminders).HasDefaultValue(true);

            entity.HasOne(d => d.Patient).WithOne(p => p.PatientNotificationPreference).HasConstraintName("FK_PatientNotificationPreferences_Patients");
        });

        modelBuilder.Entity<PatientVisitService>(entity =>
        {
            entity.HasKey(e => new { e.VisitId, e.ServiceId }).HasName("PK__PatientV__4D3AA1DE4D09D61B");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Description).HasDefaultValue("");

            entity.HasOne(d => d.Employee).WithMany(p => p.PatientVisitServices)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PatientVisitServices_Employees");

            entity.HasOne(d => d.Service).WithMany(p => p.PatientVisitServices)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PatientVisitServices_Services");

            entity.HasOne(d => d.Visit).WithMany(p => p.PatientVisitServices).HasConstraintName("FK_PatientVisitServices_Visits1");
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Clinic).WithMany(p => p.Positions).HasConstraintName("FK_Positions_Clinics");
        });

        modelBuilder.Entity<RecurringAvailability>(entity =>
        {
            entity.HasIndex(e => new { e.ServiceId, e.DayOfWeek }, "IX_RecurringAvailability_Service_Day").HasFilter("([IsActive]=(1))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Employee).WithMany(p => p.RecurringAvailabilities).HasConstraintName("FK_RecurringAvailability_Employees");

            entity.HasOne(d => d.Service).WithMany(p => p.RecurringAvailabilities)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RecurringAvailability_Services");
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasOne(d => d.Department).WithMany(p => p.Rooms)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Departments");

            entity.HasOne(d => d.RoomType).WithMany(p => p.Rooms)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_RoomTypes");

            entity.HasMany(d => d.Services).WithMany(p => p.Rooms)
                .UsingEntity<Dictionary<string, object>>(
                    "RoomService",
                    r => r.HasOne<Service>().WithMany()
                        .HasForeignKey("ServiceId")
                        .HasConstraintName("FK_RoomServices_Services"),
                    l => l.HasOne<Room>().WithMany()
                        .HasForeignKey("RoomId")
                        .HasConstraintName("FK_RoomServices_Rooms"),
                    j =>
                    {
                        j.HasKey("RoomId", "ServiceId");
                        j.ToTable("RoomServices", "dbo");
                    });
        });

        modelBuilder.Entity<RoomType>(entity =>
        {
            entity.Property(e => e.RoomTypeId).ValueGeneratedNever();
        });

        modelBuilder.Entity<SalaryPayment>(entity =>
        {
            entity.Property(e => e.SalaryPaymentId).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.PaidAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.BankAccount).WithMany(p => p.SalaryPayments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalaryPayments_BankAccounts");

            entity.HasOne(d => d.Clinic).WithMany(p => p.SalaryPayments).HasConstraintName("FK_SalaryPayments_Clinics");

            entity.HasOne(d => d.Employee).WithMany(p => p.SalaryPayments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalaryPayments_Employees");
        });

        modelBuilder.Entity<SavedSearchFilter>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.ServiceId).HasName("PK__Services__3214EC07373DE3BE");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Department).WithMany(p => p.Services)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Services_Departments");
        });

        modelBuilder.Entity<State>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<Visit>(entity =>
        {
            entity.HasKey(e => e.VisitId).HasName("PK__Visits__4D3AA1DEC599B9A1");

            entity.Property(e => e.VisitId).ValueGeneratedNever();
            entity.Property(e => e.AdditionalNotes).HasDefaultValue("");
            entity.Property(e => e.Description).HasDefaultValue("");
            entity.Property(e => e.PrescriptionDetails).HasDefaultValue("");
            entity.Property(e => e.ServicesReceivedSummary).HasDefaultValue("");
            entity.Property(e => e.VisitStatus).HasDefaultValue("Scheduled");

            entity.HasOne(d => d.Appointment).WithOne(p => p.Visit).HasForeignKey<Visit>(d => d.AppointmentId)
                .HasConstraintName("FK_Visits_Appointments");

            entity.HasOne(d => d.MainPractitioner).WithMany(p => p.Visits)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Visits_Employees");

            entity.HasOne(d => d.Patient).WithMany(p => p.Visits)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Visits_Patients");

            entity.HasOne(d => d.Room).WithMany(p => p.Visits).HasConstraintName("FK_Visits_Rooms");

            entity.HasOne(d => d.VisitType).WithMany(p => p.Visits)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Visits_VisitTypes");
        });

        modelBuilder.Entity<VisitType>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.RequiresAppointment).HasDefaultValue(true);
        });

        modelBuilder.Entity<Waitlist>(entity =>
        {
            entity.Property(e => e.AddedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Priority).HasDefaultValue(1);
            entity.Property(e => e.Status).HasDefaultValue("Active");

            entity.HasOne(d => d.Employee).WithMany(p => p.Waitlists).HasConstraintName("FK_Waitlist_Employees");

            entity.HasOne(d => d.Patient).WithMany(p => p.Waitlists)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Waitlist_Patients");

            entity.HasOne(d => d.Service).WithMany(p => p.Waitlists)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Waitlist_Services");
        });

        modelBuilder.Entity<vw_ActivePatient>(entity =>
        {
            entity.ToView("vw_ActivePatients", "dbo");
        });

        modelBuilder.Entity<vw_ActiveWaitlist>(entity =>
        {
            entity.ToView("vw_ActiveWaitlist", "dbo");
        });

        modelBuilder.Entity<vw_AppointmentAnalytic>(entity =>
        {
            entity.ToView("vw_AppointmentAnalytics", "dbo");
        });

        modelBuilder.Entity<vw_AppointmentSearch>(entity =>
        {
            entity.ToView("vw_AppointmentSearch", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.AppointmentStatusId).HasColumnName("AppointmentStatusId").HasColumnType("int");
            entity.Property(e => e.NoShowReasonId).HasColumnName("NoShowReasonId").HasColumnType("int");
        });

        modelBuilder.Entity<vw_AvailableSlotsSummary>(entity =>
        {
            entity.ToView("vw_AvailableSlotsSummary", "dbo");
        });

        modelBuilder.Entity<vw_EmployeeProductivity>(entity =>
        {
            entity.ToView("vw_EmployeeProductivity", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Year).HasColumnName("Year").HasColumnType("int");
            entity.Property(e => e.Month).HasColumnName("Month").HasColumnType("int");
            entity.Property(e => e.CompletedAppointments).HasColumnName("CompletedAppointments").HasColumnType("int");
            entity.Property(e => e.NoShows).HasColumnName("NoShows").HasColumnType("int");
        });

        modelBuilder.Entity<vw_FinancialSummary>(entity =>
        {
            entity.ToView("vw_FinancialSummary", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Year).HasColumnName("Year").HasColumnType("int");
            entity.Property(e => e.Month).HasColumnName("Month").HasColumnType("int");
            entity.Property(e => e.PaidBills).HasColumnName("PaidBills").HasColumnType("int");
            entity.Property(e => e.PartialBills).HasColumnName("PartialBills").HasColumnType("int");
            entity.Property(e => e.PendingBills).HasColumnName("PendingBills").HasColumnType("int");
            entity.Property(e => e.CancelledBills).HasColumnName("CancelledBills").HasColumnType("int");
        });

        modelBuilder.Entity<vw_MedicalPractitionerDailySchedule>(entity =>
        {
            entity.ToView("vw_MedicalPractitionerDailySchedule", "dbo");
        });

        modelBuilder.Entity<vw_PatientAppointmentsOverview>(entity =>
        {
            entity.ToView("vw_PatientAppointmentsOverview", "dbo");
        });

        modelBuilder.Entity<vw_PatientContact>(entity =>
        {
            entity.ToView("vw_PatientContacts", "dbo");
        });

        modelBuilder.Entity<vw_PatientMedicalSummary>(entity =>
        {
            entity.ToView("vw_PatientMedicalSummary", "dbo");

            entity.Property(e => e.PatientId).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<vw_PatientStatistic>(entity =>
        {
            entity.ToView("vw_PatientStatistics", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Age).HasColumnName("Age").HasColumnType("int");
            entity.Property(e => e.CompletedAppointments).HasColumnName("CompletedAppointments").HasColumnType("int");
            entity.Property(e => e.CancelledAppointments).HasColumnName("CancelledAppointments").HasColumnType("int");
            entity.Property(e => e.NoShowAppointments).HasColumnName("NoShowAppointments").HasColumnType("int");
        });

        modelBuilder.Entity<vw_ServicePerformance>(entity =>
        {
            entity.ToView("vw_ServicePerformance", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.Year).HasColumnName("Year").HasColumnType("int");
            entity.Property(e => e.Month).HasColumnName("Month").HasColumnType("int");
            entity.Property(e => e.Duration).HasColumnName("Duration").HasColumnType("int");
            entity.Property(e => e.CompletedAppointments).HasColumnName("CompletedAppointments").HasColumnType("int");
            entity.Property(e => e.CancelledAppointments).HasColumnName("CancelledAppointments").HasColumnType("int");
            entity.Property(e => e.MalePatients).HasColumnName("MalePatients").HasColumnType("int");
            entity.Property(e => e.FemalePatients).HasColumnName("FemalePatients").HasColumnType("int");
        });

        modelBuilder.Entity<vw_ServiceUtilization>(entity =>
        {
            entity.ToView("vw_ServiceUtilization", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.AppointmentsThisMonth).HasColumnName("AppointmentsThisMonth").HasColumnType("int");
            entity.Property(e => e.AppointmentsLastMonth).HasColumnName("AppointmentsLastMonth").HasColumnType("int");
            entity.Property(e => e.AppointmentsThisYear).HasColumnName("AppointmentsThisYear").HasColumnType("int");
            entity.Property(e => e.AverageMonthlyAppointments).HasColumnName("AverageMonthlyAppointments").HasColumnType("int");
        });

        modelBuilder.Entity<vw_UpcomingAppointment>(entity =>
        {
            entity.ToView("vw_UpcomingAppointments", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.AppointmentStatusId).HasColumnName("AppointmentStatusId").HasColumnType("int");
        });

        modelBuilder.Entity<vw_WorkflowStatus>(entity =>
        {
            entity.ToView("vw_WorkflowStatus", "dbo");
            
            // Explicit column type mappings to prevent string to int casting errors
            entity.Property(e => e.AppointmentStatusId).HasColumnName("AppointmentStatusId").HasColumnType("int");
            entity.Property(e => e.VisitDuration).HasColumnName("VisitDuration").HasColumnType("int");
            entity.Property(e => e.BillStatusId).HasColumnName("BillStatusId").HasColumnType("int");
            entity.Property(e => e.DaysSinceAppointment).HasColumnName("DaysSinceAppointment").HasColumnType("int");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
