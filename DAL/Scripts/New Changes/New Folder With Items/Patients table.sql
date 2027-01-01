ALTER TABLE [dbo].[patients]
    ADD FatherName nvarchar(50) NULL,
        InsuranceNumber nvarchar(50) NULL,
        GenderId int NULL,
        FirstVisitDate DATETIME not NULL default(getdate()),
        PatientCode NVARCHAR(50) not null default(N''),
        NationalCode NVARCHAR(20) not null default(N'')
GO

/* DROP Commands for Employees and Positions tables */
-- Drop foreign keys that reference Employees table
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Employees')
    ALTER TABLE [dbo].[Visits] DROP CONSTRAINT FK_Visits_Employees;
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientVisitServices_Employees')
    ALTER TABLE [dbo].[PatientVisitServices] DROP CONSTRAINT FK_PatientVisitServices_Employees;
GO

-- Drop foreign key that references Positions table
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Employees_Positions')
    ALTER TABLE [dbo].[Employees] DROP CONSTRAINT FK_Employees_Positions;
GO

-- Drop Employees table
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Employees')
    DROP TABLE [dbo].[Employees];
GO

-- Drop Positions table
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Positions')
    DROP TABLE [dbo].[Positions];
GO
/* END DROP Commands */

/* Employees table */
CREATE TABLE [dbo].[Employees](
	[EmployeeId] [bigint] IDENTITY(1,1) NOT NULL,
	[ClinicId] [int] NOT NULL,
	[ClinicBranchId] [int] NOT NULL,
	[DepartmentId] [int] NULL,
	[FirstName] [nvarchar](50) NOT NULL,
	[LastName] [nvarchar](50) NOT NULL,
	[Email] [nvarchar](100) NOT NULL,
	[Phone] [nvarchar](20) NOT NULL,
	[MainPositionId] [int] NULL,
	[Specialization] [nvarchar](100) NOT NULL,
	[LicenseNumber] [nvarchar](50) NOT NULL,
	[Experience] [int] NOT NULL,
	[Education] [nvarchar](500) NOT NULL,
	[Availability] [nvarchar](max) NOT NULL,
	[ConsultationFee] [decimal](10, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[HireDate] [date] NULL,
	[Address] [nvarchar](200) NULL,
	[EmergencyContact] [nvarchar](100) NULL,
	[EmergencyPhone] [nvarchar](20) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK__Employees__3214EC075286EA9B] PRIMARY KEY CLUSTERED 
(
	[EmployeeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ__Employees__A9D105342432C5A1] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ__Employees__E8890166347398C8] UNIQUE NONCLUSTERED 
(
	[LicenseNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
CREATE NONCLUSTERED INDEX [IX_Employees_Email] ON [dbo].[Employees]
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
CREATE NONCLUSTERED INDEX [IX_Employees_IsActive] ON [dbo].[Employees]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
CREATE NONCLUSTERED INDEX [IX_Employees_LicenseNumber] ON [dbo].[Employees]
(
	[LicenseNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
CREATE NONCLUSTERED INDEX [IX_Employees_Specialization] ON [dbo].[Employees]
(
	[Specialization] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [DF__Employees__IsActiv__440B1D61]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [DF_Employees_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Employees] ADD  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [FK_Employees_Positions] FOREIGN KEY([MainPositionId])
REFERENCES [dbo].[Positions] ([PositionId])
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [FK_Employees_Positions]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Employees_ConsultationFee] CHECK  (([ConsultationFee]>(0)))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Employees_ConsultationFee]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Employees_Email] CHECK  (([Email] like '%@%.%'))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Employees_Email]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Employees_Experience] CHECK  (([Experience]>=(0) AND [Experience]<=(50)))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Employees_Experience]
GO
/* Employees table END */

/* Positions table */
CREATE TABLE [dbo].[Positions](
	[PositionId] [int] NOT NULL,
	[ClinicId] [int] NOT NULL,
	[PositionTitle] [nvarchar](50) NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_Positions] PRIMARY KEY CLUSTERED 
