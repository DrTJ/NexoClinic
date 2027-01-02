-- =============================================
-- Script: 19_ServicePrices_Database_Changes.sql
-- Adds special service prices per clinic and per patient.
-- Run this before deploying the version of the app that needs it.
-- =============================================
SET NOCOUNT ON;

IF OBJECT_ID('dbo.ServicePrices', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ServicePrices](
        [ServicePriceId] [int] IDENTITY(1,1) NOT NULL,
        [ServiceId] [bigint] NOT NULL,
        [ClinicId] [int] NULL,
        [PatientId] [bigint] NULL,
        [Price] [decimal](18, 2) NOT NULL,
        [IsActive] [bit] NOT NULL,
        [CreatedAt] [datetime2] NOT NULL,
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime2] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_ServicePrices] PRIMARY KEY CLUSTERED ([ServicePriceId] ASC),
        CONSTRAINT [FK_ServicePrices_Services] FOREIGN KEY ([ServiceId]) REFERENCES [dbo].[Services]([ServiceId]),
        CONSTRAINT [FK_ServicePrices_Clinics] FOREIGN KEY ([ClinicId]) REFERENCES [dbo].[Clinics]([ClinicId]),
        CONSTRAINT [FK_ServicePrices_Patients] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([PatientId]),
        CONSTRAINT [CK_ServicePrices_Price] CHECK ([Price] >= 0),
        CONSTRAINT [CK_ServicePrices_Target] CHECK ([ClinicId] IS NOT NULL OR [PatientId] IS NOT NULL)
    );

    -- One price for each combination. SQL Server counts two empty values as equal here.
    CREATE UNIQUE INDEX [UQ_ServicePrices_Target] ON [dbo].[ServicePrices]([ServiceId], [ClinicId], [PatientId]);
    CREATE INDEX [IX_ServicePrices_PatientId] ON [dbo].[ServicePrices]([PatientId]);
END
GO
