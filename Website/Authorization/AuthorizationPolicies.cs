using Microsoft.AspNetCore.Authorization;

namespace RoyaClinic.Website.Authorization
{
    public static class AuthorizationPolicies
    {
        public static void ConfigurePolicies(AuthorizationOptions options)
        {
            // Anything without its own rule requires a signed-in user.
            // Pages that must be public opt out with [AllowAnonymous].
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            // SuperAdmin is included in every staff policy: it is the highest role.

            // SuperAdmin Only Policy - Ultimate system access
            options.AddPolicy(AuthorizationConstants.SuperAdminOnlyPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole));

            // SuperAdmin or Admin Policy - Enhanced administrative access
            options.AddPolicy(AuthorizationConstants.SuperAdminOrAdminPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.AdminRole));

            // Admin Only Policy - Full system access
            options.AddPolicy(AuthorizationConstants.AdminOnlyPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.AdminRole));

            // Doctor or Admin Policy - Medical operations
            options.AddPolicy(AuthorizationConstants.DoctorOrAdminPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.DoctorRole, AuthorizationConstants.AdminRole));

            // Receptionist or Admin Policy - Administrative operations
            options.AddPolicy(AuthorizationConstants.ReceptionistOrAdminPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.ReceptionistRole, AuthorizationConstants.AdminRole));

            // Medical Staff Policy - All medical personnel
            options.AddPolicy(AuthorizationConstants.MedicalStaffPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.DoctorRole, AuthorizationConstants.NurseRole, AuthorizationConstants.AdminRole));

            // Clinic Staff Policy - All non-patient staff
            options.AddPolicy(AuthorizationConstants.ClinicStaffPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.SuperAdminRole, AuthorizationConstants.AdminRole, AuthorizationConstants.DoctorRole,
                                 AuthorizationConstants.ReceptionistRole, AuthorizationConstants.NurseRole));

            // The pages where patients see their own records
            options.AddPolicy(AuthorizationConstants.PatientOnlyPolicy, policy =>
                policy.RequireRole(AuthorizationConstants.PatientRole));

            // Claim-based policies for more granular permissions
            options.AddPolicy("PatientManagement", policy =>
                policy.RequireClaim(AuthorizationConstants.PatientManagementClaim));

            options.AddPolicy("AppointmentManagement", policy =>
                policy.RequireClaim(AuthorizationConstants.AppointmentManagementClaim));

            options.AddPolicy("VisitManagement", policy =>
                policy.RequireClaim(AuthorizationConstants.VisitManagementClaim));

            options.AddPolicy("BillingManagement", policy =>
                policy.RequireClaim(AuthorizationConstants.BillingManagementClaim));

            options.AddPolicy("ReportViewing", policy =>
                policy.RequireClaim(AuthorizationConstants.ReportViewingClaim));

            options.AddPolicy("UserManagement", policy =>
                policy.RequireClaim(AuthorizationConstants.UserManagementClaim));

            options.AddPolicy("SystemAdministration", policy =>
                policy.RequireClaim(AuthorizationConstants.SystemAdministrationClaim));
        }
    }
}
