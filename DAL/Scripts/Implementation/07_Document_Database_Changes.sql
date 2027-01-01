-- =========================================
-- Patient Document Management Database Changes
-- =========================================
-- This script enhances the document management system
-- Creates DocumentTypes table and enhances PatientDocuments table
-- =========================================
-- Drop existing tables if they exist (to ensure correct data types)
-- =========================================

IF EXISTS (SELECT * FROM sysobjects WHERE name='PatientDocuments' AND xtype='U')
BEGIN
    DROP TABLE [dbo].[PatientDocuments]
END
GO

IF EXISTS (SELECT * FROM sysobjects WHERE name='DocumentTypes' AND xtype='U')
BEGIN
    DROP TABLE [dbo].[DocumentTypes]
END
GO

-- =========================================
-- Create DocumentTypes Table
-- =========================================

CREATE TABLE [dbo].[DocumentTypes] (
    [DocumentTypeId] [int] IDENTITY(1,1) NOT NULL,
    [TypeName] [nvarchar](100) NOT NULL,
    [Description] [nvarchar](500) NULL,
    [AllowedExtensions] [nvarchar](500) NULL, -- Comma-separated file extensions
    [MaxFileSizeMB] [int] NOT NULL DEFAULT 10, -- Maximum file size in MB
    [IsActive] [bit] NOT NULL DEFAULT 1,
    [CreatedAt] [datetime2] NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] [datetime2] NULL,
    [CreatedBy] [int] NULL,
    [UpdatedBy] [int] NULL,
    CONSTRAINT [PK_DocumentTypes] PRIMARY KEY CLUSTERED ([DocumentTypeId] ASC)
)
GO

-- =========================================
-- Create PatientDocuments Table (Enhanced)
-- =========================================

CREATE TABLE [dbo].[PatientDocuments] (
    [PatientDocumentId] [bigint] IDENTITY(1,1) NOT NULL,
    [PatientId] [bigint] NOT NULL,
    [DocumentTypeId] [int] NOT NULL,
    [FileName] [nvarchar](255) NOT NULL,
    [OriginalFileName] [nvarchar](255) NOT NULL,
    [FilePath] [nvarchar](1000) NOT NULL, -- Physical path or cloud storage URL
    [FileSize] [bigint] NOT NULL, -- File size in bytes
    [MimeType] [nvarchar](100) NOT NULL,
    [Description] [nvarchar](500) NULL,
    [Tags] [nvarchar](500) NULL, -- Comma-separated tags for searching
    [IsConfidential] [bit] NOT NULL DEFAULT 0,
    [UploadedBy] [int] NOT NULL,
    [UploadedAt] [datetime2] NOT NULL DEFAULT GETUTCDATE(),
    [LastAccessedAt] [datetime2] NULL,
    [AccessCount] [int] NOT NULL DEFAULT 0,
    [IsDeleted] [bit] NOT NULL DEFAULT 0,
    [DeletedAt] [datetime2] NULL,
    [DeletedBy] [int] NULL,
    CONSTRAINT [PK_PatientDocuments] PRIMARY KEY CLUSTERED ([PatientDocumentId] ASC)
)
GO

-- =========================================
-- Add Foreign Key Constraints
-- =========================================

-- PatientDocuments foreign keys
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientDocuments_Patients')
BEGIN
    ALTER TABLE [dbo].[PatientDocuments] WITH CHECK ADD CONSTRAINT [FK_PatientDocuments_Patients]
        FOREIGN KEY([PatientId]) REFERENCES [dbo].[Patients] ([PatientId])
        ON DELETE CASCADE
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientDocuments_DocumentTypes')
BEGIN
    ALTER TABLE [dbo].[PatientDocuments] WITH CHECK ADD CONSTRAINT [FK_PatientDocuments_DocumentTypes]
        FOREIGN KEY([DocumentTypeId]) REFERENCES [dbo].[DocumentTypes] ([DocumentTypeId])
        ON DELETE NO ACTION
