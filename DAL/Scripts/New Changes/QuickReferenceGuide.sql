-- =============================================
-- PHYSICAL THERAPY APPOINTMENT SYSTEM
-- Quick Reference Guide - Common Queries
-- =============================================

-- =============================================
-- SECTION 1: AVAILABILITY MANAGEMENT
-- =============================================

-- 1.1 View all available slots for next 7 days
SELECT 
    SlotId,
    SlotDate,
    FORMAT(SlotStartTime, 'hh:mm tt') AS StartTime,
    FORMAT(SlotEndTime, 'hh:mm tt') AS EndTime,
    ServiceName,
    TherapistName,
    AvailableCapacity,
    TotalCapacity
FROM vw_PTAvailableSlotsSummary
WHERE SlotDate BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 7, CAST(GETDATE() AS DATE))
    AND AvailableCapacity > 0
ORDER BY SlotDate, SlotStartTime;

-- 1.2 View slots for a specific date
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE SlotDate = '2025-11-03'
ORDER BY SlotStartTime;

-- 1.3 View slots for a specific therapist
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE TherapistName = 'John Smith'
    AND SlotDate >= CAST(GETDATE() AS DATE)
ORDER BY SlotDate, SlotStartTime;

-- 1.4 Check slot capacity details
SELECT 
    s.SlotId,
    s.SlotDate,
    s.SlotStartTime,
    srv.Name AS ServiceName,
    s.TotalCapacity,
    s.AvailableCapacity,
    (s.TotalCapacity - s.AvailableCapacity) AS BookedSlots,
    CAST((s.TotalCapacity - s.AvailableCapacity) * 100.0 / s.TotalCapacity AS DECIMAL(5,2)) AS UtilizationPct
FROM PhysicalTherapyAvailabilitySlots s
INNER JOIN Services srv ON s.ServiceId = srv.ServiceId
WHERE s.SlotDate >= CAST(GETDATE() AS DATE)
    AND s.IsActive = 1
ORDER BY s.SlotDate, s.SlotStartTime;

-- =============================================
-- SECTION 2: BOOKING APPOINTMENTS
-- =============================================

-- 2.1 Book a new appointment (using stored procedure)
DECLARE @NewAppointmentId BIGINT;
EXEC sp_PTBookAppointment
    @SlotId = 1,                    -- Replace with actual SlotId
    @PatientId = 1,                 -- Replace with actual PatientId
    @IsFirstVisit = 0,
    @ChiefComplaint = 'Back pain',
    @PatientNotes = 'Patient prefers morning appointments',
    @CreatedBy = 1,                 -- Replace with current user ID
    @AppointmentId = @NewAppointmentId OUTPUT;
SELECT @NewAppointmentId AS NewAppointmentId;

-- 2.2 Find patient by name to get PatientId
SELECT 
    PatientId,
    FirstName + ' ' + LastName AS PatientName,
    Phone,
    Email,
    DateOfBirth
FROM Patients
WHERE LastName LIKE '%Smith%'
    AND IsDeleted = 0;

-- 2.3 Manually book appointment (alternative to stored procedure)
BEGIN TRANSACTION;

    -- Insert appointment
    INSERT INTO PhysicalTherapyAppointments
        (SlotId, PatientId, ServiceId, EmployeeId, AppointmentDate, 
         AppointmentStartTime, AppointmentEndTime, Status, IsFirstVisit,
         ChiefComplaint, PatientNotes, CreatedBy, CreatedAt)
    SELECT 
        s.SlotId,
        1 AS PatientId,  -- Replace with actual PatientId
        s.ServiceId,
        s.EmployeeId,
        s.SlotDate,
        s.SlotStartTime,
        s.SlotEndTime,
        'Scheduled',
        0 AS IsFirstVisit,
        'Neck pain' AS ChiefComplaint,
        '' AS PatientNotes,
        1 AS CreatedBy,  -- Replace with current user ID
        GETDATE()
    FROM PhysicalTherapyAvailabilitySlots s
    WHERE s.SlotId = 1  -- Replace with actual SlotId
        AND s.AvailableCapacity > 0;
    
    -- Update slot capacity
    UPDATE PhysicalTherapyAvailabilitySlots
    SET AvailableCapacity = AvailableCapacity - 1,
        UpdatedAt = GETDATE(),
        UpdatedBy = 1  -- Replace with current user ID
    WHERE SlotId = 1;  -- Replace with actual SlotId

