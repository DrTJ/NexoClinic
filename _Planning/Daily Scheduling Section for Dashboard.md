# Daily Scheduling Section for Dashboard

## Overview

Add a daily scheduling section to the Dashboard page with:

- Persian calendar month day selector (horizontal ribbon)
- Hour-based scheduling UI with patient autocomplete
- AvailabilityPattern model/table for configurable hour ranges
- Endpoint to sync appointments for selected date

## Implementation Steps

### 1. Create AvailabilityPattern Model and Table

- **File**: `DAL/Models/AvailabilityPattern.cs`
- Properties: DayOfWeek (int), StartTime (TimeOnly), EndTime (TimeOnly), StartDate (DateOnly), EndDate (DateOnly?), IsActive (bool)
- Add to `ClinicDataContext.cs`
- **Database**: Create table `AvailabilityPatterns` with appropriate indexes

### 2. Add Patient Search API Endpoint

- **File**: `Website/Controllers/AppointmentController.cs`
- Add `SearchPatients(string query)` action method
- Returns patients where FullName contains query OR NationalCode starts with query
- Returns JSON: `{ patientId, fullName, nationalCode }`

### 3. Add Daily Schedule Sync Endpoint

- **File**: `Website/Controllers/AppointmentController.cs`
- Add `[HttpPost] UpdateDailySchedule(DateTime date, Dictionary<long, int> schedule)` action
- Parameters: `date` (selected date), `schedule` (Dictionary<PatientId, Hour>)
- Logic:
- Delete all appointments for the specified date
- For each entry in dictionary, create new appointment:
- Parse room ID from patient input (format: "PatientName, RoomId")
- Get Room by RoomId, use `ResponsibleEmployeeId` and `DefaultServiceId`
- Get Service by `DefaultServiceId`, use `Duration` property
- Set `AppointmentStatusId = 1` (Scheduled)
- Calculate StartTime and EndTime based on hour and duration
- Set `CreatedBy = 0` (hardcoded for now)

### 4. Update Dashboard View Model

- **File**: `Website/Models/DashboardViewModel.cs`
- Add properties for scheduling section:
- `List<DateTime> MonthDays` (Persian calendar dates for current month)
- `DateTime SelectedDate` (default: today)
- `List<int> AvailableHours` (from AvailabilityPattern for selected date)

### 5. Update Dashboard Controller

- **File**: `Website/Controllers/HomeController.cs`
- Update `Dashboard()` action to:
- Load AvailabilityPatterns for current/selected date
- Calculate available hours based on pattern (StartTime to EndTime)
- Generate Persian calendar month days list
- Load existing appointments for selected date grouped by hour

### 6. Create Scheduling UI Section

- **File**: `Website/Views/Home/Dashboard.cshtml`
- Add new card section below existing appointments table
- **Persian Calendar Ribbon**:
- Horizontal scrollable list of month days
- Display Persian date format (using `PersianDateHelper.GregorianToPersian()`)
- Click handler to update selected date and refresh schedule UI
- **Hour-Based Schedule List**:
- Right-aligned hour labels (12, 13, 14, 15, etc.)
- Text input field for each hour
- Autocomplete dropdown (positioned at cursor)
- Badge display above input for selected patients (with X remove button)
- Support Enter key to select highlighted item
- Support comma-separated room ID input (format: "PatientName, RoomId")

### 7. Implement JavaScript for Scheduling UI

- **File**: `Website/Views/Home/Dashboard.cshtml` (in `@section Scripts`)
- **Date Selection**:
- Handle clicks on Persian calendar days
- Update selected date and reload schedule for that date
- **Patient Autocomplete**:
- AJAX call to `SearchPatients` endpoint on input
- Display dropdown menu at cursor position
- Keyboard navigation (arrow keys, Enter to select)
- Handle comma input for room ID parsing
- **Badge Management**:
- Display selected patients as badges above input
- Remove badge on X click
- Store patient IDs and room IDs per hour
- **Save Schedule**:
- Collect all hour-patient mappings
- Send Dictionary<PatientId, Hour> to `UpdateDailySchedule` endpoint
- Show success/error messages

### 8. Load Existing Appointments

- **File**: `Website/Controllers/HomeController.cs`
- In `Dashboard()` action, load existing appointments for selected date
- Group by hour and pass to view
- **File**: `Website/Views/Home/Dashboard.cshtml`
- Pre-populate text fields and badges with existing appointments
- Display patient names and room IDs

## Key Implementation Details

- **Hour Range**: Determined from AvailabilityPattern table based on:
- Selected date's day of week
- Pattern's StartDate/EndDate range
- IsActive flag
- **Room ID Parsing**: Input format "PatientName, RoomId" - extract room ID after comma
- **Appointment Duration**: Use `Service.Duration` (in minutes) from room's `DefaultServiceId`
- **Date Handling**: Use `PersianDateHelper` for Persian calendar conversions
- **Autocomplete**: Custom implementation with jQuery (no external library needed)
- **Badge Display**: Bootstrap badges with close button (X icon)

## Files to Create/Modify

**New Files:**

- `DAL/Models/AvailabilityPattern.cs`
- Database migration script for `AvailabilityPatterns` table

**Modified Files:**

- `DAL/Models/ClinicDataContext.cs` (add DbSet for AvailabilityPattern)
- `Website/Controllers/AppointmentController.cs` (add SearchPatients and UpdateDailySchedule)
- `Website/Controllers/HomeController.cs` (update Dashboard action)
- `Website/Models/DashboardViewModel.cs` (add scheduling properties)
- `Website/Views/Home/Dashboard.cshtml` (add scheduling UI section and JavaScript)