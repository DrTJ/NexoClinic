-- =============================================
-- Create Reporting Views
-- =============================================
-- This script creates database views for reporting purposes
-- These views aggregate data for financial summaries, appointment analytics,
-- employee productivity, service performance, and patient statistics

-- =============================================
-- 1. Financial Summary View
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_FinancialSummary]'))
    DROP VIEW [dbo].[vw_FinancialSummary]
GO

CREATE VIEW [dbo].[vw_FinancialSummary] WITH SCHEMABINDING AS
SELECT
    CONVERT(DATE, b.CreatedAt) AS Date,
    YEAR(b.CreatedAt) AS Year,
    MONTH(b.CreatedAt) AS Month,

    -- Revenue metrics
    SUM(b.TotalCost) AS TotalRevenue,
    SUM(b.InsuranceCoverageAmount) AS TotalInsuranceCoverage,
    SUM(b.PatientPayAmount) AS TotalPatientPayments,

    -- Bill counts
    COUNT_BIG(*) AS TotalBills,
    SUM(CASE WHEN b.BillStatusId = 2 THEN 1 ELSE 0 END) AS PaidBills,
    SUM(CASE WHEN b.BillStatusId = 1 THEN 1 ELSE 0 END) AS PartialBills,
    SUM(CASE WHEN b.BillStatusId = 0 THEN 1 ELSE 0 END) AS PendingBills,
    SUM(CASE WHEN b.BillStatusId = 3 THEN 1 ELSE 0 END) AS CancelledBills,

    -- Outstanding amounts
    SUM(CASE WHEN b.BillStatusId IN (0, 1) THEN b.TotalCost - ISNULL(bp.TotalPaid, 0) ELSE 0 END) AS OutstandingAmount,

    -- Payment method breakdown
    SUM(CASE WHEN pm.MethodName = 'Cash' THEN ISNULL(bp.TotalPaid, 0) ELSE 0 END) AS CashPayments,
    SUM(CASE WHEN pm.MethodName = 'Card' THEN ISNULL(bp.TotalPaid, 0) ELSE 0 END) AS CardPayments,
    SUM(CASE WHEN pm.MethodName = 'Bank Transfer' THEN ISNULL(bp.TotalPaid, 0) ELSE 0 END) AS BankTransferPayments,
    SUM(CASE WHEN pm.MethodName = 'Insurance' THEN ISNULL(bp.TotalPaid, 0) ELSE 0 END) AS InsurancePayments

FROM
    [dbo].[Bills] b
INNER JOIN
    [dbo].[BillPayments] bp ON b.Id = bp.BillId
INNER JOIN
    [dbo].[PaymentMethods] pm ON b.PaymentMethodId = pm.PaymentMethodId

GROUP BY
    CONVERT(DATE, b.CreatedAt),
    YEAR(b.CreatedAt),
    MONTH(b.CreatedAt)
GO

-- =============================================
-- 2. Appointment Analytics View
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_AppointmentAnalytics]'))
    DROP VIEW [dbo].[vw_AppointmentAnalytics]
GO

CREATE VIEW [dbo].[vw_AppointmentAnalytics] WITH SCHEMABINDING AS
SELECT
    CONVERT(DATE, a.StartTime) AS Date,
    YEAR(a.StartTime) AS Year,
    MONTH(a.StartTime) AS Month,

    -- Appointment counts
    COUNT_BIG(*) AS TotalAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Completed' THEN 1 ELSE 0 END) AS CompletedAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'No-Show' THEN 1 ELSE 0 END) AS NoShowAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Scheduled' THEN 1 ELSE 0 END) AS ScheduledAppointments,

    -- Service utilization
    s.ServiceId,
    s.Name AS ServiceName,
    s.Price AS ServicePrice,

    -- Practitioner performance
    e.EmployeeId AS PractitionerId,
    e.FirstName + ' ' + e.LastName AS PractitionerName,

    -- Room utilization
    r.RoomId,
    r.RoomTitle,

    -- Patient demographics (simplified)
    SUM(CASE WHEN p.GenderId = 1 THEN 1 ELSE 0 END) AS MalePatients,
    SUM(CASE WHEN p.GenderId = 2 THEN 1 ELSE 0 END) AS FemalePatients

FROM
    [dbo].[Appointments] a
INNER JOIN
    [dbo].[AppointmentStatus] ast ON a.AppointmentStatusId = ast.AppointmentStatusId
INNER JOIN
    [dbo].[Services] s ON a.ServiceId = s.ServiceId
INNER JOIN
    [dbo].[Employees] e ON a.EmployeeId = e.EmployeeId
INNER JOIN
    [dbo].[Rooms] r ON a.RoomId = r.RoomId
INNER JOIN
    [dbo].[Patients] p ON a.PatientId = p.PatientId

