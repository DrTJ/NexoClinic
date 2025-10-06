-- Update existing patients with sample City and State data
-- This script assigns random cities and states to existing patients

-- Check if there are any patients without CityId or StateId
IF EXISTS (SELECT 1 FROM [dbo].[Patients] WHERE [CityId] IS NULL OR [StateId] IS NULL)
BEGIN
    -- Update patients with random states and cities
    UPDATE [dbo].[Patients]
    SET 
        [StateId] = (
            SELECT TOP 1 [StateId] 
            FROM [dbo].[States] 
            ORDER BY NEWID()
        ),
        [CityId] = (
            SELECT TOP 1 [CityId] 
            FROM [dbo].[Cities] 
            ORDER BY NEWID()
        )
    WHERE [CityId] IS NULL OR [StateId] IS NULL;
    
    PRINT 'Existing patients updated with random City and State data.';
END
ELSE
BEGIN
    PRINT 'All patients already have City and State assigned.';
END
GO

-- Verify the updates
SELECT 
    p.[Id],
    p.[FirstName],
    p.[LastName],
    s.[StateName],
    c.[CityName]
FROM [dbo].[Patients] p
LEFT JOIN [dbo].[States] s ON p.[StateId] = s.[StateId]
LEFT JOIN [dbo].[Cities] c ON p.[CityId] = c.[CityId]
WHERE p.[StateId] IS NOT NULL AND p.[CityId] IS NOT NULL;

PRINT 'Patient data verification completed.';
GO
