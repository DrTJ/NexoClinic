-- =============================================
-- Script: 22_Gateways_Database_Changes.sql
-- Adds the payment and SMS gateways that the super admin sets, and online payments.
-- Both features are off until the super admin turns them on.
-- Run this before deploying the version of the app that needs it.
-- =============================================
SET NOCOUNT ON;

IF OBJECT_ID('dbo.GatewaySettings', 'U') IS NULL
    CREATE TABLE dbo.GatewaySettings(
        GatewaySettingId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GatewaySettings PRIMARY KEY,
        Kind int NOT NULL,
        Provider nvarchar(30) NOT NULL,
        Secret nvarchar(max) NOT NULL,
        Sender nvarchar(30) NULL,
        TestMode bit NOT NULL,
        IsActive bit NOT NULL,
        UpdatedAt datetime2 NOT NULL,
        UpdatedBy int NOT NULL,
        CONSTRAINT UQ_GatewaySettings_Provider UNIQUE (Kind, Provider)
    );

IF OBJECT_ID('dbo.PlatformSettings', 'U') IS NULL
    CREATE TABLE dbo.PlatformSettings(
        Name nvarchar(50) NOT NULL CONSTRAINT PK_PlatformSettings PRIMARY KEY,
        Value nvarchar(2000) NOT NULL
    );

IF OBJECT_ID('dbo.OnlinePayments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OnlinePayments(
        OnlinePaymentId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_OnlinePayments PRIMARY KEY,
        Description nvarchar(200) NOT NULL,
        Amount decimal(18, 2) NOT NULL CONSTRAINT CK_OnlinePayments_Amount CHECK (Amount > 0),
        Provider nvarchar(30) NOT NULL,
        TestMode bit NOT NULL,
        Reference nvarchar(100) NULL,
        Receipt nvarchar(100) NULL,
        Status int NOT NULL,
        Error nvarchar(300) NULL,
        CreatedAt datetime2 NOT NULL,
        CreatedBy int NOT NULL,
        PaidAt datetime2 NULL
    );
    CREATE INDEX IX_OnlinePayments_Reference ON dbo.OnlinePayments(Provider, Reference);
END;
GO
