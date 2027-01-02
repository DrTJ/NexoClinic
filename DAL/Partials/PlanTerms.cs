namespace RoyaClinic.DAL.Models;

public partial class ClinicSubscription
{
    public void CopyTerms(Plan plan)
    {
        PlanId = plan.PlanId;
        PlanName = plan.Name;
        Price = plan.Price;
        Days = plan.Days;
        MaxServices = plan.MaxServices;
        StorageMb = plan.StorageMb;
    }
}
