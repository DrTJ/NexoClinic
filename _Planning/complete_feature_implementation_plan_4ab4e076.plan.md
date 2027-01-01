---
name: Complete Feature Implementation Plan
overview: Comprehensive implementation plan for all missing features with database changes, controllers, services, and views
todos:
  - id: db-billing-changes
    content: "Create SQL script 01_Billing_Database_Changes.sql: Create BillStatuses and PaymentMethods tables, alter Bills table (TotalCost to decimal, add BillNumber, BillStatusId, DueDate, InsuranceCoverageAmount, PatientPayAmount, PaymentMethodId), create indexes. avoid sql triggers, use c# code instead."
    status: completed
  - id: db-visit-changes
    content: "Create SQL script 02_Visit_Database_Changes.sql: Create VisitTypes table, alter Visits table (add AppointmentId FK, VisitTypeId FK), create indexes. avoid sql triggers, use c# code instead."
    status: completed
  - id: db-integration-changes
    content: "Create SQL script 03_Integration_Database_Changes.sql: Add VisitId FK to Bills, add AppointmentId FK to Bills, create indexes for performance. avoid sql triggers, use c# code instead."
    status: completed
    dependencies:
      - db-billing-changes
      - db-visit-changes
  - id: billing-models
    content: Update Bill.cs model, create BillStatus.cs and PaymentMethod.cs models, update ClinicDataContext.cs with new DbSets
    status: completed
    dependencies:
      - db-billing-changes
  - id: billing-service
    content: "Create BillingService.cs: Calculate insurance coverage, generate bill from appointment/visit, calculate outstanding balance, validate payment amounts"
    status: completed
    dependencies:
      - billing-models
  - id: billing-controller
    content: "Create BillController.cs with full CRUD: Index (with filters), Details, Create (from appointment/visit or standalone), Edit, Delete, GenerateBillNumber"
    status: completed
    dependencies:
      - billing-service
  - id: billing-payment-controller
    content: "Create BillPaymentController.cs: Record payment (full/partial), view payment history, refund payment, print receipt"
    status: completed
    dependencies:
      - billing-service
  - id: billing-viewmodels
    content: "Create ViewModels: BillViewModel.cs, BillCreateViewModel.cs, BillPaymentViewModel.cs, BillSummaryViewModel.cs"
    status: completed
    dependencies:
      - billing-models
  - id: billing-views
    content: Create Views/Bill/ (Index, Details, Create, Edit) and Views/BillPayment/ (Create, Receipt), add billing menu items to navigation
    status: completed
    dependencies:
      - billing-controller
      - billing-payment-controller
      - billing-viewmodels
  - id: visit-models
    content: Update Visit.cs model with new properties, create VisitType.cs model, update ClinicDataContext.cs
    status: completed
    dependencies:
      - db-visit-changes
  - id: visit-service
    content: "Create VisitService.cs: Create visit from completed appointment, link multiple services to visit, calculate visit duration, generate visit summary"
    status: completed
    dependencies:
      - visit-models
  - id: visit-controller
    content: "Create VisitController.cs with full CRUD: Index (with filters), Details, Create (standalone or from appointment), Edit, Delete, PatientHistory"
    status: completed
    dependencies:
      - visit-service
  - id: visit-viewmodels
    content: "Create ViewModels: VisitViewModel.cs, VisitCreateViewModel.cs, VisitDetailsViewModel.cs, PatientVisitHistoryViewModel.cs"
    status: completed
    dependencies:
      - visit-models
  - id: visit-views
    content: Create Views/Visit/ (Index, Details, Create, Edit, PatientHistory), add Create Visit button on completed appointment details, add visit menu items
    status: completed
    dependencies:
      - visit-controller
      - visit-viewmodels
  - id: workflow-service
    content: "Create WorkflowService.cs: Convert appointment to visit, generate bill from visit/appointment, validate workflow transitions, check appointment completion"
    status: completed
    dependencies:
      - visit-service
      - billing-service
      - db-integration-changes
  - id: workflow-integration
    content: Update AppointmentController.cs, VisitController.cs, BillController.cs with workflow actions (Create Visit, Generate Bill), add workflow status validation
    status: completed
    dependencies:
      - workflow-service
  - id: workflow-ui
    content: Add workflow buttons to Appointment/Details.cshtml and Visit/Details.cshtml, create workflow status indicators and timeline view
    status: completed
    dependencies:
      - workflow-integration
  - id: db-reporting-views
    content: "Create SQL script 04_Reporting_Views.sql: Create views vw_FinancialSummary, vw_AppointmentAnalytics, vw_EmployeeProductivity, vw_ServicePerformance, vw_PatientStatistics"
    status: completed
    dependencies:
      - db-integration-changes
  - id: report-service
    content: "Create ReportService.cs: Generate financial reports, calculate appointment analytics, generate employee productivity reports, calculate service performance metrics, generate patient statistics"
    status: completed
    dependencies:
      - db-reporting-views
  - id: report-controller
    content: "Create ReportController.cs: FinancialReports, AppointmentAnalytics, EmployeeProductivity, ServicePerformance, PatientStatistics, ExportToExcel, ExportToPdf"
    status: completed
    dependencies:
      - report-service
  - id: report-viewmodels
    content: "Create ViewModels: FinancialReportViewModel.cs, AppointmentAnalyticsViewModel.cs, EmployeeProductivityViewModel.cs, ServicePerformanceViewModel.cs, PatientStatisticsViewModel.cs"
    status: completed
  - id: report-views
    content: Create Views/Report/ (Index, Financial, AppointmentAnalytics, EmployeeProductivity, ServicePerformance, PatientStatistics), add chart.js, date range picker, export buttons
    status: completed
    dependencies:
      - report-controller
      - report-viewmodels
  - id: rbac-setup
    content: Create AuthorizationConstants.cs and AuthorizationPolicies.cs, update Program.cs to register authorization policies, add [Authorize] attributes to all controllers
    status: completed
  - id: rbac-implementation
    content: Add role-specific authorization (Admin, Doctor, Receptionist), create RoleManagementController.cs, create PermissionService.cs, update controllers with role checks
    status: completed
    dependencies:
      - rbac-setup
  - id: rbac-ui
    content: Create Views/RoleManagement/Index.cshtml, update _DashboardLayout.cshtml for role-based menu visibility, add role-based UI elements, enhance access denied page
    status: completed
    dependencies:
      - rbac-implementation
  - id: db-notification-changes
    content: "Create SQL script 06_Notification_Database_Changes.sql: Create NotificationLogs, NotificationTemplates, PatientNotificationPreferences tables with indexes"
    status: completed
  - id: notification-models
    content: Create NotificationLog.cs, NotificationTemplate.cs, PatientNotificationPreference.cs models, update ClinicDataContext.cs
    status: completed
    dependencies:
      - db-notification-changes
  - id: notification-service
    content: "Create NotificationService.cs: Send email/SMS notifications, schedule reminders, process reminder queue, log notifications"
    status: completed
    dependencies:
      - notification-models
  - id: notification-background
    content: Create ReminderBackgroundService.cs (IHostedService), register in Program.cs, check appointments needing reminders, send reminders 24h before
    status: completed
    dependencies:
      - notification-service
  - id: notification-controller
    content: "Create NotificationController.cs (admin): Manage templates, view notification logs, resend notifications. Update AppointmentController.cs with manual reminder send"
    status: completed
    dependencies:
      - notification-service
  - id: notification-ui
    content: Create Views/Notification/ (Templates, Logs), add notification preferences to Patient/Edit.cshtml, add Send Reminder button, create email template views
    status: completed
    dependencies:
      - notification-controller
  - id: db-document-changes
    content: "Create SQL script 07_Document_Database_Changes.sql: Create DocumentTypes table, alter PatientDocuments table (add DocumentTypeId, FileSize, MimeType), create indexes"
    status: completed
  - id: document-models
    content: Update PatientDocument.cs model, create DocumentType.cs model, update ClinicDataContext.cs
    status: completed
    dependencies:
      - db-document-changes
  - id: file-storage-service
    content: "Create FileStorageService.cs: Upload files (local/cloud), delete files, generate secure download URLs, validate file types and sizes"
    status: completed
    dependencies:
      - document-models
  - id: document-controller
    content: "Create PatientDocumentController.cs: Index, Upload (with validation), Download (with security check), Delete, Preview"
    status: completed
    dependencies:
      - file-storage-service
  - id: document-ui
    content: Create Views/PatientDocument/ (Index, Upload), add document section to Patient/Details.cshtml, create document preview modal, add file type icons
    status: completed
    dependencies:
      - document-controller
  - id: db-advanced-appointment-changes
    content: "Create SQL script 08_Advanced_Appointment_Database_Changes.sql: Create Waitlist, AppointmentRecurrences, NoShowReasons tables, add NoShowReasonId FK to Appointments, create indexes"
    status: completed
  - id: advanced-appointment-models
    content: Create Waitlist.cs, AppointmentRecurrence.cs, NoShowReason.cs models, update Appointment.cs model, update ClinicDataContext.cs
    status: completed
    dependencies:
      - db-advanced-appointment-changes
  - id: appointment-service
    content: "Create AppointmentService.cs: Check room availability, detect conflicts, create recurring appointments, manage waitlist, handle no-shows"
    status: completed
    dependencies:
      - advanced-appointment-models
  - id: advanced-appointment-controllers
    content: "Update AppointmentController.cs: Add calendar view (monthly/weekly), create recurring, waitlist management, reschedule, no-show tracking. Create WaitlistController.cs"
    status: completed
    dependencies:
      - appointment-service
  - id: advanced-appointment-ui
    content: Create Views/Appointment/Calendar.cshtml, Weekly.cshtml, CreateRecurring.cshtml, Views/Waitlist/Index.cshtml, add calendar navigation, conflict warnings, waitlist UI
    status: completed
    dependencies:
      - advanced-appointment-controllers
  - id: db-medical-history-changes
    content: "Create SQL script 09_Medical_History_Database_Changes.sql: Create PatientAllergies, PatientMedications, PatientFamilyHistory tables with indexes"
    status: completed
  - id: medical-history-models
    content: Create PatientAllergy.cs, PatientMedication.cs, PatientFamilyHistory.cs models, update ClinicDataContext.cs
    status: completed
    dependencies:
      - db-medical-history-changes
  - id: medical-history-service
    content: "Create MedicalHistoryService.cs: Aggregate patient timeline, calculate visit frequency, track treatment progress"
    status: completed
    dependencies:
      - medical-history-models
  - id: medical-history-controller
    content: "Update PatientController.cs: Add MedicalHistory action (timeline), Allergies CRUD, Medications CRUD, FamilyHistory CRUD"
    status: completed
    dependencies:
      - medical-history-service
  - id: medical-history-ui
    content: Create Views/Patient/MedicalHistory.cshtml (timeline), Allergies.cshtml, Medications.cshtml, FamilyHistory.cshtml, add medical history tab to Details, create timeline visualization
    status: completed
    dependencies:
      - medical-history-controller
  - id: db-search-changes
    content: "Create SQL script 10_Search_Database_Changes.sql: Create full-text indexes on key search fields, create filtered views for common searches"
    status: completed
  - id: search-service
    content: "Create SearchService.cs: Global search across entities, advanced filtering logic, saved filter management"
    status: completed
    dependencies:
      - db-search-changes
  - id: search-controller
    content: "Create SearchController.cs: GlobalSearch, AdvancedFilter, SaveFilter, LoadSavedFilters actions"
    status: completed
    dependencies:
      - search-service
  - id: search-ui
    content: Create Views/Search/Index.cshtml and Results.cshtml, add global search bar to layout, add advanced filter panels, add save filter functionality
    status: completed
    dependencies:
      - search-controller
  - id: dashboard-service
    content: "Create DashboardService.cs: Calculate dashboard metrics, get upcoming appointments, get pending payments, get employee performance data"
    status: completed
    dependencies:
      - report-service
  - id: dashboard-enhancements
    content: Update HomeController.cs Dashboard action and DashboardViewModel.cs with revenue metrics, trends, widgets. Update Views/Home/Dashboard.cshtml with charts and widgets
    status: completed
    dependencies:
      - dashboard-service
  - id: db-auditlog-changes
    content: "Create SQL script 12_AuditLog_Database_Changes.sql: Create AuditLogs table (EntityType, EntityId, Action, OldValues, NewValues, UserId, Timestamp), create indexes. NO TRIGGERS - all logging via C# code"
    status: completed
  - id: audit-models
    content: Create AuditLog.cs model, update ClinicDataContext.cs with AuditLogs DbSet
    status: completed
    dependencies:
      - db-auditlog-changes
  - id: audit-service
    content: "Create AuditService.cs: LogEntityChange method, LogCreate/LogUpdate/LogDelete helpers, query audit logs with filters, export audit logs, serialize old/new values to JSON"
    status: completed
    dependencies:
      - audit-models
  - id: audit-interceptor
    content: "Create AuditLogInterceptor.cs (EF Core SaveChanges interceptor): Override SaveChangesAsync to intercept entity changes, detect added/modified/deleted entities, automatically log changes, get current user from HttpContext, serialize entity state changes"
    status: completed
    dependencies:
      - audit-models
  - id: audit-registration
    content: "Register AuditLogInterceptor in Program.cs: Add interceptor to DbContext configuration, ensure HttpContext access is available"
    status: completed
    dependencies:
      - audit-interceptor
  - id: audit-service-integration
    content: "Update all service methods to use AuditService: Call AuditService.LogEntityChange in Create/Update/Delete operations, pass old and new entity states, include user context"
    status: completed
    dependencies:
      - audit-service
  - id: audit-controller
    content: "Create AuditLogController.cs (admin only): Index (with filters: entity type, entity ID, user, date range), Details (show full change details), Export (to Excel/CSV)"
    status: completed
    dependencies:
      - audit-service
  - id: audit-viewmodels
    content: "Create ViewModels: AuditLogViewModel.cs, AuditLogFilterViewModel.cs, AuditLogDetailsViewModel.cs"
    status: completed
    dependencies:
      - audit-models
  - id: audit-ui
    content: Create Views/AuditLog/Index.cshtml and Details.cshtml, add audit log menu (admin only), add audit trail links to entity details
    status: completed
    dependencies:
      - audit-controller
      - audit-viewmodels
  - id: export-service
    content: "Create ExportService.cs: Export to Excel, CSV, PDF. Create ImportService.cs: Import patients from CSV, validate import data, bulk import"
    status: completed
  - id: import-controller
    content: "Update controllers with export actions. Create ImportController.cs: Import patients, import appointments, validate import file, preview import"
    status: completed
    dependencies:
      - export-service
  - id: export-import-ui
    content: Add export buttons to list views, create Views/Import/Index.cshtml and Preview.cshtml, add file upload for imports, add export format selection
    status: completed
    dependencies:
      - import-controller
  - id: api-setup
    content: Create Api folder structure, configure JWT authentication, create API models/DTOs, add API versioning, add Swagger/OpenAPI documentation
    status: completed
  - id: api-controllers
    content: "Create API controllers: Api/PatientsController.cs, Api/AppointmentsController.cs, Api/VisitsController.cs, Api/BillsController.cs, create API authentication service"
    status: completed
    dependencies:
      - api-setup
  - id: api-ui
    content: Create API documentation page, add API key management (if needed)
    status: completed
    dependencies:
      - api-controllers
  - id: db-multiclinic-changes
    content: "Create SQL script 15_MultiClinic_Database_Changes.sql: Add ClinicBranchId FK to Appointments, Visits, Bills, create indexes"
    status: completed
  - id: multiclinic-service
    content: "Update models with ClinicBranchId, create ClinicBranchService.cs: Filter data by branch, switch branch context, update controllers to filter by branch"
    status: completed
    dependencies:
      - db-multiclinic-changes
  - id: multiclinic-ui
    content: Add branch selector to layout, add branch filtering to views, create branch switching UI
    status: completed
    dependencies:
      - multiclinic-service
