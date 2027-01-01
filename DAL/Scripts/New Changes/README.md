# Physical Therapy Clinic Appointment Management System

A comprehensive SQL Server database solution for managing physical therapy appointments with hourly availability slots, capacity management, and complete audit trails.

---

## 📋 Overview

This system enables physical therapy clinics to:
- **Define hourly time slots** with configurable patient capacity
- **Manage service-based scheduling** with different capacities per service
- **Assign therapists** to specific time slots (optional)
- **Track patient appointments** from booking to completion
- **Create recurring schedules** using weekly templates
- **Maintain complete audit history** of all changes
- **Generate comprehensive reports** on utilization, revenue, and productivity

---

## 🎯 Key Features

### 1. Flexible Availability Management
- Define time slots with customizable capacity (e.g., 4 patients per hour)
- Set different capacities for different services
- Optional therapist assignment to slots
- Automatic capacity tracking to prevent overbooking

### 2. Smart Scheduling
- **Recurring Templates**: Define weekly patterns once, generate slots automatically
- **Bulk Generation**: Create slots for weeks or months in advance
- **Service-Specific**: Different services can have different durations and capacities

### 3. Complete Appointment Lifecycle
- **Booking**: Reserve slots for patients with relevant information
- **Status Tracking**: Monitor appointments from scheduled → confirmed → in progress → completed
- **Check-In/Out**: Track actual arrival and departure times
- **Clinical Notes**: Record treatment notes and recommendations
- **Cancellation**: Proper cancellation workflow with reason tracking

### 4. Audit & History
- Complete history of all appointment changes
- Track who made changes and when
- Record reasons for cancellations and reschedules

### 5. Ready-to-Use Reports
- Available slots summary
- Patient appointments overview
- Therapist daily schedules
- Utilization rates
- Revenue projections
- No-show analysis

---

## 📦 What's Included

### Core Files

1. **PhysicalTherapyAppointmentSystem.sql**
   - Main installation script
   - Creates all tables, views, stored procedures, and indexes
   - ~800 lines of production-ready SQL code

2. **PhysicalTherapyAppointmentSystem_UserGuide.md**
   - Comprehensive user documentation
   - Detailed usage examples
   - Common scenarios and workflows
   - Best practices

3. **QuickReferenceGuide.sql**
   - 10 sections of common queries
   - Copy-paste ready SQL statements
   - Covers all major operations
   - ~500 lines of example queries

4. **Implementation_StepByStep.md**
   - Step-by-step installation guide
   - Testing procedures
   - Go-live checklist
   - Troubleshooting guide

5. **README.md** (this file)
   - Project overview
   - Quick start guide
   - File descriptions

---

## 🚀 Quick Start

### Prerequisites
- SQL Server 2016 or later
- Existing database with:
  - `Patients` table
  - `Employees` table (therapists)
  - `Services` table

### Installation (5 minutes)

1. **Backup your database**
   ```sql
   BACKUP DATABASE [YourDatabase] TO DISK = 'C:\Backup\YourDatabase.bak';
   ```

2. **Run the main script**
   - Open `PhysicalTherapyAppointmentSystem.sql` in SSMS
   - Change `USE [master]` to your database name
   - Execute the script (F5)

3. **Verify installation**
   ```sql
   -- Should return 4 tables
   SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES 
   WHERE TABLE_NAME LIKE 'PhysicalTherapy%';
   ```

4. **Create your first recurring template**
   ```sql
   INSERT INTO PhysicalTherapyRecurringAvailability
       (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, 
        TotalCapacity, IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
   VALUES
       (2, 1, 1, '09:00:00', '10:00:00', 4, 1, '2025-10-27', 1, GETDATE());
   ```

5. **Generate availability slots**
   ```sql
   EXEC sp_PTGenerateSlotsFromTemplate 
       @TemplateId = 1, 
       @StartDate = '2025-10-27', 
       @EndDate = '2025-11-27', 
       @CreatedBy = 1;
   ```

6. **Book your first appointment**
   ```sql
   DECLARE @AppointmentId BIGINT;
   EXEC sp_PTBookAppointment
       @SlotId = 1,
       @PatientId = 1,
       @IsFirstVisit = 0,
       @ChiefComplaint = 'Back pain',
       @CreatedBy = 1,
       @AppointmentId = @AppointmentId OUTPUT;
   ```

