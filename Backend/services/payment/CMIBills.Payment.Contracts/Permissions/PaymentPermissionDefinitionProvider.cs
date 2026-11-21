using CMIBills.Payment.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Payment.Permissions;

public class PaymentPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(PaymentPermissions.GroupName);

        var paymentMethodPermission = myGroup.AddPermission(PaymentPermissions.PaymentMethods.Default, L("Permission:PaymentMethods"));
        paymentMethodPermission.AddChild(PaymentPermissions.PaymentMethods.Create, L("Permission:Create"));
        paymentMethodPermission.AddChild(PaymentPermissions.PaymentMethods.Edit, L("Permission:Edit"));
        paymentMethodPermission.AddChild(PaymentPermissions.PaymentMethods.Delete, L("Permission:Delete"));

        var receiptPermission = myGroup.AddPermission(PaymentPermissions.Receipts.Default, L("Permission:Receipts"));
        receiptPermission.AddChild(PaymentPermissions.Receipts.Create, L("Permission:Create"));
        receiptPermission.AddChild(PaymentPermissions.Receipts.Edit, L("Permission:Edit"));
        receiptPermission.AddChild(PaymentPermissions.Receipts.Delete, L("Permission:Delete"));

        var paymentPermission = myGroup.AddPermission(PaymentPermissions.Payments.Default, L("Permission:Payments"));
        paymentPermission.AddChild(PaymentPermissions.Payments.Create, L("Permission:Create"));
        paymentPermission.AddChild(PaymentPermissions.Payments.Edit, L("Permission:Edit"));
        paymentPermission.AddChild(PaymentPermissions.Payments.Delete, L("Permission:Delete"));

        var actorPaymentMethodPermission = myGroup.AddPermission(PaymentPermissions.ActorPaymentMethods.Default, L("Permission:ActorPaymentMethods"));
        actorPaymentMethodPermission.AddChild(PaymentPermissions.ActorPaymentMethods.Create, L("Permission:Create"));
        actorPaymentMethodPermission.AddChild(PaymentPermissions.ActorPaymentMethods.Edit, L("Permission:Edit"));
        actorPaymentMethodPermission.AddChild(PaymentPermissions.ActorPaymentMethods.Delete, L("Permission:Delete"));

        var refundPermission = myGroup.AddPermission(PaymentPermissions.Refunds.Default, L("Permission:Refunds"));
        refundPermission.AddChild(PaymentPermissions.Refunds.Create, L("Permission:Create"));
        refundPermission.AddChild(PaymentPermissions.Refunds.Edit, L("Permission:Edit"));
        refundPermission.AddChild(PaymentPermissions.Refunds.Delete, L("Permission:Delete"));

        var paymentModePermission = myGroup.AddPermission(PaymentPermissions.PaymentModes.Default, L("Permission:PaymentModes"));
        paymentModePermission.AddChild(PaymentPermissions.PaymentModes.Create, L("Permission:Create"));
        paymentModePermission.AddChild(PaymentPermissions.PaymentModes.Edit, L("Permission:Edit"));
        paymentModePermission.AddChild(PaymentPermissions.PaymentModes.Delete, L("Permission:Delete"));

        var actorPaymentModePermission = myGroup.AddPermission(PaymentPermissions.ActorPaymentModes.Default, L("Permission:ActorPaymentModes"));
        actorPaymentModePermission.AddChild(PaymentPermissions.ActorPaymentModes.Create, L("Permission:Create"));
        actorPaymentModePermission.AddChild(PaymentPermissions.ActorPaymentModes.Edit, L("Permission:Edit"));
        actorPaymentModePermission.AddChild(PaymentPermissions.ActorPaymentModes.Delete, L("Permission:Delete"));

        var timeoutConfigPermission = myGroup.AddPermission(PaymentPermissions.TimeoutConfigs.Default, L("Permission:TimeoutConfigs"));
        timeoutConfigPermission.AddChild(PaymentPermissions.TimeoutConfigs.Create, L("Permission:Create"));
        timeoutConfigPermission.AddChild(PaymentPermissions.TimeoutConfigs.Edit, L("Permission:Edit"));
        timeoutConfigPermission.AddChild(PaymentPermissions.TimeoutConfigs.Delete, L("Permission:Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<PaymentResource>(name);
    }
}