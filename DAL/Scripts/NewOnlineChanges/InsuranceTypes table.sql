CREATE TABLE [dbo].[InsuranceTypes]
(
    [InsuranceTypeId] INT NOT NULL PRIMARY KEY, -- Primary Key column
    [InsuranceTypeTitle] NVARCHAR(100) NOT NULL,
    [CreatedAt] DATETIME NOT NULL,
    [CreatedBy] bigint NOT NULL,
    [UpdatedAt] DATETIME NULL,
    [UpdatedBy] bigint NULL
);
GO


    ALTER TABLE [dbo].[Insurances]
    WITH CHECK ADD CONSTRAINT [FK_Insurances_InsuranceTypes]
    FOREIGN KEY ([InsuranceTypeId])
    REFERENCES [dbo].[InsuranceTypes] ([InsuranceTypeId])
    ON DELETE NO ACTION
    ON UPDATE CASCADE;
    
    -- Enable the constraint
    ALTER TABLE [dbo].[Insurances]
    CHECK CONSTRAINT [FK_Insurances_InsuranceTypes];
