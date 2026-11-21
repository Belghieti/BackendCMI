using Volo.Abp.Reflection;

namespace CMIBills.MerchantConfiguration.Permissions;

public class MerchantConfigurationPermissions
{
    public const string GroupName = "MerchantConfiguration";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(MerchantConfigurationPermissions));
    }

    public static class ActorTypes
    {
        public const string Default = GroupName + ".ActorTypes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class OperatorTypes
    {
        public const string Default = GroupName + ".OperatorTypes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }
    public static class PdvTypes
    {
        public const string Default = GroupName + ".PdvTypes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalStatuses
    {
        public const string Default = GroupName + ".TerminalStatuses";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Actors
    {
        public const string Default = GroupName + ".Actors";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Billers
    {
        public const string Default = GroupName + ".Billers";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Operators
    {
        public const string Default = GroupName + ".Operators";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class PointsOfServices
    {
        public const string Default = GroupName + ".PointsOfServices";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalBrands
    {
        public const string Default = GroupName + ".TerminalBrands";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalModels
    {
        public const string Default = GroupName + ".TerminalModels";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalOperatingSystems
    {
        public const string Default = GroupName + ".TerminalOperatingSystems";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalTypes
    {
        public const string Default = GroupName + ".TerminalTypes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class TerminalCapacities
    {
        public const string Default = GroupName + ".TerminalCapacities";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class OperatorBillers
    {
        public const string Default = GroupName + ".OperatorBillers";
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

    public static class ActorMenuLines
    {
        public const string Default = GroupName + ".ActorMenuLines";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class ActorRelationTypes
    {
        public const string Default = GroupName + ".ActorRelationTypes";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class ActorRelations
    {
        public const string Default = GroupName + ".ActorRelations";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Bills
    {
        public const string Default = GroupName + ".Bills";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class BillGroups
    {
        public const string Default = GroupName + ".BillGroups";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Forms
    {
        public const string Default = GroupName + ".Forms";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class FormLines
    {
        public const string Default = GroupName + ".FormLines";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class MenuLines
    {
        public const string Default = GroupName + ".MenuLines";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class UserActorAssignments
    {
        public const string Default = GroupName + ".UserActorAssignments";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class FatouratiSystemKeys
    {
        public const string Default = GroupName + ".FatouratiSystemKeys";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }
}