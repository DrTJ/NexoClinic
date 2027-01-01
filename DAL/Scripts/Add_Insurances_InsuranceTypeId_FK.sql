-- Add foreign key relationship between Insurances.InsuranceTypeId and InsuranceTypes.InsuranceTypeId
-- ON DELETE: NO ACTION
-- ON UPDATE: CASCADE

-- Check if the foreign key constraint already exists before creating it
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Insurances_InsuranceTypes')
BEGIN
    -- Add the foreign key constraint
    ALTER TABLE [dbo].[Insurances]
    WITH CHECK ADD CONSTRAINT [FK_Insurances_InsuranceTypes]
    FOREIGN KEY ([InsuranceTypeId])
    REFERENCES [dbo].[InsuranceTypes] ([InsuranceTypeId])
    ON DELETE NO ACTION
    ON UPDATE CASCADE;
    
    -- Enable the constraint
    ALTER TABLE [dbo].[Insurances]
    CHECK CONSTRAINT [FK_Insurances_InsuranceTypes];
    
    PRINT 'Foreign key constraint FK_Insurances_InsuranceTypes created successfully.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_Insurances_InsuranceTypes already exists.';
END
GO