GROUP BY
    CONVERT(DATE, a.StartTime),
    YEAR(a.StartTime),
    MONTH(a.StartTime),
    s.ServiceId,
    s.Name,
    s.Price,
    e.EmployeeId,
    e.FirstName + ' ' + e.LastName,
    r.RoomId,
    r.RoomTitle
GO

-- =============================================
-- 3. Employee Productivity View
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_EmployeeProductivity]'))
    DROP VIEW [dbo].[vw_EmployeeProductivity]
GO

CREATE VIEW [dbo].[vw_EmployeeProductivity] WITH SCHEMABINDING AS
SELECT
    e.EmployeeId,
    e.FirstName + ' ' + e.LastName AS EmployeeName,
    e.Specialization,
    p.PositionTitle AS PositionTitle,

    -- Date dimensions
    CONVERT(DATE, a.StartTime) AS Date,
    YEAR(a.StartTime) AS Year,
    MONTH(a.StartTime) AS Month,

    -- Appointment metrics
    COUNT_BIG(DISTINCT a.AppointmentId) AS TotalAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Completed' THEN 1 ELSE 0 END) AS CompletedAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'No-Show' THEN 1 ELSE 0 END) AS NoShows,

    -- Revenue metrics
    SUM(ISNULL(s.Price, 0)) AS ServiceRevenue,
    SUM(ISNULL(b.TotalCost, 0)) AS BillRevenue,

    -- Average ratings (placeholder - would need rating system)
    0.0 AS AverageRating

FROM
    [dbo].[Employees] e
INNER JOIN
    [dbo].[Positions] p ON e.MainPositionId = p.Id
INNER JOIN
    [dbo].[Appointments] a ON e.EmployeeId = a.EmployeeId
INNER JOIN
    [dbo].[AppointmentStatus] ast ON a.AppointmentStatusId = ast.AppointmentStatusId
INNER JOIN
    [dbo].[Services] s ON a.ServiceId = s.ServiceId
INNER JOIN
    [dbo].[Visits] v ON e.EmployeeId = v.MainPractitionerId
INNER JOIN
    [dbo].[Bills] b ON (a.AppointmentId = b.AppointmentId OR v.VisitId = b.VisitId)

WHERE
    e.IsActive = 1
    AND e.IsDeleted = 0

GROUP BY
    e.EmployeeId,
    e.FirstName + ' ' + e.LastName,
    e.Specialization,
    p.PositionTitle,
    CONVERT(DATE, a.StartTime),
    YEAR(a.StartTime),
    MONTH(a.StartTime)
GO

-- =============================================
-- 4. Service Performance View
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_ServicePerformance]'))
    DROP VIEW [dbo].[vw_ServicePerformance]
GO

CREATE VIEW [dbo].[vw_ServicePerformance] WITH SCHEMABINDING AS
SELECT
    s.ServiceId,
    s.Name AS ServiceName,
    s.Description,
    s.Price,
    s.Duration,
    s.IsActive,

    -- Date dimensions
    CONVERT(DATE, a.StartTime) AS Date,
    YEAR(a.StartTime) AS Year,
    MONTH(a.StartTime) AS Month,

    -- Usage metrics
    COUNT_BIG(DISTINCT a.AppointmentId) AS TotalAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Completed' THEN 1 ELSE 0 END) AS CompletedAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledAppointments,

    -- Visit metrics
    COUNT_BIG(*) AS TotalServicesPerformed,

    -- Revenue metrics
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Completed' THEN ISNULL(s.Price, 0) ELSE 0 END) AS PotentialRevenue,
    SUM(ISNULL(b.TotalCost, 0)) AS ActualRevenue,

    -- Patient demographics
    SUM(CASE WHEN p.GenderId = 1 THEN 1 ELSE 0 END) AS MalePatients,
    SUM(CASE WHEN p.GenderId = 2 THEN 1 ELSE 0 END) AS FemalePatients,

    -- Cancellation rate
    CASE
        WHEN COUNT_BIG(a.AppointmentId) > 0
        THEN CAST(SUM(CASE WHEN ast.AppointmentStatusTitle = 'Cancelled' THEN 1 ELSE 0 END) AS DECIMAL(10,2)) / CAST(COUNT_BIG(a.AppointmentId) AS DECIMAL(10,2)) * 100
        ELSE 0
    END AS CancellationRate

FROM
    [dbo].[Services] s
INNER JOIN
    [dbo].[Appointments] a ON s.ServiceId = a.ServiceId
INNER JOIN
    [dbo].[AppointmentStatus] ast ON a.AppointmentStatusId = ast.AppointmentStatusId
INNER JOIN
    [dbo].[Patients] p ON a.PatientId = p.PatientId
