-- =============================================
-- Script: 21_Separate_Clinics_Database_Changes.sql
-- Gives every record an owner clinic, so that many clinics can share one website, and adds the
-- shared patient registration.
--
-- Make a backup first, and run this before deploying the version of the app that needs it.
-- All existing records are given to the one clinic that uses this database. If more than one
-- clinic already has records, the script changes nothing and says so: only a person can decide
-- who owns shared rooms, services and patients.
-- It can be run again safely.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @clinic int, @used int, @sql nvarchar(max), @table sysname, @name sysname;

-- 1. Which clinic owns the existing records?
SELECT @used = COUNT(DISTINCT b.ClinicId), @clinic = MIN(b.ClinicId)
FROM dbo.ClinicBranches b
WHERE EXISTS (SELECT 1 FROM dbo.Appointments a WHERE a.ClinicBranchId = b.ClinicBranchId)
   OR EXISTS (SELECT 1 FROM dbo.Visits v WHERE v.ClinicBranchId = b.ClinicBranchId)
   OR EXISTS (SELECT 1 FROM dbo.Bills i WHERE i.ClinicBranchId = b.ClinicBranchId)
   OR EXISTS (SELECT 1 FROM dbo.Employees e WHERE e.ClinicBranchId = b.ClinicBranchId);

IF COL_LENGTH('dbo.Patients', 'ClinicId') IS NULL AND @used > 1
    THROW 51021, 'More than one clinic already has records in this database. Nothing was changed.', 1;

IF @clinic IS NULL
    SELECT @clinic = MIN(ClinicId) FROM dbo.Clinics;

IF @clinic IS NULL
BEGIN
    INSERT INTO dbo.Clinics (ClinicTitle, CreatedAt, CreatedBy, IsDeleted) VALUES (N'کلینیک', GETUTCDATE(), 1, 0);
    SET @clinic = SCOPE_IDENTITY();
END;

-- 2. Every clinic record gets its owner.
DECLARE owned CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE t.schema_id = SCHEMA_ID('dbo') AND t.name IN (
        'AppointmentRecurrences',
        'Appointments',
        'AvailabilityPatterns',
        'BankAccounts',
        'BillPayments',
        'Bills',
        'ClinicBranches',
        'Departments',
        'EmployeePositions',
        'Employees',
        'NotificationLogs',
        'PatientAllergies',
        'PatientDocuments',
        'PatientFamilyHistory',
        'PatientMedications',
        'PatientNotificationPreferences',
        'PatientVisitServices',
        'Patients',
        'Positions',
        'RecurringAvailability',
        'Rooms',
        'SalaryPayments',
        'SavedSearchFilters',
        'Services',
        'Visits',
        'Waitlist');
OPEN owned;
FETCH NEXT FROM owned INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF COL_LENGTH('dbo.' + @table, 'ClinicId') IS NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@table) + N' ADD ClinicId int NULL;';
        EXEC sys.sp_executesql @sql;
        SET @sql = N'UPDATE dbo.' + QUOTENAME(@table) + N' SET ClinicId = @clinic;';
        EXEC sys.sp_executesql @sql, N'@clinic int', @clinic;
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@table) + N' ALTER COLUMN ClinicId int NOT NULL;';
        EXEC sys.sp_executesql @sql;
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
                   WHERE parent_object_id = OBJECT_ID('dbo.' + @table) AND referenced_object_id = OBJECT_ID('dbo.Clinics'))
    BEGIN
        -- Some tables had the column without a check, so it may name a clinic that is gone.
        SET @sql = N'UPDATE dbo.' + QUOTENAME(@table) + N' SET ClinicId = @clinic WHERE ClinicId NOT IN (SELECT ClinicId FROM dbo.Clinics);';
        EXEC sys.sp_executesql @sql, N'@clinic int', @clinic;
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@table) + N' WITH CHECK ADD CONSTRAINT ' + QUOTENAME('FK_' + @table + '_Clinics_ClinicId')
                 + N' FOREIGN KEY (ClinicId) REFERENCES dbo.Clinics(ClinicId);';
        EXEC sys.sp_executesql @sql;
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                   WHERE ic.object_id = OBJECT_ID('dbo.' + @table) AND c.name = 'ClinicId' AND ic.key_ordinal = 1)
    BEGIN
        SET @sql = N'CREATE INDEX ' + QUOTENAME('IX_' + @table + '_ClinicId') + N' ON dbo.' + QUOTENAME(@table) + N'(ClinicId);';
        EXEC sys.sp_executesql @sql;
    END;
    FETCH NEXT FROM owned INTO @table;
