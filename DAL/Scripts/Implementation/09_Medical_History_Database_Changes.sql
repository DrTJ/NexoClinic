-- =============================================
-- 09_Medical_History_Database_Changes.sql
-- =============================================
-- Purpose: Add medical history tables for patient allergies, medications, and family history
-- Changes: Create PatientAllergies, PatientMedications, PatientFamilyHistory tables with indexes
-- Note: All auditing will be done via C# code, no SQL triggers

-- =============================================
-- 1. CREATE PATIENTALLERGIES TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='PatientAllergies' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[PatientAllergies](
        [PatientAllergyId] [int] IDENTITY(1,1) NOT NULL,
        [PatientId] [int] NOT NULL,
        [AllergenName] [nvarchar](200) NOT NULL,
        [AllergenType] [nvarchar](50) NULL, -- Drug, Food, Environmental, Other
        [Severity] [nvarchar](20) NOT NULL DEFAULT ('Mild'), -- Mild, Moderate, Severe
        [Reaction] [nvarchar](500) NULL,
        [FirstReactionDate] [date] NULL,
        [DiagnosisDate] [date] NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [Notes] [nvarchar](1000) NULL,
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_PatientAllergies] PRIMARY KEY CLUSTERED ([PatientAllergyId] ASC),
        CONSTRAINT [CHK_PatientAllergies_Severity] CHECK ([Severity] IN ('Mild', 'Moderate', 'Severe')),
        CONSTRAINT [CHK_PatientAllergies_AllergenType] CHECK ([AllergenType] IN ('Drug', 'Food', 'Environmental', 'Other'))
    );
END
GO

-- =============================================
-- 2. CREATE PATIENTMEDICATIONS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='PatientMedications' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[PatientMedications](
        [PatientMedicationId] [int] IDENTITY(1,1) NOT NULL,
        [PatientId] [int] NOT NULL,
        [MedicationName] [nvarchar](200) NOT NULL,
        [GenericName] [nvarchar](200) NULL,
        [Dosage] [nvarchar](100) NULL,
        [Frequency] [nvarchar](100) NULL, -- e.g., "Once daily", "Twice daily", "Every 8 hours"
        [Route] [nvarchar](50) NULL, -- Oral, Topical, Injection, etc.
        [StartDate] [date] NULL,
        [EndDate] [date] NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [PrescribedBy] [nvarchar](200) NULL,
        [Indication] [nvarchar](500) NULL, -- Reason for taking medication
        [SideEffects] [nvarchar](500) NULL,
        [Notes] [nvarchar](1000) NULL,
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_PatientMedications] PRIMARY KEY CLUSTERED ([PatientMedicationId] ASC)
    );
END
GO

-- =============================================
-- 3. CREATE PATIENTFAMILYHISTORY TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='PatientFamilyHistory' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[PatientFamilyHistory](
        [PatientFamilyHistoryId] [int] IDENTITY(1,1) NOT NULL,
        [PatientId] [int] NOT NULL,
        [Relationship] [nvarchar](50) NOT NULL, -- Mother, Father, Brother, Sister, etc.
        [Condition] [nvarchar](200) NOT NULL,
        [ConditionType] [nvarchar](50) NULL, -- Genetic, Environmental, Unknown
        [DiagnosisAge] [int] NULL, -- Age at which the condition was diagnosed
        [IsDeceased] [bit] NOT NULL DEFAULT (0),
        [DeceasedAge] [int] NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [Notes] [nvarchar](1000) NULL,
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_PatientFamilyHistory] PRIMARY KEY CLUSTERED ([PatientFamilyHistoryId] ASC),
        CONSTRAINT [CHK_PatientFamilyHistory_Relationship] CHECK ([Relationship] IN ('Mother', 'Father', 'Brother', 'Sister', 'Grandmother', 'Grandfather', 'Aunt', 'Uncle', 'Cousin', 'Other')),
        CONSTRAINT [CHK_PatientFamilyHistory_ConditionType] CHECK ([ConditionType] IN ('Genetic', 'Environmental', 'Unknown')),
        CONSTRAINT [CHK_PatientFamilyHistory_DeceasedAge] CHECK ([DeceasedAge] IS NULL OR [DeceasedAge] > 0 AND [DeceasedAge] <= 150),
        CONSTRAINT [CHK_PatientFamilyHistory_DiagnosisAge] CHECK ([DiagnosisAge] IS NULL OR [DiagnosisAge] > 0 AND [DiagnosisAge] <= 150)
    );
END
GO

-- =============================================
-- 4. CREATE FOREIGN KEY CONSTRAINTS
-- =============================================
-- PatientAllergies.PatientId -> Patients.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientAllergies_Patients')
BEGIN
    ALTER TABLE [dbo].[PatientAllergies] ADD CONSTRAINT [FK_PatientAllergies_Patients] FOREIGN KEY([PatientId])
    REFERENCES [dbo].[Patients] ([PatientId]) ON DELETE CASCADE;
