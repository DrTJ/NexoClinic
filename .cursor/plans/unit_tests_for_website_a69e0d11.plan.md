---
name: Unit Tests for Website
overview: Create comprehensive unit and integration tests for all controllers and services in the RoyaClinic Website project using xUnit, Moq, and in-memory database for integration tests.
todos:
  - id: setup-test-project
    content: Create test project structure, install NuGet packages (xUnit, Moq, FluentAssertions, EF Core InMemory), and set up project references
    status: completed
  - id: create-test-helpers
    content: "Create test helper classes: TestDataBuilder, DbContextFactory, ControllerTestHelpers for reusable test infrastructure"
    status: completed
    dependencies:
      - setup-test-project
  - id: test-appointment-service
    content: Create comprehensive unit tests for AppointmentService (availability checks, conflict detection, recurring appointments, waitlist, rescheduling)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-billing-service
    content: Create unit tests for BillingService (insurance calculations, bill generation, payment processing, status updates)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-workflow-service
    content: Create unit tests for WorkflowService (appointment-to-visit conversion, bill generation workflows, validation logic)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-notification-service
    content: Create unit tests for NotificationService (sending notifications, reminders, preference checking, batch processing)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-email-service
    content: Create unit tests for EmailService (email sending, SMTP configuration handling, error scenarios, HTML email formatting)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-remaining-services
    content: Create unit tests for remaining 13 services (AuditService, ClinicBranchService, DashboardService, ExportService, etc.)
    status: completed
    dependencies:
      - test-appointment-service
      - test-billing-service
      - test-workflow-service
      - test-notification-service
      - test-email-service
  - id: test-account-controller
    content: Create unit tests for AccountController (login, register, logout, access denied, forgot password, reset password scenarios)
    status: completed
    dependencies:
      - create-test-helpers
      - test-email-service
  - id: test-patient-controller
    content: Create unit tests for PatientController (CRUD operations, medical history, allergies, medications, family history, export)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-appointment-controller
    content: Create unit tests for AppointmentController (CRUD, calendar, recurring appointments, rescheduling, waitlist, workflow actions)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-api-controllers
    content: Create unit tests for all 5 API controllers (AuthController, AppointmentsController, PatientsController, BillsController, VisitsController)
    status: completed
    dependencies:
      - create-test-helpers
  - id: test-remaining-mvc-controllers
    content: Create unit tests for remaining 29 MVC controllers (BillController, VisitController, EmployeeController, etc.)
    status: completed
    dependencies:
      - test-account-controller
      - test-patient-controller
      - test-appointment-controller
  - id: test-helpers-filters
    content: Create unit tests for helper classes (DateTimeExtensions, PersianDateHelper, EmployeePositions) and filters (ExcludeNavigationPropertiesAttribute)
    status: completed
    dependencies:
      - create-test-helpers
  - id: create-integration-tests
    content: Create integration tests for critical workflows (Appointment→Visit→Bill, authentication flows including password reset, end-to-end scenarios) using in-memory database
    status: completed
    dependencies:
      - test-remaining-services
      - test-remaining-mvc-controllers
---

# Unit Test

Implementation Plan for RoyaClinic Website

## Overview

This plan covers creating comprehensive unit and integration tests for all controllers (32 MVC + 5 API) and services (18) in the Website project. Tests will use xUnit framework, Moq for mocking, and in-memory database for integration tests.

## Test Project Structure

### Test Project Setup

- Create `RoyaClinic.Website.Tests` project (xUnit)
- Add project references to `RoyaClinic.Website` and `RoyaClinic.DAL`
- Install NuGet packages:
- `xunit` and `xunit.runner.visualstudio`
- `Moq`
- `Microsoft.EntityFrameworkCore.InMemory` (for integration tests)
- `Microsoft.AspNetCore.Mvc.Testing` (for integration tests)
- `FluentAssertions` (for better assertions)

### Test Organization

```javascript
RoyaClinic.Website.Tests/
├── Controllers/
│   ├── MVC/
│   │   ├── AccountControllerTests.cs
│   │   ├── AppointmentControllerTests.cs
│   │   ├── PatientControllerTests.cs
│   │   └── [29 more controller test files]
│   └── Api/
│       ├── AuthControllerTests.cs
│       ├── AppointmentsControllerTests.cs
│       ├── PatientsControllerTests.cs
│       ├── BillsControllerTests.cs
│       └── VisitsControllerTests.cs
├── Services/
│   ├── AppointmentServiceTests.cs
│   ├── NotificationServiceTests.cs
│   ├── WorkflowServiceTests.cs
│   ├── BillingServiceTests.cs
│   ├── EmailServiceTests.cs
│   └── [13 more service test files]
├── Helpers/
│   ├── DateTimeExtensionsTests.cs
│   ├── PersianDateHelperTests.cs
│   └── EmployeePositionsTests.cs
├── Filters/
│   └── ExcludeNavigationPropertiesAttributeTests.cs
├── Integration/
│   ├── Controllers/
│   │   └── [Integration tests for critical controllers]
│   └── Services/
│       └── [Integration tests for critical services]
└── TestHelpers/
    ├── TestDataBuilder.cs
    ├── DbContextFactory.cs
    └── ControllerTestHelpers.cs
```



