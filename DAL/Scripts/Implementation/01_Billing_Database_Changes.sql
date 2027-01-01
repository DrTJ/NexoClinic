-- =============================================
-- 01_Billing_Database_Changes.sql
-- =============================================
-- Purpose: Enhance billing system with proper statuses, payment methods, and improved Bill model
-- Changes: Create BillStatuses and PaymentMethods tables, alter Bills table
-- Note: All auditing will be done via C# code, no SQL triggers

USE [royapajo_ClinicData]
GO

-- =============================================
-- 1. CREATE BILLSTATUSES TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='BillStatuses' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[BillStatuses](
        [BillStatusId] [int] IDENTITY(1,1) NOT NULL,
        [StatusName] [nvarchar](50) NOT NULL,
        [Description] [nvarchar](200) NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [UpdatedAt] [datetime] NULL,
        CONSTRAINT [PK_BillStatuses] PRIMARY KEY CLUSTERED ([BillStatusId] ASC),
        CONSTRAINT [UQ_BillStatuses_StatusName] UNIQUE NONCLUSTERED ([StatusName] ASC)
    );

    -- Insert default bill statuses
    INSERT INTO [dbo].[BillStatuses] ([StatusName], [Description], [IsActive]) VALUES
    ('Pending', 'Bill created but not yet sent to patient', 1),
    ('Sent', 'Bill sent to patient', 1),
    ('Partial', 'Partially paid', 1),
    ('Paid', 'Fully paid', 1),
    ('Cancelled', 'Bill cancelled', 1),
    ('Refunded', 'Payment refunded', 1),
    ('Overdue', 'Payment overdue', 1);
END
GO

-- =============================================
-- 2. CREATE PAYMENTMETHODS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='PaymentMethods' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[PaymentMethods](
        [PaymentMethodId] [int] IDENTITY(1,1) NOT NULL,
        [MethodName] [nvarchar](50) NOT NULL,
        [Description] [nvarchar](200) NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [RequiresBankAccount] [bit] NOT NULL DEFAULT (0),
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [UpdatedAt] [datetime] NULL,
        CONSTRAINT [PK_PaymentMethods] PRIMARY KEY CLUSTERED ([PaymentMethodId] ASC),
        CONSTRAINT [UQ_PaymentMethods_MethodName] UNIQUE NONCLUSTERED ([MethodName] ASC)
    );
    -- Insert default payment methods
    INSERT INTO [dbo].[PaymentMethods] ([MethodName], [Description], [IsActive], [RequiresBankAccount]) VALUES
    ('Cash', 'Cash payment', 1, 0),
    ('Card', 'Credit/Debit card payment', 1, 0),
    ('BankTransfer', 'Bank transfer payment', 1, 1),
    ('Insurance', 'Insurance payment', 1, 0),
    ('Check', 'Check payment', 1, 0),
    ('Online', 'Online payment', 1, 0);
END
GO

-- =============================================
-- 3. ALTER BILLS TABLE
-- =============================================
-- Add new columns to Bills table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'BillNumber')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [BillNumber] [nvarchar](50) NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'BillStatusId')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [BillStatusId] [int] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'DueDate')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [DueDate] [datetime] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'InsuranceCoverageAmount')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [InsuranceCoverageAmount] [decimal](18,2) NOT NULL DEFAULT (0);
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'PatientPayAmount')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [PatientPayAmount] [decimal](18,2) NOT NULL DEFAULT (0);
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'PaymentMethodId')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [PaymentMethodId] [int] NULL;
END

-- Change TotalCost from nchar(10) to decimal(18,2)
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'TotalCost' AND system_type_id = 175) -- nchar
BEGIN
    -- Add temp column
    ALTER TABLE [dbo].[Bills] ADD [TotalCost_New] [decimal](18,2) NULL
    GO

    -- Convert existing data (this might lose precision for non-numeric values)
    UPDATE [dbo].[Bills] SET [TotalCost_New] = TRY_CAST([TotalCost] AS decimal(18,2)) WHERE [TotalCost] IS NOT NULL
    GO

    -- Drop old column and rename new one
    ALTER TABLE [dbo].[Bills] DROP COLUMN [TotalCost];
    EXEC sp_rename 'dbo.Bills.TotalCost_New', 'TotalCost', 'COLUMN';
    go  

    -- Make it not null
    ALTER TABLE [dbo].[Bills] ALTER COLUMN [TotalCost] [decimal](18,2) NOT NULL
    GO