INNER JOIN
    [dbo].[PatientVisitServices] pvs ON s.ServiceId = pvs.ServiceId
INNER JOIN
    [dbo].[Bills] b ON a.AppointmentId = b.AppointmentId

GROUP BY
    s.ServiceId,
    s.Name,
    s.Description,
    s.Price,
    s.Duration,
    s.IsActive,
    CONVERT(DATE, a.StartTime),
    YEAR(a.StartTime),
    MONTH(a.StartTime)
GO

-- =============================================
-- 5. Patient Statistics View
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_PatientStatistics]'))
    DROP VIEW [dbo].[vw_PatientStatistics]
GO

CREATE VIEW [dbo].[vw_PatientStatistics] WITH SCHEMABINDING AS
SELECT
    p.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.DateOfBirth,
    DATEDIFF(YEAR, p.DateOfBirth, GETDATE()) AS Age,
    g.GenderName,
    p.Phone,
    p.Email,
    ins.InsuranceTypeTitle,

    -- Visit history
    COUNT_BIG(DISTINCT v.VisitId) AS TotalVisits,
    COUNT_BIG(DISTINCT a.AppointmentId) AS TotalAppointments,


    -- Financial metrics
    SUM(ISNULL(b.TotalCost, 0)) AS TotalSpent,

    -- Service utilization
    COUNT_BIG(DISTINCT pvs.ServiceId) AS UniqueServicesUsed,

    -- Appointment status breakdown
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Completed' THEN 1 ELSE 0 END) AS CompletedAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledAppointments,
    SUM(CASE WHEN ast.AppointmentStatusTitle = 'No-Show' THEN 1 ELSE 0 END) AS NoShowAppointments,

    -- Cancellation rate
    CASE
        WHEN COUNT_BIG(a.AppointmentId) > 0
        THEN CAST(SUM(CASE WHEN ast.AppointmentStatusTitle = 'Cancelled' THEN 1 ELSE 0 END) AS DECIMAL(10,2)) / CAST(COUNT_BIG(a.AppointmentId) AS DECIMAL(10,2)) * 100
        ELSE 0
    END AS CancellationRate

FROM
    [dbo].[Patients] p
INNER JOIN
    [dbo].[Genders] g ON p.GenderId = g.GenderId
INNER JOIN
    [dbo].[Insurances] i ON p.InsuranceId = i.InsuranceId
INNER JOIN
    [dbo].[InsuranceTypes] ins ON i.InsuranceTypeId = ins.InsuranceTypeId
INNER JOIN
    [dbo].[Visits] v ON p.PatientId = v.PatientId
INNER JOIN
    [dbo].[Appointments] a ON p.PatientId = a.PatientId
INNER JOIN
    [dbo].[AppointmentStatus] ast ON a.AppointmentStatusId = ast.AppointmentStatusId
INNER JOIN
    [dbo].[PatientVisitServices] pvs ON v.VisitId = pvs.VisitId
INNER JOIN
    [dbo].[Services] s ON pvs.ServiceId = s.ServiceId
INNER JOIN
    [dbo].[Bills] b ON (a.AppointmentId = b.AppointmentId OR v.VisitId = b.VisitId)

WHERE
    p.IsDeleted = 0

GROUP BY
    p.PatientId,
    p.FirstName + ' ' + p.LastName,
    p.DateOfBirth,
    g.GenderName,
    p.Phone,
    p.Email,
    ins.InsuranceTypeTitle
GO

-- =============================================
-- Create indexes for performance
-- =============================================

-- Financial Summary indexes
CREATE UNIQUE CLUSTERED INDEX IX_vw_FinancialSummary_Clustered ON [dbo].[vw_FinancialSummary] ([Date])
CREATE NONCLUSTERED INDEX IX_vw_FinancialSummary_YearMonth ON [dbo].[vw_FinancialSummary] ([Year], [Month])

-- Appointment Analytics indexes
CREATE UNIQUE CLUSTERED INDEX IX_vw_AppointmentAnalytics_Clustered ON [dbo].[vw_AppointmentAnalytics] ([Date], [ServiceId], [PractitionerId], [RoomId])

-- Employee Productivity indexes
-- CREATE UNIQUE CLUSTERED INDEX IX_vw_EmployeeProductivity_Clustered ON [dbo].[vw_EmployeeProductivity] ([EmployeeId], [Date])

-- Service Performance indexes
-- CREATE UNIQUE CLUSTERED INDEX IX_vw_ServicePerformance_Clustered ON [dbo].[vw_ServicePerformance] ([ServiceId], [Date])

-- Patient Statistics indexes
-- CREATE UNIQUE CLUSTERED INDEX IX_vw_PatientStatistics_Clustered ON [dbo].[vw_PatientStatistics] ([PatientId])

PRINT 'Reporting views created successfully.'
GO