END;
CLOSE owned;
DEALLOCATE owned;

-- 3. Accounts work in a clinic, and the audit log belongs to one.
IF COL_LENGTH('dbo.AspNetUsers', 'ClinicId') IS NULL
BEGIN
    EXEC sys.sp_executesql N'ALTER TABLE dbo.AspNetUsers ADD ClinicId int NULL CONSTRAINT FK_AspNetUsers_Clinics_ClinicId FOREIGN KEY REFERENCES dbo.Clinics(ClinicId);';
    EXEC sys.sp_executesql N'UPDATE dbo.AspNetUsers SET ClinicId = @clinic;', N'@clinic int', @clinic;
END;
IF COL_LENGTH('dbo.AuditLogs', 'ClinicId') IS NULL
BEGIN
    EXEC sys.sp_executesql N'ALTER TABLE dbo.AuditLogs ADD ClinicId int NULL;';
    EXEC sys.sp_executesql N'UPDATE dbo.AuditLogs SET ClinicId = @clinic;', N'@clinic int', @clinic;
    EXEC sys.sp_executesql N'CREATE INDEX IX_AuditLogs_Clinic_Timestamp ON dbo.AuditLogs(ClinicId, [Timestamp]);';
END;

-- 4. Two clinics may have the same patient or employ the same doctor, so emails and license
--    numbers are no longer unique for the whole website.
DECLARE uniques CURSOR LOCAL FAST_FORWARD FOR
    SELECT CASE WHEN i.is_unique_constraint = 1
                THEN N'ALTER TABLE dbo.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(i.name) + N';'
                ELSE N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.' + QUOTENAME(t.name) + N';' END
    FROM sys.indexes i
    JOIN sys.tables t ON t.object_id = i.object_id AND t.schema_id = SCHEMA_ID('dbo')
    WHERE i.is_unique = 1 AND i.is_primary_key = 0
      AND (SELECT COUNT(*) FROM sys.index_columns ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0) = 1
      AND EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ((t.name = 'Patients' AND c.name = 'Email') OR (t.name = 'Employees' AND c.name IN ('Email', 'LicenseNumber'))));
OPEN uniques;
FETCH NEXT FROM uniques INTO @sql;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM uniques INTO @sql;
END;
CLOSE uniques;
DEALLOCATE uniques;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Employees_Clinic_Email' AND object_id = OBJECT_ID('dbo.Employees'))
    CREATE UNIQUE INDEX UQ_Employees_Clinic_Email ON dbo.Employees(ClinicId, Email);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Employees_Clinic_License' AND object_id = OBJECT_ID('dbo.Employees'))
    CREATE UNIQUE INDEX UQ_Employees_Clinic_License ON dbo.Employees(ClinicId, LicenseNumber);