END
GO

-- =========================================
-- Create Indexes for Performance
-- =========================================

-- PatientDocuments indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientDocuments_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientDocuments_PatientId] ON [dbo].[PatientDocuments]
        ([PatientId] ASC, [IsDeleted] ASC)
        INCLUDE ([DocumentTypeId], [FileName], [UploadedAt])
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientDocuments_DocumentTypeId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientDocuments_DocumentTypeId] ON [dbo].[PatientDocuments]
        ([DocumentTypeId] ASC, [IsDeleted] ASC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientDocuments_UploadedAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientDocuments_UploadedAt] ON [dbo].[PatientDocuments]
        ([UploadedAt] DESC, [IsDeleted] ASC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientDocuments_IsDeleted')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientDocuments_IsDeleted] ON [dbo].[PatientDocuments]
        ([IsDeleted] ASC)
        WHERE ([IsDeleted] = 0)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientDocuments_FileName')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PatientDocuments_FileName] ON [dbo].[PatientDocuments]
        ([FileName] ASC)
        WHERE ([IsDeleted] = 0)
END
GO

-- DocumentTypes indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DocumentTypes_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DocumentTypes_IsActive] ON [dbo].[DocumentTypes]
        ([IsActive] ASC, [TypeName] ASC)
END
GO

-- =========================================
-- Insert Default Document Types
-- =========================================

-- Medical Documents
IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Prescription')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Prescription',
        'نسخه‌های پزشکی و دارویی',
        '.pdf,.jpg,.jpeg,.png,.doc,.docx',
        5,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Lab Results')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Lab Results',
        'نتایج آزمایشگاهی',
        '.pdf,.jpg,.jpeg,.png,.doc,.docx,.xls,.xlsx',
        10,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'X-Ray')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'X-Ray',
        'تصاویر رادیولوژی و اشعه ایکس',
        '.jpg,.jpeg,.png,.dcm,.pdf',
        20,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'MRI')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'MRI',
        'تصاویر ام‌آر‌آی',
        '.jpg,.jpeg,.png,.dcm,.pdf',
        50,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'CT Scan')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'CT Scan',
        'تصاویر سی‌تی اسکن',
        '.jpg,.jpeg,.png,.dcm,.pdf',
        50,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Ultrasound')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Ultrasound',
        'تصاویر سونوگرافی',
        '.jpg,.jpeg,.png,.avi,.mp4,.pdf',
        100,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Medical Report')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Medical Report',
        'گزارش‌های پزشکی',
        '.pdf,.doc,.docx,.rtf',
        10,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Discharge Summary')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Discharge Summary',
        'خلاصه ترخیص از بیمارستان',
        '.pdf,.doc,.docx',
        5,
        1
    )
END
GO

-- Administrative Documents
IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Insurance Documents')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Insurance Documents',
        'اسناد بیمه‌ای',
        '.pdf,.jpg,.jpeg,.png,.doc,.docx',
        10,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'ID Documents')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'ID Documents',
        'اسناد شناسایی',
        '.pdf,.jpg,.jpeg,.png',
        5,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Consent Forms')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Consent Forms',
        'فرم‌های رضایت‌نامه',
        '.pdf,.doc,.docx',
        5,
        1
    )
END
GO

IF NOT EXISTS (SELECT * FROM [dbo].[DocumentTypes] WHERE [TypeName] = 'Other')
BEGIN
    INSERT INTO [dbo].[DocumentTypes] ([TypeName], [Description], [AllowedExtensions], [MaxFileSizeMB], [IsActive])
    VALUES (
        'Other',
        'سایر اسناد پزشکی',
        '.pdf,.jpg,.jpeg,.png,.doc,.docx,.xls,.xlsx,.txt',
        10,
        1
    )
END
GO

PRINT 'Patient document management database changes completed successfully!'
GO
