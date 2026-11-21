using Volo.Abp.Reflection;

namespace CMIBills.Reconciliation.Permissions;

public class ReconciliationPermissions
{
    public const string GroupName = "Reconciliation";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(ReconciliationPermissions));
    }
}