---

# Complete Feature Implementation Plan

## Database Schema Changes Required

### Phase 1: Critical Database Changes

#### 1.1 Link Appointments, Visits, and Bills

**Why**: Currently these entities are disconnected. We need foreign keys to establish relationships and enable workflow integration.**Changes Needed**:

- Add `AppointmentId` FK to `Visits` table (nullable - visits can exist without appointments)
- Add `VisitId` FK to `Bills` table (nullable - bills can be created from appointments directly)
- Add `AppointmentId` FK to `Bills` table (nullable - bills can be created from visits)

#### 1.2 Enhance Bill Model

**Why**: Current Bill model uses string for TotalCost and only has IsPaid boolean. We need proper decimal types, bill statuses, payment methods, and insurance tracking.**Changes Needed**:

- Change `TotalCost` from `nchar(10)` to `decimal(18,2)`
- Add `BillNumber` (unique identifier)
- Add `BillStatusId` FK (instead of just IsPaid boolean)
- Add `DueDate`
- Add `InsuranceCoverageAmount` and `PatientPayAmount` for insurance calculations
- Add `PaymentMethodId` FK for payment method tracking

#### 1.3 Enhance Visit Model

**Why**: Need to track visit types and link to appointments properly.**Changes Needed**:

- Add `AppointmentId` FK (nullable)
- Add `VisitTypeId` FK (Initial, Follow-up, Emergency, etc.)

