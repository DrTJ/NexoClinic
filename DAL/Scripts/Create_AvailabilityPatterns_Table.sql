-- =============================================
-- Create AvailabilityPatterns Table
-- Purpose: Store configurable hour ranges for daily scheduling
--          based on day of week and date ranges
-- Created: 2025
-- =============================================

-- Drop table if exists (for development/testing)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AvailabilityPatterns]') AND type in (N'U'))
BEGIN
    DROP TABLE [dbo].[AvailabilityPatterns];
    PRINT 'Existing AvailabilityPatterns table dropped.';
END
GO

-- Create AvailabilityPatterns table
CREATE TABLE [dbo].[AvailabilityPatterns](
    [AvailabilityPatternId] [bigint] IDENTITY(1,1) NOT NULL,
    [DayOfWeek] [int] NOT NULL, -- 1=Monday, 2=Tuesday, ..., 7=Sunday
    [StartTime] [time](7) NOT NULL, -- Start hour for scheduling (e.g., 08:00:00)
    [EndTime] [time](7) NOT NULL, -- End hour for scheduling (e.g., 18:00:00)
    [StartDate] [date] NOT NULL, -- Effective from date
    [EndDate] [date] NULL, -- Effective to date (NULL means no end date)
    [IsActive] [bit] NOT NULL DEFAULT 1, -- Whether this pattern is currently active
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [CreatedBy] [bigint] NOT NULL,
    [UpdatedAt] [datetime] NULL,
    [UpdatedBy] [bigint] NULL,
    CONSTRAINT [PK_AvailabilityPatterns] PRIMARY KEY CLUSTERED ([AvailabilityPatternId] ASC)
) ON [PRIMARY]
GO

-- Add check constraints
ALTER TABLE [dbo].[AvailabilityPatterns]
    ADD CONSTRAINT [CK_AvailabilityPatterns_DayOfWeek] 
    CHECK ([DayOfWeek] BETWEEN 1 AND 7);
GO

ALTER TABLE [dbo].[AvailabilityPatterns]
    ADD CONSTRAINT [CK_AvailabilityPatterns_TimeRange] 
    CHECK ([EndTime] > [StartTime]);
GO

ALTER TABLE [dbo].[AvailabilityPatterns]
    ADD CONSTRAINT [CK_AvailabilityPatterns_DateRange] 
    CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate]);
GO

-- Create indexes for better query performance
CREATE NONCLUSTERED INDEX [IX_AvailabilityPatterns_DayOfWeek_IsActive] 
    ON [dbo].[AvailabilityPatterns] ([DayOfWeek], [IsActive])
    INCLUDE ([StartTime], [EndTime], [StartDate], [EndDate]);
GO

CREATE NONCLUSTERED INDEX [IX_AvailabilityPatterns_DateRange] 
    ON [dbo].[AvailabilityPatterns] ([StartDate], [EndDate])
    WHERE [IsActive] = 1;
GO

PRINT 'AvailabilityPatterns table created successfully.';
GO

-- Insert default pattern for all weekdays (Monday-Friday) 8:00 AM to 6:00 PM
-- Adjust these values as needed for your clinic's operating hours
IF NOT EXISTS (SELECT 1 FROM [dbo].[AvailabilityPatterns])
BEGIN
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);
    
    -- Monday (DayOfWeek = 1)
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (1, '08:00:00', '18:00:00', @Today, NULL, 1, 0);
    
    -- Tuesday (DayOfWeek = 2)
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (2, '08:00:00', '18:00:00', @Today, NULL, 1, 0);
    
    -- Wednesday (DayOfWeek = 3)
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (3, '08:00:00', '18:00:00', @Today, NULL, 1, 0);
    
    -- Thursday (DayOfWeek = 4)
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (4, '08:00:00', '18:00:00', @Today, NULL, 1, 0);
    
    -- Friday (DayOfWeek = 5)
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (5, '08:00:00', '18:00:00', @Today, NULL, 1, 0);
    
    -- Saturday (DayOfWeek = 6) - Optional, adjust as needed
    INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    VALUES (6, '08:00:00', '14:00:00', @Today, NULL, 1, 0);
    
    -- Sunday (DayOfWeek = 7) - Optional, adjust as needed
    -- Uncomment if your clinic operates on Sundays
    -- INSERT INTO [dbo].[AvailabilityPatterns] ([DayOfWeek], [StartTime], [EndTime], [StartDate], [EndDate], [IsActive], [CreatedBy])
    -- VALUES (7, '08:00:00', '14:00:00', @Today, NULL, 1, 0);
    
    PRINT 'Default availability patterns inserted successfully.';
END
ELSE
BEGIN
    PRINT 'AvailabilityPatterns table already contains data.';
END
GO

