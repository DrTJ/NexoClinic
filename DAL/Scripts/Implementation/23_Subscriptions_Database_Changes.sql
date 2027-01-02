-- =============================================
-- Script: 23_Subscriptions_Database_Changes.sql
-- Adds the plans and the subscription of each clinic. A clinic without a running subscription is blocked, so every
-- clinic that exists now gets one without an end. The super admin can end it on the website.
-- Make a backup first, and run this before deploying the version of the app that needs it. It runs once.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID('dbo.Plans', 'U') IS NULL
BEGIN
BEGIN TRANSACTION;

ALTER TABLE dbo.Clinics ADD Phone nvarchar(20) NULL;

CREATE TABLE dbo.Plans (
    PlanId int NOT NULL IDENTITY,
    Name nvarchar(100) NOT NULL,
    Description nvarchar(500) NULL,
    Price decimal(18,2) NOT NULL,
    Days int NOT NULL,
    MaxServices int NULL,
    StorageMb int NULL,
    IsActive bit NOT NULL,
    SortOrder int NOT NULL,
    CreatedAt datetime2 NOT NULL,
    UpdatedAt datetime2 NULL,
    CONSTRAINT PK_Plans PRIMARY KEY (PlanId)
);

CREATE TABLE dbo.SchemaVersions (
    Version int NOT NULL,
    AppliedAt datetime2 NOT NULL,
    CONSTRAINT PK_SchemaVersions PRIMARY KEY (Version)
);

CREATE TABLE dbo.ClinicSubscriptions (
    ClinicSubscriptionId int NOT NULL IDENTITY,
    ClinicId int NOT NULL,
    PlanId int NULL,
    PlanName nvarchar(100) NOT NULL,
    Price decimal(18,2) NOT NULL,
    Days int NOT NULL,
    MaxServices int NULL,
    StorageMb int NULL,
    Kind int NOT NULL,
    Status int NOT NULL,
    StartsAt datetime2 NULL,
    EndsAt datetime2 NULL,
    OnlinePaymentId bigint NULL,
    Note nvarchar(500) NULL,
    CreatedAt datetime2 NOT NULL,
    CreatedBy int NOT NULL,
    DecidedBy int NULL,
    CONSTRAINT PK_ClinicSubscriptions PRIMARY KEY (ClinicSubscriptionId),
    CONSTRAINT FK_ClinicSubscriptions_Clinics_ClinicId FOREIGN KEY (ClinicId) REFERENCES dbo.Clinics (ClinicId) ON DELETE NO ACTION,
    CONSTRAINT FK_ClinicSubscriptions_OnlinePayments_OnlinePaymentId FOREIGN KEY (OnlinePaymentId) REFERENCES dbo.OnlinePayments (OnlinePaymentId) ON DELETE NO ACTION,
    CONSTRAINT FK_ClinicSubscriptions_Plans_PlanId FOREIGN KEY (PlanId) REFERENCES dbo.Plans (PlanId) ON DELETE NO ACTION
);

CREATE INDEX IX_ClinicSubscriptions_Clinic ON dbo.ClinicSubscriptions (ClinicId, Status, EndsAt);

CREATE INDEX IX_ClinicSubscriptions_OnlinePaymentId ON dbo.ClinicSubscriptions (OnlinePaymentId);

CREATE INDEX IX_ClinicSubscriptions_PlanId ON dbo.ClinicSubscriptions (PlanId);

-- Examples. The super admin changes or deletes them on the website.
INSERT INTO dbo.Plans (Name, Description, Price, Days, MaxServices, StorageMb, IsActive, SortOrder, CreatedAt) VALUES
    (N'کوچک (نمونه)', N'برای یک درمانگر', 500000, 30, 5, 1024, 1, 1, SYSUTCDATETIME()),
    (N'متوسط (نمونه)', N'برای یک کلینیک با چند خدمت', 1200000, 30, 20, 10240, 1, 2, SYSUTCDATETIME()),
    (N'بزرگ (نمونه)', N'برای کلینیک‌های بزرگ و تصویربرداری', 2500000, 30, NULL, 51200, 1, 3, SYSUTCDATETIME());

INSERT INTO dbo.ClinicSubscriptions (ClinicId, PlanName, Price, Days, Kind, Status, StartsAt, EndsAt, CreatedAt, CreatedBy)
SELECT ClinicId, N'از قبل فعال', 0, 0, 2, 2, SYSUTCDATETIME(), '2199-01-01', SYSUTCDATETIME(), 0 FROM dbo.Clinics;

COMMIT TRANSACTION;
END;
GO
