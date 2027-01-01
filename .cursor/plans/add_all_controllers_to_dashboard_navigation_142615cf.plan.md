---
name: Add All Controllers to Dashboard Navigation
overview: Add navigation links for all missing controllers in the Dashboard sidebar menu, fix duplicate entries, and update placeholder links in the Reports section to point to actual ReportController actions.
todos:
  - id: add-waitlist-link
    content: Add WaitlistController navigation link after VisitController with appropriate icon and Persian label
    status: completed
  - id: add-complementary-insurance-link
    content: Add ComplementaryInsuranceController navigation link after InsuranceTypeController
    status: completed
  - id: add-import-link
    content: Add ImportController navigation link in Admin section with proper authorization check
    status: completed
  - id: add-notification-link
    content: Add NotificationController navigation link in Admin section with proper authorization check
    status: completed
  - id: fix-reports-links
    content: Update Reports section placeholder links to point to actual ReportController actions (PatientStatistics, Financial, AppointmentAnalytics)
    status: completed
  - id: remove-duplicate-clinicbranch
    content: Remove duplicate ClinicBranch navigation entry (keep the first one, remove the second)
    status: completed
---

# Add All

Controllers to Dashboard Navigation

## Overview

The Dashboard sidebar navigation (`_DashboardLayout.cshtml`) is missing links to several controllers. This plan will add all missing controllers while respecting authorization policies and organizing them logically.

## Current Status

### Controllers Already in Navigation

- Home (Dashboard), Search, Patient, Appointment, Visit, AvailabilityPattern, AppointmentStatus
- Bill, BillPayment, Department, Service, Room, RoomType, Gender, Insurance, InsuranceType
- State, City, ClinicBranch, Position, BankAccount
- Employee, RoleManagement, AuditLog (Admin only)

### Missing Controllers

1. **WaitlistController** - No authorization (accessible to all authenticated users)
2. **ComplementaryInsuranceController** - No authorization (accessible to all authenticated users)
3. **ImportController** - AdminOnlyPolicy
4. **NotificationController** - AdminOnlyPolicy
5. **ReportController** - ClinicStaffPolicy (has section but placeholder links)
6. **PatientDocumentController** - ClinicStaffPolicy (special case: requires patientId, typically accessed from Patient details page)

### Issues Found

- **ClinicBranch** appears twice in navigation (lines 352 and 458)
- **Reports section** (lines 396-424) has placeholder links (`href="#"`) instead of actual ReportController actions
- **ClinicController** is commented out (lines 329-336) - decision needed on whether to include

## Implementation Plan

### 1. Add WaitlistController Link

- **Location**: After VisitController link (around line 258)
- **Icon**: `fas fa-list-alt` or `fas fa-clock`
- **Persian Label**: "لیست انتظار"
- **Authorization**: None (accessible to all authenticated users)

### 2. Add ComplementaryInsuranceController Link

- **Location**: After InsuranceTypeController link (around line 328)
- **Icon**: `fas fa-shield-alt` or `fas fa-plus-circle`
- **Persian Label**: "بیمه‌های تکمیلی"
- **Authorization**: None (accessible to all authenticated users)

### 3. Add ImportController Link (Admin Only)

- **Location**: Inside Admin section (after AuditLog, around line 240)
- **Icon**: `fas fa-file-import` or `fas fa-upload`
- **Persian Label**: "واردات داده"
- **Authorization**: Wrap in `@if (User.IsInRole("Admin"))`

### 4. Add NotificationController Link (Admin Only)

- **Location**: Inside Admin section (after ImportController)
- **Icon**: `fas fa-bell` or `fas fa-envelope`
- **Persian Label**: "اعلان‌ها"
- **Authorization**: Wrap in `@if (User.IsInRole("Admin"))`

### 5. Fix Reports Section Links

- **Location**: Lines 396-424
- **Update placeholder links** to point to actual ReportController actions:
- "آمار بیماران" → `@Url.Action("PatientStatistics", "Report")`
- "گزارش‌های مالی" → `@Url.Action("Financial", "Report")`
- "تحلیل نوبت‌ها" → `@Url.Action("AppointmentAnalytics", "Report")`
- **Add additional report links** if needed:
- Employee Productivity
- Service Performance

### 6. Remove Duplicate ClinicBranch Entry

- **Location**: Remove the duplicate at line 457-462 (keep the one at line 352)

### 7. Handle PatientDocumentController

- **Note**: This controller requires a `patientId` parameter, so it's typically accessed from Patient details page
- **Decision**: Do not add direct link to Index (requires patientId)
- **Alternative**: Ensure Patient details page has proper link to documents

### 8. Optional: Uncomment ClinicController

- **Location**: Lines 329-336
- **Decision**: Ask user if ClinicController should be accessible (currently commented out)

## File to Modify

- [`Website/Views/Shared/_DashboardLayout.cshtml`](Website/Views/Shared/_DashboardLayout.cshtml) - Main navigation sidebar

## Implementation Details

### Navigation Structure

The sidebar uses AdminLTE navigation structure with:

- Top-level items for main controllers
- Nested treeview menus for grouped items (Financial, Reports, Settings)
- Role-based visibility using `@if (User.IsInRole("Admin"))`

### Icon Selection

Use Font Awesome icons consistent with existing patterns:

- Waitlist: `fas fa-list-alt`
- ComplementaryInsurance: `fas fa-shield-alt` (or `fas fa-plus-circle`)
- Import: `fas fa-file-import`