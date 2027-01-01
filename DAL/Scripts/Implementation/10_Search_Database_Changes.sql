-- =============================================
-- 10_Search_Database_Changes.sql
-- =============================================
-- Purpose: Enhance search capabilities with full-text indexes and filtered views for common searches
-- Changes: Create full-text catalogs, indexes on key search fields, and filtered views
-- Note: Improves search performance across patients, appointments, and medical records

-- =============================================
-- 1. CREATE FULL-TEXT CATALOG
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.fulltext_catalogs WHERE name = 'ClinicSearchCatalog')
BEGIN
    CREATE FULLTEXT CATALOG [ClinicSearchCatalog] WITH ACCENT_SENSITIVITY = OFF;
END
GO

-- =============================================
-- 2. CREATE FULL-TEXT INDEXES ON KEY TABLES
-- =============================================

-- Patients table - full-text index on searchable fields
IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Patients'))
BEGIN
    CREATE FULLTEXT INDEX ON [dbo].[Patients]
    (
        [FirstName] LANGUAGE 1033,
        [LastName] LANGUAGE 1033,
        [Email] LANGUAGE 1033,
        [Phone] LANGUAGE 1033,
        [Address] LANGUAGE 1033
    )
    KEY INDEX [PK__Patients__3214EC07E130203A]
    ON [ClinicSearchCatalog]
    WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
END

-- Appointments table - full-text index
-- IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Appointments'))
-- BEGIN
--     CREATE FULLTEXT INDEX ON [dbo].[Appointments]
--     (
--         [ClinicalNotes] LANGUAGE 1033
--     )
--     KEY INDEX [PK__Appointm__3214EC07A7154604]
--     ON [ClinicSearchCatalog]
--     WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
-- END

-- Visits table - full-text index
IF EXISTS (SELECT * FROM sysobjects WHERE name='Visits' AND xtype='U')
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Visits'))
    BEGIN
        CREATE FULLTEXT INDEX ON [dbo].[Visits]
        (
            [Notes] LANGUAGE 1033,
            [Diagnosis] LANGUAGE 1033,
            [Treatment] LANGUAGE 1033
        )
        KEY INDEX [PK_Visits]
        ON [ClinicSearchCatalog]
        WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
    END
END

-- PatientMedications table - full-text index
IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.PatientMedications'))
BEGIN
    CREATE FULLTEXT INDEX ON [dbo].[PatientMedications]
    (
        [MedicationName] LANGUAGE 1033,
        [GenericName] LANGUAGE 1033,
        [Indication] LANGUAGE 1033,
        [SideEffects] LANGUAGE 1033,
        [Notes] LANGUAGE 1033
    )
    KEY INDEX [PK_PatientMedications]
    ON [ClinicSearchCatalog]
    WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
END

-- PatientAllergies table - full-text index
IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.PatientAllergies'))
BEGIN
    CREATE FULLTEXT INDEX ON [dbo].[PatientAllergies]
    (
        [AllergenName] LANGUAGE 1033,
        [Reaction] LANGUAGE 1033,
        [Notes] LANGUAGE 1033
    )
    KEY INDEX [PK_PatientAllergies]
    ON [ClinicSearchCatalog]
    WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
END

-- PatientFamilyHistory table - full-text index
IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.PatientFamilyHistory'))
BEGIN
    CREATE FULLTEXT INDEX ON [dbo].[PatientFamilyHistory]
    (
        [Condition] LANGUAGE 1033,
        [Notes] LANGUAGE 1033
    )
    KEY INDEX [PK_PatientFamilyHistory]
    ON [ClinicSearchCatalog]
    WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
END

-- Services table - full-text index
IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Services'))
BEGIN
    CREATE FULLTEXT INDEX ON [dbo].[Services]
    (
        [Name] LANGUAGE 1033,
        [Description] LANGUAGE 1033
    )
    KEY INDEX [PK__Services__3214EC07373DE3BE]
    ON [ClinicSearchCatalog]
    WITH (CHANGE_TRACKING AUTO, STOPLIST = SYSTEM);
END

GO

-- =============================================
-- 3. CREATE FILTERED VIEWS FOR COMMON SEARCHES
-- =============================================

