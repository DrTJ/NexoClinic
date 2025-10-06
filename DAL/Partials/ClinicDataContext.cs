namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
}

// Open Terminal and go to the Project's Directory
// dotnet tool update --global dotnet-ef
// dotnet ef dbcontext Scaffold "Server=ipv4.royapajoohesh.ir;Database=royapajo_ClinicData;User Id=royapajo_ClinicUser;Password=666666;TrustServerCertificate=true;Persist Security Info=False;MultipleActiveResultSets=True;Encrypt=True;App=EntityFramework" Microsoft.EntityFrameworkCore.SqlServer --output-dir Models  --context ClinicDataContext --data-annotations --use-database-names --force --verbose


// The Other Version
// dotnet ef Scaffold-DbContext "Server=ipv4.royapajoohesh.ir;Database=royapajo_ClinicData;User Id=royapajo_ClinicUser;Password=666666;TrustServerCertificate=true;Persist Security Info=False;MultipleActiveResultSets=True;Encrypt=True;App=EntityFramework" Microsoft.EntityFrameworkCore.SqlServer -OutputDir Models -Context ClinicDataContext  -DataAnnotations -UseDatabaseNames