END

-- =============================================
-- 4. CREATE FOREIGN KEY CONSTRAINTS
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Bills_BillStatuses')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [FK_Bills_BillStatuses] FOREIGN KEY([BillStatusId])
    REFERENCES [dbo].[BillStatuses] ([BillStatusId])
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Bills_PaymentMethods')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [FK_Bills_PaymentMethods] FOREIGN KEY([PaymentMethodId])
    REFERENCES [dbo].[PaymentMethods] ([PaymentMethodId]);
END

-- =============================================
-- 5. CREATE INDEXES FOR PERFORMANCE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_BillStatusId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_BillStatusId] ON [dbo].[Bills]
    ([BillStatusId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_PaymentMethodId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_PaymentMethodId] ON [dbo].[Bills]
    ([PaymentMethodId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_BillNumber')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_BillNumber] ON [dbo].[Bills]
    ([BillNumber] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_DueDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_DueDate] ON [dbo].[Bills]
    ([DueDate] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_IsPaid_DueDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_IsPaid_DueDate] ON [dbo].[Bills]
    ([IsPaid] ASC, [DueDate] ASC);
END

-- =============================================
-- 6. SET DEFAULT VALUES FOR EXISTING RECORDS
-- =============================================
-- Set default BillStatusId to 'Pending' (1) for existing bills
UPDATE [dbo].[Bills] SET [BillStatusId] = 1 WHERE [BillStatusId] IS NULL;

-- Set PatientPayAmount equal to TotalCost for existing bills (assuming no insurance)
UPDATE [dbo].[Bills] SET [PatientPayAmount] = [TotalCost] WHERE [PatientPayAmount] = 0;

-- Generate BillNumbers for existing bills
UPDATE [dbo].[Bills]
SET [BillNumber] = 'BILL-' + CAST([Id] AS nvarchar(20))
WHERE [BillNumber] IS NULL;

-- =============================================
-- 7. UPDATE BILLS TABLE CONSTRAINTS
-- =============================================



IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'BillStatusId' AND is_nullable = 1)
BEGIN
    -- Drop the index first since we need to alter the column nullability
    IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_BillStatusId')
    BEGIN
        DROP INDEX [IX_Bills_BillStatusId] ON [dbo].[Bills];
    END
    
    ALTER TABLE [dbo].[Bills] ALTER COLUMN [BillStatusId] [int] NOT NULL;
    
    -- Recreate the index after altering the column
    CREATE NONCLUSTERED INDEX [IX_Bills_BillStatusId] ON [dbo].[Bills]
    ([BillStatusId] ASC);
END




-- Make BillStatusId NOT NULL after setting defaults
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'BillStatusId' AND is_nullable = 1)
BEGIN
    ALTER TABLE [dbo].[Bills] ALTER COLUMN [BillStatusId] [int] NOT NULL;
END

-- =============================================
-- 8. UPDATE BILLPAYMENTS TABLE (IF EXISTS)
-- =============================================
-- Add PaymentMethodId to BillPayments if not exists
IF EXISTS (SELECT * FROM sysobjects WHERE name='BillPayments' AND xtype='U')
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.BillPayments') AND name = 'PaymentMethodId')
    BEGIN
        ALTER TABLE [dbo].[BillPayments] ADD [PaymentMethodId] [int] NULL;

        ALTER TABLE [dbo].[BillPayments] ADD CONSTRAINT [FK_BillPayments_PaymentMethods] FOREIGN KEY([PaymentMethodId])
        REFERENCES [dbo].[PaymentMethods] ([PaymentMethodId]);
        
        CREATE NONCLUSTERED INDEX [IX_BillPayments_PaymentMethodId] ON [dbo].[BillPayments]
        ([PaymentMethodId] ASC);
    END
END

PRINT 'Billing database changes completed successfully.'
GO
