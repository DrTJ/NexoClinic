IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Services]') AND type in (N'U'))
ALTER TABLE [dbo].[Services] DROP CONSTRAINT IF EXISTS [CK_Services_Price]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Services]') AND type in (N'U'))
ALTER TABLE [dbo].[Services] DROP CONSTRAINT IF EXISTS [CK_Services_Duration]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [CK_RecurringAvailability_TimeRange]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [CK_RecurringAvailability_DayOfWeek]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [CK_RecurringAvailability_Capacity]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [CK_Patients_Email]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [CK_Patients_DateOfBirth]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Employees_Experience]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Employees_Email]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Employees_ConsultationFee]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Doctors_Experience]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Doctors_Email]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [CK_Doctors_ConsultationFee]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [FK_Visits_Patients]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [FK_Visits_Employees]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Services]') AND type in (N'U'))
ALTER TABLE [dbo].[Services] DROP CONSTRAINT IF EXISTS [FK_Services_Departments]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SalaryPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[SalaryPayments] DROP CONSTRAINT IF EXISTS [FK_SalaryPayments_Employees]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SalaryPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[SalaryPayments] DROP CONSTRAINT IF EXISTS [FK_SalaryPayments_Clinics]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SalaryPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[SalaryPayments] DROP CONSTRAINT IF EXISTS [FK_SalaryPayments_BankAccounts]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RoomServices]') AND type in (N'U'))
ALTER TABLE [dbo].[RoomServices] DROP CONSTRAINT IF EXISTS [FK_RoomServices_Services]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RoomServices]') AND type in (N'U'))
ALTER TABLE [dbo].[RoomServices] DROP CONSTRAINT IF EXISTS [FK_RoomServices_Rooms]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND type in (N'U'))
ALTER TABLE [dbo].[Rooms] DROP CONSTRAINT IF EXISTS [FK_Rooms_RoomTypes]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND type in (N'U'))
ALTER TABLE [dbo].[Rooms] DROP CONSTRAINT IF EXISTS [FK_Rooms_Departments]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [FK_RecurringAvailability_Services]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [FK_RecurringAvailability_Employees]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Positions]') AND type in (N'U'))
ALTER TABLE [dbo].[Positions] DROP CONSTRAINT IF EXISTS [FK_Positions_Clinics]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientVisitServices]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientVisitServices] DROP CONSTRAINT IF EXISTS [FK_PatientVisitServices_Visits1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientVisitServices]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientVisitServices] DROP CONSTRAINT IF EXISTS [FK_PatientVisitServices_Services]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientVisitServices]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientVisitServices] DROP CONSTRAINT IF EXISTS [FK_PatientVisitServices_Employees]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [FK_Patients_States]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [FK_Patients_Insurances]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [FK_Patients_Genders]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [FK_Patients_ComplementaryInsurances]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [FK_Patients_Cities]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientDocuments]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientDocuments] DROP CONSTRAINT IF EXISTS [FK_PatientDocuments_Patients]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeePositions]') AND type in (N'U'))
ALTER TABLE [dbo].[EmployeePositions] DROP CONSTRAINT IF EXISTS [FK_EmployeePositions_Employees]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Departments]') AND type in (N'U'))
ALTER TABLE [dbo].[Departments] DROP CONSTRAINT IF EXISTS [FK_Departments_ClinicBranches]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ClinicBranches]') AND type in (N'U'))
ALTER TABLE [dbo].[ClinicBranches] DROP CONSTRAINT IF EXISTS [FK_ClinicBranches_Clinics]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Cities]') AND type in (N'U'))
ALTER TABLE [dbo].[Cities] DROP CONSTRAINT IF EXISTS [FK_Cities_States]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Bills]') AND type in (N'U'))
ALTER TABLE [dbo].[Bills] DROP CONSTRAINT IF EXISTS [FK_Bills_Services]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Bills]') AND type in (N'U'))
ALTER TABLE [dbo].[Bills] DROP CONSTRAINT IF EXISTS [FK_Bills_Patients]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BillPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[BillPayments] DROP CONSTRAINT IF EXISTS [FK_BillPayments_Bills]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BillPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[BillPayments] DROP CONSTRAINT IF EXISTS [FK_BillPayments_BankAccounts]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUserTokens]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetUserTokens] DROP CONSTRAINT IF EXISTS [FK_AspNetUserTokens_AspNetUsers_UserId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUserRoles]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetUserRoles] DROP CONSTRAINT IF EXISTS [FK_AspNetUserRoles_AspNetUsers_UserId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUserRoles]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetUserRoles] DROP CONSTRAINT IF EXISTS [FK_AspNetUserRoles_AspNetRoles_RoleId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUserLogins]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetUserLogins] DROP CONSTRAINT IF EXISTS [FK_AspNetUserLogins_AspNetUsers_UserId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUserClaims]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetUserClaims] DROP CONSTRAINT IF EXISTS [FK_AspNetUserClaims_AspNetUsers_UserId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AspNetRoleClaims]') AND type in (N'U'))
ALTER TABLE [dbo].[AspNetRoleClaims] DROP CONSTRAINT IF EXISTS [FK_AspNetRoleClaims_AspNetRoles_RoleId]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [FK_ScheduledAppointments_Services]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [FK_ScheduledAppointments_Patients]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [FK_ScheduledAppointments_AppointmentStatus]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [DF__Visits__Services__6F1576F7]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [DF__Visits__Addition__6E2152BE]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [DF__Visits__Prescrip__6D2D2E85]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Visits]') AND type in (N'U'))
ALTER TABLE [dbo].[Visits] DROP CONSTRAINT IF EXISTS [DF__Visits__Descript__6C390A4C]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[States]') AND type in (N'U'))
ALTER TABLE [dbo].[States] DROP CONSTRAINT IF EXISTS [DF__States__CreatedA__6B44E613]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Services]') AND type in (N'U'))
ALTER TABLE [dbo].[Services] DROP CONSTRAINT IF EXISTS [DF_Services_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Services]') AND type in (N'U'))
ALTER TABLE [dbo].[Services] DROP CONSTRAINT IF EXISTS [DF__Services__IsActi__3C69FB99]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SalaryPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[SalaryPayments] DROP CONSTRAINT IF EXISTS [DF_SalaryPayments_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SalaryPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[SalaryPayments] DROP CONSTRAINT IF EXISTS [DF_SalaryPayments_CreatedAt1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND type in (N'U'))
ALTER TABLE [dbo].[Rooms] DROP CONSTRAINT IF EXISTS [DF_Rooms_Address]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [DF__Recurring__Creat__19CACAD2]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringAvailability]') AND type in (N'U'))
ALTER TABLE [dbo].[RecurringAvailability] DROP CONSTRAINT IF EXISTS [DF__Recurring__IsAct__18D6A699]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Positions]') AND type in (N'U'))
ALTER TABLE [dbo].[Positions] DROP CONSTRAINT IF EXISTS [DF_Positions_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientVisitServices]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientVisitServices] DROP CONSTRAINT IF EXISTS [DF__PatientVi__Descr__658C0CBD]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [DF__Patients__IsDele__61BB7BD9]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [DF_Patients_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [DF__Patients__FirstV__62AFA012]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [DF__Patients__Nation__6497E884]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [DF__Patients__Patien__63A3C44B]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientDocuments]') AND type in (N'U'))
ALTER TABLE [dbo].[PatientDocuments] DROP CONSTRAINT IF EXISTS [DF_PatientDocuments_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Insurances]') AND type in (N'U'))
ALTER TABLE [dbo].[Insurances] DROP CONSTRAINT IF EXISTS [DF_Insurances_IsDeleted]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Insurances]') AND type in (N'U'))
ALTER TABLE [dbo].[Insurances] DROP CONSTRAINT IF EXISTS [DF_Insurances_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Insurances]') AND type in (N'U'))
ALTER TABLE [dbo].[Insurances] DROP CONSTRAINT IF EXISTS [DF_Insurances_IsActive]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [DF__Employees__IsDel__5C02A283]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [DF_Employees_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [DF__Doctors__IsActiv__440B1D61]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeePositions]') AND type in (N'U'))
ALTER TABLE [dbo].[EmployeePositions] DROP CONSTRAINT IF EXISTS [DF_EmployeePositions_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Departments]') AND type in (N'U'))
ALTER TABLE [dbo].[Departments] DROP CONSTRAINT IF EXISTS [DF_Departments_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ComplementaryInsurances]') AND type in (N'U'))
ALTER TABLE [dbo].[ComplementaryInsurances] DROP CONSTRAINT IF EXISTS [DF_ComplementaryInsurances_IsDeleted]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ComplementaryInsurances]') AND type in (N'U'))
ALTER TABLE [dbo].[ComplementaryInsurances] DROP CONSTRAINT IF EXISTS [DF_ComplementaryInsurances_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ComplementaryInsurances]') AND type in (N'U'))
ALTER TABLE [dbo].[ComplementaryInsurances] DROP CONSTRAINT IF EXISTS [DF_ComplementaryInsurances_IsActive]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Clinics]') AND type in (N'U'))
ALTER TABLE [dbo].[Clinics] DROP CONSTRAINT IF EXISTS [DF__Clinics__IsDelet__546180BB]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Clinics]') AND type in (N'U'))
ALTER TABLE [dbo].[Clinics] DROP CONSTRAINT IF EXISTS [DF_Clinics_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ClinicBranches]') AND type in (N'U'))
ALTER TABLE [dbo].[ClinicBranches] DROP CONSTRAINT IF EXISTS [DF__ClinicBra__IsDel__52793849]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ClinicBranches]') AND type in (N'U'))
ALTER TABLE [dbo].[ClinicBranches] DROP CONSTRAINT IF EXISTS [DF_ClinicBranches_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Cities]') AND type in (N'U'))
ALTER TABLE [dbo].[Cities] DROP CONSTRAINT IF EXISTS [DF__Cities__CreatedA__5090EFD7]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Bills]') AND type in (N'U'))
ALTER TABLE [dbo].[Bills] DROP CONSTRAINT IF EXISTS [DF_Bills_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BillPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[BillPayments] DROP CONSTRAINT IF EXISTS [DF_BillPayments_CreatedAt_1]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BillPayments]') AND type in (N'U'))
ALTER TABLE [dbo].[BillPayments] DROP CONSTRAINT IF EXISTS [DF_BillPayments_PaidAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BankAccounts]') AND type in (N'U'))
ALTER TABLE [dbo].[BankAccounts] DROP CONSTRAINT IF EXISTS [DF_BankAccounts_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [DF_ScheduledAppointments_CreatedAt]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [DF_ScheduledAppointments_ReminderSent]
GO
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Appointments]') AND type in (N'U'))
ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT IF EXISTS [DF_ScheduledAppointments_AppointmentStatusId]
GO
/****** Object:  Index [IX_States_StateName]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_States_StateName] ON [dbo].[States]
GO
/****** Object:  Index [IX_Services_Name]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Services_Name] ON [dbo].[Services]
GO
/****** Object:  Index [IX_Services_IsActive]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Services_IsActive] ON [dbo].[Services]
GO
/****** Object:  Index [IX_Services_Category]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Services_Category] ON [dbo].[Services]
GO
/****** Object:  Index [IX_RecurringAvailability_Service_Day]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_RecurringAvailability_Service_Day] ON [dbo].[RecurringAvailability]
GO
/****** Object:  Index [IX_Patients_StateId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Patients_StateId] ON [dbo].[Patients]
GO
/****** Object:  Index [IX_Patients_LastName]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Patients_LastName] ON [dbo].[Patients]
GO
/****** Object:  Index [IX_Patients_Email]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Patients_Email] ON [dbo].[Patients]
GO
/****** Object:  Index [IX_Patients_CityId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Patients_CityId] ON [dbo].[Patients]
GO
/****** Object:  Index [UQ__Patients__A9D1053495521970]    Script Date: Oct 26, 2025 9:43:16 PM ******/
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Patients]') AND type in (N'U'))
ALTER TABLE [dbo].[Patients] DROP CONSTRAINT IF EXISTS [UQ__Patients__A9D1053495521970]
GO
/****** Object:  Index [IX_Insurances_IsActive]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Insurances_IsActive] ON [dbo].[Insurances]
GO
/****** Object:  Index [IX_Employees_Specialization]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Employees_Specialization] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Employees_LicenseNumber]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Employees_LicenseNumber] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Employees_IsActive]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Employees_IsActive] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Employees_Email]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Employees_Email] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Doctors_Specialization]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Doctors_Specialization] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Doctors_LicenseNumber]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Doctors_LicenseNumber] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Doctors_IsActive]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Doctors_IsActive] ON [dbo].[Employees]
GO
/****** Object:  Index [IX_Doctors_Email]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Doctors_Email] ON [dbo].[Employees]
GO
/****** Object:  Index [UQ__Doctors__E8890166347398C8]    Script Date: Oct 26, 2025 9:43:16 PM ******/
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [UQ__Doctors__E8890166347398C8]
GO
/****** Object:  Index [UQ__Doctors__A9D105342432C5A1]    Script Date: Oct 26, 2025 9:43:16 PM ******/
IF  EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Employees]') AND type in (N'U'))
ALTER TABLE [dbo].[Employees] DROP CONSTRAINT IF EXISTS [UQ__Doctors__A9D105342432C5A1]
GO
/****** Object:  Index [IX_ComplementaryInsurances_IsActive]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_ComplementaryInsurances_IsActive] ON [dbo].[ComplementaryInsurances]
GO
/****** Object:  Index [IX_Cities_StateId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Cities_StateId] ON [dbo].[Cities]
GO
/****** Object:  Index [IX_Cities_CityName]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_Cities_CityName] ON [dbo].[Cities]
GO
/****** Object:  Index [UserNameIndex]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [UserNameIndex] ON [dbo].[AspNetUsers]
GO
/****** Object:  Index [EmailIndex]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [EmailIndex] ON [dbo].[AspNetUsers]
GO
/****** Object:  Index [IX_AspNetUserRoles_RoleId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles]
GO
/****** Object:  Index [IX_AspNetUserLogins_UserId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins]
GO
/****** Object:  Index [IX_AspNetUserClaims_UserId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims]
GO
/****** Object:  Index [RoleNameIndex]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [RoleNameIndex] ON [dbo].[AspNetRoles]
GO
/****** Object:  Index [IX_AspNetRoleClaims_RoleId]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP INDEX IF EXISTS [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims]
GO
/****** Object:  Table [dbo].[Visits]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Visits]
GO
/****** Object:  Table [dbo].[States]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[States]
GO
/****** Object:  Table [dbo].[Services]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Services]
GO
/****** Object:  Table [dbo].[SalaryPayments]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[SalaryPayments]
GO
/****** Object:  Table [dbo].[RoomTypes]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[RoomTypes]
GO
/****** Object:  Table [dbo].[RoomServices]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[RoomServices]
GO
/****** Object:  Table [dbo].[Rooms]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Rooms]
GO
/****** Object:  Table [dbo].[RecurringAvailability]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[RecurringAvailability]
GO
/****** Object:  Table [dbo].[Positions]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Positions]
GO
/****** Object:  Table [dbo].[PatientVisitServices]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[PatientVisitServices]
GO
/****** Object:  Table [dbo].[Patients]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Patients]
GO
/****** Object:  Table [dbo].[PatientDocuments]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[PatientDocuments]
GO
/****** Object:  Table [dbo].[Insurances]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Insurances]
GO
/****** Object:  Table [dbo].[Genders]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Genders]
GO
/****** Object:  Table [dbo].[Employees]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Employees]
GO
/****** Object:  Table [dbo].[EmployeePositions]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[EmployeePositions]
GO
/****** Object:  Table [dbo].[Departments]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Departments]
GO
/****** Object:  Table [dbo].[ComplementaryInsurances]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[ComplementaryInsurances]
GO
/****** Object:  Table [dbo].[CommonCancellationReasons]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[CommonCancellationReasons]
GO
/****** Object:  Table [dbo].[Clinics]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Clinics]
GO
/****** Object:  Table [dbo].[ClinicBranches]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[ClinicBranches]
GO
/****** Object:  Table [dbo].[Cities]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Cities]
GO
/****** Object:  Table [dbo].[Bills]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Bills]
GO
/****** Object:  Table [dbo].[BillPayments]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[BillPayments]
GO
/****** Object:  Table [dbo].[BankAccounts]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[BankAccounts]
GO
/****** Object:  Table [dbo].[AspNetUserTokens]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetUserTokens]
GO
/****** Object:  Table [dbo].[AspNetUsers]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetUsers]
GO
/****** Object:  Table [dbo].[AspNetUserRoles]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetUserRoles]
GO
/****** Object:  Table [dbo].[AspNetUserLogins]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetUserLogins]
GO
/****** Object:  Table [dbo].[AspNetUserClaims]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetUserClaims]
GO
/****** Object:  Table [dbo].[AspNetRoles]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetRoles]
GO
/****** Object:  Table [dbo].[AspNetRoleClaims]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AspNetRoleClaims]
GO
/****** Object:  Table [dbo].[AppointmentStatus]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[AppointmentStatus]
GO
/****** Object:  Table [dbo].[Appointments]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[Appointments]
GO
/****** Object:  Table [dbo].[__EFMigrationsHistory]    Script Date: Oct 26, 2025 9:43:16 PM ******/
DROP TABLE IF EXISTS [dbo].[__EFMigrationsHistory]
GO
/****** Object:  Table [dbo].[__EFMigrationsHistory]    Script Date: Oct 26, 2025 9:43:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
 CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED 
(
	[MigrationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Appointments]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Appointments](
	[AppointmentId] [bigint] IDENTITY(1,1) NOT NULL,
	[RoomId] [bigint] NOT NULL,
	[ServiceId] [bigint] NOT NULL,
	[PatientId] [bigint] NOT NULL,
	[EmployeeId] [bigint] NOT NULL,
	[StartTime] [datetime] NOT NULL,
	[EndTime] [datetime] NOT NULL,
	[CheckInTime] [datetime] NULL,
	[CheckOutTime] [datetime] NULL,
	[AppointmentStatusId] [int] NOT NULL,
	[ClinicalNotes] [nvarchar](max) NULL,
	[TreatmentNotes] [nvarchar](max) NULL,
	[PatientNotes] [nvarchar](500) NULL,
	[CancellationReason] [nvarchar](500) NULL,
	[ReminderSent] [bit] NOT NULL,
	[ReminderSentAt] [datetime] NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_ScheduledAppointments_1] PRIMARY KEY CLUSTERED 
(
	[AppointmentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AppointmentStatus]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AppointmentStatus](
	[AppointmentStatusId] [int] NOT NULL,
	[AppointmentStatusTitle] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_AppointmentStatus] PRIMARY KEY CLUSTERED 
(
	[AppointmentStatusId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetRoleClaims]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetRoleClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetRoles]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetRoles](
	[Id] [nvarchar](450) NOT NULL,
	[Name] [nvarchar](256) NULL,
	[NormalizedName] [nvarchar](256) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserClaims]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserLogins]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserLogins](
	[LoginProvider] [nvarchar](128) NOT NULL,
	[ProviderKey] [nvarchar](128) NOT NULL,
	[ProviderDisplayName] [nvarchar](max) NULL,
	[UserId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED 
(
	[LoginProvider] ASC,
	[ProviderKey] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserRoles]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserRoles](
	[UserId] [nvarchar](450) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUsers]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUsers](
	[Id] [nvarchar](450) NOT NULL,
	[UserName] [nvarchar](256) NULL,
	[NormalizedUserName] [nvarchar](256) NULL,
	[Email] [nvarchar](256) NULL,
	[NormalizedEmail] [nvarchar](256) NULL,
	[EmailConfirmed] [bit] NOT NULL,
	[PasswordHash] [nvarchar](max) NULL,
	[SecurityStamp] [nvarchar](max) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
	[PhoneNumber] [nvarchar](max) NULL,
	[PhoneNumberConfirmed] [bit] NOT NULL,
	[TwoFactorEnabled] [bit] NOT NULL,
	[LockoutEnd] [datetimeoffset](7) NULL,
	[LockoutEnabled] [bit] NOT NULL,
	[AccessFailedCount] [int] NOT NULL,
 CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserTokens]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserTokens](
	[UserId] [nvarchar](450) NOT NULL,
	[LoginProvider] [nvarchar](128) NOT NULL,
	[Name] [nvarchar](128) NOT NULL,
	[Value] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[LoginProvider] ASC,
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BankAccounts]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BankAccounts](
	[Id] [int] NOT NULL,
	[BankAccountTitle] [nvarchar](100) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[UpdatedAt] [datetime] NULL,
 CONSTRAINT [PK_BankAccounts] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BillPayments]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BillPayments](
	[BillId] [bigint] NOT NULL,
	[PaymentId] [int] NOT NULL,
	[TotalPaid] [money] NOT NULL,
	[PaidAt] [datetime2](7) NOT NULL,
	[BankAccountId] [int] NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_BillPayments] PRIMARY KEY CLUSTERED 
(
	[BillId] ASC,
	[PaymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Bills]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Bills](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[PatientId] [bigint] NOT NULL,
	[ServiceId] [bigint] NULL,
	[TotalCost] [nchar](10) NOT NULL,
	[Notes] [nvarchar](500) NOT NULL,
	[IsPaid] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_Bills] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Cities]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Cities](
	[CityId] [int] IDENTITY(1,1) NOT NULL,
	[CityName] [nvarchar](100) NOT NULL,
	[StateId] [int] NOT NULL,
	[PostalCode] [nvarchar](10) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_Cities] PRIMARY KEY CLUSTERED 
(
	[CityId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ClinicBranches]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ClinicBranches](
	[ClinicBranchId] [int] IDENTITY(1,1) NOT NULL,
	[ClinicId] [int] NOT NULL,
	[BranchTitle] [nvarchar](200) NOT NULL,
	[Address] [nvarchar](200) NULL,
	[Ciity] [nvarchar](50) NULL,
	[State] [nvarchar](50) NULL,
	[ZipCode] [nvarchar](10) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK_ClinicBranches] PRIMARY KEY CLUSTERED 
(
	[ClinicBranchId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Clinics]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Clinics](
	[ClinicId] [int] IDENTITY(1,1) NOT NULL,
	[ClinicTitle] [nvarchar](200) NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK_Clinics] PRIMARY KEY CLUSTERED 
(
	[ClinicId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CommonCancellationReasons]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CommonCancellationReasons](
	[CommonCancellationReasonId] [int] IDENTITY(1,1) NOT NULL,
	[CancellationReasonTitle] [nvarchar](200) NOT NULL,
 CONSTRAINT [PK_CommonCancellationReasons] PRIMARY KEY CLUSTERED 
(
	[CommonCancellationReasonId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ComplementaryInsurances]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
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
/****** Object:  Table [dbo].[Departments]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Departments](
	[DepartmentId] [bigint] NOT NULL,
	[ClinicBranchId] [int] NOT NULL,
	[DepartmentTitle] [nvarchar](50) NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_Departments] PRIMARY KEY CLUSTERED 
(
	[DepartmentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[EmployeePositions]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[EmployeePositions](
	[EmployeeId] [bigint] NOT NULL,
	[PositionId] [int] NOT NULL,
	[StartDate] [datetime2](7) NOT NULL,
	[EndDate] [datetime2](7) NULL,
	[Notes] [nvarchar](500) NOT NULL,
	[Salary] [money] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_EmployeePositions] PRIMARY KEY CLUSTERED 
(
	[EmployeeId] ASC,
	[PositionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Employees]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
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
 CONSTRAINT [PK__Doctors__3214EC075286EA9B] PRIMARY KEY CLUSTERED 
(
	[EmployeeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Genders]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Genders](
	[GenderId] [int] NOT NULL,
	[GenderName] [nvarchar](50) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[GenderId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Insurances]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Insurances](
	[InsuranceId] [bigint] IDENTITY(1,1) NOT NULL,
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
/****** Object:  Table [dbo].[PatientDocuments]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PatientDocuments](
	[PatientId] [bigint] NOT NULL,
	[DocumentId] [bigint] NOT NULL,
	[Title] [nvarchar](100) NULL,
	[DocumentFilePath] [nvarchar](500) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_PatientDocuments] PRIMARY KEY CLUSTERED 
(
	[PatientId] ASC,
	[DocumentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Patients]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Patients](
	[PatientId] [bigint] IDENTITY(1,1) NOT NULL,
	[PatientCode] [nvarchar](50) NOT NULL,
	[FirstName] [nvarchar](50) NOT NULL,
	[LastName] [nvarchar](50) NOT NULL,
	[NationalCode] [nvarchar](20) NOT NULL,
	[Email] [nvarchar](100) NOT NULL,
	[Phone] [nvarchar](20) NOT NULL,
	[DateOfBirth] [date] NOT NULL,
	[DateOfBirthShamsi] [nvarchar](10) NOT NULL,
	[Address] [nvarchar](250) NULL,
	[Address2] [nvarchar](250) NULL,
	[CityId] [int] NULL,
	[StateId] [int] NULL,
	[PostalCode] [nvarchar](15) NULL,
	[Notes] [nvarchar](500) NOT NULL,
	[MedicalHistory] [nvarchar](500) NULL,
	[EmergencyContact] [nvarchar](100) NOT NULL,
	[EmergencyPhone] [nvarchar](20) NOT NULL,
	[FatherName] [nvarchar](50) NULL,
	[InsuranceNumber] [nvarchar](50) NULL,
	[GenderId] [int] NULL,
	[FirstVisitDate] [datetime] NOT NULL,
	[InsuranceId] [bigint] NULL,
	[ComplementaryInsuranceId] [int] NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [bigint] NULL,
 CONSTRAINT [PK__Patients__3214EC07E130203A] PRIMARY KEY CLUSTERED 
(
	[PatientId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PatientVisitServices]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PatientVisitServices](
	[VisitId] [bigint] NOT NULL,
	[ServiceId] [bigint] NOT NULL,
	[EmployeeId] [bigint] NOT NULL,
	[Description] [nvarchar](max) NOT NULL,
 CONSTRAINT [PK__PatientV__4D3AA1DE4D09D61B] PRIMARY KEY CLUSTERED 
(
	[VisitId] ASC,
	[ServiceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Positions]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Positions](
	[Id] [int] NOT NULL,
	[ClinicId] [int] NOT NULL,
	[PositionTitle] [nvarchar](50) NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_Positions] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RecurringAvailability]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RecurringAvailability](
	[TemplateId] [bigint] IDENTITY(1,1) NOT NULL,
	[ServiceId] [bigint] NOT NULL,
	[EmployeeId] [bigint] NULL,
	[DayOfWeek] [int] NOT NULL,
	[StartTime] [time](7) NOT NULL,
	[EndTime] [time](7) NOT NULL,
	[TotalCapacity] [int] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[EffectiveFromDate] [date] NOT NULL,
	[EffectiveToDate] [date] NULL,
	[Notes] [nvarchar](500) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_RecurringAvailability] PRIMARY KEY CLUSTERED 
(
	[TemplateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Rooms]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Rooms](
	[RoomId] [bigint] NOT NULL,
	[DepartmentId] [bigint] NOT NULL,
	[RoomCode] [nvarchar](50) NULL,
	[RoomTitle] [nvarchar](50) NOT NULL,
	[RoomTypeId] [int] NOT NULL,
	[Address] [nvarchar](100) NOT NULL,
 CONSTRAINT [PK_Rooms] PRIMARY KEY CLUSTERED 
(
	[RoomId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomServices]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomServices](
	[RoomId] [bigint] NOT NULL,
	[ServiceId] [bigint] NOT NULL,
 CONSTRAINT [PK_RoomServices] PRIMARY KEY CLUSTERED 
(
	[RoomId] ASC,
	[ServiceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomTypes]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomTypes](
	[RoomTypeId] [int] NOT NULL,
	[RoomTypeTitle] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_RoomTypes] PRIMARY KEY CLUSTERED 
(
	[RoomTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[SalaryPayments]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[SalaryPayments](
	[SalaryPaymentId] [bigint] NOT NULL,
	[ClinicId] [int] NOT NULL,
	[EmployeeId] [bigint] NOT NULL,
	[BankAccountId] [int] NOT NULL,
	[TotalPaid] [money] NOT NULL,
	[Notes] [nvarchar](500) NULL,
	[PaidAt] [datetime2](7) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
 CONSTRAINT [PK_SalaryPayments] PRIMARY KEY CLUSTERED 
(
	[SalaryPaymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Services]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Services](
	[ServiceId] [bigint] IDENTITY(1,1) NOT NULL,
	[DepartmentId] [bigint] NOT NULL,
	[RoomId] [bigint] NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NOT NULL,
	[Price] [decimal](10, 2) NOT NULL,
	[Duration] [int] NOT NULL,
	[Category] [nvarchar](50) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK__Services__3214EC07373DE3BE] PRIMARY KEY CLUSTERED 
(
	[ServiceId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[States]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[States](
	[StateId] [int] IDENTITY(1,1) NOT NULL,
	[StateName] [nvarchar](100) NOT NULL,
	[StateCode] [nvarchar](10) NULL,
	[Country] [nvarchar](100) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[CreatedBy] [bigint] NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
	[UpdatedBy] [bigint] NULL,
 CONSTRAINT [PK_States] PRIMARY KEY CLUSTERED 
(
	[StateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Visits]    Script Date: Oct 26, 2025 9:43:17 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Visits](
	[VisitId] [bigint] NOT NULL,
	[PatientId] [bigint] NOT NULL,
	[MainPractitionerId] [bigint] NOT NULL,
	[VisitDateTime] [datetime] NOT NULL,
	[Description] [nvarchar](max) NOT NULL,
	[PrescriptionCode] [nvarchar](20) NULL,
	[PrescriptionDetails] [nvarchar](max) NOT NULL,
	[AdditionalNotes] [nvarchar](max) NOT NULL,
	[ServicesReceivedSummary] [nvarchar](max) NOT NULL,
 CONSTRAINT [PK__Visits__4D3AA1DEC599B9A1] PRIMARY KEY CLUSTERED 
(
	[VisitId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
INSERT [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'00000000000000_CreateIdentitySchema', N'9.0.2')
GO
INSERT [dbo].[AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumber], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnd], [LockoutEnabled], [AccessFailedCount]) VALUES (N'fa24b00e-8444-40df-a65c-484726a2cf72', N'DrTJ2066@gmail.com', N'DRTJ2066@GMAIL.COM', N'DrTJ2066@gmail.com', N'DRTJ2066@GMAIL.COM', 1, N'AQAAAAIAAYagAAAAEIVKpfQYnbeeVL00ZSiMeSzo68pGvsTSMc8D5fLBGVj7gLtQe4Sg0A0J1hl3oixxjQ==', N'KJITMZC5UDFX762GIKWF6XRCTEOHCQQ5', N'fd75377b-9639-441e-be26-52e0ef1cca12', NULL, 0, 0, NULL, 1, 0)
GO
SET IDENTITY_INSERT [dbo].[Cities] ON 
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (1, N'تبریز', 32, N'51335', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (2, N'مراغه', 32, N'55136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (3, N'بناب', 32, N'54136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (4, N'میانه', 32, N'53136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (5, N'اهر', 32, N'52136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (6, N'سراب', 32, N'56136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (7, N'شبستر', 32, N'57136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (8, N'هشترود', 32, N'58136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (9, N'کلیبر', 32, N'59136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (10, N'ورزقان', 32, N'60136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (11, N'هریس', 32, N'61136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (12, N'ملکان', 32, N'62136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (13, N'آذرشهر', 32, N'63136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (14, N'بستان آباد', 32, N'64136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (15, N'چاراویماق', 32, N'65136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (16, N'خداآفرین', 32, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (17, N'شبستر', 32, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (18, N'عجب شیر', 32, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (19, N'کندوان', 32, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (20, N'تسوج', 32, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (21, N'ارومیه', 33, N'57136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (22, N'خوی', 33, N'58136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (23, N'مهاباد', 33, N'59136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (24, N'بوکان', 33, N'60136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (25, N'سلماس', 33, N'61136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (26, N'نقده', 33, N'62136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (27, N'پیرانشهر', 33, N'63136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (28, N'سردشت', 33, N'64136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (29, N'تکاب', 33, N'65136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (30, N'شاهین دژ', 33, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (31, N'چالدران', 33, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (32, N'اشنویه', 33, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (33, N'پلدشت', 33, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (34, N'چایپاره', 33, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (35, N'میاندوآب', 33, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (36, N'شوط', 33, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (37, N'فیرورق', 33, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (38, N'قره ضیاءالدین', 33, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (39, N'کشاورز', 33, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (40, N'مرند', 33, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (41, N'اردبیل', 34, N'56136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (42, N'پارس آباد', 34, N'57136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (43, N'خلخال', 34, N'58136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (44, N'مشگین شهر', 34, N'59136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (45, N'گرمی', 34, N'60136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (46, N'کوثر', 34, N'61136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (47, N'سرعین', 34, N'62136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (48, N'نمین', 34, N'63136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (49, N'بیله سوار', 34, N'64136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (50, N'کوراییم', 34, N'65136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (51, N'فیروزآباد', 34, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (52, N'هیر', 34, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (53, N'سنجبد', 34, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (54, N'انگوت', 34, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (55, N'رضی', 34, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (56, N'اصفهان', 35, N'81465', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (57, N'کاشان', 35, N'87136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (58, N'نجف آباد', 35, N'85143', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (59, N'خمینی شهر', 35, N'84155', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (60, N'شهرضا', 35, N'86136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (61, N'اردستان', 35, N'88136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (62, N'آران و بیدگل', 35, N'89136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (63, N'تیران و کرون', 35, N'90136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (64, N'خوانسار', 35, N'91136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (65, N'دهاقان', 35, N'92136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (66, N'سمیرم', 35, N'93136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (67, N'شاهین شهر و میمه', 35, N'94136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (68, N'فریدن', 35, N'95136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (69, N'فریدونشهر', 35, N'96136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (70, N'فلاورجان', 35, N'97136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (71, N'کوهپایه', 35, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (72, N'لنجان', 35, N'99136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (73, N'مبارکه', 35, N'100136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (74, N'نطنز', 35, N'101136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (75, N'نایین', 35, N'102136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (76, N'کرج', 36, N'31485', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (77, N'نظرآباد', 36, N'32136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (78, N'فردیس', 36, N'33136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (79, N'ساوجبلاغ', 36, N'34136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (80, N'طالقان', 36, N'35136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (81, N'نظرآباد', 36, N'36136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (82, N'فشاپویه', 36, N'37136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (83, N'ماهدشت', 36, N'38136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (84, N'مشکین دشت', 36, N'39136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (85, N'هشتگرد', 36, N'40136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (86, N'ایلام', 37, N'69311', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (87, N'دهلران', 37, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (88, N'آبدانان', 37, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (89, N'دره شهر', 37, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (90, N'سرابله', 37, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (91, N'چرداول', 37, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (92, N'ملکشاهی', 37, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (93, N'بدره', 37, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (94, N'چوان', 37, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (95, N'زرین آباد', 37, N'78136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (96, N'بوشهر', 38, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (97, N'برازجان', 38, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (98, N'گناوه', 38, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (99, N'کنگان', 38, N'78136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (100, N'عسلویه', 38, N'79136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (101, N'دشتستان', 38, N'80136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (102, N'دشتی', 38, N'81136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (103, N'دیر', 38, N'82136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (104, N'جم', 38, N'83136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (105, N'تنگستان', 38, N'84136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (106, N'کاکی', 38, N'85136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (107, N'خورموج', 38, N'86136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (108, N'اهرم', 38, N'87136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (109, N'سیراف', 38, N'88136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (110, N'ریز', 38, N'89136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (111, N'تهران', 39, N'11369', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (112, N'ورامین', 39, N'33817', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (113, N'شهریار', 39, N'33516', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (114, N'اسلامشهر', 39, N'33147', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (115, N'ری', 39, N'18136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (116, N'پاکدشت', 39, N'19136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (117, N'دماوند', 39, N'20136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (118, N'فیروزکوه', 39, N'21136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (119, N'رباط کریم', 39, N'22136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (120, N'بهارستان', 39, N'23136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (121, N'ملارد', 39, N'24136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (122, N'قدس', 39, N'25136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (123, N'پردیس', 39, N'26136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (124, N'بومهن', 39, N'27136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (125, N'اندیشه', 39, N'28136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (126, N'شهرکرد', 40, N'88136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (127, N'بروجن', 40, N'89136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (128, N'فارسان', 40, N'90136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (129, N'لردگان', 40, N'91136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (130, N'اردل', 40, N'92136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (131, N'کوهرنگ', 40, N'93136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (132, N'کیان', 40, N'94136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (133, N'سامان', 40, N'95136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (134, N'بن', 40, N'96136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (135, N'فردوس', 40, N'97136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (136, N'بیرجند', 41, N'97136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (137, N'قائن', 41, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (138, N'فردوس', 41, N'99136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (139, N'طبس', 41, N'100136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (140, N'نهبندان', 41, N'101136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (141, N'درمیان', 41, N'102136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (142, N'سرایان', 41, N'103136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (143, N'بشرویه', 41, N'104136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (144, N'سربیشه', 41, N'105136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (145, N'فردوس', 41, N'106136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (146, N'مشهد', 42, N'91335', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (147, N'سبزوار', 42, N'96136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (148, N'نیشابور', 42, N'93136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (149, N'تربت حیدریه', 42, N'95136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (150, N'کاشمر', 42, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (151, N'تربت جام', 42, N'101136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (152, N'فریمان', 42, N'102136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (153, N'قوچان', 42, N'103136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (154, N'کلات', 42, N'104136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (155, N'گناباد', 42, N'105136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (156, N'خواف', 42, N'106136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (157, N'رشتخوار', 42, N'107136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (158, N'فیروزه', 42, N'108136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (159, N'مه ولات', 42, N'109136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (160, N'بجستان', 42, N'110136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (161, N'بجنورد', 43, N'94136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (162, N'شیروان', 43, N'95136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (163, N'فاروج', 43, N'96136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (164, N'اسفراین', 43, N'97136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (165, N'مانه و سملقان', 43, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (166, N'راز و جرگلان', 43, N'99136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (167, N'جاجرم', 43, N'100136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (168, N'کلات', 43, N'101136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (169, N'فیروزه', 43, N'102136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (170, N'مه ولات', 43, N'103136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (171, N'اهواز', 44, N'64136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (172, N'آبادان', 44, N'65136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (173, N'خرمشهر', 44, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (174, N'دزفول', 44, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (175, N'اندیمشک', 44, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (176, N'شوش', 44, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (177, N'شوشتر', 44, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (178, N'ایذه', 44, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (179, N'باغملک', 44, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (180, N'بهبهان', 44, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (181, N'رامهرمز', 44, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (182, N'مسجدسلیمان', 44, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (183, N'لالی', 44, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (184, N'هندیجان', 44, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (185, N'باوی', 44, N'78136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (186, N'زنجان', 45, N'45136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (187, N'ابهر', 45, N'46136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (188, N'خدابنده', 45, N'47136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (189, N'خرمدره', 45, N'48136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (190, N'ماهنشان', 45, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (191, N'ایجرود', 45, N'50136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (192, N'طارم', 45, N'51136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (193, N'سلطانیه', 45, N'52136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (194, N'ماهنشان', 45, N'53136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (195, N'خدابنده', 45, N'54136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (196, N'سمنان', 46, N'35136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (197, N'شاهرود', 46, N'36136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (198, N'دامغان', 46, N'37136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (199, N'گرمسار', 46, N'38136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (200, N'مهدیشهر', 46, N'39136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (201, N'بسطام', 46, N'40136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (202, N'میامی', 46, N'41136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (203, N'فرومد', 46, N'42136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (204, N'کلاته خیج', 46, N'43136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (205, N'بیارجمند', 46, N'44136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (206, N'زاهدان', 47, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (207, N'زابل', 47, N'99136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (208, N'چابهار', 47, N'100136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (209, N'ایرانشهر', 47, N'101136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (210, N'خاش', 47, N'102136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (211, N'سراوان', 47, N'103136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (212, N'نیکشهر', 47, N'104136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (213, N'کنارک', 47, N'105136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (214, N'قصرقند', 47, N'106136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (215, N'فنوج', 47, N'107136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (216, N'شیراز', 48, N'71345', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (217, N'کازرون', 48, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (218, N'مرودشت', 48, N'73711', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (219, N'جهرم', 48, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (220, N'فسا', 48, N'74611', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (221, N'لارستان', 48, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (222, N'لامرد', 48, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (223, N'ممسنی', 48, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (224, N'نی ریز', 48, N'78136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (225, N'پاسارگاد', 48, N'79136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (226, N'قیر و کارزین', 48, N'80136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (227, N'زرین دشت', 48, N'81136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (228, N'سپیدان', 48, N'82136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (229, N'فراشبند', 48, N'83136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (230, N'کوار', 48, N'84136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (231, N'قزوین', 49, N'34136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (232, N'تاکستان', 49, N'35136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (233, N'آبیک', 49, N'36136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (234, N'بوئین زهرا', 49, N'37136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (235, N'الوند', 49, N'38136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (236, N'آوج', 49, N'39136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (237, N'محمودآباد', 49, N'40136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (238, N'سیروان', 49, N'41136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (239, N'رودبار', 49, N'42136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (240, N'سیروان', 49, N'43136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (241, N'قم', 50, N'37136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (242, N'کهک', 50, N'38136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (243, N'سلفچگان', 50, N'39136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (244, N'نوفل لوشاتو', 50, N'40136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (245, N'سلفچگان', 50, N'41136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (246, N'کهک', 50, N'42136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (247, N'سلفچگان', 50, N'43136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (248, N'کهک', 50, N'44136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (249, N'سلفچگان', 50, N'45136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (250, N'کهک', 50, N'46136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (251, N'سنندج', 51, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (252, N'مریوان', 51, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (253, N'سقز', 51, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (254, N'بانه', 51, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (255, N'قروه', 51, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (256, N'بیجار', 51, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (257, N'کامیاران', 51, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (258, N'دهگلان', 51, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (259, N'دیواندره', 51, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (260, N'سروآباد', 51, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (261, N'کرمان', 52, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (262, N'رفسنجان', 52, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (263, N'جیرفت', 52, N'78136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (264, N'بم', 52, N'79136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (265, N'سیرجان', 52, N'80136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (266, N'بردسیر', 52, N'81136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (267, N'رودبار جنوب', 52, N'82136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (268, N'عنبرآباد', 52, N'83136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (269, N'فهرج', 52, N'84136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (270, N'قلعه گنج', 52, N'85136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (271, N'کوهبنان', 52, N'86136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (272, N'منوجان', 52, N'87136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (273, N'نرماشیر', 52, N'88136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (274, N'فاریاب', 52, N'89136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (275, N'ریگان', 52, N'90136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (276, N'کرمانشاه', 53, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (277, N'اسلام آباد غرب', 53, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (278, N'کنگاور', 53, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (279, N'هرسین', 53, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (280, N'صحنه', 53, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (281, N'قصرشیرین', 53, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (282, N'گیلان غرب', 53, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (283, N'سنقر', 53, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (284, N'ثلاث باباجانی', 53, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (285, N'دالاهو', 53, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (286, N'یاسوج', 54, N'75911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (287, N'دوگنبدان', 54, N'76911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (288, N'سی سخت', 54, N'77911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (289, N'لنده', 54, N'78911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (290, N'مارگون', 54, N'79911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (291, N'بویراحمد', 54, N'80911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (292, N'دنا', 54, N'81911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (293, N'چرام', 54, N'82911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (294, N'لنده', 54, N'83911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (295, N'مارگون', 54, N'84911', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (296, N'گرگان', 55, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (297, N'گنبد کاووس', 55, N'49611', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (298, N'علی آباد کتول', 55, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (299, N'مینودشت', 55, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (300, N'آزادشهر', 55, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (301, N'کردکوی', 55, N'50136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (302, N'کلاله', 55, N'51136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (303, N'رامیان', 55, N'52136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (304, N'فاضل آباد', 55, N'53136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (305, N'مراوه تپه', 55, N'54136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (306, N'رشت', 56, N'41335', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (307, N'انزلی', 56, N'43311', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (308, N'لاهیجان', 56, N'44136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (309, N'لنگرود', 56, N'44711', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (310, N'فومن', 56, N'43511', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (311, N'آستارا', 56, N'45136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (312, N'آستانه اشرفیه', 56, N'46136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (313, N'املش', 56, N'47136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (314, N'بندر انزلی', 56, N'48136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (315, N'تالش', 56, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (316, N'رودبار', 56, N'50136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (317, N'رودسر', 56, N'51136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (318, N'سیاهکل', 56, N'52136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (319, N'شفت', 56, N'53136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (320, N'صومعه سرا', 56, N'54136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (321, N'خرم آباد', 57, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (322, N'بروجرد', 57, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (323, N'دورود', 57, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (324, N'کوهدشت', 57, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (325, N'الیگودرز', 57, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (326, N'ازنا', 57, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (327, N'پل دختر', 57, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (328, N'سلسله', 57, N'75136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (329, N'دلفان', 57, N'76136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (330, N'رومشکان', 57, N'77136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (331, N'ساری', 58, N'48136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (332, N'بابل', 58, N'48411', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (333, N'آمل', 58, N'46136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (334, N'قائمشهر', 58, N'47136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (335, N'بابلسر', 58, N'47411', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (336, N'تنکابن', 58, N'48136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (337, N'رامسر', 58, N'49136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (338, N'نوشهر', 58, N'50136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (339, N'نکا', 58, N'51136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (340, N'فریدونکنار', 58, N'52136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (341, N'کلاردشت', 58, N'53136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (342, N'گلوگاه', 58, N'54136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (343, N'عباس آباد', 58, N'55136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (344, N'کلاردشت', 58, N'56136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (345, N'گلوگاه', 58, N'57136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (346, N'اراک', 59, N'38136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (347, N'ساوه', 59, N'39136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (348, N'خمین', 59, N'40136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (349, N'محلات', 59, N'41136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (350, N'دلیجان', 59, N'42136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (351, N'تفرش', 59, N'43136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (352, N'فراهان', 59, N'44136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (353, N'کمیجان', 59, N'45136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (354, N'زرندیه', 59, N'46136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (355, N'آشتیان', 59, N'47136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (356, N'بندرعباس', 60, N'79136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (357, N'قشم', 60, N'80136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (358, N'کیش', 60, N'81136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (359, N'بندر لنگه', 60, N'82136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (360, N'میناب', 60, N'83136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (361, N'رودان', 60, N'84136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (362, N'حاجی آباد', 60, N'85136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (363, N'پارسیان', 60, N'86136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (364, N'جاسک', 60, N'87136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (365, N'سیریک', 60, N'88136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (366, N'همدان', 61, N'65136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (367, N'ملایر', 61, N'66136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (368, N'نهاوند', 61, N'67136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (369, N'تویسرکان', 61, N'68136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (370, N'کبودراهنگ', 61, N'69136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (371, N'بهار', 61, N'70136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (372, N'رزن', 61, N'71136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (373, N'فامنین', 61, N'72136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (374, N'اسدآباد', 61, N'73136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (375, N'بهار', 61, N'74136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (376, N'یزد', 62, N'89136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (377, N'میبد', 62, N'90136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (378, N'اردکان', 62, N'91136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (379, N'بافق', 62, N'92136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (380, N'تفت', 62, N'93136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (381, N'ابرکوه', 62, N'94136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (382, N'بهاباد', 62, N'95136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (383, N'خاتم', 62, N'96136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (384, N'مهریز', 62, N'97136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[Cities] ([CityId], [CityName], [StateId], [PostalCode], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (385, N'هرات', 62, N'98136', CAST(N'2025-10-05T22:25:16.4866667' AS DateTime2), 1, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[Cities] OFF
GO
SET IDENTITY_INSERT [dbo].[Clinics] ON 
GO
INSERT [dbo].[Clinics] ([ClinicId], [ClinicTitle], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy], [IsDeleted], [DeletedAt], [DeletedBy]) VALUES (1, N'مرکز فیزیوتراپی دستان', CAST(N'2025-10-06T01:56:57.127' AS DateTime), 1, NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Clinics] ([ClinicId], [ClinicTitle], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy], [IsDeleted], [DeletedAt], [DeletedBy]) VALUES (2, N'مطب دکتر محققی', CAST(N'2025-10-06T01:57:15.007' AS DateTime), 1, NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[Clinics] OFF
GO
SET IDENTITY_INSERT [dbo].[Patients] ON 
GO
INSERT [dbo].[Patients] ([PatientId], [PatientCode], [FirstName], [LastName], [NationalCode], [Email], [Phone], [DateOfBirth], [DateOfBirthShamsi], [Address], [Address2], [CityId], [StateId], [PostalCode], [Notes], [MedicalHistory], [EmergencyContact], [EmergencyPhone], [FatherName], [InsuranceNumber], [GenderId], [FirstVisitDate], [InsuranceId], [ComplementaryInsuranceId], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy], [IsDeleted], [DeletedAt], [DeletedBy]) VALUES (1, N'', N'محمدتقی', N'جاهد', N'', N'DrTJ2066@gmail.com', N'09306921356', CAST(N'1987-07-26' AS Date), N'1366/05/04', N'فاز دو پادادشهر خیابان ۴۹ بصیر پلاک ۱۵۷', NULL, 171, 44, NULL, N'بیمار تست', NULL, N'خودش', N'09306921356', NULL, NULL, NULL, CAST(N'2025-10-26T03:36:01.650' AS DateTime), NULL, NULL, CAST(N'2025-10-05T21:38:54.747' AS DateTime), 1, CAST(N'2025-10-12T02:32:13.733' AS DateTime), NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Patients] ([PatientId], [PatientCode], [FirstName], [LastName], [NationalCode], [Email], [Phone], [DateOfBirth], [DateOfBirthShamsi], [Address], [Address2], [CityId], [StateId], [PostalCode], [Notes], [MedicalHistory], [EmergencyContact], [EmergencyPhone], [FatherName], [InsuranceNumber], [GenderId], [FirstVisitDate], [InsuranceId], [ComplementaryInsuranceId], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy], [IsDeleted], [DeletedAt], [DeletedBy]) VALUES (2, N'', N'بیمار', N'تست ۲', N'', N'Test@gmail.com', N'123', CAST(N'2008-03-12' AS Date), N'1387/05/04', NULL, NULL, NULL, NULL, NULL, N'test', NULL, N'se', N'3', NULL, NULL, NULL, CAST(N'2025-10-26T03:36:01.650' AS DateTime), NULL, NULL, CAST(N'2025-10-12T02:34:17.503' AS DateTime), 1, NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[Patients] OFF
GO
SET IDENTITY_INSERT [dbo].[States] ON 
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (32, N'آذربایجان شرقی', N'AZE', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (33, N'آذربایجان غربی', N'AZW', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (34, N'اردبیل', N'ARD', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (35, N'اصفهان', N'ISF', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (36, N'البرز', N'ALB', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (37, N'ایلام', N'ILM', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (38, N'بوشهر', N'BUS', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (39, N'تهران', N'TEH', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (40, N'چهارمحال و بختیاری', N'CHB', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (41, N'خراسان جنوبی', N'KHS', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (42, N'خراسان رضوی', N'KHR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (43, N'خراسان شمالی', N'KHN', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (44, N'خوزستان', N'KHU', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (45, N'زنجان', N'ZAN', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (46, N'سمنان', N'SEM', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (47, N'سیستان و بلوچستان', N'SIB', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (48, N'فارس', N'FAR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (49, N'قزوین', N'QAZ', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (50, N'قم', N'QOM', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (51, N'کردستان', N'KUR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (52, N'کرمان', N'KER', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (53, N'کرمانشاه', N'KSH', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (54, N'کهگیلویه و بویراحمد', N'KOH', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (55, N'گلستان', N'GOL', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (56, N'گیلان', N'GIL', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (57, N'لرستان', N'LOR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (58, N'مازندران', N'MAZ', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (59, N'مرکزی', N'MAR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (60, N'هرمزگان', N'HOR', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (61, N'همدان', N'HAM', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
INSERT [dbo].[States] ([StateId], [StateName], [StateCode], [Country], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy]) VALUES (62, N'یزد', N'YAZ', N'Iran', CAST(N'2025-10-05T22:12:41.8000000' AS DateTime2), 1, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[States] OFF
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AspNetRoleClaims_RoleId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims]
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [RoleNameIndex]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [RoleNameIndex] ON [dbo].[AspNetRoles]
(
	[NormalizedName] ASC
)
WHERE ([NormalizedName] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AspNetUserClaims_UserId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AspNetUserLogins_UserId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_AspNetUserRoles_RoleId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles]
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [EmailIndex]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [EmailIndex] ON [dbo].[AspNetUsers]
(
	[NormalizedEmail] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UserNameIndex]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UserNameIndex] ON [dbo].[AspNetUsers]
(
	[NormalizedUserName] ASC
)
WHERE ([NormalizedUserName] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Cities_CityName]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Cities_CityName] ON [dbo].[Cities]
(
	[CityName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Cities_StateId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Cities_StateId] ON [dbo].[Cities]
(
	[StateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_ComplementaryInsurances_IsActive]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_ComplementaryInsurances_IsActive] ON [dbo].[ComplementaryInsurances]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Doctors__A9D105342432C5A1]    Script Date: Oct 26, 2025 9:43:17 PM ******/
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [UQ__Doctors__A9D105342432C5A1] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Doctors__E8890166347398C8]    Script Date: Oct 26, 2025 9:43:17 PM ******/
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [UQ__Doctors__E8890166347398C8] UNIQUE NONCLUSTERED 
(
	[LicenseNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Doctors_Email]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Doctors_Email] ON [dbo].[Employees]
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Doctors_IsActive]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Doctors_IsActive] ON [dbo].[Employees]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Doctors_LicenseNumber]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Doctors_LicenseNumber] ON [dbo].[Employees]
(
	[LicenseNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Doctors_Specialization]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Doctors_Specialization] ON [dbo].[Employees]