(
	[PositionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Positions] ADD  CONSTRAINT [DF_Positions_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Positions]  WITH CHECK ADD  CONSTRAINT [FK_Positions_Clinics] FOREIGN KEY([ClinicId])
REFERENCES [dbo].[Clinics] ([ClinicId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Positions] CHECK CONSTRAINT [FK_Positions_Clinics]
GO

/* Positions table END */


/* Gender table */
CREATE TABLE [dbo].[Genders]
(
    [GenderId] INT NOT NULL PRIMARY KEY, -- Primary Key column
    [GenderName] NVARCHAR(50) NOT NULL,
);
GO

-- Add foreign key relationship between Patients and Genders
ALTER TABLE [dbo].[Patients]
    ADD CONSTRAINT FK_Patients_Genders
    FOREIGN KEY ([GenderId]) REFERENCES [dbo].[Genders]([GenderId]);
GO

/** Visits table */
CREATE TABLE [dbo].[Visits]
(
    [VisitId] INT NOT NULL PRIMARY KEY, -- Primary Key column
    [PatientId] int NOT NULL,
    [MainPractitionerId] int not null,
    [VisitDateTime] datetime NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL default(N''),
    [PrescriptionCode] NVARCHAR(20) NULL,
    [PrescriptionDetails] NVARCHAR(MAX) NOT NULL default(N''),
    [AdditionalNotes] NVARCHAR(MAX) NOT NULL default(N''),
    [ServicesReceivedSummary] NVARCHAR(MAX) NOT NULL default(N''),
);
GO

-- Add foreign key relationship between Visits and Patients
ALTER TABLE [dbo].[Visits]
    ADD CONSTRAINT FK_Visits_Patients
    FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([PatientId]);
GO

-- Add foreign key relationship between Visits and Employees (MainPractitionerId references Employees.EmployeeId)
ALTER TABLE [dbo].[Visits]
    ADD CONSTRAINT FK_Visits_Employees
    FOREIGN KEY ([MainPractitionerId]) REFERENCES [dbo].[Employees]([EmployeeId]);
GO

CREATE TABLE [dbo].[PatientVisitServices]
(
    [VisitId] INT NOT NULL PRIMARY KEY, -- Primary Key column
    [ServiceId] int NOT NULL,
    -- [PatientId] int NOT NULL,
    [EmployeeId] int not null,
    [Description] NVARCHAR(MAX) NOT NULL default(N''),
);
GO

-- Add foreign key relationship between PatientVisitServices and Visits
ALTER TABLE [dbo].[PatientVisitServices]
    ADD CONSTRAINT FK_PatientVisitServices_Visits
    FOREIGN KEY ([VisitId]) REFERENCES [dbo].[Visits]([VisitId]);
GO

-- Add foreign key relationship between PatientVisitServices and Employees
ALTER TABLE [dbo].[PatientVisitServices]
    ADD CONSTRAINT FK_PatientVisitServices_Employees
    FOREIGN KEY ([EmployeeId]) REFERENCES [dbo].[Employees]([EmployeeId]);
GO

/* Insurances table */
CREATE TABLE [dbo].[Insurances](
	[InsuranceId] [int] IDENTITY(1,1) NOT NULL,
	[InsuranceName] [nvarchar](200) NOT NULL,
	[InsuranceCode] [nvarchar](50) NULL,
	[ContactPhone] [nvarchar](20) NULL,
	[ContactEmail] [nvarchar](100) NULL,
	[Address] [nvarchar](500) NULL,
	[Website] [nvarchar](200) NULL,
	[IsActive] [bit] NOT NULL,
	[Notes] [nvarchar](max) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK_Insurances] PRIMARY KEY CLUSTERED 
(
	[InsuranceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

ALTER TABLE [dbo].[Insurances] ADD CONSTRAINT [DF_Insurances_IsActive] DEFAULT ((1)) FOR [IsActive]
GO

ALTER TABLE [dbo].[Insurances] ADD CONSTRAINT [DF_Insurances_CreatedAt] DEFAULT (getutcdate()) FOR [CreatedAt]
GO

ALTER TABLE [dbo].[Insurances] ADD CONSTRAINT [DF_Insurances_IsDeleted] DEFAULT ((0)) FOR [IsDeleted]
GO

CREATE NONCLUSTERED INDEX [IX_Insurances_IsActive] ON [dbo].[Insurances]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/* Insurances table END */

/* Complementary Insurances table */
CREATE TABLE [dbo].[ComplementaryInsurances](
	[ComplementaryInsuranceId] [int] IDENTITY(1,1) NOT NULL,
	[InsuranceName] [nvarchar](200) NOT NULL,
	[InsuranceCode] [nvarchar](50) NULL,
	[ContactPhone] [nvarchar](20) NULL,
	[ContactEmail] [nvarchar](100) NULL,
	[Address] [nvarchar](500) NULL,
	[Website] [nvarchar](200) NULL,
	[IsActive] [bit] NOT NULL,
	[Notes] [nvarchar](max) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK_ComplementaryInsurances] PRIMARY KEY CLUSTERED 
(
	[ComplementaryInsuranceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

ALTER TABLE [dbo].[ComplementaryInsurances] ADD CONSTRAINT [DF_ComplementaryInsurances_IsActive] DEFAULT ((1)) FOR [IsActive]
GO

ALTER TABLE [dbo].[ComplementaryInsurances] ADD CONSTRAINT [DF_ComplementaryInsurances_CreatedAt] DEFAULT (getutcdate()) FOR [CreatedAt]
GO

ALTER TABLE [dbo].[ComplementaryInsurances] ADD CONSTRAINT [DF_ComplementaryInsurances_IsDeleted] DEFAULT ((0)) FOR [IsDeleted]
GO

CREATE NONCLUSTERED INDEX [IX_ComplementaryInsurances_IsActive] ON [dbo].[ComplementaryInsurances]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/* Complementary Insurances table END */

/* Update Patients table to add Insurance fields */
ALTER TABLE [dbo].[Patients]
    ADD [InsuranceId] INT NULL,
        [ComplementaryInsuranceId] INT NULL;
GO

-- Add foreign key relationship between Patients and Insurances
ALTER TABLE [dbo].[Patients]
    ADD CONSTRAINT FK_Patients_Insurances
    FOREIGN KEY ([InsuranceId]) REFERENCES [dbo].[Insurances]([InsuranceId]);
GO

-- Add foreign key relationship between Patients and ComplementaryInsurances
ALTER TABLE [dbo].[Patients]
    ADD CONSTRAINT FK_Patients_ComplementaryInsurances
    FOREIGN KEY ([ComplementaryInsuranceId]) REFERENCES [dbo].[ComplementaryInsurances]([ComplementaryInsuranceId]);
GO
/* Update Patients table END */

