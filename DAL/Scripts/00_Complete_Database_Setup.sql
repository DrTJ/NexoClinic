-- Complete Database Setup Script
-- This script runs all the necessary scripts to set up the City and State functionality
-- Run this script to apply all changes at once

PRINT 'Starting complete database setup for City and State functionality...';
PRINT '==============================================================';

-- Run States table creation
PRINT 'Step 1: Creating States table...';
:r 01_Create_States_Table.sql

PRINT 'Step 2: Creating Cities table...';
:r 02_Create_Cities_Table.sql

PRINT 'Step 3: Updating Patients table...';
:r 03_Update_Patients_Table.sql

PRINT 'Step 4: Inserting additional sample data...';
:r 04_Insert_Sample_Data.sql

PRINT 'Step 5: Updating existing patients...';
:r 05_Update_Existing_Patients.sql

PRINT '==============================================================';
PRINT 'Database setup completed successfully!';
PRINT 'The following tables have been created/updated:';
PRINT '- States table with sample data';
PRINT '- Cities table with sample data';
PRINT '- Patients table updated with foreign key constraints';
PRINT 'All existing patients have been assigned random cities and states.';
PRINT '==============================================================';
GO