-- View for active patients with contact info
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_ActivePatients')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_ActivePatients] AS
        SELECT
            p.PatientId,
            p.FirstName,
            p.LastName,
            p.Email,
            p.Phone,
            p.DateOfBirth,
            g.GenderName,
            p.Address,
            c.CityName,
            s.StateName,
            p.CreatedAt,
            p.UpdatedAt
        FROM [dbo].[Patients] p
        LEFT JOIN [dbo].[Genders] g ON p.GenderId = g.GenderId
        LEFT JOIN [dbo].[Cities] c ON p.CityId = c.CityId
        LEFT JOIN [dbo].[States] s ON p.StateId = s.StateId
        WHERE p.IsDeleted = 0;');
END

-- View for upcoming appointments
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_UpcomingAppointments')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_UpcomingAppointments] AS
        SELECT
            a.AppointmentId,
            a.PatientId,
            p.FirstName + '' '' + p.LastName AS PatientName,
            a.EmployeeId,
            e.FirstName + '' '' + e.LastName AS EmployeeName,
            a.ServiceId,
            s.Name AS ServiceName,
            a.StartTime,
            a.EndTime,
            a.AppointmentStatusId,
            a.RoomId,
            r.RoomTitle,
            a.ClinicalNotes,
            a.PatientNotes,
            a.CreatedAt
        FROM [dbo].[Appointments] a
        INNER JOIN [dbo].[Patients] p ON a.PatientId = p.PatientId AND p.IsDeleted = 0
        INNER JOIN [dbo].[Employees] e ON a.EmployeeId = e.EmployeeId
        INNER JOIN [dbo].[Services] s ON a.ServiceId = s.ServiceId
        LEFT JOIN [dbo].[Rooms] r ON a.RoomId = r.RoomId
        WHERE a.StartTime >= CAST(GETDATE() AS DATE)
        AND a.AppointmentStatusId IN (1, 2);');
END

-- View for patient medical summary
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_PatientMedicalSummary')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_PatientMedicalSummary] AS
        SELECT
            p.PatientId,
            p.FirstName + '' '' + p.LastName AS PatientName,
            p.DateOfBirth,

            -- Allergy count
            (SELECT COUNT(*) FROM [dbo].[PatientAllergies] pa
             WHERE pa.PatientId = p.PatientId AND pa.IsActive = 1) AS ActiveAllergyCount,

            -- Current medication count
            (SELECT COUNT(*) FROM [dbo].[PatientMedications] pm
             WHERE pm.PatientId = p.PatientId AND pm.IsActive = 1
             AND (pm.EndDate IS NULL OR pm.EndDate >= CAST(GETDATE() AS DATE))) AS CurrentMedicationCount,

            -- Family history count
            (SELECT COUNT(*) FROM [dbo].[PatientFamilyHistory] pfh
             WHERE pfh.PatientId = p.PatientId AND pfh.IsActive = 1) AS FamilyHistoryCount,

            -- Last visit date
            (SELECT MAX(v.VisitDateTime) FROM [dbo].[Visits] v
             WHERE v.PatientId = p.PatientId) AS LastVisitDate,

            -- Total visits
            (SELECT COUNT(*) FROM [dbo].[Visits] v
             WHERE v.PatientId = p.PatientId) AS TotalVisits,

            -- Next appointment
            (SELECT MIN(a.StartTime) FROM [dbo].[Appointments] a
             WHERE a.PatientId = p.PatientId
             AND a.StartTime >= CAST(GETDATE() AS DATE)
             AND a.AppointmentStatusId IN (1, 2)) AS NextAppointmentDate

        FROM [dbo].[Patients] p
        WHERE p.IsDeleted = 0;');
END

-- View for appointment search
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_AppointmentSearch')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_AppointmentSearch] AS
        SELECT
            a.AppointmentId,
            a.PatientId,
            p.FirstName + '' '' + p.LastName AS PatientName,
            p.Phone AS PatientPhone,
            a.EmployeeId,
            e.FirstName + '' '' + e.LastName AS EmployeeName,
            a.ServiceId,
            s.Name AS ServiceName,
            s.DepartmentId,
            d.DepartmentTitle,
            a.StartTime,
            a.EndTime,
            a.AppointmentStatusId,
            a.RoomId,
            r.RoomTitle,
            a.ClinicalNotes,
            a.PatientNotes,
            a.NoShowReasonId,
            nsr.ReasonName AS NoShowReason,
            a.CreatedAt,
            a.UpdatedAt
        FROM [dbo].[Appointments] a
        INNER JOIN [dbo].[Patients] p ON a.PatientId = p.PatientId AND p.IsDeleted = 0
        INNER JOIN [dbo].[Employees] e ON a.EmployeeId = e.EmployeeId
        INNER JOIN [dbo].[Services] s ON a.ServiceId = s.ServiceId
        LEFT JOIN [dbo].[Departments] d ON s.DepartmentId = d.DepartmentId
        LEFT JOIN [dbo].[Rooms] r ON a.RoomId = r.RoomId
        LEFT JOIN [dbo].[NoShowReasons] nsr ON a.NoShowReasonId = nsr.NoShowReasonId;');
