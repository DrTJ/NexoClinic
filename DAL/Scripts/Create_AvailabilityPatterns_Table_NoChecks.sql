-- =============================================
-- Create AvailabilityPatterns Table (simple, no CHECK constraints)
-- From model: DAL/Models/AvailabilityPattern.cs
-- Relationships: CreatedBy, UpdatedBy -> dbo.Employees(EmployeeId)
-- =============================================

-- Create table if it does not exist
IF OBJECT_ID(N'[dbo].[AvailabilityPatterns]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AvailabilityPatterns](
        [AvailabilityPatternId] [bigint] IDENTITY(1,1) NOT NULL,
        [DayOfWeek] [int] NOT NULL,
        [StartTime] [time](7) NOT NULL,
        [EndTime] [time](7) NOT NULL,
        [StartDate] [date] NOT NULL,
        [EndDate] [date] NULL,
        [IsActive] [bit] NOT NULL,
        [CreatedAt] [datetime] NOT NULL,
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_AvailabilityPatterns] PRIMARY KEY CLUSTERED ([AvailabilityPatternId] ASC)
    );
END
GO

-- Add FK: AvailabilityPatterns.CreatedBy -> Employees.EmployeeId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AvailabilityPatterns_CreatedBy_Employees')
BEGIN
    ALTER TABLE [dbo].[AvailabilityPatterns]
    ADD CONSTRAINT [FK_AvailabilityPatterns_CreatedBy_Employees]
        FOREIGN KEY ([CreatedBy]) REFERENCES [dbo].[Employees]([EmployeeId])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
END
GO

-- Add FK: AvailabilityPatterns.UpdatedBy -> Employees.EmployeeId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AvailabilityPatterns_UpdatedBy_Employees')
BEGIN
    ALTER TABLE [dbo].[AvailabilityPatterns]
    ADD CONSTRAINT [FK_AvailabilityPatterns_UpdatedBy_Employees]
        FOREIGN KEY ([UpdatedBy]) REFERENCES [dbo].[Employees]([EmployeeId])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
END
GO