## Testing Strategy

### Unit Tests (with Mocking)

- **Controllers**: Mock all dependencies (DbContext, Services, UserManager, etc.)
- **Services**: Mock DbContext and dependent services
- Test all action methods, error handling, authorization, and validation

### Integration Tests (with In-Memory Database)

- Test critical workflows end-to-end
- Test database operations with real EF Core behavior
- Test authentication/authorization flows

## Test Coverage by Component

### 1. MVC Controllers (32 controllers)

#### AccountController

- `Login` (GET/POST) - success, invalid credentials, model validation
- `Register` (GET/POST) - success, validation errors, user creation failures
- `Logout` - sign out functionality
- `AccessDenied` - access denied view
- `ForgotPassword` (GET/POST) - password reset request, email sending, user not found scenarios
- `ForgotPasswordConfirmation` - confirmation view
- `ResetPassword` (GET/POST) - password reset with token validation, invalid token, expired token, success scenarios
- `ResetPasswordConfirmation` - reset confirmation view

#### AppointmentController

- `Index` - filtering, searching, pagination
- `Details` - appointment retrieval, not found scenarios
- `Create` (GET/POST) - form display, successful creation, validation errors
- `Edit` (GET/POST) - update scenarios, concurrency handling
- `Delete` - soft delete functionality
- `Cancel` - appointment cancellation
- `Complete` - appointment completion
- `CreateVisit` - workflow conversion
- `GenerateBill` - bill generation workflow
- `Calendar` - calendar view with date filtering
- `CreateRecurring` - recurring appointment creation
- `Reschedule` - appointment rescheduling with conflict detection
- `MarkNoShow` - no-show marking
- `AddToWaitlist` - waitlist functionality
- `Export` - Excel, CSV, PDF export

#### PatientController

- `Index` - patient listing with filters
- `Details` - patient details view
- `Create` (GET/POST) - patient creation
- `Edit` (GET/POST) - patient updates
- `Delete` - soft delete
- `Export` - export functionality
- `GetCitiesByState` - AJAX endpoint
- `MedicalHistory` - medical history display
- `Allergies` - allergy management (CRUD)
- `Medications` - medication management (CRUD)
- `FamilyHistory` - family history management (CRUD)

#### Remaining 29 MVC Controllers

Similar patterns for:

- AppointmentStatusController
- AuditLogController
- AvailabilityPatternController
- BankAccountController
- BillController
- BillPaymentController
- CityController
- ClinicBranchController
- ClinicController
- ComplementaryInsuranceController
- DepartmentController
- EmployeeController
- GenderController
- HomeController
- ImportController
- InsuranceController
- InsuranceTypeController
- NotificationController
- PatientDocumentController
- PositionController
- ReportController
- RoleManagementController
- RoomController
- RoomTypeController
- SearchController
- ServiceController
- StateController
- VisitController
- WaitlistController

### 2. API Controllers (5 controllers)

#### AuthController

- `Login` - JWT token generation, invalid credentials
- `ValidateToken` - token validation

#### AppointmentsController

- `GetAppointments` - filtering, pagination
- `GetAppointment` - single appointment retrieval
- `CreateAppointment` - appointment creation via API
- `UpdateAppointment` - appointment updates
- `DeleteAppointment` - appointment deletion
- Authorization checks

#### PatientsController

- `GetPatients` - listing with search and pagination
- `GetPatient` - single patient retrieval
- `CreatePatient` - patient creation
- `UpdatePatient` - patient updates
- `DeletePatient` - patient deletion

#### BillsController

- `GetBills` - bill listing with filters
- `GetBill` - single bill retrieval
- `CreateBill` - bill creation
- `RecordPayment` - payment recording

#### VisitsController

- `GetVisits` - visit listing
- `GetVisit` - single visit retrieval
- `CreateVisit` - visit creation

### 3. Services (17 services)

#### AppointmentService

- `IsRoomAvailable` - room availability checking
- `IsEmployeeAvailable` - employee availability checking
- `DetectConflicts` - conflict detection logic
- `CreateRecurringAppointments` - recurring appointment creation
- `AddToWaitlist` - waitlist management
- `ProcessWaitlist` - waitlist processing
- `MarkAsNoShow` - no-show handling
- `RescheduleAppointment` - rescheduling with conflict checks
- `GetAvailableTimeSlots` - time slot calculation
- `GetAvailableRooms` - room availability

