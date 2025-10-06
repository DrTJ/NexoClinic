-- Create States table
-- This script creates the States table with all necessary columns and constraints

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='States' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[States] (
        [StateId] int IDENTITY(1,1) NOT NULL,
        [StateName] nvarchar(100) NOT NULL,
        [StateCode] nvarchar(10) NULL,
        [Country] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] bigint NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] bigint NULL,
        CONSTRAINT [PK_States] PRIMARY KEY CLUSTERED ([StateId] ASC)
    );
    
    PRINT 'States table created successfully.';
END
ELSE
BEGIN
    PRINT 'States table already exists.';
END
GO

-- Create index on StateName for better performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_States_StateName' AND object_id = OBJECT_ID('dbo.States'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_States_StateName] ON [dbo].[States] ([StateName] ASC);
    PRINT 'Index IX_States_StateName created successfully.';
END
GO

-- Insert sample data for States - All 31 Provinces of Iran
IF NOT EXISTS (SELECT 1 FROM [dbo].[States])
BEGIN
    INSERT INTO [dbo].[States] ([StateName], [StateCode], [Country], [CreatedBy])
    VALUES 
        (N'آذربایجان شرقی', N'AZE', N'Iran', 1),
        (N'آذربایجان غربی', N'AZW', N'Iran', 1),
        (N'اردبیل', N'ARD', N'Iran', 1),
        (N'اصفهان', N'ISF', N'Iran', 1),
        (N'البرز', N'ALB', N'Iran', 1),
        (N'ایلام', N'ILM', N'Iran', 1),
        (N'بوشهر', N'BUS', N'Iran', 1),
        (N'تهران', N'TEH', N'Iran', 1),
        (N'چهارمحال و بختیاری', N'CHB', N'Iran', 1),
        (N'خراسان جنوبی', N'KHS', N'Iran', 1),
        (N'خراسان رضوی', N'KHR', N'Iran', 1),
        (N'خراسان شمالی', N'KHN', N'Iran', 1),
        (N'خوزستان', N'KHU', N'Iran', 1),
        (N'زنجان', N'ZAN', N'Iran', 1),
        (N'سمنان', N'SEM', N'Iran', 1),
        (N'سیستان و بلوچستان', N'SIB', N'Iran', 1),
        (N'فارس', N'FAR', N'Iran', 1),
        (N'قزوین', N'QAZ', N'Iran', 1),
        (N'قم', N'QOM', N'Iran', 1),
        (N'کردستان', N'KUR', N'Iran', 1),
        (N'کرمان', N'KER', N'Iran', 1),
        (N'کرمانشاه', N'KSH', N'Iran', 1),
        (N'کهگیلویه و بویراحمد', N'KOH', N'Iran', 1),
        (N'گلستان', N'GOL', N'Iran', 1),
        (N'گیلان', N'GIL', N'Iran', 1),
        (N'لرستان', N'LOR', N'Iran', 1),
        (N'مازندران', N'MAZ', N'Iran', 1),
        (N'مرکزی', N'MAR', N'Iran', 1),
        (N'هرمزگان', N'HOR', N'Iran', 1),
        (N'همدان', N'HAM', N'Iran', 1),
        (N'یزد', N'YAZ', N'Iran', 1);
    
    PRINT 'All 31 Iranian provinces inserted successfully.';
END
ELSE
BEGIN
    PRINT 'States table already contains data.';
END
GO