---

## 📊 Database Schema

### Core Tables

#### 1. PhysicalTherapyAvailabilitySlots
Defines available time slots with capacity for appointments.

**Key Fields:**
- `SlotId` - Primary key
- `ServiceId` - FK to Services
- `EmployeeId` - FK to Employees (optional)
- `SlotDate` - Date of the slot
- `SlotStartTime` / `SlotEndTime` - Time range
- `TotalCapacity` - Maximum patients
- `AvailableCapacity` - Remaining slots

#### 2. PhysicalTherapyAppointments
Stores patient appointment bookings.

**Key Fields:**
- `AppointmentId` - Primary key
- `SlotId` - FK to AvailabilitySlots
- `PatientId` - FK to Patients
- `ServiceId` - FK to Services
- `EmployeeId` - FK to Employees
- `Status` - Current status (Scheduled, Confirmed, InProgress, Completed, etc.)
- `ChiefComplaint` - Reason for visit
- `TreatmentNotes` / `ClinicalNotes` - Session documentation
- `CheckInTime` / `CheckOutTime` - Actual attendance times

#### 3. PhysicalTherapyRecurringAvailability
Templates for weekly recurring schedules.

**Key Fields:**
- `TemplateId` - Primary key
- `ServiceId` - FK to Services
- `DayOfWeek` - 1=Monday, 7=Sunday
- `StartTime` / `EndTime` - Time range
- `TotalCapacity` - Capacity per slot
- `EffectiveFromDate` / `EffectiveToDate` - Active date range

#### 4. PhysicalTherapyAppointmentHistory
Audit trail of all appointment changes.

**Key Fields:**
- `HistoryId` - Primary key
- `AppointmentId` - FK to Appointments
- `Action` - What changed (Created, Updated, Cancelled, etc.)
- `OldStatus` / `NewStatus` - Status changes
- `ChangeReason` - Why the change was made

### Views

- **vw_PTAvailableSlotsSummary** - User-friendly view of available slots
- **vw_PTPatientAppointmentsOverview** - Complete appointment details with patient info
- **vw_PTTherapistDailySchedule** - Daily schedule for therapists

### Stored Procedures

- **sp_PTGenerateSlotsFromTemplate** - Auto-generate slots from recurring templates
- **sp_PTBookAppointment** - Book a new appointment (handles capacity)
- **sp_PTCancelAppointment** - Cancel appointment (restores capacity)

---

## 📖 Usage Examples

### View Available Slots
```sql
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE SlotDate >= CAST(GETDATE() AS DATE)
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;
```

### Book an Appointment
```sql
DECLARE @NewAppointmentId BIGINT;
EXEC sp_PTBookAppointment
    @SlotId = 15,
    @PatientId = 42,
    @IsFirstVisit = 0,
    @ChiefComplaint = 'Shoulder pain',
    @CreatedBy = 1,
    @AppointmentId = @NewAppointmentId OUTPUT;
```

### View Today's Schedule
```sql
SELECT * FROM vw_PTTherapistDailySchedule
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY TherapistName, AppointmentStartTime;
```

### Check In a Patient
```sql
UPDATE PhysicalTherapyAppointments
SET Status = 'InProgress',
    CheckInTime = GETDATE()
WHERE AppointmentId = 123;
```

### Complete an Appointment
```sql
UPDATE PhysicalTherapyAppointments
SET Status = 'Completed',
    CheckOutTime = GETDATE(),
    TreatmentNotes = 'Applied manual therapy to lumbar spine',
    ClinicalNotes = 'ROM improved by 15%. Patient reports decreased pain.',
    NextAppointmentRecommendation = 'Follow-up in 3 days'
WHERE AppointmentId = 123;
```

---

