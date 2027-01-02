using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace RoyaClinic.DAL.Models;

/// <summary>Keeps the clinics on one website apart.</summary>
public partial class ClinicDataContext
{
    private readonly ClinicScope? _scope;

    // Contexts made by hand, without a scope, are only used to check and copy whole databases.
    public ClinicDataContext(DbContextOptions<ClinicDataContext> options, ClinicScope scope)
        : base(options) => _scope = scope;

    public virtual DbSet<Person> People { get; set; }

    public virtual DbSet<PersonLookup> PersonLookups { get; set; }

    // The query filters read these for every query. Zero matches no clinic.
    private bool SeesAllClinics => _scope == null || _scope.AllClinics;
    private int CurrentClinicId => _scope?.ClinicId ?? 0;

    private void ConfigureClinics(ModelBuilder modelBuilder)
    {
        var configure = typeof(ClinicDataContext).GetMethod(nameof(ConfigureOwned), BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var type in modelBuilder.Model.GetEntityTypes().Select(e => e.ClrType).Where(typeof(IClinicOwned).IsAssignableFrom).ToList())
        {
            configure.MakeGenericMethod(type).Invoke(this, new object[] { modelBuilder });
        }

        modelBuilder.Entity<Clinic>().HasQueryFilter(c => SeesAllClinics || c.ClinicId == CurrentClinicId);
        modelBuilder.Entity<ServicePrice>().HasQueryFilter(p => SeesAllClinics || p.Service.ClinicId == CurrentClinicId);
        modelBuilder.Entity<PersonLookup>().HasQueryFilter(p => SeesAllClinics || p.ClinicId == CurrentClinicId);
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasQueryFilter(a => SeesAllClinics || a.ClinicId == CurrentClinicId);
            entity.HasIndex(a => new { a.ClinicId, a.Timestamp }, "IX_AuditLogs_Clinic_Timestamp");
        });

        modelBuilder.Entity<AspNetUser>().HasOne<Clinic>().WithMany().HasForeignKey(u => u.ClinicId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasIndex(p => new { p.IdentityType, p.IdentityNumber }, "UQ_People_Identity").IsUnique();
            entity.HasOne<Gender>().WithMany().HasForeignKey(p => p.GenderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<City>().WithMany().HasForeignKey(p => p.CityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<State>().WithMany().HasForeignKey(p => p.StateId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Patient>().HasOne(p => p.Person).WithMany().HasForeignKey(p => p.PersonId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PersonLookup>().HasIndex(p => new { p.ClinicId, p.LookedUpAt }, "IX_PersonLookups_Clinic_Time");

        // Two clinics may employ the same doctor.
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasIndex(e => new { e.ClinicId, e.Email }, "UQ_Employees_Clinic_Email").IsUnique();
            entity.HasIndex(e => new { e.ClinicId, e.LicenseNumber }, "UQ_Employees_Clinic_License").IsUnique();
        });
    }

    private void ConfigureOwned<T>(ModelBuilder modelBuilder) where T : class, IClinicOwned
    {
        modelBuilder.Entity<T>(entity =>
        {
            entity.HasQueryFilter(e => SeesAllClinics || e.ClinicId == CurrentClinicId);
            // Some of these tables already have this relationship.
            if (!entity.Metadata.GetForeignKeys().Any(f => f.PrincipalEntityType.ClrType == typeof(Clinic)))
            {
                entity.HasOne<Clinic>().WithMany().HasForeignKey(e => e.ClinicId).OnDelete(DeleteBehavior.Restrict);
            }
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        foreach (var check in PrepareChanges())
        {
            if (!check.Query.Any())
            {
                throw new ClinicBoundaryException(check.Error);
            }
        }
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var check in PrepareChanges())
        {
            if (!await check.Query.AnyAsync(cancellationToken))
            {
                throw new ClinicBoundaryException(check.Error);
            }
        }
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// References that the database does not declare. Zero means "none" in these columns.
    /// </summary>
    private static readonly Dictionary<string, Type> UndeclaredReferences = new()
    {
        ["ClinicBranchId"] = typeof(ClinicBranch),
        ["DepartmentId"] = typeof(Department),
        ["MainPositionId"] = typeof(Position),
        ["PositionId"] = typeof(Position),
        ["RoomId"] = typeof(Room),
        ["DefaultServiceId"] = typeof(Service),
        ["ResponsibleEmployeeId"] = typeof(Employee)
    };

    private static readonly HashSet<string> SharedPatientInfo = new()
    {
        nameof(Patient.FirstName), nameof(Patient.LastName), nameof(Patient.FatherName), nameof(Patient.DateOfBirth),
        nameof(Patient.DateOfBirthShamsi), nameof(Patient.GenderId), nameof(Patient.Email), nameof(Patient.Phone),
        nameof(Patient.Address), nameof(Patient.Address2), nameof(Patient.CityId), nameof(Patient.StateId), nameof(Patient.PostalCode)
    };

    private long? _sharedPersonId;

    /// <summary>
    /// The one change that may reach other clinics: the basic information of a shared patient,
    /// and nothing else.
    /// </summary>
    public async Task SaveSharedPatients(long personId, Action<Patient> update)
    {
        var patients = await Patients.IgnoreQueryFilters().Where(p => p.PersonId == personId).ToListAsync();
        patients.ForEach(update);
        _sharedPersonId = personId;
        try
        {
            await SaveChangesAsync();
        }
        finally
        {
            _sharedPersonId = null;
            foreach (var patient in patients.Where(p => !SeesAllClinics && p.ClinicId != CurrentClinicId))
            {
                Entry(patient).State = EntityState.Detached;
            }
        }
    }

    private bool IsSharedUpdate(EntityEntry entry) =>
        _sharedPersonId != null && entry.State == EntityState.Modified
        && entry.Entity is Patient patient && patient.PersonId == _sharedPersonId
        && entry.Properties.Where(p => p.IsModified).All(p => SharedPatientInfo.Contains(p.Metadata.Name));

    /// <summary>
    /// Gives new records their clinic, and lists what must exist in this clinic before saving:
    /// every changed record itself, and every record that a new or changed one points to.
    /// </summary>
    private List<(IQueryable<int> Query, string Error)> PrepareChanges()
    {
        var checks = new Dictionary<string, (IQueryable<int>, string)>();
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.State == EntityState.Modified)
            {
                KeepUnsetCreation(entry);
            }
            if (SeesAllClinics || entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }
            if (entry.Entity is AuditLog log)
            {
                log.ClinicId ??= _scope!.ClinicId;
                continue;
            }
            if (IsSharedUpdate(entry))
            {
                continue;
            }

            var name = entry.Metadata.ClrType.Name;
            if (entry.Entity is IClinicOwned owned)
            {
                if (CurrentClinicId == 0)
                {
                    throw new ClinicBoundaryException($"Changing a {name} needs a clinic");
                }
                if (entry.State != EntityState.Added)
                {
                    // A form can send any number, and an entity attached by hand claims any owner.
                    // Only the database knows who owns the record.
                    var clinic = entry.Property(nameof(IClinicOwned.ClinicId));
                    clinic.CurrentValue = CurrentClinicId;
                    clinic.IsModified = false;
                }
                else if (owned.ClinicId != 0 && owned.ClinicId != CurrentClinicId)
                {
                    throw new ClinicBoundaryException($"The new {name} belongs to another clinic");
                }
                else
                {
                    owned.ClinicId = CurrentClinicId;
                }
            }
            if (entry.State != EntityState.Added && entry.Metadata.GetQueryFilter() != null)
            {
                var key = entry.Metadata.FindPrimaryKey()!.Properties;
                Require(checks, entry.Metadata, key.Select(k => entry.Property(k.Name).OriginalValue!).ToArray(), $"This {name} is not in the current clinic");
            }
            if (entry.State == EntityState.Deleted)
            {
                continue;
            }

            var declared = entry.Metadata.GetForeignKeys().Where(f => f.Properties.Count == 1)
                .ToLookup(f => f.Properties[0].Name, f => f.PrincipalEntityType);
            foreach (var property in entry.Properties)
            {
                // What does not change is not written either. A referral points to a patient of each of its two clinics.
                if (entry.State == EntityState.Modified && !property.IsModified)
                {
                    continue;
                }
                var target = declared[property.Metadata.Name].FirstOrDefault();
                if (target == null && UndeclaredReferences.TryGetValue(property.Metadata.Name, out var type)
                    && type != entry.Metadata.ClrType && property.CurrentValue is not (null or 0 or 0L))
                {
                    target = Model.FindEntityType(type);
                }
                // A temporary value points to a record that is being added in the same save.
                if (target == null || !(typeof(IClinicOwned).IsAssignableFrom(target.ClrType) || target.ClrType == typeof(Referral) || target.ClrType == typeof(ReferralEntry))
                    || property.CurrentValue == null || property.IsTemporary || IsBeingAdded(target.ClrType, property.CurrentValue))
                {
                    continue;
                }
                Require(checks, target, new[] { property.CurrentValue }, $"The {target.ClrType.Name} of this {name} is not in the current clinic");
            }
        }
        return checks.Values.ToList();
    }

    private bool IsBeingAdded(Type type, object key) => ChangeTracker.Entries().Any(e =>
        e.State == EntityState.Added && e.Metadata.ClrType == type
        && e.Metadata.FindPrimaryKey()!.Properties is [var property] && key.Equals(e.Property(property.Name).CurrentValue));

    private void Require(Dictionary<string, (IQueryable<int>, string)> checks, IEntityType type, object[] key, string error)
    {
        var id = $"{type.Name}:{string.Join(",", key)}";
        if (!checks.ContainsKey(id))
        {
            var query = typeof(ClinicDataContext).GetMethod(nameof(FindInClinic), BindingFlags.Instance | BindingFlags.NonPublic)!
                .MakeGenericMethod(type.ClrType)
                .Invoke(this, new object[] { type.FindPrimaryKey()!.Properties, key })!;
            checks[id] = ((IQueryable<int>)query, error);
        }
    }

    // The query filter limits this to the current clinic.
    private IQueryable<int> FindInClinic<T>(IReadOnlyList<IProperty> key, object[] values) where T : class
    {
        var entity = Expression.Parameter(typeof(T), "e");
        var matches = key.Select((k, i) =>
        {
            var property = Expression.Property(entity, k.PropertyInfo!);
            return Expression.Equal(property, Expression.Constant(Convert.ChangeType(values[i], property.Type), property.Type));
        }).Aggregate(Expression.AndAlso);
        return Set<T>().AsNoTracking().Where(Expression.Lambda<Func<T, bool>>(matches, entity)).Select(_ => 1);
    }

    /// <summary>
    /// Edit forms do not send when and by whom a record was created. Saving the form must not
    /// clear it.
    /// </summary>
    private static void KeepUnsetCreation(EntityEntry entry)
    {
        foreach (var name in new[] { "CreatedAt", "CreatedBy" })
        {
            if (entry.Metadata.FindProperty(name) != null)
            {
                var property = entry.Property(name);
                if (property.IsModified && property.CurrentValue is null or 0 or 0L || property.CurrentValue is DateTime { Ticks: 0 })
                {
                    property.IsModified = false;
                }
            }
        }
    }
}