END

-- View for patient contact information
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_PatientContacts')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_PatientContacts] AS
        SELECT
            p.PatientId,
            p.FirstName,
            p.LastName,
            p.FirstName + '' '' + p.LastName AS FullName,
            p.Email,
            p.Phone,
            p.EmergencyContact,
            p.EmergencyPhone,
            p.Address,
            c.CityName,
            s.StateName,
            p.DateOfBirth,
            DATEDIFF(YEAR, p.DateOfBirth, GETDATE()) AS Age,
            g.GenderName,
            i.InsuranceName,
            ci.InsuranceName AS ComplementaryInsuranceName,
            p.CreatedAt AS RegistrationDate
        FROM [dbo].[Patients] p
        LEFT JOIN [dbo].[Genders] g ON p.GenderId = g.GenderId
        LEFT JOIN [dbo].[Cities] c ON p.CityId = c.CityId
        LEFT JOIN [dbo].[States] s ON p.StateId = s.StateId
        LEFT JOIN [dbo].[Insurances] i ON p.InsuranceId = i.InsuranceId
        LEFT JOIN [dbo].[ComplementaryInsurances] ci ON p.ComplementaryInsuranceId = ci.ComplementaryInsuranceId
        WHERE p.IsDeleted = 0;');
END

-- View for active waitlist
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_ActiveWaitlist')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_ActiveWaitlist] AS
        SELECT
            w.WaitlistId,
            w.PatientId,
            p.FirstName + '' '' + p.LastName AS PatientName,
            p.Phone AS PatientPhone,
            w.ServiceId,
            s.Name AS ServiceName,
            w.EmployeeId,
            e.FirstName + '' '' + e.LastName AS PreferredEmployeeName,
            w.Priority,
            CASE w.Priority
                WHEN 1 THEN ''Low''
                WHEN 2 THEN ''Medium''
                WHEN 3 THEN ''High''
            END AS PriorityText,
            w.PreferredDateFrom,
            w.PreferredDateTo,
            w.PreferredTimeFrom,
            w.PreferredTimeTo,
            w.Notes,
            w.AddedAt,
            w.ExpiresAt,
            DATEDIFF(DAY, w.AddedAt, GETDATE()) AS DaysWaiting
        FROM [dbo].[Waitlist] w
        INNER JOIN [dbo].[Patients] p ON w.PatientId = p.PatientId AND p.IsDeleted = 0
        INNER JOIN [dbo].[Services] s ON w.ServiceId = s.ServiceId
        LEFT JOIN [dbo].[Employees] e ON w.EmployeeId = e.EmployeeId
        WHERE w.Status = ''Active''
        AND w.ExpiresAt > GETDATE();');
END