## 🎨 System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                  APPOINTMENT SYSTEM                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────────────────┐      ┌────────────────────────┐  │
│  │   Recurring          │      │   Availability         │  │
│  │   Templates          │─────▶│   Slots                │  │
│  │   (Weekly patterns)  │      │   (Specific dates)     │  │
│  └──────────────────────┘      └────────┬───────────────┘  │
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
└─────────────────────────────────────────────────────────────┘
```

---

## 🔧 Maintenance

### Weekly Tasks
- Generate slots for upcoming weeks (4 weeks out)
- Review appointment statistics
- Check for no-shows and follow up

### Monthly Tasks
- Analyze utilization rates
- Review and adjust capacities
- Archive old appointments (optional)
- Generate management reports

### As Needed
- Update recurring templates for holidays
- Adjust therapist schedules
- Add new services
- Update service prices

---

## 📈 Reports & Analytics

The system includes queries for:

- **Utilization Rate**: How full are your time slots?
- **No-Show Analysis**: Which patients frequently miss appointments?
- **Revenue Projection**: Expected revenue from scheduled appointments
- **Therapist Productivity**: Sessions completed per therapist
- **Service Popularity**: Most requested services
- **Peak Hours**: Busiest appointment times

See `QuickReferenceGuide.sql` Section 7 for all report queries.

---

## 🔒 Security Features

- **Audit Trail**: Every change is logged with user ID and timestamp
- **Data Integrity**: Foreign key constraints prevent orphaned records
- **Check Constraints**: Validate data at database level (e.g., capacity >= 0)
- **Transaction Support**: Critical operations wrapped in transactions
- **User Tracking**: CreatedBy/UpdatedBy fields on all tables

---

## 🐛 Troubleshooting

### Common Issues

1. **Foreign Key Errors**
   - Verify Services, Employees, and Patients exist
   - Check that referenced IDs are correct

2. **Capacity Mismatch**
   - Run capacity recalculation script (see Implementation guide)

3. **Duplicate Slots**
   - Check for duplicate recurring templates
   - Use the duplicate removal script if needed

4. **Views Return No Data**
   - Verify base tables have data
   - Check IsActive and IsDeleted flags

See `Implementation_StepByStep.md` for detailed troubleshooting steps.

---

## 📝 Customization

### Add Custom Fields to Appointments
```sql
ALTER TABLE PhysicalTherapyAppointments
ADD CustomField NVARCHAR(100) NULL;
```

### Add New Appointment Status
```sql
-- Update check constraint to include new status
ALTER TABLE PhysicalTherapyAppointments 
DROP CONSTRAINT CK_PTAppointments_Status;

ALTER TABLE PhysicalTherapyAppointments
ADD CONSTRAINT CK_PTAppointments_Status CHECK (
    Status IN ('Scheduled', 'Confirmed', 'InProgress', 
               'Completed', 'Cancelled', 'NoShow', 'Rescheduled', 'YourNewStatus')
);
```

### Create Custom Reports
See the views and queries in `QuickReferenceGuide.sql` as templates for creating your own custom reports.

---

## 🤝 Contributing

This system was designed to be extensible. Common extensions include:

- **SMS/Email Reminders**: Integrate with notification system
- **Online Booking**: Create web interface using the stored procedures
- **Billing Integration**: Link to your billing system via ServiceId and price
- **Equipment Tracking**: Add equipment assignment to slots
- **Room Management**: Add room assignments to slots

---

## 📄 License

This code is provided as-is for use in your clinic management system. Modify as needed for your specific requirements.

---

## 📞 Support

For questions about:
- **Installation**: See `Implementation_StepByStep.md`
- **Usage**: See `PhysicalTherapyAppointmentSystem_UserGuide.md`
- **Queries**: See `QuickReferenceGuide.sql`

---

## 🎯 Next Steps

1. ✅ Install the system (follow Quick Start above)
2. ✅ Create recurring templates for your clinic's schedule
3. ✅ Generate initial availability slots
4. ✅ Train staff on booking appointments
5. ✅ Set up weekly maintenance routine
6. ✅ Integrate with your existing workflows

---

## 📊 Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2025-10-26 | Initial release |

---

## ✨ Credits

Created for Roya Physical Therapy Clinic
Database: SQL Server 2016+
Date: October 26, 2025

---

**Ready to streamline your appointment management?** Start with the Quick Start guide above!

For detailed installation instructions, see: `Implementation_StepByStep.md`

For comprehensive usage guide, see: `PhysicalTherapyAppointmentSystem_UserGuide.md`

For quick SQL queries, see: `QuickReferenceGuide.sql`

