using Volo.Abp.Reflection;

namespace CMIBills.Payment.Permissions;

public class PaymentPermissions
{
    public const string GroupName = "Payment";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(PaymentPermissions));
    }

    public static class PaymentMethods
    {
        public const string Default = GroupName + ".PaymentMethods";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Receipts
    {
        public const string Default = GroupName + ".Receipts";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Payments
    {
        public const string Default = GroupName + ".Payments";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class ActorPaymentMethods
    {
        public const string Default = GroupName + ".ActorPaymentMethods";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Refunds
    {
        public const string Default = GroupName + ".Refunds";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TimeoutConfigs
    {
        public const string Default = GroupName + ".TimeoutConfigs";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    public static class PaymentModes
    {
        public const string Default = GroupName + ".PaymentModes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class ActorPaymentModes
    {
        public const string Default = GroupName + ".ActorPaymentModes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }
}