(
	[Specialization] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Employees_Email]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Employees_Email] ON [dbo].[Employees]
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Employees_IsActive]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Employees_IsActive] ON [dbo].[Employees]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Employees_LicenseNumber]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Employees_LicenseNumber] ON [dbo].[Employees]
(
	[LicenseNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Employees_Specialization]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Employees_Specialization] ON [dbo].[Employees]
(
	[Specialization] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Insurances_IsActive]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Insurances_IsActive] ON [dbo].[Insurances]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Patients__A9D1053495521970]    Script Date: Oct 26, 2025 9:43:17 PM ******/
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [UQ__Patients__A9D1053495521970] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Patients_CityId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Patients_CityId] ON [dbo].[Patients]
(
	[CityId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Patients_Email]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Patients_Email] ON [dbo].[Patients]
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Patients_LastName]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Patients_LastName] ON [dbo].[Patients]
(
	[LastName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Patients_StateId]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Patients_StateId] ON [dbo].[Patients]
(
	[StateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_RecurringAvailability_Service_Day]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_RecurringAvailability_Service_Day] ON [dbo].[RecurringAvailability]
(
	[ServiceId] ASC,
	[DayOfWeek] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Services_Category]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Services_Category] ON [dbo].[Services]
(
	[Category] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_Services_IsActive]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Services_IsActive] ON [dbo].[Services]