#### 1.4 Create Supporting Tables

**Why**: Need reference data for bill statuses, payment methods, visit types, etc.**New Tables Needed**:

- `BillStatuses` (Pending, Partial, Paid, Cancelled, Refunded)
- `PaymentMethods` (Cash, Card, BankTransfer, Insurance, etc.)
- `VisitTypes` (Initial, Follow-up, Emergency, Consultation, etc.)

### Phase 2: High Priority Database Changes

#### 2.1 Notification System Tables

**Why**: Need to track notifications sent, templates, and patient preferences.**New Tables Needed**:

- `NotificationLogs` (track all notifications sent)
- `NotificationTemplates` (email/SMS templates)
- `PatientNotificationPreferences` (patient communication preferences)

#### 2.2 Audit Log Table

**Why**: Need centralized audit trail for compliance and troubleshooting. Using C# EF Core interceptors instead of SQL triggers for better debugging and maintainability.**New Table Needed**:

- `AuditLogs` (entity type, entity ID, action, old values JSON, new values JSON, user ID, timestamp)

**Implementation Approach**:

- EF Core `SaveChangesInterceptor` will automatically capture entity changes
- `AuditService` will be called from interceptors and service methods
- All changes logged in C# code, making debugging easier
- No SQL triggers needed

### Phase 3: Medium Priority Database Changes