-- View for service utilization
IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'vw_ServiceUtilization')
BEGIN
    EXEC('CREATE VIEW [dbo].[vw_ServiceUtilization] AS
        SELECT
            s.ServiceId,
            s.Name AS ServiceName,
            d.DepartmentTitle,

            -- This month
            (SELECT COUNT(*) FROM [dbo].[Appointments] a
             WHERE a.ServiceId = s.ServiceId
             AND a.StartTime >= DATEADD(MONTH, DATEDIFF(MONTH, 0, GETDATE()), 0)
             AND a.AppointmentStatusId = 5) AS AppointmentsThisMonth,

            -- Last month
            (SELECT COUNT(*) FROM [dbo].[Appointments] a
             WHERE a.ServiceId = s.ServiceId
             AND a.StartTime >= DATEADD(MONTH, DATEDIFF(MONTH, 0, GETDATE()) - 1, 0)
             AND a.StartTime < DATEADD(MONTH, DATEDIFF(MONTH, 0, GETDATE()), 0)
             AND a.AppointmentStatusId = 5) AS AppointmentsLastMonth,

            -- This year
            (SELECT COUNT(*) FROM [dbo].[Appointments] a
             WHERE a.ServiceId = s.ServiceId
             AND YEAR(a.StartTime) = YEAR(GETDATE())
             AND a.AppointmentStatusId = 5) AS AppointmentsThisYear,

            -- Average monthly
            (SELECT AVG(MonthlyCount) FROM (
                SELECT YEAR(a.StartTime) AS Year, MONTH(a.StartTime) AS Month, COUNT(*) AS MonthlyCount
                FROM [dbo].[Appointments] a
                WHERE a.ServiceId = s.ServiceId AND a.AppointmentStatusId = 5
                GROUP BY YEAR(a.StartTime), MONTH(a.StartTime)
            ) monthly) AS AverageMonthlyAppointments

        FROM [dbo].[Services] s
        LEFT JOIN [dbo].[Departments] d ON s.DepartmentId = d.DepartmentId
        WHERE s.IsActive = 1;');
END

GO

-- =============================================
-- 4. CREATE INDEXES ON VIEWS (WHERE POSSIBLE)
-- =============================================
-- Note: SQL Server automatically creates indexes on views when using SCHEMABINDING
-- For now, we'll rely on the base table indexes for performance

-- =============================================
-- 5. CREATE STORED PROCEDURES FOR ADVANCED SEARCH
-- =============================================

-- Stored procedure for comprehensive patient search
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('dbo.sp_SearchPatients') AND type = 'P')
BEGIN
    EXEC('CREATE PROCEDURE [dbo].[sp_SearchPatients]
        @SearchTerm NVARCHAR(100) = NULL,
        @IncludeInactive BIT = 0,
        @MaxResults INT = 100
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT TOP (@MaxResults)
            p.PatientId,
            p.FirstName,
            p.LastName,
            p.Email,
            p.Phone,
            p.DateOfBirth,
            g.GenderName,
            p.Address,
            c.CityName,
            s.StateName,
            p.CreatedAt
        FROM [dbo].[Patients] p
        LEFT JOIN [dbo].[Genders] g ON p.GenderId = g.GenderId
        LEFT JOIN [dbo].[Cities] c ON p.CityId = c.CityId
        LEFT JOIN [dbo].[States] s ON p.StateId = s.StateId
        WHERE (@IncludeInactive = 1 OR p.IsDeleted = 0)
        AND (
            @SearchTerm IS NULL
            OR CONTAINS((p.FirstName, p.LastName, p.Email, p.Phone, p.Address), @SearchTerm)
            OR p.FirstName + '' '' + p.LastName LIKE ''%'' + @SearchTerm + ''%''
            OR p.Phone LIKE ''%'' + @SearchTerm + ''%''
        )
        ORDER BY p.CreatedAt DESC;
    END');
END

-- Stored procedure for appointment search
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('dbo.sp_SearchAppointments') AND type = 'P')
BEGIN
    EXEC('CREATE PROCEDURE [dbo].[sp_SearchAppointments]
        @PatientName NVARCHAR(100) = NULL,
        @ServiceName NVARCHAR(100) = NULL,
        @EmployeeName NVARCHAR(100) = NULL,
        @Status NVARCHAR(20) = NULL,
        @StartDate DATE = NULL,
        @EndDate DATE = NULL,
        @MaxResults INT = 100
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT TOP (@MaxResults)
            a.AppointmentId,
            a.PatientId,
            p.FirstName + '' '' + p.LastName AS PatientName,
            a.EmployeeId,
            e.FirstName + '' '' + e.LastName AS EmployeeName,
            a.ServiceId,
            s.Name AS ServiceName,
            a.StartTime,
            a.EndTime,
            a.AppointmentStatusId,
            a.ClinicalNotes,
            a.PatientNotes
        FROM [dbo].[Appointments] a
        INNER JOIN [dbo].[Patients] p ON a.PatientId = p.PatientId AND p.IsDeleted = 0
        INNER JOIN [dbo].[Employees] e ON a.EmployeeId = e.EmployeeId
        INNER JOIN [dbo].[Services] s ON a.ServiceId = s.ServiceId
        WHERE (@PatientName IS NULL OR p.FirstName + '' '' + p.LastName LIKE ''%'' + @PatientName + ''%'')
        AND (@ServiceName IS NULL OR s.Name LIKE ''%'' + @ServiceName + ''%'')
        AND (@EmployeeName IS NULL OR e.FirstName + '' '' + e.LastName LIKE ''%'' + @EmployeeName + ''%'')
        AND (@Status IS NULL OR a.AppointmentStatusId = @Status)
        AND (@StartDate IS NULL OR a.StartTime >= @StartDate)
        AND (@EndDate IS NULL OR a.StartTime <= @EndDate)
        ORDER BY a.StartTime DESC, a.EndTime DESC;
    END');
END

-- Stored procedure for medical record search
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('dbo.sp_SearchMedicalRecords') AND type = 'P')
BEGIN
    EXEC('CREATE PROCEDURE [dbo].[sp_SearchMedicalRecords]
        @PatientId INT = NULL,
        @SearchTerm NVARCHAR(200) = NULL,
        @RecordType NVARCHAR(20) = NULL, -- Allergy, Medication, FamilyHistory, Visit
        @MaxResults INT = 50
    AS
    BEGIN
        SET NOCOUNT ON;

        -- Search allergies
        IF @RecordType IS NULL OR @RecordType = ''Allergy''
        BEGIN
            SELECT TOP (@MaxResults)
                ''Allergy'' AS RecordType,
                pa.PatientAllergyId AS RecordId,
                p.FirstName + '' '' + p.LastName AS PatientName,
                pa.AllergenName AS Title,
                pa.Reaction AS Description,
                pa.CreatedAt AS RecordDate,
                pa.Severity
            FROM [dbo].[PatientAllergies] pa
            INNER JOIN [dbo].[Patients] p ON pa.PatientId = p.PatientId AND p.IsDeleted = 0
            WHERE (@PatientId IS NULL OR pa.PatientId = @PatientId)
            AND pa.IsActive = 1
            AND (@SearchTerm IS NULL OR CONTAINS((pa.AllergenName, pa.Reaction, pa.Notes), @SearchTerm))
        END

        -- Search medications
        IF @RecordType IS NULL OR @RecordType = ''Medication''
        BEGIN
            SELECT TOP (@MaxResults)
                ''Medication'' AS RecordType,
                pm.PatientMedicationId AS RecordId,
                p.FirstName + '' '' + p.LastName AS PatientName,
                pm.MedicationName AS Title,
                pm.Indication AS Description,
                pm.CreatedAt AS RecordDate,
                pm.Dosage
            FROM [dbo].[PatientMedications] pm
            INNER JOIN [dbo].[Patients] p ON pm.PatientId = p.PatientId AND p.IsDeleted = 0
            WHERE (@PatientId IS NULL OR pm.PatientId = @PatientId)
            AND pm.IsActive = 1
            AND (@SearchTerm IS NULL OR CONTAINS((pm.MedicationName, pm.GenericName, pm.Indication, pm.SideEffects, pm.Notes), @SearchTerm))
        END

        -- Search family history
        IF @RecordType IS NULL OR @RecordType = ''FamilyHistory''
        BEGIN
            SELECT TOP (@MaxResults)
                ''Family History'' AS RecordType,
                pfh.PatientFamilyHistoryId AS RecordId,
                p.FirstName + '' '' + p.LastName AS PatientName,
                pfh.Relationship + '' - '' + pfh.Condition AS Title,
                pfh.Notes AS Description,
                pfh.CreatedAt AS RecordDate,
                pfh.Condition
            FROM [dbo].[PatientFamilyHistory] pfh
            INNER JOIN [dbo].[Patients] p ON pfh.PatientId = p.PatientId AND p.IsDeleted = 0
            WHERE (@PatientId IS NULL OR pfh.PatientId = @PatientId)
            AND pfh.IsActive = 1
            AND (@SearchTerm IS NULL OR CONTAINS((pfh.Condition, pfh.Notes), @SearchTerm))
        END
    END');
END

GO

-- =============================================
-- 6. UPDATE STATISTICS FOR OPTIMIZATION
-- =============================================
-- Update statistics on all modified tables to ensure optimal query performance
UPDATE STATISTICS [dbo].[Patients];
UPDATE STATISTICS [dbo].[Appointments];
UPDATE STATISTICS [dbo].[PatientAllergies];
UPDATE STATISTICS [dbo].[PatientMedications];
UPDATE STATISTICS [dbo].[PatientFamilyHistory];
UPDATE STATISTICS [dbo].[Services];
UPDATE STATISTICS [dbo].[Waitlist];

GO

PRINT 'Search database changes completed successfully.'
GO
