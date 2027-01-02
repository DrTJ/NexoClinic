using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace RoyaClinic.DAL.Models;

/// <summary>Which clinic the current work is for. Without one, no clinic records are visible.</summary>
public class ClinicScope
{
    public const string ClaimType = "clinic_id";

    private readonly IHttpContextAccessor? _http;
    private int? _clinicId;

    public ClinicScope(IHttpContextAccessor http) => _http = http;

    public int? ClinicId => _clinicId
        ?? (int.TryParse(_http?.HttpContext?.User.FindFirstValue(ClaimType), out var id) ? id : null);

    /// <summary>
    /// True only for work on the platform itself. Records of every clinic are then visible, and
    /// every new one must name its clinic.
    /// </summary>
    public bool AllClinics { get; private set; }

    /// <summary>For work without a signed-in user, such as the reminder job.</summary>
    public void UseClinic(int clinicId)
    {
        _clinicId = clinicId;
        AllClinics = false;
    }

    public void UseAllClinics() => AllClinics = true;
}

/// <summary>Something tried to use a record of another clinic.</summary>
public class ClinicBoundaryException : Exception
{
    public ClinicBoundaryException(string message) : base(message)
    {
    }
}