#### 3.1 Patient Medical History Tables

**Why**: Need structured storage for allergies, medications, and family history.**New Tables Needed**:

- `PatientAllergies` (allergy name, severity, reaction, date discovered)
- `PatientMedications` (medication name, dosage, frequency, start date, end date)
- `PatientFamilyHistory` (condition, relationship, notes)

#### 3.2 Advanced Appointment Features Tables

**Why**: Need waitlist, recurring appointments, and no-show tracking.**New Tables Needed**:

- `Waitlist` (patient, service, preferred dates/times, priority, status)
- `AppointmentRecurrences` (recurring pattern, frequency, end date)
- `NoShowReasons` (reason code, description)

#### 3.3 Employee Scheduling Tables

**Why**: Need time-off management and better availability tracking.**New Tables Needed**:

- `EmployeeTimeOff` (employee, start date, end date, reason, approved by)
- `AvailabilityExceptions` (one-time changes to recurring availability)

### Phase 4: Nice to Have Database Changes

#### 4.1 Multi-Clinic Support

**Why**: Add clinic branch context to key entities.**Changes Needed**:

- Add `ClinicBranchId` FK to Appointments, Visits, Bills (if multi-branch needed)

#### 4.2 Document Management Enhancement

**Why**: Better categorization and metadata for documents.**Changes Needed**:

