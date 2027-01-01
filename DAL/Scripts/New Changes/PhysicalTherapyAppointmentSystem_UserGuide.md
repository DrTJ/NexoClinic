# Physical Therapy Appointment Management System
## User Guide and Documentation

---

## Table of Contents
1. [System Overview](#system-overview)
2. [Database Schema](#database-schema)
3. [Key Features](#key-features)
4. [Setup Instructions](#setup-instructions)
5. [Usage Examples](#usage-examples)
6. [Common Scenarios](#common-scenarios)
7. [Best Practices](#best-practices)

---

## System Overview

This appointment management system is specifically designed for physical therapy clinics to efficiently manage:
- **Hourly time slots** with configurable capacity for multiple patients
- **Service-based scheduling** (different services, different capacities)
- **Therapist assignments** (optional per slot)
- **Patient appointment booking** with complete tracking
- **Recurring schedules** using templates
- **Audit history** for all appointment changes

### System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    APPOINTMENT SYSTEM                        │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────────────────┐      ┌────────────────────────┐  │
│  │   Recurring          │      │   Availability         │  │
│  │   Templates          │─────▶│   Slots                │  │
│  │   (Weekly patterns)  │      │   (Specific dates)     │  │
│  └──────────────────────┘      └────────┬───────────────┘  │
│                                          │                   │
│                                          │                   │
│                                          ▼                   │
│                              ┌────────────────────────┐     │
│                              │   Appointments         │     │
│                              │   (Patient bookings)   │     │
│                              └────────┬───────────────┘     │
│                                       │                      │
│                                       ▼                      │
│                              ┌────────────────────────┐     │
│                              │   History              │     │
│                              │   (Audit trail)        │     │
│                              └────────────────────────┘     │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## Database Schema

### 1. PhysicalTherapyAvailabilitySlots
**Purpose**: Define available time slots for appointments

| Column | Type | Description |
|--------|------|-------------|
| SlotId | bigint | Primary key (auto-increment) |
| ServiceId | bigint | FK to Services table |
| EmployeeId | bigint (nullable) | FK to Employees (therapist) |
| SlotDate | date | Date of the slot |
| SlotStartTime | time | Start time of the slot |
| SlotEndTime | time | End time of the slot |
| TotalCapacity | int | Max number of patients |
| AvailableCapacity | int | Remaining slots available |
| IsActive | bit | Whether slot is active |
| Notes | nvarchar(500) | Additional notes |

**Example**:
```sql
SlotId: 1
ServiceId: 5 (Physical Therapy Session)
EmployeeId: 3 (John Smith, PT)
SlotDate: 2025-10-30
SlotStartTime: 09:00:00
SlotEndTime: 10:00:00
TotalCapacity: 4
AvailableCapacity: 2
```

### 2. PhysicalTherapyAppointments
**Purpose**: Store patient appointment bookings

| Column                | Type          | Description                   |
|-----------------------|---------------|-------------------------------|
| AppointmentId         | bigint        | Primary key (auto-increment)  |
| SlotId                | bigint        | FK to AvailabilitySlots       |
| PatientId             | bigint        | FK to Patients                |
| ServiceId             | bigint        | FK to Services                |
| EmployeeId            | bigint        | FK to Employees (therapist)   |
| AppointmentDate       | date          | Date of appointment           |
| AppointmentStartTime  | time          | Start time                    |
| AppointmentEndTime    | time          | End time                      |
| Status                | nvarchar(20)  | Status of appointment         |
| IsFirstVisit          | bit           | First visit flag              |
| ChiefComplaint        | nvarchar(500) | Main reason for visit         |
| TreatmentNotes        | nvarchar(max) | Treatment notes               |
| ClinicalNotes         | nvarchar(max) | Clinical observations         |

**Status Values**:
- `Scheduled` - Appointment is scheduled
- `Confirmed` - Patient confirmed the appointment
- `InProgress` - Patient is currently in session
- `Completed` - Session completed
- `Cancelled` - Appointment cancelled
- `NoShow` - Patient didn't show up
- `Rescheduled` - Appointment was rescheduled

### 3. PhysicalTherapyRecurringAvailability
**Purpose**: Define weekly recurring patterns for slot generation

| Column                | Type          | Description                   |
|-----------------------|---------------|-------------------------------|
| TemplateId            | bigint | Primary key |
| ServiceId             | bigint | FK to Services |
| EmployeeId            | bigint (nullable) | FK to Employees |
| DayOfWeek             | int | 1=Monday, 7=Sunday |
| StartTime             | time | Start time |
| EndTime               | time | End time |
| TotalCapacity         | int | Capacity per slot |
| EffectiveFromDate     | date | When template becomes active |
| EffectiveToDate       | date (nullable) | When template expires |

### 4. PhysicalTherapyAppointmentHistory
**Purpose**: Track all changes to appointments for audit purposes

---

## Key Features

### 1. **Flexible Capacity Management**
- Define different capacities for different services and time slots
- Automatically track available capacity
- Prevent overbooking with database constraints

### 2. **Therapist Assignment**
- Assign specific therapists to time slots (optional)
- View therapist daily schedules
- Track therapist workload

### 3. **Smart Scheduling**
- Recurring availability templates for easy setup
- Auto-generate slots for multiple days/weeks
- Support for multiple patients per time slot

### 4. **Complete Appointment Tracking**
- Track appointment lifecycle (from scheduled to completed)
- Record check-in/check-out times
- Store clinical notes and treatment information
- Cancellation tracking with reasons

### 5. **Audit Trail**
- Complete history of all appointment changes
- Track who made changes and when
- Record reason for changes

### 6. **Ready-to-Use Views**
- Available slots summary
- Patient appointments overview
- Therapist daily schedule

---

## Setup Instructions

### Step 1: Run the Main Script
```sql
-- Run the PhysicalTherapyAppointmentSystem.sql script
-- This will create all tables, views, and stored procedures
```

### Step 2: Verify Existing Data
```sql
-- Check if you have Services defined
SELECT * FROM Services WHERE IsActive = 1;

-- Check if you have Employees (therapists) defined
SELECT * FROM Employees WHERE IsActive = 1 AND IsDeleted = 0;

-- Check if you have Patients
SELECT * FROM Patients WHERE IsDeleted = 0;
```

### Step 3: Create Service Records (if needed)
```sql
-- Example: Create physical therapy services
INSERT INTO Services (DepartmentId, Name, Description, Price, Duration, Category, IsActive, CreatedBy, CreatedAt)
VALUES 
    (1, 'Initial PT Evaluation', 'Comprehensive physical therapy evaluation', 150.00, 60, 'Evaluation', 1, 1, GETDATE()),
    (1, 'PT Treatment Session', 'Standard physical therapy treatment', 100.00, 45, 'Treatment', 1, 1, GETDATE()),
    (1, 'Manual Therapy', 'Hands-on manual therapy techniques', 120.00, 30, 'Treatment', 1, 1, GETDATE()),
    (1, 'Therapeutic Exercise', 'Guided therapeutic exercises', 90.00, 45, 'Treatment', 1, 1, GETDATE());
```

---

## Usage Examples

### Example 1: Create a Recurring Weekly Schedule

```sql
-- Create a template for Monday mornings (9 AM - 12 PM)
-- Physical Therapy Sessions with capacity of 4 patients per hour

INSERT INTO PhysicalTherapyRecurringAvailability
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, 
     IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    -- Monday 9-10 AM
    (2, 1, 1, '09:00:00', '10:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Monday 10-11 AM
    (2, 1, 1, '10:00:00', '11:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Monday 11-12 PM
    (2, 1, 1, '11:00:00', '12:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Monday 2-3 PM
    (2, 1, 1, '14:00:00', '15:00:00', 4, 1, '2025-10-27', 1, GETDATE());

-- Repeat for other days of the week
INSERT INTO PhysicalTherapyRecurringAvailability
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, 
     IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    -- Wednesday 9-10 AM
    (2, 1, 3, '09:00:00', '10:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Wednesday 10-11 AM
    (2, 1, 3, '10:00:00', '11:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Friday 9-10 AM
    (2, 1, 5, '09:00:00', '10:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    -- Friday 10-11 AM
    (2, 1, 5, '10:00:00', '11:00:00', 4, 1, '2025-10-27', 1, GETDATE());
```

### Example 2: Generate Time Slots from Templates

```sql
-- Generate slots for the next 30 days based on template ID 1
DECLARE @Result TABLE (SlotsCreated INT);
INSERT INTO @Result
EXEC sp_PTGenerateSlotsFromTemplate 
    @TemplateId = 1, 
    @StartDate = '2025-10-27', 
    @EndDate = '2025-11-27', 
    @CreatedBy = 1;

SELECT * FROM @Result;

-- Generate slots from all active templates
DECLARE @TemplateId BIGINT;
DECLARE template_cursor CURSOR FOR 
    SELECT TemplateId 
    FROM PhysicalTherapyRecurringAvailability 
    WHERE IsActive = 1 AND EffectiveFromDate <= GETDATE();

OPEN template_cursor;
FETCH NEXT FROM template_cursor INTO @TemplateId;

WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC sp_PTGenerateSlotsFromTemplate 
        @TemplateId = @TemplateId, 
        @StartDate = '2025-10-27', 
        @EndDate = '2025-11-27', 
        @CreatedBy = 1;
        
    FETCH NEXT FROM template_cursor INTO @TemplateId;
END

CLOSE template_cursor;
DEALLOCATE template_cursor;
```

### Example 3: View Available Slots

```sql
-- View all available slots for the next 7 days
SELECT * 
FROM vw_PTAvailableSlotsSummary
WHERE SlotDate BETWEEN CAST(GETDATE() AS DATE) 
    AND DATEADD(DAY, 7, CAST(GETDATE() AS DATE))
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;

-- View available slots for a specific service
SELECT * 
FROM vw_PTAvailableSlotsSummary
WHERE ServiceName = 'PT Treatment Session'
    AND SlotDate >= CAST(GETDATE() AS DATE)
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;
```

### Example 4: Book an Appointment

```sql
-- Book an appointment for a patient
DECLARE @NewAppointmentId BIGINT;

EXEC sp_PTBookAppointment
    @SlotId = 1,                    -- The slot ID from available slots
    @PatientId = 15,                -- Patient ID
    @IsFirstVisit = 1,              -- Is this their first visit?
    @ChiefComplaint = 'Lower back pain for 3 weeks',
    @PatientNotes = 'Patient prefers morning appointments',
    @CreatedBy = 1,                 -- User ID who created the appointment
    @AppointmentId = @NewAppointmentId OUTPUT;

SELECT @NewAppointmentId AS NewAppointmentId;
```

### Example 5: View Patient Appointments

```sql
-- View all appointments for a specific patient
SELECT * 
FROM vw_PTPatientAppointmentsOverview
WHERE PatientName LIKE '%Smith%'
ORDER BY AppointmentDate DESC, AppointmentStartTime;

-- View today's appointments
SELECT * 
FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
    AND Status IN ('Scheduled', 'Confirmed')
ORDER BY AppointmentStartTime;
```

### Example 6: View Therapist Schedule

```sql
-- View a specific therapist's schedule for a date range
SELECT * 
FROM vw_PTTherapistDailySchedule
WHERE TherapistName LIKE '%John Smith%'
    AND AppointmentDate BETWEEN '2025-10-27' AND '2025-10-31'
ORDER BY AppointmentDate, AppointmentStartTime;

-- View all therapists' schedules for today
SELECT * 
FROM vw_PTTherapistDailySchedule
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY TherapistName, AppointmentStartTime;
```

### Example 7: Update Appointment Status

```sql
-- Patient checked in
UPDATE PhysicalTherapyAppointments
SET CheckInTime = GETDATE(),
    Status = 'InProgress',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1
WHERE AppointmentId = 1;

-- Complete appointment with notes
UPDATE PhysicalTherapyAppointments
SET Status = 'Completed',
    CheckOutTime = GETDATE(),
    TreatmentNotes = 'Applied manual therapy to lumbar spine. Patient tolerated treatment well.',
    ClinicalNotes = 'ROM improved by 15%. Patient reports 50% reduction in pain.',
    NextAppointmentRecommendation = 'Follow-up in 3 days for continued treatment',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1
WHERE AppointmentId = 1;
```

### Example 8: Cancel an Appointment

```sql
-- Cancel an appointment using stored procedure
EXEC sp_PTCancelAppointment
    @AppointmentId = 5,
    @CancellationReason = 'Patient requested cancellation due to schedule conflict',
    @CancelledBy = 1;

-- Or manually update
UPDATE PhysicalTherapyAppointments
SET Status = 'Cancelled',
    CancellationReason = 'Emergency - patient hospitalized',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1
WHERE AppointmentId = 10;

-- Don't forget to restore the slot capacity
UPDATE PhysicalTherapyAvailabilitySlots
SET AvailableCapacity = AvailableCapacity + 1,
    UpdatedAt = GETDATE(),
    UpdatedBy = 1
WHERE SlotId = (SELECT SlotId FROM PhysicalTherapyAppointments WHERE AppointmentId = 10);
```

### Example 9: View Appointment History

```sql
-- View history for a specific appointment
SELECT 
    h.*,
    p.FirstName + ' ' + p.LastName AS PatientName
FROM PhysicalTherapyAppointmentHistory h
INNER JOIN PhysicalTherapyAppointments a ON h.AppointmentId = a.AppointmentId
INNER JOIN Patients p ON a.PatientId = p.PatientId
WHERE h.AppointmentId = 5
ORDER BY h.ChangedAt DESC;
```

---

## Common Scenarios

### Scenario 1: Setting Up a New Week's Schedule

```sql
-- 1. Create recurring templates (one-time setup)
-- See Example 1 above

-- 2. Generate slots for the upcoming week
EXEC sp_PTGenerateSlotsFromTemplate 
    @TemplateId = 1, 
    @StartDate = '2025-11-03',  -- Next Monday
    @EndDate = '2025-11-09',    -- Next Sunday
    @CreatedBy = 1;

-- 3. Verify slots were created
SELECT * FROM PhysicalTherapyAvailabilitySlots
WHERE SlotDate BETWEEN '2025-11-03' AND '2025-11-09'
ORDER BY SlotDate, SlotStartTime;
```

### Scenario 2: Patient Calling to Schedule an Appointment

```sql
-- 1. Find available slots for a specific service
SELECT 
    SlotId,
    SlotDate,
    CONVERT(VARCHAR(5), SlotStartTime, 108) AS StartTime,
    CONVERT(VARCHAR(5), SlotEndTime, 108) AS EndTime,
    ServiceName,
    TherapistName,
    AvailableCapacity
FROM vw_PTAvailableSlotsSummary
WHERE ServiceName = 'PT Treatment Session'
    AND SlotDate >= CAST(GETDATE() AS DATE)
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;

-- 2. Book the appointment (patient chooses SlotId = 25)
DECLARE @AppId BIGINT;
EXEC sp_PTBookAppointment
    @SlotId = 25,
    @PatientId = 42,
    @IsFirstVisit = 0,
    @ChiefComplaint = 'Follow-up for shoulder pain',
    @CreatedBy = 1,
    @AppointmentId = @AppId OUTPUT;

-- 3. Send confirmation (integrate with your notification system)
SELECT 
    p.Email,
    p.Phone,
    a.AppointmentDate,
    a.AppointmentStartTime,
    s.Name AS ServiceName
FROM PhysicalTherapyAppointments a
INNER JOIN Patients p ON a.PatientId = p.PatientId
INNER JOIN Services s ON a.ServiceId = s.ServiceId
WHERE a.AppointmentId = @AppId;
```

### Scenario 3: Patient Check-In Process

```sql
-- 1. Find patient's appointment for today
SELECT 
    AppointmentId,
    PatientName,
    AppointmentStartTime,
    ServiceName,
    TherapistName,
    Status
FROM vw_PTPatientAppointmentsOverview
WHERE PatientName LIKE '%[PatientLastName]%'
    AND AppointmentDate = CAST(GETDATE() AS DATE);

-- 2. Check-in the patient
UPDATE PhysicalTherapyAppointments
SET CheckInTime = GETDATE(),
    Status = 'InProgress',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1
WHERE AppointmentId = [AppointmentId];
```

### Scenario 4: End of Day Reports

```sql
-- Daily appointments summary
SELECT 
    Status,
    COUNT(*) AS AppointmentCount,
    SUM(CASE WHEN CheckInTime IS NOT NULL THEN 1 ELSE 0 END) AS CheckedIn,
    SUM(CASE WHEN CheckOutTime IS NOT NULL THEN 1 ELSE 0 END) AS Completed
FROM PhysicalTherapyAppointments
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
GROUP BY Status;

-- Therapist productivity report
SELECT 
    TherapistName,
    COUNT(*) AS TotalAppointments,
    SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END) AS CompletedSessions,
    SUM(CASE WHEN Status = 'NoShow' THEN 1 ELSE 0 END) AS NoShows,
    SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancellations
FROM vw_PTTherapistDailySchedule
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
GROUP BY TherapistName;
```

---

## Best Practices

### 1. **Capacity Planning**
- Set realistic capacities based on actual treatment space and equipment
- Consider therapist-to-patient ratios for quality care
- Review and adjust capacities based on actual utilization

### 2. **Schedule Management**
- Generate slots at least 2-4 weeks in advance
- Review and approve generated slots before making them bookable
- Keep recurring templates updated for holidays and special events

### 3. **Appointment Tracking**
- Always update appointment status (Confirmed, InProgress, Completed)
- Record check-in and check-out times for accurate tracking
- Document clinical notes for continuity of care

### 4. **Cancellation Policy**
- Record cancellation reasons for analytics
- Consider creating a "late cancellation" status for policy enforcement
- Monitor no-show rates and address patterns

### 5. **Data Integrity**
- Use stored procedures for critical operations (booking, cancelling)
- Always maintain the appointment history for audit purposes
- Regularly backup the database

### 6. **Performance Optimization**
- Use the provided indexes for optimal query performance
- Archive old appointments (>1 year) to a history table
- Monitor slow queries and add indexes as needed

### 7. **Reporting**
- Use the provided views for consistent reporting
- Create additional custom views for specific business needs
- Schedule regular reports (daily, weekly, monthly)

---

## Additional Queries for Management

### Utilization Rate
```sql
-- Calculate slot utilization rate
SELECT 
    SlotDate,
    COUNT(*) AS TotalSlots,
    SUM(TotalCapacity) AS TotalCapacity,
    SUM(TotalCapacity - AvailableCapacity) AS BookedSlots,
    CAST(SUM(TotalCapacity - AvailableCapacity) * 100.0 / SUM(TotalCapacity) AS DECIMAL(5,2)) AS UtilizationRate
FROM PhysicalTherapyAvailabilitySlots
WHERE SlotDate >= DATEADD(DAY, -30, GETDATE())
GROUP BY SlotDate
ORDER BY SlotDate DESC;
```

### No-Show Analysis
```sql
-- Analyze no-show patterns
SELECT 
    DATEPART(MONTH, AppointmentDate) AS Month,
    COUNT(*) AS TotalNoShows,
    COUNT(DISTINCT PatientId) AS UniquePatients
FROM PhysicalTherapyAppointments
WHERE Status = 'NoShow'
    AND AppointmentDate >= DATEADD(MONTH, -6, GETDATE())
GROUP BY DATEPART(MONTH, AppointmentDate)
ORDER BY Month DESC;
```

### Revenue Projection
```sql
-- Project revenue from scheduled appointments
SELECT 
    DATEPART(WEEK, a.AppointmentDate) AS WeekNumber,
    COUNT(*) AS ScheduledAppointments,
    SUM(s.Price) AS ProjectedRevenue
FROM PhysicalTherapyAppointments a
INNER JOIN Services s ON a.ServiceId = s.ServiceId
WHERE a.Status IN ('Scheduled', 'Confirmed')
    AND a.AppointmentDate >= CAST(GETDATE() AS DATE)
GROUP BY DATEPART(WEEK, a.AppointmentDate)
ORDER BY WeekNumber;
```

---

## Support and Maintenance

### Regular Maintenance Tasks

**Weekly:**
- Generate slots for upcoming weeks
- Review and confirm scheduled appointments
- Send reminder notifications to patients

**Monthly:**
- Review utilization rates and adjust capacities
- Analyze no-show patterns
- Generate management reports

**Quarterly:**
- Review and update recurring templates
- Archive old appointment data
- Update services and prices as needed

---

## Conclusion

This system provides a comprehensive solution for managing physical therapy appointments with flexible scheduling, capacity management, and complete audit trails. The modular design allows for easy customization and extension based on your clinic's specific needs.

For questions or support, please refer to the SQL script comments or contact your database administrator.

