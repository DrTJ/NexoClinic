-- Drop script for Visits table
-- This script will safely drop the Visits table and its dependencies

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Drop foreign key constraint from Visits table
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_Visits_Patients]') AND parent_object_id = OBJECT_ID(N'[dbo].[Visits]'))
BEGIN
    ALTER TABLE [dbo].[Visits] DROP CONSTRAINT [FK_Visits_Patients]
    PRINT 'Foreign key constraint FK_Visits_Patients dropped successfully'
END
GO

-- Drop the Visits table
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
BEGIN
    DROP TABLE [dbo].[Visits]
    PRINT 'Table Visits dropped successfully'
END
ELSE
BEGIN
    PRINT 'Table Visits does not exist'
END
GO