-- 5. The shared registration, and the log of who looked up which number.
IF OBJECT_ID('dbo.People', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.People(
        PersonId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_People PRIMARY KEY,
        IdentityType int NOT NULL,
        IdentityNumber nvarchar(20) NOT NULL,
        FirstName nvarchar(50) NOT NULL,
        LastName nvarchar(50) NOT NULL,
        FatherName nvarchar(50) NULL,
        DateOfBirth date NOT NULL,
        DateOfBirthShamsi nvarchar(10) NOT NULL,
        GenderId int NULL CONSTRAINT FK_People_Genders_GenderId FOREIGN KEY REFERENCES dbo.Genders(GenderId),
        Email nvarchar(100) NOT NULL,
        Phone nvarchar(20) NOT NULL,
        Address nvarchar(250) NULL,
        Address2 nvarchar(250) NULL,
        CityId int NULL CONSTRAINT FK_People_Cities_CityId FOREIGN KEY REFERENCES dbo.Cities(CityId),
        StateId int NULL CONSTRAINT FK_People_States_StateId FOREIGN KEY REFERENCES dbo.States(StateId),
        PostalCode nvarchar(15) NULL,
        CreatedAt datetime2 NOT NULL,
        UpdatedAt datetime2 NULL
    );
    CREATE UNIQUE INDEX UQ_People_Identity ON dbo.People(IdentityType, IdentityNumber);

    CREATE TABLE dbo.PersonLookups(
        PersonLookupId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PersonLookups PRIMARY KEY,
        ClinicId int NOT NULL,
        UserId int NOT NULL,
        IdentityNumber nvarchar(20) NOT NULL,
        Found bit NOT NULL,
        LookedUpAt datetime2 NOT NULL
    );
    CREATE INDEX IX_PersonLookups_Clinic_Time ON dbo.PersonLookups(ClinicId, LookedUpAt);
END;

IF COL_LENGTH('dbo.Patients', 'PersonId') IS NULL
BEGIN
    EXEC sys.sp_executesql N'ALTER TABLE dbo.Patients ADD PersonId bigint NULL CONSTRAINT FK_Patients_People_PersonId FOREIGN KEY REFERENCES dbo.People(PersonId);';
    EXEC sys.sp_executesql N'CREATE INDEX IX_Patients_PersonId ON dbo.Patients(PersonId);';

    -- Only correct national codes that one patient has are registered. The others stay with the
    -- clinic until somebody corrects the number on the patient page.
    EXEC sys.sp_executesql N'
        WITH numbers AS (
            SELECT p.PatientId, p.NationalCode,
                   COUNT(*) OVER (PARTITION BY p.NationalCode) AS uses,
                   (SELECT SUM(CAST(SUBSTRING(p.NationalCode, n.i, 1) AS int) * (11 - n.i)) % 11
                    FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9)) n(i)) AS rest
            FROM dbo.Patients p
            WHERE p.IsDeleted = 0
              AND LEN(p.NationalCode) = 10
              AND p.NationalCode COLLATE Latin1_General_BIN2 NOT LIKE N''%[^0-9]%''
              AND p.NationalCode <> REPLICATE(LEFT(p.NationalCode, 1), 10)
        )
        INSERT INTO dbo.People (IdentityType, IdentityNumber, FirstName, LastName, FatherName, DateOfBirth, DateOfBirthShamsi,
                                GenderId, Email, Phone, Address, Address2, CityId, StateId, PostalCode, CreatedAt)
        SELECT 1, p.NationalCode, p.FirstName, p.LastName, p.FatherName, p.DateOfBirth, p.DateOfBirthShamsi,
               p.GenderId, p.Email, p.Phone, p.Address, p.Address2, p.CityId, p.StateId, p.PostalCode, GETUTCDATE()
        FROM dbo.Patients p
        JOIN numbers n ON n.PatientId = p.PatientId
        WHERE n.uses = 1
          AND CAST(RIGHT(p.NationalCode, 1) AS int) = CASE WHEN n.rest < 2 THEN n.rest ELSE 11 - n.rest END;

        UPDATE p SET PersonId = r.PersonId
        FROM dbo.Patients p
        JOIN dbo.People r ON r.IdentityType = 1 AND r.IdentityNumber = p.NationalCode
        WHERE p.IsDeleted = 0;';
END;

COMMIT TRANSACTION;
GO