- Add `DocumentTypeId` FK to PatientDocuments
- Create `DocumentTypes` table (Prescription, Lab Result, X-Ray, etc.)

## Implementation Todos

### PHASE 1: CRITICAL FEATURES

#### Feature 1: Billing & Payment Management

**Database Changes**:

1. Create SQL script: `01_Billing_Database_Changes.sql`

- Create BillStatuses table
- Create PaymentMethods table
- Alter Bills table (change TotalCost to decimal, add new columns)
- Create indexes

**Backend Implementation**:

2. Update `Bill.cs` model with new properties
3. Create `BillStatus.cs` model
4. Create `PaymentMethod.cs` model
5. Update `ClinicDataContext.cs` with new DbSets and configurations
6. Create `BillingService.cs` in Services layer

- Calculate insurance coverage
- Generate bill from appointment/visit
- Calculate outstanding balance
- Validate payment amounts

7. Create `BillController.cs` with full CRUD

- Index (with filters: patient, status, date range)
- Details
- Create (from appointment/visit or standalone)
- Edit
- Delete (soft delete)
- GenerateBillNumber action

8. Create `BillPaymentController.cs`

- Record payment (full or partial)
- View payment history
- Refund payment
- Print receipt

9. Create ViewModels:

- `BillViewModel.cs`
- `BillCreateViewModel.cs`
- `BillPaymentViewModel.cs`
- `BillSummaryViewModel.cs`

**Frontend Implementation**:

10. Create Views/Bill/Index.cshtml (list with filters)
11. Create Views/Bill/Details.cshtml (show bill details, payments, balance)
12. Create Views/Bill/Create.cshtml (form with patient/service selection)
13. Create Views/Bill/Edit.cshtml
14. Create Views/BillPayment/Create.cshtml (payment form)
15. Create Views/BillPayment/Receipt.cshtml (printable receipt)
16. Add billing menu items to navigation
17. Create bill generation action from Appointment/Visit details pages

#### Feature 2: Visit Management System

**Database Changes**:

18. Create SQL script: `02_Visit_Database_Changes.sql`

- Create VisitTypes table
- Alter Visits table (add AppointmentId FK, VisitTypeId FK)
- Create indexes

**Backend Implementation**:

19. Update `Visit.cs` model with new properties
20. Create `VisitType.cs` model
21. Update `ClinicDataContext.cs`
22. Create `VisitService.cs` in Services layer

- Create visit from completed appointment
- Link multiple services to visit
- Calculate visit duration
- Generate visit summary

23. Create `VisitController.cs` with full CRUD

- Index (with filters: patient, practitioner, date range)
- Details (show all services, notes, prescriptions)
- Create (standalone or from appointment)
- Edit
- Delete
- PatientHistory (all visits for a patient)

24. Create ViewModels:

- `VisitViewModel.cs`
- `VisitCreateViewModel.cs`
- `VisitDetailsViewModel.cs`
- `PatientVisitHistoryViewModel.cs`

**Frontend Implementation**:

25. Create Views/Visit/Index.cshtml
26. Create Views/Visit/Details.cshtml (show services, notes, prescriptions)
27. Create Views/Visit/Create.cshtml (with service selection)
28. Create Views/Visit/Edit.cshtml
29. Create Views/Visit/PatientHistory.cshtml (timeline view)
30. Add "Create Visit" button on completed appointment details
31. Add visit menu items to navigation

#### Feature 3: Appointment-Visit-Bill Integration

**Database Changes**:

32. Create SQL script: `03_Integration_Database_Changes.sql`

- Add AppointmentId FK to Visits (already in step 18, verify)
- Add VisitId FK to Bills
- Add AppointmentId FK to Bills
- Create indexes for performance

**Backend Implementation**:

33. Create `WorkflowService.cs` in Services layer

- Convert appointment to visit
- Generate bill from visit/appointment
- Validate workflow transitions
- Check appointment completion before visit creation

34. Update `AppointmentController.cs`

- Add "Create Visit" action (only for completed appointments)
- Add "Generate Bill" action
- Add workflow status validation

35. Update `VisitController.cs`

- Add "Generate Bill" action
- Show linked appointment in details

36. Update `BillController.cs`

- Show linked appointment/visit in details
- Auto-populate from visit/appointment when creating

**Frontend Implementation**:

37. Add workflow buttons to Appointment/Details.cshtml

- "Create Visit" (if completed)
- "Generate Bill"

38. Add workflow buttons to Visit/Details.cshtml

- "Generate Bill"

39. Create workflow status indicators
40. Add workflow timeline view