#### NotificationService

- `SendNotificationAsync` - notification sending
- `SendAppointmentReminderAsync` - reminder sending
- `SendVisitReminderAsync` - visit reminders
- `SendPaymentReminderAsync` - payment reminders
- `ProcessPendingNotificationsAsync` - batch processing
- `ProcessNotificationAsync` - individual notification processing
- Email/SMS/Push notification methods
- Patient preference checking

#### WorkflowService

- `ConvertAppointmentToVisit` - workflow conversion
- `GenerateBillFromAppointment` - bill generation from appointment
- `GenerateBillFromVisit` - bill generation from visit
- `ValidateAppointmentForVisit` - validation logic
- `ValidateVisitForBill` - bill validation
- `GetAppointmentWorkflowActions` - workflow state
- `GetVisitWorkflowActions` - visit workflow state
- `GetAppointmentWorkflowStatus` - complete status

#### BillingService

- `CalculateInsuranceCoverage` - insurance calculations
- `GenerateBillFromAppointment` - bill generation
- `GenerateBillFromVisit` - visit-based billing
- `CalculateOutstandingBalance` - balance calculations
- `ValidatePaymentAmount` - payment validation
- `RecordPayment` - payment recording
- `GenerateBillNumber` - bill number generation
- `UpdateBillStatus` - status updates
- `GetBillSummary` - summary calculations

#### EmailService

- `SendEmailAsync` - successful email sending with configured SMTP
- SMTP configuration missing (development mode) - should log and return true
- SMTP connection errors - should catch and log exceptions
- Invalid email addresses - validation handling
- HTML email formatting - proper HTML body encoding
- SSL/TLS configuration - EnableSsl setting
- From email/name configuration - default values when not configured
- Multiple recipients (if supported)

#### Remaining 13 Services

- AuditService
- ClinicBranchService
- DashboardService
- ExportService
- FileStorageService
- ImportService
- MedicalHistoryService
- PermissionService
- ReminderBackgroundService
- ReportService
- SearchService
- VisitService
- ApiAuthService

### 4. Helpers (3 files)

- `DateTimeExtensions` - date/time extension methods
- `PersianDateHelper` - Persian calendar conversions
- `EmployeePositions` - position-related helpers

### 5. Filters (1 file)

- `ExcludeNavigationPropertiesAttribute` - JSON serialization filtering

## Test Implementation Details

### Common Test Patterns

#### Controller Tests

```csharp
// Example structure
public class PatientControllerTests
{
    private Mock<ClinicDataContext> _mockContext;
    private Mock<MedicalHistoryService> _mockMedicalHistoryService;
    private PatientController _controller;
    
    [Fact]
    public async Task Index_ReturnsViewWithPatients()
    {
        // Arrange
        // Act
        // Assert
    }
}
```



#### Service Tests

```csharp
// Example structure
public class AppointmentServiceTests
{
    private Mock<ClinicDataContext> _mockContext;
    private Mock<AuditService> _mockAuditService;
    private AppointmentService _service;
    
    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenRoomIsFree()
    {
        // Arrange
        // Act
        // Assert
    }
}
```



### Integration Test Setup

- Use `Microsoft.EntityFrameworkCore.InMemory` for database
- Create test database factory
- Seed test data for integration scenarios
- Test complete workflows (e.g., Appointment → Visit → Bill)
- Test authentication flows (login, registration, password reset end-to-end)

### Test Data Builders

Create builder pattern for test data:

- `PatientBuilder`
- `AppointmentBuilder`
- `BillBuilder`
- `VisitBuilder`
- etc.

## Implementation Order

1. **Phase 1: Test Infrastructure**

- Create test project
- Set up test helpers and builders
- Configure in-memory database

2. **Phase 2: Service Tests** (Core business logic)

- AppointmentService
- BillingService
- WorkflowService
- NotificationService
- EmailService

3. **Phase 3: Controller Tests** (MVC)

- AccountController
- PatientController
- AppointmentController
- BillController

4. **Phase 4: API Controller Tests**

- All 5 API controllers

5. **Phase 5: Remaining Components**

- Remaining MVC controllers
- Remaining services
- Helpers and filters

6. **Phase 6: Integration Tests**

- Critical workflows (Appointment → Visit → Bill)
- Authentication flows (login, registration, password reset)
- End-to-end scenarios

## Key Files to Create

1. `RoyaClinic.Website.Tests/RoyaClinic.Website.Tests.csproj`