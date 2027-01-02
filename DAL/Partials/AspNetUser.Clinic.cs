namespace RoyaClinic.DAL.Models;

public partial class AspNetUser
{
    /// <summary>The clinic this account works in. Without one, the account sees no clinic records.</summary>
    public int? ClinicId { get; set; }
}

public partial class AuditLog
{
    /// <summary>The clinic the change was made in. Empty for changes to the platform itself.</summary>
    public int? ClinicId { get; set; }
}

public partial class Patient
{
    /// <summary>
    /// The shared platform registration. Empty for a patient without a national code or passport,
    /// who is then registered in this clinic only.
    /// </summary>
    public long? PersonId { get; set; }

    public virtual Person? Person { get; set; }
}