### PHASE 2: HIGH PRIORITY FEATURES

#### Feature 4: Reporting & Analytics

**Database Changes**:

41. Create SQL script: `04_Reporting_Views.sql`

- Create view: `vw_FinancialSummary` (daily/weekly/monthly revenue)
- Create view: `vw_AppointmentAnalytics` (utilization, no-shows, trends)
- Create view: `vw_EmployeeProductivity` (sessions, patients, revenue)
- Create view: `vw_ServicePerformance` (popularity, revenue, utilization)
- Create view: `vw_PatientStatistics` (visit frequency, treatment history)

**Backend Implementation**:

42. Create `ReportService.cs` in Services layer

- Generate financial reports
- Calculate appointment analytics
- Generate employee productivity reports
- Calculate service performance metrics
- Generate patient statistics

43. Create `ReportController.cs`

- FinancialReports (revenue, outstanding, trends)
- AppointmentAnalytics (utilization, no-shows, peak hours)
- EmployeeProductivity (sessions, patient load, revenue)
- ServicePerformance (popularity, revenue)
- PatientStatistics (visit frequency, history)
- ExportToExcel action
- ExportToPdf action

44. Create ViewModels:

- `FinancialReportViewModel.cs`
- `AppointmentAnalyticsViewModel.cs`
- `EmployeeProductivityViewModel.cs`
- `ServicePerformanceViewModel.cs`
- `PatientStatisticsViewModel.cs`

**Frontend Implementation**:

45. Create Views/Report/Index.cshtml (report selection page)
46. Create Views/Report/Financial.cshtml (charts and tables)
47. Create Views/Report/AppointmentAnalytics.cshtml
48. Create Views/Report/EmployeeProductivity.cshtml
49. Create Views/Report/ServicePerformance.cshtml
50. Create Views/Report/PatientStatistics.cshtml
51. Add chart.js or similar for visualizations
52. Add date range picker component
53. Add export buttons (Excel, PDF)
54. Add report menu to navigation

#### Feature 5: Role-Based Access Control

**Database Changes**:

55. No database changes needed (Identity tables exist)

**Backend Implementation**:

56. Create `AuthorizationConstants.cs` (role names: Admin, Doctor, Receptionist, etc.)
57. Create `AuthorizationPolicies.cs` (policy definitions)
58. Update `Program.cs` to register authorization policies
59. Add `[Authorize]` attributes to all controllers
60. Add role-specific authorization:

- Admin: full access
- Doctor: patients, visits, appointments (own), reports
- Receptionist: appointments, patients (view/edit), bills (create/view)

61. Create `RoleManagementController.cs` (admin only)

- Assign roles to users
- View role permissions

62. Create `PermissionService.cs`

- Check user permissions
- Get accessible data based on role

**Frontend Implementation**:

63. Create Views/RoleManagement/Index.cshtml (user-role assignment)
64. Update `_DashboardLayout.cshtml` to show/hide menu items based on roles
65. Add role-based UI elements throughout views
66. Create access denied page enhancements
67. Add role indicators in user profile

#### Feature 6: Notification & Reminder System

**Database Changes**:

68. Create SQL script: `06_Notification_Database_Changes.sql`

- Create NotificationLogs table
- Create NotificationTemplates table
- Create PatientNotificationPreferences table
- Create indexes

**Backend Implementation**:

69. Create `NotificationLog.cs` model
70. Create `NotificationTemplate.cs` model
71. Create `PatientNotificationPreference.cs` model
72. Update `ClinicDataContext.cs`
73. Create `NotificationService.cs` in Services layer

- Send email notifications
- Send SMS notifications (if integrated)
- Schedule reminders
- Process reminder queue
- Log notifications

74. Create `ReminderBackgroundService.cs` (IHostedService)

- Check appointments needing reminders
- Send reminders 24h before
- Update ReminderSent flag

75. Create `NotificationController.cs` (admin)

- Manage templates
- View notification logs
- Resend notifications

76. Update `AppointmentController.cs`

- Add manual reminder send action

77. Register background service in `Program.cs`

**Frontend Implementation**:

78. Create Views/Notification/Templates.cshtml (manage templates)
79. Create Views/Notification/Logs.cshtml (view sent notifications)
80. Add notification preferences to Patient/Edit.cshtml
81. Add "Send Reminder" button to Appointment/Details.cshtml
82. Create email template views (Razor views for emails)

### PHASE 3: MEDIUM PRIORITY FEATURES

#### Feature 7: Patient Document Management

**Database Changes**:

83. Create SQL script: `07_Document_Database_Changes.sql`

- Create DocumentTypes table
- Alter PatientDocuments table (add DocumentTypeId, FileSize, MimeType)
- Create indexes

**Backend Implementation**:

84. Update `PatientDocument.cs` model
85. Create `DocumentType.cs` model
86. Update `ClinicDataContext.cs`
87. Create `FileStorageService.cs` in Services layer

- Upload files (local storage or cloud)
- Delete files
- Generate secure download URLs
- Validate file types and sizes

