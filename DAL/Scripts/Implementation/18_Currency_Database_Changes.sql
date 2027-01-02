-- =============================================
-- Script: 18_Currency_Database_Changes.sql
-- Adds the currency history used by the super admin currency page.
-- Existing amounts are not changed: they are read as Toman.
-- Run this before deploying the version of the app that needs it.
-- =============================================
SET NOCOUNT ON;

IF OBJECT_ID('dbo.Currencies', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Currencies](
        [CurrencyId] [int] IDENTITY(1,1) NOT NULL,
        [Title] [nvarchar](50) NOT NULL,
        [ValueInToman] [decimal](28, 10) NOT NULL,
        [DecimalPlaces] [int] NOT NULL,
        [StartsAt] [datetime2] NOT NULL,
        [CreatedAt] [datetime2] NOT NULL,
        [CreatedBy] [bigint] NOT NULL,
        CONSTRAINT [PK_Currencies] PRIMARY KEY CLUSTERED ([CurrencyId] ASC),
        CONSTRAINT [CK_Currencies_ValueInToman] CHECK ([ValueInToman] > 0),
        CONSTRAINT [UQ_Currencies_StartsAt] UNIQUE ([StartsAt])
    );

    INSERT INTO [dbo].[Currencies] ([Title], [ValueInToman], [DecimalPlaces], [StartsAt], [CreatedAt], [CreatedBy])
    VALUES (N'تومان', 1, 0, '2000-01-01', SYSUTCDATETIME(), 0);
END
GO

-- The page is only open to the SuperAdmin role. Create the role if it does not exist.
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = 'SUPERADMIN')
    INSERT INTO [dbo].[AspNetRoles] ([Name], [NormalizedName], [ConcurrencyStamp])
    VALUES ('SuperAdmin', 'SUPERADMIN', CONVERT(nvarchar(36), NEWID()));
GO

-- To make someone the super admin, set their email and run this once:
-- INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
-- SELECT u.[Id], r.[Id] FROM [dbo].[AspNetUsers] u CROSS JOIN [dbo].[AspNetRoles] r
-- WHERE u.[NormalizedEmail] = UPPER('someone@example.com') AND r.[NormalizedName] = 'SUPERADMIN';
