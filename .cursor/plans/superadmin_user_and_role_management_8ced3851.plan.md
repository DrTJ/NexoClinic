---
name: SuperAdmin User and Role Management
overview: Create a comprehensive user and role management system for SuperAdmin users, allowing them to manage all users, roles, and related objects (claims, tokens, logins) from the Dashboard menus.
todos: []
---

# SuperAdmin User and Role

Management

## Overview

This plan implements a comprehensive user and role management system for SuperAdmin users, allowing them to manage all users, roles, and related objects (user claims, role claims, user tokens, user logins) from the Dashboard menus.

## Current State

- `RoleManagementController` exists with basic user/role management but is restricted to Admin role
- Dashboard has a "مدیریت نقش‌ها" (Role Management) menu item for Admin users
- Authorization uses `AdminRole` constant, no SuperAdmin role exists
- User management includes: list users, create users, edit roles, delete users
- Missing: role CRUD operations, user/role claims management, user tokens/logins management

## Implementation Plan

### 1. Authorization Infrastructure

**Files to modify:**

- [`Website/Authorization/AuthorizationConstants.cs`](Website/Authorization/AuthorizationConstants.cs) - Add SuperAdmin role constant
- [`Website/Authorization/AuthorizationPolicies.cs`](Website/Authorization/AuthorizationPolicies.cs) - Add SuperAdmin policy

**Changes:**

- Add `SuperAdminRole = "SuperAdmin"` constant
- Add `SuperAdminOnlyPolicy` that requires SuperAdmin role
- Add `SuperAdminOrAdminPolicy` for operations accessible to both SuperAdmin and Admin

### 2. Enhanced User Management Controller

**File to enhance:**

- [`Website/Controllers/RoleManagementController.cs`](Website/Controllers/RoleManagementController.cs) - Enhance existing controller

**New functionality:**

- Change authorization from `AdminOnlyPolicy` to `SuperAdminOrAdminPolicy`
- Add full user CRUD operations (currently missing direct user edit - only role editing exists)
- Add user details view showing all related data
- Add user claims management (list, add, edit, delete)
- Add user tokens management (list, delete)
- Add user logins management (list, remove external logins)
- Add password reset functionality for admins
- Add user lockout management

### 3. Role Management Controller

**New file to create:**

- [`Website/Controllers/RoleController.cs`](Website/Controllers/RoleController.cs) - New controller for role CRUD

**Functionality:**

- List all roles (Index)
- Create new roles (Create)
- Edit role details (Edit)
- Delete roles (Delete) - with safety checks
- Manage role claims (list, add, edit, delete)
- View users in each role

### 4. View Models

**File to enhance:**

- [`Website/Models/UserRoleViewModel.cs`](Website/Models/UserRoleViewModel.cs) - Add new view models

**New models needed:**

- `UserDetailsViewModel` - Complete user information with all related data
- `UserClaimViewModel` - For managing user claims
- `RoleViewModel` - For role listing and details
- `RoleDetailsViewModel` - Role with claims and users
- `RoleClaimViewModel` - For managing role claims
- `UserTokenViewModel` - For displaying user tokens
- `UserLoginViewModel` - For displaying external logins

### 5. Views

**Files to create/enhance:**

- [`Website/Views/RoleManagement/Details.cshtml`](Website/Views/RoleManagement/Details.cshtml) - User details view
- [`Website/Views/RoleManagement/EditUser.cshtml`](Website/Views/RoleManagement/EditUser.cshtml) - Edit user information
- [`Website/Views/RoleManagement/ManageClaims.cshtml`](Website/Views/RoleManagement/ManageClaims.cshtml) - Manage user claims
- [`Website/Views/Role/Index.cshtml`](Website/Views/Role/Index.cshtml) - List all roles
- [`Website/Views/Role/Create.cshtml`](Website/Views/Role/Create.cshtml) - Create new role
- [`Website/Views/Role/Edit.cshtml`](Website/Views/Role/Edit.cshtml) - Edit role
- [`Website/Views/Role/Details.cshtml`](Website/Views/Role/Details.cshtml) - Role details with claims and users
- [`Website/Views/Role/ManageClaims.cshtml`](Website/Views/Role/ManageClaims.cshtml) - Manage role claims

**Files to enhance:**

- [`Website/Views/RoleManagement/Index.cshtml`](Website/Views/RoleManagement/Index.cshtml) - Add links to user details and enhanced actions
- [`Website/Views/RoleManagement/Create.cshtml`](Website/Views/RoleManagement/Create.cshtml) - Enhance with additional fields
- [`Website/Views/RoleManagement/Edit.cshtml`](Website/Views/RoleManagement/Edit.cshtml) - Enhance with user editing capabilities

### 6. Dashboard Menu Integration

**File to modify:**

- [`Website/Views/Shared/_DashboardLayout.cshtml`](Website/Views/Shared/_DashboardLayout.cshtml) - Add SuperAdmin menu items

**Changes:**

- Add "مدیریت کاربران" (User Management) menu item for SuperAdmin users
- Add "مدیریت نقش‌ها" (Role Management) menu item for SuperAdmin users (separate from current one)
- Organize under an "مدیریت سیستم" (System Administration) section
- Update existing RoleManagement link to show for SuperAdmin as well

### 7. Service Layer (Optional Enhancement)

**Consider creating:**

- [`Website/Services/UserManagementService.cs`](Website/Services/UserManagementService.cs) - Business logic for user operations
- [`Website/Services/RoleManagementService.cs`](Website/Services/RoleManagementService.cs) - Business logic for role operations

This would help separate concerns and make the controllers thinner.

## Implementation Details

### Authorization Flow

```mermaid
flowchart TD
    A[User Request] --> B{Is SuperAdmin?}
    B -->|Yes| C[Full Access]
    B -->|No| D{Is Admin?}
    D -->|Yes| E[Limited Access]
    D -->|No| F[Access Denied]
    C --> G[All User/Role Operations]
    E --> H[Basic User/Role Operations]
```



### User Management Features

1. **User CRUD:**

- List all users with pagination and search
- Create new users with initial roles
- Edit user information (email, username, phone, etc.)
- Delete users (with safety checks)
- View user details

2. **User Claims Management:**

- List all claims for a user
- Add new claims
- Edit existing claims
- Delete claims

3. **User Tokens Management:**

- List authentication tokens
- Delete tokens (force logout)

4. **User Logins Management:**

- List external login providers
- Remove external logins

5. **User Security:**

- Reset password
- Lock/unlock account
- Enable/disable account

### Role Management Features

1. **Role CRUD:**

- List all roles
- Create new roles
- Edit role name
- Delete roles (with safety checks - prevent deletion if users assigned)

2. **Role Claims Management:**

- List all claims for a role
- Add new claims
- Edit existing claims
- Delete claims

3. **Role Users:**

- View all users in a role
- Remove users from role (via user management)

## Security Considerations

- Prevent SuperAdmin from deleting their own account
- Prevent deletion of roles that have users assigned (or require confirmation)
- Validate all inputs server-side
- Use anti-forgery tokens for all POST operations
- Log all administrative actions (audit trail)
- Implement proper error handling

## Testing Considerations

- Test SuperAdmin access to all features
- Test Admin access limitations
- Test user deletion safety checks