88. Create `PatientDocumentController.cs`

- Index (list patient documents)
- Upload (with file validation)
- Download (with security check)
- Delete
- Preview (for images/PDFs)

89. Create ViewModels:

- `PatientDocumentViewModel.cs`
- `DocumentUploadViewModel.cs`

**Frontend Implementation**:

90. Create Views/PatientDocument/Index.cshtml (document list)
91. Create Views/PatientDocument/Upload.cshtml (file upload form)
92. Add document section to Patient/Details.cshtml
93. Add document upload to Patient/Edit.cshtml
94. Create document preview modal
95. Add file type icons
96. Add download buttons

#### Feature 8: Advanced Appointment Features

**Database Changes**:

97. Create SQL script: `08_Advanced_Appointment_Database_Changes.sql`

- Create Waitlist table
- Create AppointmentRecurrences table
- Create NoShowReasons table
- Add NoShowReasonId FK to Appointments
- Create indexes

**Backend Implementation**:

98. Create `Waitlist.cs` model
99. Create `AppointmentRecurrence.cs` model
100. Create `NoShowReason.cs` model
101. Update `Appointment.cs` model
102. Update `ClinicDataContext.cs`
103. Create `AppointmentService.cs` in Services layer

    - Check room availability
    - Detect conflicts
    - Create recurring appointments
    - Manage waitlist
    - Handle no-shows

104. Update `AppointmentController.cs`

    - Add calendar view action (monthly/weekly)
    - Add create recurring action
    - Add waitlist management actions
    - Add reschedule action
    - Add no-show tracking

105. Create `WaitlistController.cs`

    - Add to waitlist
    - Remove from waitlist
    - Auto-book from waitlist

106. Create ViewModels:

    - `CalendarViewModel.cs`
    - `RecurringAppointmentViewModel.cs`
    - `WaitlistViewModel.cs`

**Frontend Implementation**:

107. Create Views/Appointment/Calendar.cshtml (monthly calendar view)
108. Create Views/Appointment/Weekly.cshtml (weekly view)
109. Create Views/Appointment/CreateRecurring.cshtml
110. Create Views/Waitlist/Index.cshtml
111. Add calendar navigation to appointment menu
112. Add conflict detection warnings
113. Add waitlist management UI
114. Add no-show reason selection

#### Feature 9: Patient Medical History View

**Database Changes**:

115. Create SQL script: `09_Medical_History_Database_Changes.sql`

    - Create PatientAllergies table
    - Create PatientMedications table
    - Create PatientFamilyHistory table
    - Create indexes

**Backend Implementation**:

116. Create `PatientAllergy.cs` model
117. Create `PatientMedication.cs` model
118. Create `PatientFamilyHistory.cs` model
119. Update `ClinicDataContext.cs`
120. Create `MedicalHistoryService.cs` in Services layer

    - Aggregate patient timeline
    - Calculate visit frequency
    - Track treatment progress

121. Update `PatientController.cs`

    - Add MedicalHistory action (timeline view)
    - Add Allergies CRUD actions
    - Add Medications CRUD actions
    - Add FamilyHistory CRUD actions

122. Create ViewModels:

    - `PatientTimelineViewModel.cs`
    - `MedicalHistorySummaryViewModel.cs`

**Frontend Implementation**:

123. Create Views/Patient/MedicalHistory.cshtml (timeline view)
124. Create Views/Patient/Allergies.cshtml
125. Create Views/Patient/Medications.cshtml
126. Create Views/Patient/FamilyHistory.cshtml
127. Add medical history tab to Patient/Details.cshtml
128. Create timeline visualization component
129. Add medical history summary widget

#### Feature 10: Search & Advanced Filtering

**Database Changes**:

130. Create SQL script: `10_Search_Database_Changes.sql`

    - Create full-text indexes on key search fields
    - Create filtered views for common searches

**Backend Implementation**:

131. Create `SearchService.cs` in Services layer

    - Global search across entities
    - Advanced filtering logic
    - Saved filter management

132. Create `SearchController.cs`

    - GlobalSearch action
    - AdvancedFilter action
    - SaveFilter action
    - LoadSavedFilters action

133. Create ViewModels:

    - `GlobalSearchViewModel.cs`
    - `AdvancedFilterViewModel.cs`
    - `SavedFilterViewModel.cs`

**Frontend Implementation**:

134. Create Views/Search/Index.cshtml (global search page)
135. Create Views/Search/Results.cshtml (search results)
136. Add global search bar to layout
137. Add advanced filter panels to list views
138. Add save filter functionality
139. Add quick search to all relevant pages
140. Create filter presets dropdown

### PHASE 4: NICE TO HAVE FEATURES

#### Feature 11: Dashboard Enhancements

**Backend Implementation**:

141. Update `HomeController.cs` Dashboard action

    - Add revenue metrics
    - Add appointment trends
    - Add employee performance widgets
    - Add pending payments alert

