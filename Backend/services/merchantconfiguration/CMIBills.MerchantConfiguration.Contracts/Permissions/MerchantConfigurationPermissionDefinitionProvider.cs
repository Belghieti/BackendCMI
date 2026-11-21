using CMIBills.MerchantConfiguration.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.MerchantConfiguration.Permissions;

public class MerchantConfigurationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(MerchantConfigurationPermissions.GroupName);

        var actorTypePermission = myGroup.AddPermission(MerchantConfigurationPermissions.ActorTypes.Default, L("Permission:ActorTypes"));
        actorTypePermission.AddChild(MerchantConfigurationPermissions.ActorTypes.Create, L("Permission:Create"));
        actorTypePermission.AddChild(MerchantConfigurationPermissions.ActorTypes.Edit, L("Permission:Edit"));
        actorTypePermission.AddChild(MerchantConfigurationPermissions.ActorTypes.Delete, L("Permission:Delete"));

        var operatorTypePermission = myGroup.AddPermission(MerchantConfigurationPermissions.OperatorTypes.Default, L("Permission:OperatorTypes"));
        operatorTypePermission.AddChild(MerchantConfigurationPermissions.OperatorTypes.Create, L("Permission:Create"));
        operatorTypePermission.AddChild(MerchantConfigurationPermissions.OperatorTypes.Edit, L("Permission:Edit"));
        operatorTypePermission.AddChild(MerchantConfigurationPermissions.OperatorTypes.Delete, L("Permission:Delete"));

        var pdvTypePermission = myGroup.AddPermission(MerchantConfigurationPermissions.PdvTypes.Default, L("Permission:PdvTypes"));
        pdvTypePermission.AddChild(MerchantConfigurationPermissions.PdvTypes.Create, L("Permission:Create"));
        pdvTypePermission.AddChild(MerchantConfigurationPermissions.PdvTypes.Edit, L("Permission:Edit"));
        pdvTypePermission.AddChild(MerchantConfigurationPermissions.PdvTypes.Delete, L("Permission:Delete"));

        var terminalStatusPermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalStatuses.Default, L("Permission:TerminalStatuses"));
        terminalStatusPermission.AddChild(MerchantConfigurationPermissions.TerminalStatuses.Create, L("Permission:Create"));
        terminalStatusPermission.AddChild(MerchantConfigurationPermissions.TerminalStatuses.Edit, L("Permission:Edit"));
        terminalStatusPermission.AddChild(MerchantConfigurationPermissions.TerminalStatuses.Delete, L("Permission:Delete"));

        var actorPermission = myGroup.AddPermission(MerchantConfigurationPermissions.Actors.Default, L("Permission:Actors"));
        actorPermission.AddChild(MerchantConfigurationPermissions.Actors.Create, L("Permission:Create"));
        actorPermission.AddChild(MerchantConfigurationPermissions.Actors.Edit, L("Permission:Edit"));
        actorPermission.AddChild(MerchantConfigurationPermissions.Actors.Delete, L("Permission:Delete"));

        var billerPermission = myGroup.AddPermission(MerchantConfigurationPermissions.Billers.Default, L("Permission:Billers"));
        billerPermission.AddChild(MerchantConfigurationPermissions.Billers.Create, L("Permission:Create"));
        billerPermission.AddChild(MerchantConfigurationPermissions.Billers.Edit, L("Permission:Edit"));
        billerPermission.AddChild(MerchantConfigurationPermissions.Billers.Delete, L("Permission:Delete"));

        var operatorPermission = myGroup.AddPermission(MerchantConfigurationPermissions.Operators.Default, L("Permission:Operators"));
        operatorPermission.AddChild(MerchantConfigurationPermissions.Operators.Create, L("Permission:Create"));
        operatorPermission.AddChild(MerchantConfigurationPermissions.Operators.Edit, L("Permission:Edit"));
        operatorPermission.AddChild(MerchantConfigurationPermissions.Operators.Delete, L("Permission:Delete"));

        var pointsOfServicePermission = myGroup.AddPermission(MerchantConfigurationPermissions.PointsOfServices.Default, L("Permission:PointsOfServices"));
        pointsOfServicePermission.AddChild(MerchantConfigurationPermissions.PointsOfServices.Create, L("Permission:Create"));
        pointsOfServicePermission.AddChild(MerchantConfigurationPermissions.PointsOfServices.Edit, L("Permission:Edit"));
        pointsOfServicePermission.AddChild(MerchantConfigurationPermissions.PointsOfServices.Delete, L("Permission:Delete"));

        var terminalBrandPermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalBrands.Default, L("Permission:TerminalBrands"));
        terminalBrandPermission.AddChild(MerchantConfigurationPermissions.TerminalBrands.Create, L("Permission:Create"));
        terminalBrandPermission.AddChild(MerchantConfigurationPermissions.TerminalBrands.Edit, L("Permission:Edit"));
        terminalBrandPermission.AddChild(MerchantConfigurationPermissions.TerminalBrands.Delete, L("Permission:Delete"));

        var terminalModelPermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalModels.Default, L("Permission:TerminalModels"));
        terminalModelPermission.AddChild(MerchantConfigurationPermissions.TerminalModels.Create, L("Permission:Create"));
        terminalModelPermission.AddChild(MerchantConfigurationPermissions.TerminalModels.Edit, L("Permission:Edit"));
        terminalModelPermission.AddChild(MerchantConfigurationPermissions.TerminalModels.Delete, L("Permission:Delete"));

        var terminalOperatingSystemPermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalOperatingSystems.Default, L("Permission:TerminalOperatingSystems"));
        terminalOperatingSystemPermission.AddChild(MerchantConfigurationPermissions.TerminalOperatingSystems.Create, L("Permission:Create"));
        terminalOperatingSystemPermission.AddChild(MerchantConfigurationPermissions.TerminalOperatingSystems.Edit, L("Permission:Edit"));
        terminalOperatingSystemPermission.AddChild(MerchantConfigurationPermissions.TerminalOperatingSystems.Delete, L("Permission:Delete"));

        var terminalTypePermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalTypes.Default, L("Permission:TerminalTypes"));
        terminalTypePermission.AddChild(MerchantConfigurationPermissions.TerminalTypes.Create, L("Permission:Create"));
        terminalTypePermission.AddChild(MerchantConfigurationPermissions.TerminalTypes.Edit, L("Permission:Edit"));
        terminalTypePermission.AddChild(MerchantConfigurationPermissions.TerminalTypes.Delete, L("Permission:Delete"));

        var terminalCapacityPermission = myGroup.AddPermission(MerchantConfigurationPermissions.TerminalCapacities.Default, L("Permission:TerminalCapacities"));
        terminalCapacityPermission.AddChild(MerchantConfigurationPermissions.TerminalCapacities.Create, L("Permission:Create"));
        terminalCapacityPermission.AddChild(MerchantConfigurationPermissions.TerminalCapacities.Edit, L("Permission:Edit"));
        terminalCapacityPermission.AddChild(MerchantConfigurationPermissions.TerminalCapacities.Delete, L("Permission:Delete"));

        var operatorBillerPermission = myGroup.AddPermission(MerchantConfigurationPermissions.OperatorBillers.Default, L("Permission:OperatorBillers"));
        operatorBillerPermission.AddChild(MerchantConfigurationPermissions.OperatorBillers.Create, L("Permission:Create"));
        operatorBillerPermission.AddChild(MerchantConfigurationPermissions.OperatorBillers.Edit, L("Permission:Edit"));
        operatorBillerPermission.AddChild(MerchantConfigurationPermissions.OperatorBillers.Delete, L("Permission:Delete"));

        var actorPaymentMethodPermission = myGroup.AddPermission(MerchantConfigurationPermissions.ActorPaymentMethods.Default, L("Permission:ActorPaymentMethods"));
        actorPaymentMethodPermission.AddChild(MerchantConfigurationPermissions.ActorPaymentMethods.Create, L("Permission:Create"));
        actorPaymentMethodPermission.AddChild(MerchantConfigurationPermissions.ActorPaymentMethods.Edit, L("Permission:Edit"));
        actorPaymentMethodPermission.AddChild(MerchantConfigurationPermissions.ActorPaymentMethods.Delete, L("Permission:Delete"));

        var actorMenuLinePermission = myGroup.AddPermission(MerchantConfigurationPermissions.ActorMenuLines.Default, L("Permission:ActorMenuLines"));
        actorMenuLinePermission.AddChild(MerchantConfigurationPermissions.ActorMenuLines.Create, L("Permission:Create"));
        actorMenuLinePermission.AddChild(MerchantConfigurationPermissions.ActorMenuLines.Edit, L("Permission:Edit"));
        actorMenuLinePermission.AddChild(MerchantConfigurationPermissions.ActorMenuLines.Delete, L("Permission:Delete"));

        var actorRelationTypePermission = myGroup.AddPermission(MerchantConfigurationPermissions.ActorRelationTypes.Default, L("Permission:ActorRelationTypes"));
        actorRelationTypePermission.AddChild(MerchantConfigurationPermissions.ActorRelationTypes.Create, L("Permission:Create"));
        actorRelationTypePermission.AddChild(MerchantConfigurationPermissions.ActorRelationTypes.Edit, L("Permission:Edit"));
        actorRelationTypePermission.AddChild(MerchantConfigurationPermissions.ActorRelationTypes.Delete, L("Permission:Delete"));

        var actorRelationPermission = myGroup.AddPermission(MerchantConfigurationPermissions.ActorRelations.Default, L("Permission:ActorRelations"));
        actorRelationPermission.AddChild(MerchantConfigurationPermissions.ActorRelations.Create, L("Permission:Create"));
        actorRelationPermission.AddChild(MerchantConfigurationPermissions.ActorRelations.Edit, L("Permission:Edit"));
        actorRelationPermission.AddChild(MerchantConfigurationPermissions.ActorRelations.Delete, L("Permission:Delete"));

        var billPermission = myGroup.AddPermission(MerchantConfigurationPermissions.Bills.Default, L("Permission:Bills"));
        billPermission.AddChild(MerchantConfigurationPermissions.Bills.Create, L("Permission:Create"));
        billPermission.AddChild(MerchantConfigurationPermissions.Bills.Edit, L("Permission:Edit"));
        billPermission.AddChild(MerchantConfigurationPermissions.Bills.Delete, L("Permission:Delete"));

        var billGroupPermission = myGroup.AddPermission(MerchantConfigurationPermissions.BillGroups.Default, L("Permission:BillGroups"));
        billGroupPermission.AddChild(MerchantConfigurationPermissions.BillGroups.Create, L("Permission:Create"));
        billGroupPermission.AddChild(MerchantConfigurationPermissions.BillGroups.Edit, L("Permission:Edit"));
        billGroupPermission.AddChild(MerchantConfigurationPermissions.BillGroups.Delete, L("Permission:Delete"));

        var formPermission = myGroup.AddPermission(MerchantConfigurationPermissions.Forms.Default, L("Permission:Forms"));
        formPermission.AddChild(MerchantConfigurationPermissions.Forms.Create, L("Permission:Create"));
        formPermission.AddChild(MerchantConfigurationPermissions.Forms.Edit, L("Permission:Edit"));
        formPermission.AddChild(MerchantConfigurationPermissions.Forms.Delete, L("Permission:Delete"));

        var formLinePermission = myGroup.AddPermission(MerchantConfigurationPermissions.FormLines.Default, L("Permission:FormLines"));
        formLinePermission.AddChild(MerchantConfigurationPermissions.FormLines.Create, L("Permission:Create"));
        formLinePermission.AddChild(MerchantConfigurationPermissions.FormLines.Edit, L("Permission:Edit"));
        formLinePermission.AddChild(MerchantConfigurationPermissions.FormLines.Delete, L("Permission:Delete"));

        var menuLinePermission = myGroup.AddPermission(MerchantConfigurationPermissions.MenuLines.Default, L("Permission:MenuLines"));
        menuLinePermission.AddChild(MerchantConfigurationPermissions.MenuLines.Create, L("Permission:Create"));
        menuLinePermission.AddChild(MerchantConfigurationPermissions.MenuLines.Edit, L("Permission:Edit"));
        menuLinePermission.AddChild(MerchantConfigurationPermissions.MenuLines.Delete, L("Permission:Delete"));

        var userActorAssignmentPermission = myGroup.AddPermission(MerchantConfigurationPermissions.UserActorAssignments.Default, L("Permission:UserActorAssignments"));
        userActorAssignmentPermission.AddChild(MerchantConfigurationPermissions.UserActorAssignments.Create, L("Permission:Create"));
        userActorAssignmentPermission.AddChild(MerchantConfigurationPermissions.UserActorAssignments.Edit, L("Permission:Edit"));
        userActorAssignmentPermission.AddChild(MerchantConfigurationPermissions.UserActorAssignments.Delete, L("Permission:Delete"));

        var fatouratiSystemKeyPermission = myGroup.AddPermission(MerchantConfigurationPermissions.FatouratiSystemKeys.Default, L("Permission:FatouratiSystemKeys"));
        fatouratiSystemKeyPermission.AddChild(MerchantConfigurationPermissions.FatouratiSystemKeys.Create, L("Permission:Create"));
        fatouratiSystemKeyPermission.AddChild(MerchantConfigurationPermissions.FatouratiSystemKeys.Edit, L("Permission:Edit"));
        fatouratiSystemKeyPermission.AddChild(MerchantConfigurationPermissions.FatouratiSystemKeys.Delete, L("Permission:Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<MerchantConfigurationResource>(name);
    }
}