COMMIT TRANSACTION;

-- =============================================
-- SECTION 3: VIEW APPOINTMENTS
-- =============================================

-- 3.1 Today's appointments (all)
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY AppointmentStartTime;

-- 3.2 Today's appointments by status
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
    AND Status = 'Scheduled'  -- or 'Confirmed', 'InProgress', 'Completed'
ORDER BY AppointmentStartTime;

-- 3.3 Patient's upcoming appointments
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE PatientName LIKE '%Smith%'  -- Replace with patient name
    AND AppointmentDate >= CAST(GETDATE() AS DATE)
ORDER BY AppointmentDate, AppointmentStartTime;

-- 3.4 Patient's appointment history
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE PatientName LIKE '%Smith%'  -- Replace with patient name
ORDER BY AppointmentDate DESC, AppointmentStartTime DESC;

-- 3.5 Appointments for a specific therapist today
SELECT * FROM vw_PTTherapistDailySchedule
WHERE TherapistName = 'John Smith'  -- Replace with therapist name
    AND AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY AppointmentStartTime;

-- 3.6 Week view for a therapist
SELECT * FROM vw_PTTherapistDailySchedule
WHERE TherapistName = 'John Smith'  -- Replace with therapist name
    AND AppointmentDate BETWEEN 
        CAST(GETDATE() AS DATE) AND 
        DATEADD(DAY, 7, CAST(GETDATE() AS DATE))
ORDER BY AppointmentDate, AppointmentStartTime;

-- 3.7 All therapists' schedules for today
SELECT * FROM vw_PTTherapistDailySchedule
WHERE AppointmentDate = CAST(GETDATE() AS DATE)
ORDER BY TherapistName, AppointmentStartTime;

-- =============================================
-- SECTION 4: UPDATE APPOINTMENTS
-- =============================================

-- 4.1 Confirm appointment
UPDATE PhysicalTherapyAppointments
SET Status = 'Confirmed',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE AppointmentId = 1;  -- Replace with actual AppointmentId

-- 4.2 Patient check-in
UPDATE PhysicalTherapyAppointments
SET Status = 'InProgress',
    CheckInTime = GETDATE(),
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE AppointmentId = 1;  -- Replace with actual AppointmentId

-- 4.3 Complete appointment with notes
UPDATE PhysicalTherapyAppointments
SET Status = 'Completed',
    CheckOutTime = GETDATE(),
    TreatmentNotes = 'Manual therapy applied to cervical spine',
    ClinicalNotes = 'Range of motion improved by 20%. Patient reports decreased pain.',
    NextAppointmentRecommendation = 'Follow-up in 1 week',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE AppointmentId = 1;  -- Replace with actual AppointmentId

-- 4.4 Mark as No-Show
UPDATE PhysicalTherapyAppointments
SET Status = 'NoShow',
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE AppointmentId = 1;  -- Replace with actual AppointmentId

-- Don't forget to restore slot capacity for no-shows
UPDATE PhysicalTherapyAvailabilitySlots
SET AvailableCapacity = AvailableCapacity + 1,
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE SlotId = (
    SELECT SlotId FROM PhysicalTherapyAppointments 
    WHERE AppointmentId = 1  -- Replace with actual AppointmentId
);

-- =============================================
-- SECTION 5: CANCEL/RESCHEDULE APPOINTMENTS
-- =============================================

-- 5.1 Cancel appointment (using stored procedure)
EXEC sp_PTCancelAppointment
    @AppointmentId = 1,  -- Replace with actual AppointmentId
    @CancellationReason = 'Patient requested cancellation - schedule conflict',
    @CancelledBy = 1;  -- Replace with current user ID

