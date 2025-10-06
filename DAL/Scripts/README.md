# Database Setup Scripts for City and State Functionality

This directory contains SQL scripts to set up the City and State functionality for the RoyaClinic application.

## Scripts Overview

### 00_Complete_Database_Setup.sql
**Main script that runs all other scripts in the correct order.**
- Use this script to apply all changes at once
- Runs all other scripts in the proper sequence
- Provides comprehensive setup for the entire City/State functionality

### 01_Create_States_Table.sql
**Creates the States table with sample data.**
- Creates the `States` table with all necessary columns
- Adds primary key and indexes for performance
- Inserts sample Iranian states data
- Includes audit fields (CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)

### 02_Create_Cities_Table.sql
**Creates the Cities table with foreign key to States.**
- Creates the `Cities` table with all necessary columns
- Adds foreign key constraint to States table
- Creates performance indexes
- Inserts sample Iranian cities data
- Links cities to their respective states

### 03_Update_Patients_Table.sql
**Updates the existing Patients table with foreign key constraints.**
- Adds CityId and StateId columns if they don't exist
- Creates foreign key constraints to Cities and States tables
- Adds performance indexes
- Uses SET NULL on delete for data integrity

### 04_Insert_Sample_Data.sql
**Adds additional comprehensive sample data.**
- Inserts more states and cities for better testing
- Covers different regions of Iran
- Provides realistic postal codes
- Ensures good data coverage for dropdown lists

### 05_Update_Existing_Patients.sql
**Updates existing patients with sample city and state data.**
- Assigns random cities and states to existing patients
- Ensures all patients have valid location data
- Provides verification query to check the updates
- Maintains data integrity

## Usage Instructions

### Option 1: Run Complete Setup (Recommended)
```sql
-- Run the main script to apply all changes
:r 00_Complete_Database_Setup.sql
```

### Option 2: Run Individual Scripts
```sql
-- Run scripts in order
:r 01_Create_States_Table.sql
:r 02_Create_Cities_Table.sql
:r 03_Update_Patients_Table.sql
:r 04_Insert_Sample_Data.sql
:r 05_Update_Existing_Patients.sql
```

## Database Schema Changes

### New Tables Created:
1. **States Table**
   - StateId (Primary Key)
   - StateName, StateCode, Country
   - Audit fields (CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)

2. **Cities Table**
   - CityId (Primary Key)
   - CityName, StateId (Foreign Key), PostalCode
   - Audit fields (CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)

### Modified Tables:
1. **Patients Table**
   - Added CityId (Foreign Key to Cities)
   - Added StateId (Foreign Key to States)
   - Added foreign key constraints
   - Added performance indexes

## Sample Data Included

### States (10+ Iranian States):
- Tehran, Isfahan, Shiraz, Mashhad, Tabriz
- Kerman, Ahvaz, Qom, Kermanshah, Rasht
- Gilan, Mazandaran, Golestan, and more

### Cities (50+ Iranian Cities):
- Major cities from each state
- Realistic postal codes
- Proper state associations
- Geographic distribution

## Performance Optimizations

### Indexes Created:
- IX_States_StateName (on States.StateName)
- IX_Cities_CityName (on Cities.CityName)
- IX_Cities_StateId (on Cities.StateId)
- IX_Patients_StateId (on Patients.StateId)
- IX_Patients_CityId (on Patients.CityId)

### Foreign Key Constraints:
- FK_Cities_States (Cities.StateId → States.StateId)
- FK_Patients_States (Patients.StateId → States.StateId)
- FK_Patients_Cities (Patients.CityId → Cities.CityId)

## Data Integrity Features

### Constraints:
- Foreign key constraints ensure referential integrity
- SET NULL on delete for patient location data
- Proper cascade handling for data consistency

### Validation:
- All foreign keys are validated
- Sample data provides realistic test scenarios
- Existing patients are updated with valid location data

## Rollback Instructions

If you need to rollback these changes:

```sql
-- Remove foreign key constraints
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT [FK_Patients_States];
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT [FK_Patients_Cities];

-- Remove columns (optional)
ALTER TABLE [dbo].[Patients] DROP COLUMN [StateId];
ALTER TABLE [dbo].[Patients] DROP COLUMN [CityId];

-- Drop tables (if no data is needed)
DROP TABLE [dbo].[Cities];
DROP TABLE [dbo].[States];
```

## Verification Queries

After running the scripts, use these queries to verify the setup:

```sql
-- Check States data
SELECT COUNT(*) as StateCount FROM [dbo].[States];

-- Check Cities data
SELECT COUNT(*) as CityCount FROM [dbo].[Cities];

-- Check Patients with location data
SELECT 
    COUNT(*) as PatientsWithLocation,
    COUNT([StateId]) as PatientsWithState,
    COUNT([CityId]) as PatientsWithCity
FROM [dbo].[Patients];

-- Verify foreign key relationships
SELECT 
    p.[FirstName],
    p.[LastName],
    s.[StateName],
    c.[CityName]
FROM [dbo].[Patients] p
LEFT JOIN [dbo].[States] s ON p.[StateId] = s.[StateId]
LEFT JOIN [dbo].[Cities] c ON p.[CityId] = c.[CityId]
WHERE p.[StateId] IS NOT NULL;
```

## Notes

- All scripts include error checking and will not fail if run multiple times
- Sample data is comprehensive and realistic for Iranian locations
- Performance indexes are created for optimal query performance
- Foreign key constraints ensure data integrity
- Existing patient data is preserved and updated appropriately