142. Create `DashboardService.cs`

    - Calculate dashboard metrics
    - Get upcoming appointments
    - Get pending payments
    - Get employee performance data

143. Update `DashboardViewModel.cs`

    - Add revenue properties
    - Add trend data
    - Add widget data

**Frontend Implementation**:

144. Update Views/Home/Dashboard.cshtml

    - Add revenue charts
    - Add appointment trend charts
    - Add employee performance widgets
    - Add pending payments alert
    - Add quick actions panel

145. Add chart.js integration
146. Create dashboard widget components
147. Add dashboard customization options

#### Feature 12: Audit Log Viewing

**Database Changes**:

148. Create SQL script: `12_AuditLog_Database_Changes.sql`

    - Create AuditLogs table (EntityType, EntityId, Action, OldValues, NewValues, UserId, Timestamp)
    - Create indexes for performance (EntityType, EntityId, UserId, Timestamp)
    - NO TRIGGERS - All logging will be done via C# code

**Backend Implementation**:

149. Create `AuditLog.cs` model
150. Update `ClinicDataContext.cs` with AuditLogs DbSet
151. Create `AuditService.cs` in Services layer

    - LogEntityChange method (called explicitly from services/controllers)
    - LogCreate, LogUpdate, LogDelete helper methods
    - Query audit logs with filters
    - Export audit logs
    - Serialize old/new values to JSON

152. Create `AuditLogInterceptor.cs` (EF Core SaveChanges interceptor)

    - Override SaveChangesAsync to intercept entity changes
    - Detect added/modified/deleted entities
    - Automatically log changes without manual calls
    - Get current user from HttpContext
    - Serialize entity state changes

153. Create `AuditLogController.cs` (admin only)

    - Index (with filters: entity type, entity ID, user, date range)
    - Details (show full change details)
    - Export (to Excel/CSV)

154. Update all service methods to use AuditService

    - Call AuditService.LogEntityChange in Create/Update/Delete operations
    - Pass old and new entity states
    - Include user context

155. Register AuditLogInterceptor in `Program.cs`

    - Add interceptor to DbContext configuration
    - Ensure HttpContext access is available

156. Create ViewModels:

    - `AuditLogViewModel.cs`
    - `AuditLogFilterViewModel.cs`
    - `AuditLogDetailsViewModel.cs`

**Frontend Implementation**:

155. Create Views/AuditLog/Index.cshtml
156. Create Views/AuditLog/Details.cshtml
157. Add audit log menu (admin only)
158. Add audit trail links to entity details pages

#### Feature 13: Data Export & Import

**Backend Implementation**:

159. Create `ExportService.cs`

    - Export to Excel
    - Export to CSV
    - Export to PDF

160. Create `ImportService.cs`

    - Import patients from CSV
    - Validate import data
    - Bulk import

161. Update controllers with export actions
162. Create `ImportController.cs`

    - Import patients
    - Import appointments
    - Validate import file
    - Preview import

**Frontend Implementation**:

163. Add export buttons to list views
164. Create Views/Import/Index.cshtml
165. Create Views/Import/Preview.cshtml
166. Add file upload for imports
167. Add export format selection

#### Feature 14: API Endpoints

**Backend Implementation**:

168. Create `Api` folder structure
169. Create API controllers:

    - `Api/PatientsController.cs`
    - `Api/AppointmentsController.cs`
    - `Api/VisitsController.cs`
    - `Api/BillsController.cs`

170. Configure JWT authentication
171. Create API models/DTOs
172. Add API versioning
173. Add Swagger/OpenAPI documentation
174. Create API authentication service

**Frontend Implementation**:

175. Create API documentation page
176. Add API key management (if needed)

#### Feature 15: Multi-Clinic Features

**Database Changes**:

177. Create SQL script: `15_MultiClinic_Database_Changes.sql`

    - Add ClinicBranchId FK to Appointments
    - Add ClinicBranchId FK to Visits
    - Add ClinicBranchId FK to Bills
    - Create indexes

**Backend Implementation**:

178. Update models with ClinicBranchId
179. Create `ClinicBranchService.cs`

    - Filter data by branch
    - Switch branch context

180. Update controllers to filter by branch
181. Create branch switching middleware

**Frontend Implementation**:

182. Add branch selector to layout
183. Add branch filtering to views
184. Create branch switching UI

## SQL Scripts Summary

All SQL scripts will be created in `DAL/Scripts/Implementation/` folder:

1. `01_Billing_Database_Changes.sql` - Bill enhancements, statuses, payment methods
2. `02_Visit_Database_Changes.sql` - Visit enhancements, visit types
3. `03_Integration_Database_Changes.sql` - Foreign keys linking entities
4. `04_Reporting_Views.sql` - Reporting views
5. `06_Notification_Database_Changes.sql` - Notification tables
6. `07_Document_Database_Changes.sql` - Document type enhancements
7. `08_Advanced_Appointment_Database_Changes.sql` - Waitlist, recurrences, no-shows
8. `09_Medical_History_Database_Changes.sql` - Allergies, medications, family history