-- 5.2 Cancel appointment (manual)
BEGIN TRANSACTION;

    -- Get the SlotId first
    DECLARE @SlotId BIGINT;
    SELECT @SlotId = SlotId 
    FROM PhysicalTherapyAppointments 
    WHERE AppointmentId = 1;  -- Replace with actual AppointmentId
    
    -- Update appointment
    UPDATE PhysicalTherapyAppointments
    SET Status = 'Cancelled',
        CancellationReason = 'Patient called to cancel',
        UpdatedAt = GETDATE(),
        UpdatedBy = 1  -- Replace with current user ID
    WHERE AppointmentId = 1;  -- Replace with actual AppointmentId
    
    -- Restore slot capacity
    UPDATE PhysicalTherapyAvailabilitySlots
    SET AvailableCapacity = AvailableCapacity + 1,
        UpdatedAt = GETDATE(),
        UpdatedBy = 1  -- Replace with current user ID
    WHERE SlotId = @SlotId;

COMMIT TRANSACTION;

-- 5.3 Reschedule appointment (two-step process)
-- Step 1: Cancel old appointment
EXEC sp_PTCancelAppointment
    @AppointmentId = 1,  -- Old appointment
    @CancellationReason = 'Rescheduled to new date/time',
    @CancelledBy = 1;

-- Step 2: Book new appointment
DECLARE @NewAppointmentId BIGINT;
EXEC sp_PTBookAppointment
    @SlotId = 5,  -- New slot
    @PatientId = 1,
    @IsFirstVisit = 0,
    @ChiefComplaint = 'Continued from previous appointment',
    @CreatedBy = 1,
    @AppointmentId = @NewAppointmentId OUTPUT;

-- =============================================
-- SECTION 6: RECURRING TEMPLATES
-- =============================================

-- 6.1 View all recurring templates
SELECT 
    t.TemplateId,
    s.Name AS ServiceName,
    ISNULL(e.FirstName + ' ' + e.LastName, 'Any Therapist') AS TherapistName,
    CASE t.DayOfWeek
        WHEN 1 THEN 'Monday'
        WHEN 2 THEN 'Tuesday'
        WHEN 3 THEN 'Wednesday'
        WHEN 4 THEN 'Thursday'
        WHEN 5 THEN 'Friday'
        WHEN 6 THEN 'Saturday'
        WHEN 7 THEN 'Sunday'
    END AS DayOfWeek,
    FORMAT(t.StartTime, 'hh:mm tt') AS StartTime,
    FORMAT(t.EndTime, 'hh:mm tt') AS EndTime,
    t.TotalCapacity,
    t.IsActive
FROM PhysicalTherapyRecurringAvailability t
INNER JOIN Services s ON t.ServiceId = s.ServiceId
LEFT JOIN Employees e ON t.EmployeeId = e.EmployeeId
ORDER BY t.DayOfWeek, t.StartTime;

-- 6.2 Create a new recurring template
INSERT INTO PhysicalTherapyRecurringAvailability
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, 
     IsActive, EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    (2,                     -- ServiceId (e.g., PT Treatment Session)
     1,                     -- EmployeeId (or NULL for any therapist)
     1,                     -- DayOfWeek (1=Monday)
     '09:00:00',            -- StartTime
     '10:00:00',            -- EndTime
     4,                     -- TotalCapacity
     1,                     -- IsActive
     '2025-11-01',          -- EffectiveFromDate
     1,                     -- CreatedBy
     GETDATE());            -- CreatedAt

-- 6.3 Generate slots from a template
EXEC sp_PTGenerateSlotsFromTemplate 
    @TemplateId = 1,                -- Replace with actual TemplateId
    @StartDate = '2025-11-01',      -- Start date
    @EndDate = '2025-11-30',        -- End date
    @CreatedBy = 1;                 -- Replace with current user ID

-- 6.4 Generate slots from all active templates for next month
DECLARE @TId BIGINT, @StartDt DATE, @EndDt DATE;
SET @StartDt = CAST(GETDATE() AS DATE);
SET @EndDt = DATEADD(MONTH, 1, @StartDt);

DECLARE template_cursor CURSOR FOR 
    SELECT TemplateId 
    FROM PhysicalTherapyRecurringAvailability 
    WHERE IsActive = 1;

OPEN template_cursor;
FETCH NEXT FROM template_cursor INTO @TId;

WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC sp_PTGenerateSlotsFromTemplate 
        @TemplateId = @TId, 
        @StartDate = @StartDt, 
        @EndDate = @EndDt, 
        @CreatedBy = 1;
    FETCH NEXT FROM template_cursor INTO @TId;
END

CLOSE template_cursor;
DEALLOCATE template_cursor;

-- 6.5 Disable a recurring template
UPDATE PhysicalTherapyRecurringAvailability
SET IsActive = 0,
    EffectiveToDate = GETDATE(),
    UpdatedAt = GETDATE(),
    UpdatedBy = 1  -- Replace with current user ID
WHERE TemplateId = 1;  -- Replace with actual TemplateId

-- =============================================
-- SECTION 7: REPORTS & ANALYTICS
-- =============================================

-- 7.1 Daily appointment summary
SELECT 
    AppointmentDate,
    COUNT(*) AS TotalAppointments,
    SUM(CASE WHEN Status = 'Scheduled' THEN 1 ELSE 0 END) AS Scheduled,
    SUM(CASE WHEN Status = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
    SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END) AS Completed,
    SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
    SUM(CASE WHEN Status = 'NoShow' THEN 1 ELSE 0 END) AS NoShows
FROM PhysicalTherapyAppointments
WHERE AppointmentDate >= DATEADD(DAY, -30, CAST(GETDATE() AS DATE))
GROUP BY AppointmentDate
ORDER BY AppointmentDate DESC;