(
	[IsActive] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Services_Name]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_Services_Name] ON [dbo].[Services]
(
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_States_StateName]    Script Date: Oct 26, 2025 9:43:17 PM ******/
CREATE NONCLUSTERED INDEX [IX_States_StateName] ON [dbo].[States]
(
	[StateName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Appointments] ADD  CONSTRAINT [DF_ScheduledAppointments_AppointmentStatusId]  DEFAULT ((0)) FOR [AppointmentStatusId]
GO
ALTER TABLE [dbo].[Appointments] ADD  CONSTRAINT [DF_ScheduledAppointments_ReminderSent]  DEFAULT ((0)) FOR [ReminderSent]
GO
ALTER TABLE [dbo].[Appointments] ADD  CONSTRAINT [DF_ScheduledAppointments_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[BankAccounts] ADD  CONSTRAINT [DF_BankAccounts_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[BillPayments] ADD  CONSTRAINT [DF_BillPayments_PaidAt]  DEFAULT (getutcdate()) FOR [PaidAt]
GO
ALTER TABLE [dbo].[BillPayments] ADD  CONSTRAINT [DF_BillPayments_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Bills] ADD  CONSTRAINT [DF_Bills_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Cities] ADD  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[ClinicBranches] ADD  CONSTRAINT [DF_ClinicBranches_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[ClinicBranches] ADD  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Clinics] ADD  CONSTRAINT [DF_Clinics_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Clinics] ADD  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[ComplementaryInsurances] ADD  CONSTRAINT [DF_ComplementaryInsurances_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[ComplementaryInsurances] ADD  CONSTRAINT [DF_ComplementaryInsurances_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[ComplementaryInsurances] ADD  CONSTRAINT [DF_ComplementaryInsurances_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Departments] ADD  CONSTRAINT [DF_Departments_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[EmployeePositions] ADD  CONSTRAINT [DF_EmployeePositions_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [DF__Doctors__IsActiv__440B1D61]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Employees] ADD  CONSTRAINT [DF_Employees_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Employees] ADD  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Insurances] ADD  CONSTRAINT [DF_Insurances_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Insurances] ADD  CONSTRAINT [DF_Insurances_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Insurances] ADD  CONSTRAINT [DF_Insurances_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[PatientDocuments] ADD  CONSTRAINT [DF_PatientDocuments_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [DF__Patients__Patien__63A3C44B]  DEFAULT (N'') FOR [PatientCode]
GO
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [DF__Patients__Nation__6497E884]  DEFAULT (N'') FOR [NationalCode]
GO
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [DF__Patients__FirstV__62AFA012]  DEFAULT (getdate()) FOR [FirstVisitDate]
GO
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [DF_Patients_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Patients] ADD  CONSTRAINT [DF__Patients__IsDele__61BB7BD9]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[PatientVisitServices] ADD  CONSTRAINT [DF__PatientVi__Descr__658C0CBD]  DEFAULT (N'') FOR [Description]
GO
ALTER TABLE [dbo].[Positions] ADD  CONSTRAINT [DF_Positions_CreatedAt_1]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[RecurringAvailability] ADD  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[RecurringAvailability] ADD  DEFAULT (getdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_Address]  DEFAULT (N'') FOR [Address]
GO
ALTER TABLE [dbo].[SalaryPayments] ADD  CONSTRAINT [DF_SalaryPayments_CreatedAt1]  DEFAULT (getutcdate()) FOR [PaidAt]
GO
ALTER TABLE [dbo].[SalaryPayments] ADD  CONSTRAINT [DF_SalaryPayments_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Services] ADD  CONSTRAINT [DF__Services__IsActi__3C69FB99]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Services] ADD  CONSTRAINT [DF_Services_CreatedAt]  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[States] ADD  DEFAULT (getutcdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Visits] ADD  CONSTRAINT [DF__Visits__Descript__6C390A4C]  DEFAULT (N'') FOR [Description]
GO
ALTER TABLE [dbo].[Visits] ADD  CONSTRAINT [DF__Visits__Prescrip__6D2D2E85]  DEFAULT (N'') FOR [PrescriptionDetails]
GO
ALTER TABLE [dbo].[Visits] ADD  CONSTRAINT [DF__Visits__Addition__6E2152BE]  DEFAULT (N'') FOR [AdditionalNotes]
GO
ALTER TABLE [dbo].[Visits] ADD  CONSTRAINT [DF__Visits__Services__6F1576F7]  DEFAULT (N'') FOR [ServicesReceivedSummary]
GO
ALTER TABLE [dbo].[Appointments]  WITH CHECK ADD  CONSTRAINT [FK_ScheduledAppointments_AppointmentStatus] FOREIGN KEY([AppointmentStatusId])
REFERENCES [dbo].[AppointmentStatus] ([AppointmentStatusId])
ON UPDATE CASCADE
ON DELETE SET DEFAULT
GO
ALTER TABLE [dbo].[Appointments] CHECK CONSTRAINT [FK_ScheduledAppointments_AppointmentStatus]
GO
ALTER TABLE [dbo].[Appointments]  WITH CHECK ADD  CONSTRAINT [FK_ScheduledAppointments_Patients] FOREIGN KEY([PatientId])
REFERENCES [dbo].[Patients] ([PatientId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Appointments] CHECK CONSTRAINT [FK_ScheduledAppointments_Patients]
GO
ALTER TABLE [dbo].[Appointments]  WITH CHECK ADD  CONSTRAINT [FK_ScheduledAppointments_Services] FOREIGN KEY([ServiceId])
REFERENCES [dbo].[Services] ([ServiceId])
ON UPDATE CASCADE
GO
ALTER TABLE [dbo].[Appointments] CHECK CONSTRAINT [FK_ScheduledAppointments_Services]
GO
ALTER TABLE [dbo].[AspNetRoleClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetRoleClaims] CHECK CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId]
GO
ALTER TABLE [dbo].[AspNetUserClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserClaims] CHECK CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId]
GO
ALTER TABLE [dbo].[AspNetUserLogins]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserLogins] CHECK CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId]
GO
ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId]
GO
ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId]
GO
ALTER TABLE [dbo].[AspNetUserTokens]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserTokens] CHECK CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId]
GO
ALTER TABLE [dbo].[BillPayments]  WITH CHECK ADD  CONSTRAINT [FK_BillPayments_BankAccounts] FOREIGN KEY([BankAccountId])
REFERENCES [dbo].[BankAccounts] ([Id])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[BillPayments] CHECK CONSTRAINT [FK_BillPayments_BankAccounts]
GO
ALTER TABLE [dbo].[BillPayments]  WITH CHECK ADD  CONSTRAINT [FK_BillPayments_Bills] FOREIGN KEY([BillId])
REFERENCES [dbo].[Bills] ([Id])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[BillPayments] CHECK CONSTRAINT [FK_BillPayments_Bills]
GO
ALTER TABLE [dbo].[Bills]  WITH CHECK ADD  CONSTRAINT [FK_Bills_Patients] FOREIGN KEY([PatientId])
REFERENCES [dbo].[Patients] ([PatientId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Bills] CHECK CONSTRAINT [FK_Bills_Patients]
GO
ALTER TABLE [dbo].[Bills]  WITH CHECK ADD  CONSTRAINT [FK_Bills_Services] FOREIGN KEY([ServiceId])
REFERENCES [dbo].[Services] ([ServiceId])
ON UPDATE CASCADE
ON DELETE SET NULL
GO
ALTER TABLE [dbo].[Bills] CHECK CONSTRAINT [FK_Bills_Services]
GO
ALTER TABLE [dbo].[Cities]  WITH CHECK ADD  CONSTRAINT [FK_Cities_States] FOREIGN KEY([StateId])
REFERENCES [dbo].[States] ([StateId])
GO
ALTER TABLE [dbo].[Cities] CHECK CONSTRAINT [FK_Cities_States]
GO
ALTER TABLE [dbo].[ClinicBranches]  WITH CHECK ADD  CONSTRAINT [FK_ClinicBranches_Clinics] FOREIGN KEY([ClinicId])
REFERENCES [dbo].[Clinics] ([ClinicId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[ClinicBranches] CHECK CONSTRAINT [FK_ClinicBranches_Clinics]
GO
ALTER TABLE [dbo].[Departments]  WITH CHECK ADD  CONSTRAINT [FK_Departments_ClinicBranches] FOREIGN KEY([ClinicBranchId])
REFERENCES [dbo].[ClinicBranches] ([ClinicBranchId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Departments] CHECK CONSTRAINT [FK_Departments_ClinicBranches]
GO
ALTER TABLE [dbo].[EmployeePositions]  WITH CHECK ADD  CONSTRAINT [FK_EmployeePositions_Employees] FOREIGN KEY([EmployeeId])
REFERENCES [dbo].[Employees] ([EmployeeId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[EmployeePositions] CHECK CONSTRAINT [FK_EmployeePositions_Employees]
GO
ALTER TABLE [dbo].[PatientDocuments]  WITH CHECK ADD  CONSTRAINT [FK_PatientDocuments_Patients] FOREIGN KEY([PatientId])
REFERENCES [dbo].[Patients] ([PatientId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[PatientDocuments] CHECK CONSTRAINT [FK_PatientDocuments_Patients]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [FK_Patients_Cities] FOREIGN KEY([CityId])
REFERENCES [dbo].[Cities] ([CityId])
ON DELETE SET NULL
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [FK_Patients_Cities]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [FK_Patients_ComplementaryInsurances] FOREIGN KEY([ComplementaryInsuranceId])
REFERENCES [dbo].[ComplementaryInsurances] ([ComplementaryInsuranceId])
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [FK_Patients_ComplementaryInsurances]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [FK_Patients_Genders] FOREIGN KEY([GenderId])
REFERENCES [dbo].[Genders] ([GenderId])
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [FK_Patients_Genders]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [FK_Patients_Insurances] FOREIGN KEY([InsuranceId])
REFERENCES [dbo].[Insurances] ([InsuranceId])
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [FK_Patients_Insurances]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [FK_Patients_States] FOREIGN KEY([StateId])
REFERENCES [dbo].[States] ([StateId])
ON DELETE SET NULL
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [FK_Patients_States]
GO
ALTER TABLE [dbo].[PatientVisitServices]  WITH CHECK ADD  CONSTRAINT [FK_PatientVisitServices_Employees] FOREIGN KEY([EmployeeId])
REFERENCES [dbo].[Employees] ([EmployeeId])
GO
ALTER TABLE [dbo].[PatientVisitServices] CHECK CONSTRAINT [FK_PatientVisitServices_Employees]
GO
ALTER TABLE [dbo].[PatientVisitServices]  WITH CHECK ADD  CONSTRAINT [FK_PatientVisitServices_Services] FOREIGN KEY([ServiceId])
REFERENCES [dbo].[Services] ([ServiceId])
ON UPDATE CASCADE
GO
ALTER TABLE [dbo].[PatientVisitServices] CHECK CONSTRAINT [FK_PatientVisitServices_Services]
GO
ALTER TABLE [dbo].[PatientVisitServices]  WITH CHECK ADD  CONSTRAINT [FK_PatientVisitServices_Visits1] FOREIGN KEY([VisitId])
REFERENCES [dbo].[Visits] ([VisitId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[PatientVisitServices] CHECK CONSTRAINT [FK_PatientVisitServices_Visits1]
GO
ALTER TABLE [dbo].[Positions]  WITH CHECK ADD  CONSTRAINT [FK_Positions_Clinics] FOREIGN KEY([ClinicId])
REFERENCES [dbo].[Clinics] ([ClinicId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Positions] CHECK CONSTRAINT [FK_Positions_Clinics]
GO
ALTER TABLE [dbo].[RecurringAvailability]  WITH CHECK ADD  CONSTRAINT [FK_RecurringAvailability_Employees] FOREIGN KEY([EmployeeId])
REFERENCES [dbo].[Employees] ([EmployeeId])
GO
ALTER TABLE [dbo].[RecurringAvailability] CHECK CONSTRAINT [FK_RecurringAvailability_Employees]
GO
ALTER TABLE [dbo].[RecurringAvailability]  WITH CHECK ADD  CONSTRAINT [FK_RecurringAvailability_Services] FOREIGN KEY([ServiceId])
REFERENCES [dbo].[Services] ([ServiceId])
GO
ALTER TABLE [dbo].[RecurringAvailability] CHECK CONSTRAINT [FK_RecurringAvailability_Services]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_Departments] FOREIGN KEY([DepartmentId])
REFERENCES [dbo].[Departments] ([DepartmentId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_Departments]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_RoomTypes] FOREIGN KEY([RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([RoomTypeId])
ON UPDATE CASCADE
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_RoomTypes]
GO
ALTER TABLE [dbo].[RoomServices]  WITH CHECK ADD  CONSTRAINT [FK_RoomServices_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomServices] CHECK CONSTRAINT [FK_RoomServices_Rooms]
GO
ALTER TABLE [dbo].[RoomServices]  WITH CHECK ADD  CONSTRAINT [FK_RoomServices_Services] FOREIGN KEY([ServiceId])
REFERENCES [dbo].[Services] ([ServiceId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomServices] CHECK CONSTRAINT [FK_RoomServices_Services]
GO
ALTER TABLE [dbo].[SalaryPayments]  WITH CHECK ADD  CONSTRAINT [FK_SalaryPayments_BankAccounts] FOREIGN KEY([BankAccountId])
REFERENCES [dbo].[BankAccounts] ([Id])
GO
ALTER TABLE [dbo].[SalaryPayments] CHECK CONSTRAINT [FK_SalaryPayments_BankAccounts]
GO
ALTER TABLE [dbo].[SalaryPayments]  WITH CHECK ADD  CONSTRAINT [FK_SalaryPayments_Clinics] FOREIGN KEY([ClinicId])
REFERENCES [dbo].[Clinics] ([ClinicId])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[SalaryPayments] CHECK CONSTRAINT [FK_SalaryPayments_Clinics]
GO
ALTER TABLE [dbo].[SalaryPayments]  WITH CHECK ADD  CONSTRAINT [FK_SalaryPayments_Employees] FOREIGN KEY([EmployeeId])
REFERENCES [dbo].[Employees] ([EmployeeId])
GO
ALTER TABLE [dbo].[SalaryPayments] CHECK CONSTRAINT [FK_SalaryPayments_Employees]
GO
ALTER TABLE [dbo].[Services]  WITH CHECK ADD  CONSTRAINT [FK_Services_Departments] FOREIGN KEY([DepartmentId])
REFERENCES [dbo].[Departments] ([DepartmentId])
GO
ALTER TABLE [dbo].[Services] CHECK CONSTRAINT [FK_Services_Departments]
GO
ALTER TABLE [dbo].[Visits]  WITH CHECK ADD  CONSTRAINT [FK_Visits_Employees] FOREIGN KEY([MainPractitionerId])
REFERENCES [dbo].[Employees] ([EmployeeId])
GO
ALTER TABLE [dbo].[Visits] CHECK CONSTRAINT [FK_Visits_Employees]
GO
ALTER TABLE [dbo].[Visits]  WITH CHECK ADD  CONSTRAINT [FK_Visits_Patients] FOREIGN KEY([PatientId])
REFERENCES [dbo].[Patients] ([PatientId])
GO
ALTER TABLE [dbo].[Visits] CHECK CONSTRAINT [FK_Visits_Patients]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Doctors_ConsultationFee] CHECK  (([ConsultationFee]>(0)))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Doctors_ConsultationFee]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Doctors_Email] CHECK  (([Email] like '%@%.%'))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Doctors_Email]
GO
ALTER TABLE [dbo].[Employees]  WITH CHECK ADD  CONSTRAINT [CK_Doctors_Experience] CHECK  (([Experience]>=(0) AND [Experience]<=(50)))
GO
ALTER TABLE [dbo].[Employees] CHECK CONSTRAINT [CK_Doctors_Experience]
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
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [CK_Patients_DateOfBirth] CHECK  (([DateOfBirth]<=getdate()))
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [CK_Patients_DateOfBirth]
GO
ALTER TABLE [dbo].[Patients]  WITH CHECK ADD  CONSTRAINT [CK_Patients_Email] CHECK  (([Email] like '%@%.%'))
GO
ALTER TABLE [dbo].[Patients] CHECK CONSTRAINT [CK_Patients_Email]
GO
ALTER TABLE [dbo].[RecurringAvailability]  WITH CHECK ADD  CONSTRAINT [CK_RecurringAvailability_Capacity] CHECK  (([TotalCapacity]>(0)))
GO
ALTER TABLE [dbo].[RecurringAvailability] CHECK CONSTRAINT [CK_RecurringAvailability_Capacity]
GO
ALTER TABLE [dbo].[RecurringAvailability]  WITH CHECK ADD  CONSTRAINT [CK_RecurringAvailability_DayOfWeek] CHECK  (([DayOfWeek]>=(1) AND [DayOfWeek]<=(7)))
GO
ALTER TABLE [dbo].[RecurringAvailability] CHECK CONSTRAINT [CK_RecurringAvailability_DayOfWeek]
GO
ALTER TABLE [dbo].[RecurringAvailability]  WITH CHECK ADD  CONSTRAINT [CK_RecurringAvailability_TimeRange] CHECK  (([EndTime]>[StartTime]))
GO
ALTER TABLE [dbo].[RecurringAvailability] CHECK CONSTRAINT [CK_RecurringAvailability_TimeRange]
GO
ALTER TABLE [dbo].[Services]  WITH CHECK ADD  CONSTRAINT [CK_Services_Duration] CHECK  (([Duration]>(0)))
GO
ALTER TABLE [dbo].[Services] CHECK CONSTRAINT [CK_Services_Duration]
GO
ALTER TABLE [dbo].[Services]  WITH CHECK ADD  CONSTRAINT [CK_Services_Price] CHECK  (([Price]>(0)))
GO
ALTER TABLE [dbo].[Services] CHECK CONSTRAINT [CK_Services_Price]
GO
