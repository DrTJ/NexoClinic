# Physical Therapy Appointment System
## Step-by-Step Implementation Guide

---

## Table of Contents
1. [Pre-Implementation Checklist](#pre-implementation-checklist)
2. [Installation Steps](#installation-steps)
3. [Initial Configuration](#initial-configuration)
4. [Testing the System](#testing-the-system)
5. [Going Live](#going-live)
6. [Troubleshooting](#troubleshooting)

---

## Pre-Implementation Checklist

Before implementing the appointment system, ensure you have:

- [ ] SQL Server database access with CREATE TABLE permissions
- [ ] Existing `Patients` table with active patient records
- [ ] Existing `Employees` table with therapist records
- [ ] Existing `Services` table with physical therapy services defined
- [ ] Database backup completed
- [ ] Test environment available (recommended)
- [ ] User IDs for CreatedBy/UpdatedBy fields identified

---

## Installation Steps

### Step 1: Database Backup

**ALWAYS backup your database before making changes!**

```sql
-- Create a backup
BACKUP DATABASE [YourDatabaseName] 
TO DISK = 'C:\Backups\YourDatabaseName_BeforeAppointmentSystem.bak'
WITH FORMAT, INIT, NAME = 'Before Appointment System Implementation';
```

### Step 2: Run the Main Script

1. Open SQL Server Management Studio (SSMS)
2. Connect to your database server
3. Open the file: `PhysicalTherapyAppointmentSystem.sql`
4. **Important**: Change `USE [master]` to `USE [YourDatabaseName]`
5. Execute the script (F5 or click Execute)

```sql
-- Change this line in the script:
USE [master]  -- Change to your actual database name
GO

-- Example:
USE [ClinicDatabase]
GO
```

### Step 3: Verify Installation

Check that all objects were created successfully:

```sql
-- Check tables
SELECT TABLE_NAME 
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME LIKE 'PhysicalTherapy%'
ORDER BY TABLE_NAME;

-- Expected results:
-- PhysicalTherapyAppointmentHistory
-- PhysicalTherapyAppointments
-- PhysicalTherapyAvailabilitySlots
-- PhysicalTherapyRecurringAvailability

-- Check views
SELECT TABLE_NAME 
FROM INFORMATION_SCHEMA.VIEWS 
WHERE TABLE_NAME LIKE 'vw_PT%'
ORDER BY TABLE_NAME;

-- Expected results:
-- vw_PTAvailableSlotsSummary
-- vw_PTPatientAppointmentsOverview
-- vw_PTTherapistDailySchedule

-- Check stored procedures
SELECT ROUTINE_NAME 
FROM INFORMATION_SCHEMA.ROUTINES 
WHERE ROUTINE_TYPE = 'PROCEDURE' 
AND ROUTINE_NAME LIKE 'sp_PT%'
ORDER BY ROUTINE_NAME;

-- Expected results:
-- sp_PTBookAppointment
-- sp_PTCancelAppointment
-- sp_PTGenerateSlotsFromTemplate
```

### Step 4: Verify Foreign Key Relationships

```sql
-- Check that foreign keys were created successfully
SELECT 
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS TableName,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc 
    ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fk.parent_object_id) LIKE 'PhysicalTherapy%'
ORDER BY TableName, ForeignKeyName;
```

---

## Initial Configuration

### Step 1: Review Existing Services

```sql
-- List all active services
SELECT 
    ServiceId,
    Name,
    Description,
    Price,
    Duration,
    Category,
    IsActive
FROM Services
WHERE IsActive = 1
ORDER BY Category, Name;
```

If you don't have physical therapy services yet, create them:

```sql
-- Example: Create physical therapy services
INSERT INTO Services 
    (DepartmentId, Name, Description, Price, Duration, Category, IsActive, CreatedBy, CreatedAt)
VALUES 
    (1, 'Initial PT Evaluation', 'Comprehensive physical therapy evaluation and assessment', 150.00, 60, 'Evaluation', 1, 1, GETDATE()),
    (1, 'PT Treatment Session', 'Standard physical therapy treatment session', 100.00, 45, 'Treatment', 1, 1, GETDATE()),
    (1, 'Manual Therapy', 'Hands-on manual therapy and soft tissue mobilization', 120.00, 30, 'Treatment', 1, 1, GETDATE()),
    (1, 'Therapeutic Exercise', 'Guided therapeutic exercise program', 90.00, 45, 'Treatment', 1, 1, GETDATE()),
    (1, 'Sports Rehabilitation', 'Sports-specific rehabilitation and injury prevention', 110.00, 45, 'Sports', 1, 1, GETDATE());

-- Get the ServiceIds for later use
SELECT ServiceId, Name FROM Services WHERE Category IN ('Evaluation', 'Treatment', 'Sports');
```

### Step 2: Review Active Therapists

```sql
-- List all active therapists/employees
SELECT 
    EmployeeId,
    FirstName + ' ' + LastName AS TherapistName,
    Specialization,
    Email,
    Phone,
    IsActive
FROM Employees
WHERE IsActive = 1 
    AND IsDeleted = 0
    AND Specialization LIKE '%Physical Therap%'
ORDER BY LastName, FirstName;
```

### Step 3: Create Recurring Availability Templates

This is the most important step. Define your clinic's regular schedule:

```sql
-- Example: Monday through Friday schedule for a therapist
-- Therapist works 9 AM - 5 PM with lunch break 12-1 PM

DECLARE @TherapistId BIGINT = 1;  -- Replace with actual EmployeeId
DECLARE @ServiceId BIGINT = 2;    -- Replace with actual ServiceId for PT Treatment
DECLARE @Capacity INT = 4;        -- 4 patients per hour

-- Monday schedule (DayOfWeek = 1)
INSERT INTO PhysicalTherapyRecurringAvailability
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, 
     IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    -- Morning slots
    (@ServiceId, @TherapistId, 1, '09:00:00', '10:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 1, '10:00:00', '11:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 1, '11:00:00', '12:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    -- Lunch break 12-1 PM
    -- Afternoon slots
    (@ServiceId, @TherapistId, 1, '13:00:00', '14:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 1, '14:00:00', '15:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 1, '15:00:00', '16:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 1, '16:00:00', '17:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE());

-- Tuesday schedule (DayOfWeek = 2)
INSERT INTO PhysicalTherapyRecurringAvailability
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, 
     IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    (@ServiceId, @TherapistId, 2, '09:00:00', '10:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '10:00:00', '11:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '11:00:00', '12:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '13:00:00', '14:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '14:00:00', '15:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '15:00:00', '16:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE()),
    (@ServiceId, @TherapistId, 2, '16:00:00', '17:00:00', @Capacity, 1, '2025-10-27', 1, GETDATE());

-- Repeat for Wednesday (3), Thursday (4), Friday (5)
-- Add Saturday/Sunday if your clinic operates on weekends

-- Verify templates were created
SELECT 
    TemplateId,
    ServiceId,
    EmployeeId,
    CASE DayOfWeek
        WHEN 1 THEN 'Monday'
        WHEN 2 THEN 'Tuesday'
        WHEN 3 THEN 'Wednesday'
        WHEN 4 THEN 'Thursday'
        WHEN 5 THEN 'Friday'
        WHEN 6 THEN 'Saturday'
        WHEN 7 THEN 'Sunday'
    END AS DayName,
    FORMAT(StartTime, 'hh:mm tt') AS StartTime,
    FORMAT(EndTime, 'hh:mm tt') AS EndTime,
    TotalCapacity
FROM PhysicalTherapyRecurringAvailability
WHERE IsActive = 1
ORDER BY DayOfWeek, StartTime;
```

### Step 4: Generate Initial Availability Slots

Generate slots for the next 4 weeks:

```sql
-- Calculate date range
DECLARE @StartDate DATE = CAST(GETDATE() AS DATE);
DECLARE @EndDate DATE = DATEADD(WEEK, 4, @StartDate);

PRINT 'Generating slots from ' + CAST(@StartDate AS VARCHAR(10)) + 
      ' to ' + CAST(@EndDate AS VARCHAR(10));

-- Generate slots from each template
DECLARE @TemplateId BIGINT;
DECLARE template_cursor CURSOR FOR 
    SELECT TemplateId 
    FROM PhysicalTherapyRecurringAvailability 
    WHERE IsActive = 1;

OPEN template_cursor;
FETCH NEXT FROM template_cursor INTO @TemplateId;

WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC sp_PTGenerateSlotsFromTemplate 
        @TemplateId = @TemplateId, 
        @StartDate = @StartDate, 
        @EndDate = @EndDate, 
        @CreatedBy = 1;
    
    PRINT 'Generated slots for template: ' + CAST(@TemplateId AS VARCHAR(10));
    
    FETCH NEXT FROM template_cursor INTO @TemplateId;
END

CLOSE template_cursor;
DEALLOCATE template_cursor;

-- Verify slots were created
SELECT 
    COUNT(*) AS TotalSlotsCreated,
    MIN(SlotDate) AS FirstSlotDate,
    MAX(SlotDate) AS LastSlotDate,
    SUM(TotalCapacity) AS TotalCapacity
FROM PhysicalTherapyAvailabilitySlots
WHERE IsActive = 1;

-- View sample of created slots
SELECT TOP 20 * 
FROM vw_PTAvailableSlotsSummary
ORDER BY SlotDate, SlotStartTime;
```

---

## Testing the System

### Test 1: Book a Test Appointment

```sql
-- Step 1: Find a test patient
SELECT TOP 1 
    PatientId,
    FirstName + ' ' + LastName AS PatientName,
    Phone
FROM Patients
WHERE IsDeleted = 0;

-- Step 2: Find an available slot
SELECT TOP 1 * 
FROM vw_PTAvailableSlotsSummary
WHERE SlotDate >= CAST(GETDATE() AS DATE)
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;

-- Step 3: Book the appointment
DECLARE @TestAppointmentId BIGINT;
DECLARE @TestSlotId BIGINT = 1;     -- Replace with SlotId from step 2
DECLARE @TestPatientId BIGINT = 1;  -- Replace with PatientId from step 1

EXEC sp_PTBookAppointment
    @SlotId = @TestSlotId,
    @PatientId = @TestPatientId,
    @IsFirstVisit = 0,
    @ChiefComplaint = 'TEST APPOINTMENT - Shoulder pain',
    @PatientNotes = 'This is a test appointment',
    @CreatedBy = 1,
    @AppointmentId = @TestAppointmentId OUTPUT;

PRINT 'Test appointment created: ' + CAST(@TestAppointmentId AS VARCHAR(10));

-- Step 4: Verify the appointment
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentId = @TestAppointmentId;

-- Step 5: Verify slot capacity decreased
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE SlotId = @TestSlotId;
```

### Test 2: Update Appointment Status

```sql
-- Check in the patient
UPDATE PhysicalTherapyAppointments
SET Status = 'InProgress',
    CheckInTime = GETDATE()
WHERE AppointmentId = @TestAppointmentId;

-- Complete the appointment
UPDATE PhysicalTherapyAppointments
SET Status = 'Completed',
    CheckOutTime = GETDATE(),
    TreatmentNotes = 'TEST: Applied manual therapy',
    ClinicalNotes = 'TEST: Patient responded well to treatment'
WHERE AppointmentId = @TestAppointmentId;

-- Verify status changes
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentId = @TestAppointmentId;
```

### Test 3: Cancel an Appointment

```sql
-- Cancel the test appointment
EXEC sp_PTCancelAppointment
    @AppointmentId = @TestAppointmentId,
    @CancellationReason = 'TEST CANCELLATION',
    @CancelledBy = 1;

-- Verify cancellation
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentId = @TestAppointmentId;

-- Verify slot capacity increased
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE SlotId = @TestSlotId;

-- View appointment history
SELECT * FROM PhysicalTherapyAppointmentHistory
WHERE AppointmentId = @TestAppointmentId
ORDER BY ChangedAt;
```

### Test 4: View Reports

```sql
-- Test all views
SELECT TOP 10 * FROM vw_PTAvailableSlotsSummary
ORDER BY SlotDate, SlotStartTime;

SELECT TOP 10 * FROM vw_PTPatientAppointmentsOverview
ORDER BY AppointmentDate DESC;

SELECT TOP 10 * FROM vw_PTTherapistDailySchedule
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY AppointmentStartTime;
```

---

## Going Live

### Phase 1: Soft Launch (First Week)

1. **Day 1-2: Internal Testing**
   - Have staff book test appointments
   - Practice the check-in/check-out process
   - Test cancellations and rescheduling
   - Verify all reports work correctly

2. **Day 3-4: Limited Patient Use**
   - Start booking real appointments for willing patients
   - Monitor system closely
   - Gather feedback from staff

3. **Day 5-7: Gradual Rollout**
   - Increase the number of bookings
   - Continue monitoring and adjusting
   - Train all staff on the system

### Phase 2: Full Production

```sql
-- Before going live, perform final checks:

-- 1. Verify all templates are correct
SELECT * FROM PhysicalTherapyRecurringAvailability WHERE IsActive = 1;

-- 2. Ensure adequate slots are generated
SELECT 
    SlotDate,
    COUNT(*) AS SlotCount,
    SUM(TotalCapacity) AS TotalCapacity
FROM PhysicalTherapyAvailabilitySlots
WHERE SlotDate >= CAST(GETDATE() AS DATE)
    AND IsActive = 1
GROUP BY SlotDate
ORDER BY SlotDate;

-- 3. Check for any orphaned data
SELECT COUNT(*) FROM PhysicalTherapyAppointments 
WHERE SlotId NOT IN (SELECT SlotId FROM PhysicalTherapyAvailabilitySlots);

-- Should return 0

-- 4. Verify foreign key relationships
SELECT 
    a.AppointmentId,
    a.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    a.ServiceId,
    s.Name AS ServiceName,
    a.EmployeeId,
    e.FirstName + ' ' + e.LastName AS TherapistName
FROM PhysicalTherapyAppointments a
INNER JOIN Patients p ON a.PatientId = p.PatientId
INNER JOIN Services s ON a.ServiceId = s.ServiceId
INNER JOIN Employees e ON a.EmployeeId = e.EmployeeId
WHERE a.AppointmentDate >= CAST(GETDATE() AS DATE);
```

### Weekly Maintenance Schedule

Create a weekly maintenance routine:

```sql
-- Run this every Monday morning:

-- 1. Generate slots for 4 weeks out
DECLARE @StartDate DATE = DATEADD(WEEK, 3, CAST(GETDATE() AS DATE));
DECLARE @EndDate DATE = DATEADD(WEEK, 4, CAST(GETDATE() AS DATE));

DECLARE @TId BIGINT;
DECLARE maint_cursor CURSOR FOR 
    SELECT TemplateId FROM PhysicalTherapyRecurringAvailability WHERE IsActive = 1;

OPEN maint_cursor;
FETCH NEXT FROM maint_cursor INTO @TId;

WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC sp_PTGenerateSlotsFromTemplate 
        @TemplateId = @TId, 
        @StartDate = @StartDate, 
        @EndDate = @EndDate, 
        @CreatedBy = 1;
    FETCH NEXT FROM maint_cursor INTO @TId;
END

CLOSE maint_cursor;
DEALLOCATE maint_cursor;

-- 2. Review last week's statistics
SELECT 
    'Last Week Summary' AS Report,
    COUNT(*) AS TotalAppointments,
    SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END) AS Completed,
    SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
    SUM(CASE WHEN Status = 'NoShow' THEN 1 ELSE 0 END) AS NoShows
FROM PhysicalTherapyAppointments
WHERE AppointmentDate BETWEEN 
    DATEADD(WEEK, -1, CAST(GETDATE() AS DATE)) AND 
    CAST(GETDATE() AS DATE);
```

---

## Troubleshooting

### Issue 1: Foreign Key Constraint Errors

**Problem**: Cannot insert data due to foreign key violations

**Solution**:
```sql
-- Check if referenced data exists
SELECT * FROM Services WHERE ServiceId = [YourServiceId];
SELECT * FROM Employees WHERE EmployeeId = [YourEmployeeId];
SELECT * FROM Patients WHERE PatientId = [YourPatientId];

-- If data doesn't exist, create it first or use existing IDs
```

### Issue 2: Slot Capacity Mismatch

**Problem**: Available capacity doesn't match actual bookings

**Solution**:
```sql
-- Recalculate slot capacities
UPDATE s
SET s.AvailableCapacity = s.TotalCapacity - ISNULL(booking_count.BookedCount, 0),
    s.UpdatedAt = GETDATE(),
    s.UpdatedBy = 1
FROM PhysicalTherapyAvailabilitySlots s
LEFT JOIN (
    SELECT SlotId, COUNT(*) AS BookedCount
    FROM PhysicalTherapyAppointments
    WHERE Status NOT IN ('Cancelled')
    GROUP BY SlotId
) booking_count ON s.SlotId = booking_count.SlotId;

-- Verify the fix
SELECT 
    s.SlotId,
    s.TotalCapacity,
    s.AvailableCapacity,
    COUNT(a.AppointmentId) AS ActualBookings
FROM PhysicalTherapyAvailabilitySlots s
LEFT JOIN PhysicalTherapyAppointments a ON s.SlotId = a.SlotId 
    AND a.Status NOT IN ('Cancelled')
GROUP BY s.SlotId, s.TotalCapacity, s.AvailableCapacity;
```

### Issue 3: Duplicate Slots Created

**Problem**: Running the template generation multiple times created duplicates

**Solution**:
```sql
-- Find duplicates
SELECT 
    ServiceId, 
    EmployeeId, 
    SlotDate, 
    SlotStartTime, 
    SlotEndTime,
    COUNT(*) AS DuplicateCount
FROM PhysicalTherapyAvailabilitySlots
WHERE IsActive = 1
GROUP BY ServiceId, EmployeeId, SlotDate, SlotStartTime, SlotEndTime
HAVING COUNT(*) > 1;

-- Remove duplicates (keeps the one with lowest SlotId)
WITH CTE AS (
    SELECT *,
        ROW_NUMBER() OVER (
            PARTITION BY ServiceId, EmployeeId, SlotDate, SlotStartTime, SlotEndTime 
            ORDER BY SlotId
        ) AS RowNum
    FROM PhysicalTherapyAvailabilitySlots
    WHERE IsActive = 1
)
DELETE FROM CTE WHERE RowNum > 1;
```

### Issue 4: Cannot Cancel Appointment

**Problem**: Stored procedure fails when cancelling

**Solution**:
```sql
-- Check appointment exists and status
SELECT * FROM PhysicalTherapyAppointments WHERE AppointmentId = [YourAppointmentId];

-- If appointment is already cancelled or completed, you may need to handle it differently
-- Or cancel manually:
BEGIN TRANSACTION;

    DECLARE @SlotId BIGINT;
    SELECT @SlotId = SlotId FROM PhysicalTherapyAppointments WHERE AppointmentId = [YourAppointmentId];
    
    UPDATE PhysicalTherapyAppointments
    SET Status = 'Cancelled',
        CancellationReason = 'Manual cancellation',
        UpdatedAt = GETDATE(),
        UpdatedBy = 1
    WHERE AppointmentId = [YourAppointmentId];
    
    UPDATE PhysicalTherapyAvailabilitySlots
    SET AvailableCapacity = AvailableCapacity + 1,
        UpdatedAt = GETDATE(),
        UpdatedBy = 1
    WHERE SlotId = @SlotId;

COMMIT TRANSACTION;
```

### Issue 5: Views Return No Data

**Problem**: Views show no results even though tables have data

**Solution**:
```sql
-- Check if data exists in base tables
SELECT COUNT(*) FROM PhysicalTherapyAvailabilitySlots;
SELECT COUNT(*) FROM PhysicalTherapyAppointments;

-- Check for data type or join issues
-- Verify view definitions
sp_helptext 'vw_PTAvailableSlotsSummary';

-- Try querying the base tables directly
SELECT * FROM PhysicalTherapyAvailabilitySlots WHERE IsActive = 1;
SELECT * FROM PhysicalTherapyAppointments WHERE Status = 'Scheduled';
```

---

## Support Contacts

**Database Administrator**: [Your DBA Contact]
**System Developer**: [Your Developer Contact]
**Clinic Manager**: [Manager Contact]

---

## Additional Resources

- `PhysicalTherapyAppointmentSystem.sql` - Main installation script
- `PhysicalTherapyAppointmentSystem_UserGuide.md` - Comprehensive user guide
- `QuickReferenceGuide.sql` - Common queries and operations

---

## Change Log

| Date | Version | Changes |
|------|---------|---------|
| 2025-10-26 | 1.0 | Initial release |

---

## Feedback and Improvements

As you use the system, document any issues or desired improvements:

```sql
-- Create a feedback/issues table (optional)
CREATE TABLE SystemFeedback (
    FeedbackId INT IDENTITY(1,1) PRIMARY KEY,
    Category NVARCHAR(50), -- 'Bug', 'Feature Request', 'Enhancement'
    Description NVARCHAR(MAX),
    ReportedBy BIGINT,
    ReportedAt DATETIME DEFAULT GETDATE(),
    Status NVARCHAR(20) DEFAULT 'Open', -- 'Open', 'In Progress', 'Resolved'
    Resolution NVARCHAR(MAX),
    ResolvedAt DATETIME
);
```

---

**Congratulations!** Your Physical Therapy Appointment System is now fully configured and ready to use. Remember to backup your database regularly and monitor the system's performance.