-- 7.2 Therapist productivity report
SELECT 
    e.FirstName + ' ' + e.LastName AS TherapistName,
    COUNT(a.AppointmentId) AS TotalAppointments,
    SUM(CASE WHEN a.Status = 'Completed' THEN 1 ELSE 0 END) AS CompletedSessions,
    SUM(CASE WHEN a.Status = 'NoShow' THEN 1 ELSE 0 END) AS NoShows,
    SUM(CASE WHEN a.Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancellations,
    CAST(SUM(CASE WHEN a.Status = 'Completed' THEN 1 ELSE 0 END) * 100.0 / 
         NULLIF(COUNT(a.AppointmentId), 0) AS DECIMAL(5,2)) AS CompletionRate
FROM Employees e
LEFT JOIN PhysicalTherapyAppointments a ON e.EmployeeId = a.EmployeeId
    AND a.AppointmentDate >= DATEADD(DAY, -30, CAST(GETDATE() AS DATE))
WHERE e.IsActive = 1 AND e.IsDeleted = 0
GROUP BY e.FirstName, e.LastName
ORDER BY TotalAppointments DESC;

-- 7.3 Slot utilization rate
SELECT 
    SlotDate,
    COUNT(*) AS TotalSlots,
    SUM(TotalCapacity) AS TotalCapacity,
    SUM(TotalCapacity - AvailableCapacity) AS BookedSlots,
    SUM(AvailableCapacity) AS RemainingSlots,
    CAST(SUM(TotalCapacity - AvailableCapacity) * 100.0 / 
         NULLIF(SUM(TotalCapacity), 0) AS DECIMAL(5,2)) AS UtilizationRate
FROM PhysicalTherapyAvailabilitySlots
WHERE SlotDate >= DATEADD(DAY, -30, CAST(GETDATE() AS DATE))
    AND IsActive = 1
GROUP BY SlotDate
ORDER BY SlotDate DESC;

-- 7.4 Service popularity
SELECT 
    s.Name AS ServiceName,
    COUNT(a.AppointmentId) AS TotalAppointments,
    SUM(CASE WHEN a.Status = 'Completed' THEN 1 ELSE 0 END) AS CompletedAppointments,
    SUM(s.Price) AS TotalRevenue
FROM Services s
LEFT JOIN PhysicalTherapyAppointments a ON s.ServiceId = a.ServiceId
    AND a.AppointmentDate >= DATEADD(DAY, -30, CAST(GETDATE() AS DATE))
WHERE s.IsActive = 1
GROUP BY s.Name, s.Price
ORDER BY TotalAppointments DESC;

-- 7.5 Revenue report
SELECT 
    DATEPART(YEAR, a.AppointmentDate) AS Year,
    DATEPART(MONTH, a.AppointmentDate) AS Month,
    COUNT(a.AppointmentId) AS TotalAppointments,
    SUM(CASE WHEN a.Status = 'Completed' THEN s.Price ELSE 0 END) AS ActualRevenue,
    SUM(s.Price) AS PotentialRevenue,
    SUM(CASE WHEN a.Status IN ('Cancelled', 'NoShow') THEN s.Price ELSE 0 END) AS LostRevenue
FROM PhysicalTherapyAppointments a
INNER JOIN Services s ON a.ServiceId = s.ServiceId
WHERE a.AppointmentDate >= DATEADD(MONTH, -6, CAST(GETDATE() AS DATE))
GROUP BY DATEPART(YEAR, a.AppointmentDate), DATEPART(MONTH, a.AppointmentDate)
ORDER BY Year DESC, Month DESC;

-- 7.6 Patient appointment frequency
SELECT 
    p.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone,
    COUNT(a.AppointmentId) AS TotalAppointments,
    MAX(a.AppointmentDate) AS LastAppointmentDate,
    MIN(a.AppointmentDate) AS FirstAppointmentDate,
    SUM(CASE WHEN a.Status = 'NoShow' THEN 1 ELSE 0 END) AS NoShowCount
FROM Patients p
INNER JOIN PhysicalTherapyAppointments a ON p.PatientId = a.PatientId
WHERE p.IsDeleted = 0
    AND a.AppointmentDate >= DATEADD(MONTH, -6, CAST(GETDATE() AS DATE))
GROUP BY p.PatientId, p.FirstName, p.LastName, p.Phone
ORDER BY TotalAppointments DESC;

-- 7.7 No-show analysis
SELECT 
    p.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone,
    COUNT(*) AS NoShowCount,
    MAX(a.AppointmentDate) AS LastNoShowDate
FROM PhysicalTherapyAppointments a
INNER JOIN Patients p ON a.PatientId = p.PatientId
WHERE a.Status = 'NoShow'
    AND a.AppointmentDate >= DATEADD(MONTH, -3, CAST(GETDATE() AS DATE))
GROUP BY p.PatientId, p.FirstName, p.LastName, p.Phone
HAVING COUNT(*) >= 2  -- Patients with 2+ no-shows
ORDER BY NoShowCount DESC;

-- 7.8 Peak hours analysis
SELECT 
    DATEPART(HOUR, AppointmentStartTime) AS Hour,
    COUNT(*) AS AppointmentCount
FROM PhysicalTherapyAppointments
WHERE AppointmentDate >= DATEADD(DAY, -30, CAST(GETDATE() AS DATE))
    AND Status NOT IN ('Cancelled')
GROUP BY DATEPART(HOUR, AppointmentStartTime)
ORDER BY Hour;

-- =============================================
-- SECTION 8: MAINTENANCE
-- =============================================

-- 8.1 Find and fix slot capacity issues
SELECT 
    s.SlotId,
    s.SlotDate,
    s.SlotStartTime,
    s.TotalCapacity,
    s.AvailableCapacity,
    COUNT(a.AppointmentId) AS ActualBookings,
    (s.TotalCapacity - s.AvailableCapacity) AS CalculatedBookings
FROM PhysicalTherapyAvailabilitySlots s
LEFT JOIN PhysicalTherapyAppointments a ON s.SlotId = a.SlotId 
    AND a.Status NOT IN ('Cancelled')
GROUP BY s.SlotId, s.SlotDate, s.SlotStartTime, s.TotalCapacity, s.AvailableCapacity
HAVING COUNT(a.AppointmentId) != (s.TotalCapacity - s.AvailableCapacity);

-- 8.2 Recalculate slot capacities (fix inconsistencies)
UPDATE s
SET s.AvailableCapacity = s.TotalCapacity - ISNULL(booking_count.BookedCount, 0)
FROM PhysicalTherapyAvailabilitySlots s
LEFT JOIN (
    SELECT SlotId, COUNT(*) AS BookedCount
    FROM PhysicalTherapyAppointments
    WHERE Status NOT IN ('Cancelled')
    GROUP BY SlotId
) booking_count ON s.SlotId = booking_count.SlotId;

-- 8.3 Archive old appointments (move to history table)
-- First, ensure you have a history table or backup
-- Then delete appointments older than 2 years
/*
DELETE FROM PhysicalTherapyAppointments
WHERE AppointmentDate < DATEADD(YEAR, -2, CAST(GETDATE() AS DATE))
    AND Status IN ('Completed', 'Cancelled', 'NoShow');
*/

-- 8.4 Clean up old availability slots (past dates with no bookings)
/*
DELETE FROM PhysicalTherapyAvailabilitySlots
WHERE SlotDate < DATEADD(MONTH, -6, CAST(GETDATE() AS DATE))
    AND AvailableCapacity = TotalCapacity;  -- No bookings
*/

-- 8.5 Find duplicate slots (potential data quality issue)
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

-- =============================================
-- SECTION 9: REMINDERS & NOTIFICATIONS
-- =============================================

-- 9.1 Get appointments needing reminders (24 hours before)
SELECT 
    a.AppointmentId,
    p.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone,
    p.Email,
    a.AppointmentDate,
    FORMAT(a.AppointmentStartTime, 'hh:mm tt') AS AppointmentTime,
    s.Name AS ServiceName,
    e.FirstName + ' ' + e.LastName AS TherapistName
FROM PhysicalTherapyAppointments a
INNER JOIN Patients p ON a.PatientId = p.PatientId
INNER JOIN Services s ON a.ServiceId = s.ServiceId
INNER JOIN Employees e ON a.EmployeeId = e.EmployeeId
WHERE a.Status IN ('Scheduled', 'Confirmed')
    AND a.ReminderSent = 0
    AND a.AppointmentDate = DATEADD(DAY, 1, CAST(GETDATE() AS DATE))
    AND p.IsDeleted = 0;

-- 9.2 Mark reminders as sent
UPDATE PhysicalTherapyAppointments
SET ReminderSent = 1,
    ReminderSentAt = GETDATE()
WHERE AppointmentId IN (1, 2, 3);  -- Replace with actual AppointmentIds

-- 9.3 Get confirmation needed list
SELECT 
    a.AppointmentId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone,
    a.AppointmentDate,
    FORMAT(a.AppointmentStartTime, 'hh:mm tt') AS AppointmentTime
FROM PhysicalTherapyAppointments a
INNER JOIN Patients p ON a.PatientId = p.PatientId
WHERE a.Status = 'Scheduled'
    AND a.AppointmentDate BETWEEN 
        CAST(GETDATE() AS DATE) AND 
        DATEADD(DAY, 3, CAST(GETDATE() AS DATE))
ORDER BY a.AppointmentDate, a.AppointmentStartTime;

-- =============================================
-- SECTION 10: SEARCH & LOOKUP
-- =============================================

-- 10.1 Search patient by phone number
SELECT 
    PatientId,
    FirstName + ' ' + LastName AS PatientName,
    Phone,
    Email,
    DateOfBirth
FROM Patients
WHERE Phone LIKE '%555-1234%'  -- Replace with search term
    AND IsDeleted = 0;

-- 10.2 Find all appointments for a date range
SELECT * FROM vw_PTPatientAppointmentsOverview
WHERE AppointmentDate BETWEEN '2025-11-01' AND '2025-11-07'
ORDER BY AppointmentDate, AppointmentStartTime;

-- 10.3 Find available slots for specific criteria
SELECT * FROM vw_PTAvailableSlotsSummary
WHERE SlotDate = '2025-11-05'
    AND ServiceName = 'PT Treatment Session'
    AND AvailableCapacity > 0
ORDER BY SlotStartTime;

-- 10.4 Find patient's last appointment
SELECT TOP 1 *
FROM vw_PTPatientAppointmentsOverview
WHERE PatientId = 1  -- Replace with actual PatientId
    AND Status = 'Completed'
ORDER BY AppointmentDate DESC, AppointmentStartTime DESC;

-- =============================================
-- END OF QUICK REFERENCE GUIDE
-- =============================================

PRINT 'Quick Reference Guide loaded successfully!';
PRINT 'Tip: Use Ctrl+F to search for specific queries by section number or keyword.';

