using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext : IdentityDbContext<AspNetUser, AspNetRole, string>
{
    public ClinicDataContext()
    {
    }

    public ClinicDataContext(DbContextOptions<ClinicDataContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Appointment> Appointments { get; set; }


    public virtual DbSet<BankAccount> BankAccounts { get; set; }

    public virtual DbSet<Bill> Bills { get; set; }

    public virtual DbSet<City> Cities { get; set; }

    public virtual DbSet<BillPayment> BillPayments { get; set; }

    public virtual DbSet<Clinic> Clinics { get; set; }

    public virtual DbSet<ClinicBranch> ClinicBranches { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<EmployeePosition> EmployeePositions { get; set; }

    public virtual DbSet<Patient> Patients { get; set; }

    public virtual DbSet<PatientDocument> PatientDocuments { get; set; }

    public virtual DbSet<Position> Positions { get; set; }

    public virtual DbSet<SalaryPayment> SalaryPayments { get; set; }

    public virtual DbSet<Service> Services { get; set; }

    public virtual DbSet<State> States { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=ipv4.royapajoohesh.ir;Database=royapajo_ClinicData;User Id=royapajo_ClinicUser;Password=666666;TrustServerCertificate=true;Persist Security Info=False;MultipleActiveResultSets=True;Encrypt=True;App=EntityFramework");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("royapajo_clinicuser");

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Appointm__3214EC07A7154604");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Status).HasDefaultValue("Scheduled");

            entity.HasOne(d => d.Employee).WithMany(p => p.Appointments).HasConstraintName("FK_Appointments_Employees");

            entity.HasOne(d => d.Service).WithMany(p => p.Appointments).HasConstraintName("FK_Appointments_Services");
        });


        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<Bill>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.TotalCost).IsFixedLength();

            entity.HasOne(d => d.Patient).WithMany(p => p.Bills).HasConstraintName("FK_Bills_Patients");

            entity.HasOne(d => d.Service).WithMany(p => p.Bills)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Bills_Services");
        });

        modelBuilder.Entity<BillPayment>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.PaidAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.BankAccount).WithMany(p => p.BillPayments)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_BillPayments_BankAccounts");

            entity.HasOne(d => d.Bill).WithMany(p => p.BillPayments).HasConstraintName("FK_BillPayments_Bills");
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

        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.ClinicBranch).WithMany(p => p.Departments).HasConstraintName("FK_Departments_ClinicBranches");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Doctors__3214EC075286EA9B");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.MainPosition).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Positions");
        });

        modelBuilder.Entity<EmployeePosition>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Employee).WithMany(p => p.EmployeePositions).HasConstraintName("FK_EmployeePositions_Employees");

            entity.HasOne(d => d.Position).WithMany(p => p.EmployeePositions).HasConstraintName("FK_EmployeePositions_Positions");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Patients__3214EC07E130203A");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<PatientDocument>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientDocuments).HasConstraintName("FK_PatientDocuments_Patients");
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Clinic).WithMany(p => p.Positions).HasConstraintName("FK_Positions_Clinics");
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

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Services__3214EC07373DE3BE");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Department).WithMany(p => p.Services).HasConstraintName("FK_Services_Departments");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
