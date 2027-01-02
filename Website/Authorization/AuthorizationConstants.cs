namespace RoyaClinic.Website.Authorization
{
    public static class AuthorizationConstants
    {
        // Role Names
        public const string SuperAdminRole = "SuperAdmin";
        public const string AdminRole = "Admin";
        public const string DoctorRole = "Doctor";
        public const string ReceptionistRole = "Receptionist";
        public const string NurseRole = "Nurse";
        public const string PatientRole = "Patient";

        // Policy Names
        public const string SuperAdminOnlyPolicy = "SuperAdminOnly";
        public const string SuperAdminOrAdminPolicy = "SuperAdminOrAdmin";
        public const string AdminOnlyPolicy = "AdminOnly";
        public const string DoctorOrAdminPolicy = "DoctorOrAdmin";
        public const string ReceptionistOrAdminPolicy = "ReceptionistOrAdmin";
        public const string MedicalStaffPolicy = "MedicalStaff"; // Doctors, Nurses, Admins
        public const string PatientOnlyPolicy = "PatientOnly";
        public const string ClinicStaffPolicy = "ClinicStaff"; // All staff except patients

        // Permission Claims
        public const string PatientManagementClaim = "PatientManagement";
        public const string AppointmentManagementClaim = "AppointmentManagement";
        public const string VisitManagementClaim = "VisitManagement";
        public const string BillingManagementClaim = "BillingManagement";
        public const string ReportViewingClaim = "ReportViewing";
        public const string UserManagementClaim = "UserManagement";
        public const string SystemAdministrationClaim = "SystemAdministration";

        // Resource Types for Ownership-based authorization
        public const string OwnResource = "Own";
        public const string AllResources = "All";
        public const string DepartmentResources = "Department";
        public const string ClinicResources = "Clinic";
    }
}