END

-- PatientMedications.PatientId -> Patients.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientMedications_Patients')
BEGIN
    ALTER TABLE [dbo].[PatientMedications] ADD CONSTRAINT [FK_PatientMedications_Patients] FOREIGN KEY([PatientId])
    REFERENCES [dbo].[Patients] ([PatientId]) ON DELETE CASCADE;
END

-- PatientFamilyHistory.PatientId -> Patients.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientFamilyHistory_Patients')
BEGIN
    ALTER TABLE [dbo].[PatientFamilyHistory] ADD CONSTRAINT [FK_PatientFamilyHistory_Patients] FOREIGN KEY([PatientId])
    REFERENCES [dbo].[Patients] ([PatientId]) ON DELETE CASCADE;
END

GO

-- =============================================
-- 5. CREATE INDEXES FOR PERFORMANCE
-- =============================================
-- PatientAllergies indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientAllergies_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientAllergies_PatientId] ON [dbo].[PatientAllergies]
    ([PatientId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientAllergies_AllergenType')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientAllergies_AllergenType] ON [dbo].[PatientAllergies]
    ([AllergenType] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientAllergies_Severity')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientAllergies_Severity] ON [dbo].[PatientAllergies]
    ([Severity] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientAllergies_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientAllergies_IsActive] ON [dbo].[PatientAllergies]
    ([IsActive] ASC);
END

-- PatientMedications indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientMedications_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientMedications_PatientId] ON [dbo].[PatientMedications]
    ([PatientId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientMedications_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientMedications_IsActive] ON [dbo].[PatientMedications]
    ([IsActive] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientMedications_StartDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientMedications_StartDate] ON [dbo].[PatientMedications]
    ([StartDate] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientMedications_EndDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientMedications_EndDate] ON [dbo].[PatientMedications]
    ([EndDate] ASC);
END

-- PatientFamilyHistory indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientFamilyHistory_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientFamilyHistory_PatientId] ON [dbo].[PatientFamilyHistory]
    ([PatientId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientFamilyHistory_Relationship')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientFamilyHistory_Relationship] ON [dbo].[PatientFamilyHistory]
    ([Relationship] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientFamilyHistory_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientFamilyHistory_IsActive] ON [dbo].[PatientFamilyHistory]
    ([IsActive] ASC);
END

-- Composite indexes for common queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientAllergies_PatientId_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientAllergies_PatientId_IsActive] ON [dbo].[PatientAllergies]
    ([PatientId] ASC, [IsActive] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientMedications_PatientId_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientMedications_PatientId_IsActive] ON [dbo].[PatientMedications]
    ([PatientId] ASC, [IsActive] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientFamilyHistory_PatientId_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientFamilyHistory_PatientId_IsActive] ON [dbo].[PatientFamilyHistory]
    ([PatientId] ASC, [IsActive] ASC);
END

GO

-- =============================================
-- 6. INSERT COMMON ALLERGENS (OPTIONAL SEED DATA)
-- =============================================
-- This section is commented out as it may not be needed for all implementations
-- Uncomment and modify as needed

/*
-- Insert common allergens
INSERT INTO [dbo].[PatientAllergies] ([PatientId], [AllergenName], [AllergenType], [Severity], [Reaction], [IsActive], [CreatedBy])
SELECT
    p.Id,
    a.AllergenName,
    a.AllergenType,
    a.Severity,
    a.Reaction,
    1,
    1 -- System user
FROM [dbo].[Patients] p
CROSS APPLY (
    VALUES
    ('Penicillin', 'Drug', 'Severe', 'Anaphylaxis'),
    ('Aspirin', 'Drug', 'Moderate', 'Stomach upset, bleeding'),
    ('Latex', 'Environmental', 'Moderate', 'Contact dermatitis'),
    ('Peanuts', 'Food', 'Severe', 'Anaphylaxis'),
    ('Shellfish', 'Food', 'Severe', 'Anaphylaxis'),
    ('Dust mites', 'Environmental', 'Mild', 'Sneezing, itchy eyes'),
    ('Cat dander', 'Environmental', 'Moderate', 'Asthma exacerbation')
) a(AllergenName, AllergenType, Severity, Reaction)
WHERE p.Id IN (SELECT TOP 5 Id FROM [dbo].[Patients] ORDER BY Id) -- Only for first 5 patients as examples
    AND a.AllergenName NOT IN (
        SELECT AllergenName FROM [dbo].[PatientAllergies] WHERE PatientId = p.Id
    );
*/

PRINT 'Medical history database changes completed successfully.'
GO
