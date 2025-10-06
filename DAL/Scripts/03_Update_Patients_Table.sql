-- Update Patients table to add foreign key constraints
-- This script adds foreign key constraints to the existing Patients table

-- Check if CityId column exists and add it if it doesn't
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Patients') AND name = 'CityId')
BEGIN
    ALTER TABLE [dbo].[Patients]
    ADD [CityId] int NULL;
    
    PRINT 'CityId column added to Patients table.';
END
ELSE
BEGIN
    PRINT 'CityId column already exists in Patients table.';
END
GO

-- Check if StateId column exists and add it if it doesn't
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Patients') AND name = 'StateId')
BEGIN
    ALTER TABLE [dbo].[Patients]
    ADD [StateId] int NULL;
    
    PRINT 'StateId column added to Patients table.';
END
ELSE
BEGIN
    PRINT 'StateId column already exists in Patients table.';
END
GO

-- Create foreign key constraint from Patients to States
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Patients_States')
BEGIN
    ALTER TABLE [dbo].[Patients]
    ADD CONSTRAINT [FK_Patients_States] 
    FOREIGN KEY ([StateId]) REFERENCES [dbo].[States] ([StateId]) ON DELETE SET NULL ON UPDATE NO ACTION;
    
    PRINT 'Foreign key constraint FK_Patients_States created successfully.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_Patients_States already exists.';
END
GO

-- Create foreign key constraint from Patients to Cities
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Patients_Cities')
BEGIN
    ALTER TABLE [dbo].[Patients]
    ADD CONSTRAINT [FK_Patients_Cities] 
    FOREIGN KEY ([CityId]) REFERENCES [dbo].[Cities] ([CityId]) ON DELETE SET NULL ON UPDATE NO ACTION;
    
    PRINT 'Foreign key constraint FK_Patients_Cities created successfully.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_Patients_Cities already exists.';
END
GO

-- Create index on StateId for better performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Patients_StateId' AND object_id = OBJECT_ID('dbo.Patients'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Patients_StateId] ON [dbo].[Patients] ([StateId] ASC);
    PRINT 'Index IX_Patients_StateId created successfully.';
END
GO

-- Create index on CityId for better performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Patients_CityId' AND object_id = OBJECT_ID('dbo.Patients'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Patients_CityId] ON [dbo].[Patients] ([CityId] ASC);
    PRINT 'Index IX_Patients_CityId created successfully.';
END
GO
