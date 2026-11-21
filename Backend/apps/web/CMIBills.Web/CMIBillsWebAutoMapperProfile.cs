using CMIBills.Payment.Web.Pages.ActorPaymentModes;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Web.Pages.PaymentModes;
using CMIBills.Payment.PaymentModes;
using CMIBills.MerchantConfiguration.Web.Pages.UserActorAssignments;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.Payment.Web.Pages.Refunds;
using CMIBills.Payment.Refunds;
using CMIBills.MerchantConfiguration.Web.Pages.FormLines;
using CMIBills.MerchantConfiguration.FormLines;
using CMIBills.MerchantConfiguration.Web.Pages.Forms;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.Web.Pages.BillGroups;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.Payment.Web.Pages.Payments;
using CMIBills.Payment.Payments;
using CMIBills.MerchantConfiguration.Web.Pages.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.Web.Pages.ActorRelationTypes;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.Payment.Web.Pages.Receipts;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Web.Pages.PaymentMethods;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Creances.Web.Pages.Bills;
using CMIBills.Creances.Bills;
using CMIBills.Creances.Web.Pages.Bills;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.OperatorBillers;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Web.Pages.ActorMenuLines;
using CMIBills.MerchantConfiguration.Web.Pages.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.Web.Pages.ActorRelations;
using CMIBills.MerchantConfiguration.Web.Pages.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Web.Pages.Actors;
using CMIBills.MerchantConfiguration.Web.Pages.ActorTypes;
using CMIBills.MerchantConfiguration.Web.Pages.Billers;
using CMIBills.MerchantConfiguration.Web.Pages.OperatorBillers;
using CMIBills.MerchantConfiguration.Web.Pages.Operators;
using CMIBills.MerchantConfiguration.Web.Pages.OperatorTypes;
using CMIBills.MerchantConfiguration.Web.Pages.PdvTypes;
using CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalCapacities;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalModels;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalStatuses;
using CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Web.Pages.PaymentMethods;
using CMIBills.Payment.Web.Pages.Receipts;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Web.Pages.AuthChallenges;
using CMIBills.POSAuthentication.Web.Pages.Terminals;
using Volo.Abp.AutoMapper;
using AutoMapper;

namespace CMIBills.Web;

public class CMIBillsWebAutoMapperProfile : Profile
{
    public CMIBillsWebAutoMapperProfile()
    {
        /* Create your AutoMapper object mappings here */

        CreateMap<ActorTypeDto, ActorTypeUpdateViewModel>();
        CreateMap<ActorTypeUpdateViewModel, ActorTypeUpdateDto>();
        CreateMap<ActorTypeCreateViewModel, ActorTypeCreateDto>();

        CreateMap<OperatorTypeDto, OperatorTypeUpdateViewModel>();
        CreateMap<OperatorTypeUpdateViewModel, OperatorTypeUpdateDto>();
        CreateMap<OperatorTypeCreateViewModel, OperatorTypeCreateDto>();

        CreateMap<PdvTypeDto, PdvTypeUpdateViewModel>();
        CreateMap<PdvTypeUpdateViewModel, PdvTypeUpdateDto>();
        CreateMap<PdvTypeCreateViewModel, PdvTypeCreateDto>();

        CreateMap<TerminalStatusDto, TerminalStatusUpdateViewModel>();
        CreateMap<TerminalStatusUpdateViewModel, TerminalStatusUpdateDto>();
        CreateMap<TerminalStatusCreateViewModel, TerminalStatusCreateDto>();

        CreateMap<ActorDto, ActorUpdateViewModel>();
        CreateMap<ActorUpdateViewModel, ActorUpdateDto>();
        CreateMap<ActorCreateViewModel, ActorCreateDto>();

        CreateMap<BillerDto, BillerUpdateViewModel>();
        CreateMap<BillerUpdateViewModel, BillerUpdateDto>();
        CreateMap<BillerCreateViewModel, BillerCreateDto>();

        // Anciens mappings pour compatibilit� (si n�cessaire)
        CreateMap<OperatorDto, OperatorUpdateViewModel>()
            .ForMember(dest => dest.MerchantCode, opt => opt.Ignore())
            .ForMember(dest => dest.Actor, opt => opt.Ignore())
            .ForMember(dest => dest.ActorId, opt => opt.Ignore())
            .ForMember(dest => dest.Name, opt => opt.Ignore())
            .ForMember(dest => dest.Code, opt => opt.Ignore())
            .ForMember(dest => dest.Description, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore());

        CreateMap<OperatorUpdateViewModel, OperatorUpdateDto>()
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.Ignore());

        // Nouveaux mappings pour les fonctions WithActor
        CreateMap<OperatorWithActorDto, OperatorUpdateViewModel>()
            .ForMember(dest => dest.MerchantCode, opt => opt.MapFrom(src => src.MerchantCode))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Name : ""))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Code : ""))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Description : ""))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.IsActive : false));

        CreateMap<OperatorUpdateViewModel, OperatorWithActorUpdateDto>()
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp));

        CreateMap<OperatorCreateViewModel, OperatorWithActorCreateDto>()
            .ForMember(dest => dest.ActorId, opt => opt.Ignore());

        CreateMap<PointsOfServiceWithActorDto, PointsOfServiceUpdateViewModel>()
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Name : ""))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Code : ""))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.Description : ""))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.Actor != null ? src.Actor.IsActive : false));

        CreateMap<PointsOfServiceUpdateViewModel, PointsOfServiceWithActorUpdateDto>()
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp));

        CreateMap<PointsOfServiceCreateViewModel, PointsOfServiceCreateDto>()
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<TerminalBrandDto, TerminalBrandUpdateViewModel>();
        CreateMap<TerminalBrandUpdateViewModel, TerminalBrandUpdateDto>();
        CreateMap<TerminalBrandCreateViewModel, TerminalBrandCreateDto>();

        CreateMap<TerminalModelDto, TerminalModelUpdateViewModel>();
        CreateMap<TerminalModelUpdateViewModel, TerminalModelUpdateDto>();
        CreateMap<TerminalModelCreateViewModel, TerminalModelCreateDto>();

        CreateMap<TerminalOperatingSystemDto, TerminalOperatingSystemUpdateViewModel>();
        CreateMap<TerminalOperatingSystemUpdateViewModel, TerminalOperatingSystemUpdateDto>();
        CreateMap<TerminalOperatingSystemCreateViewModel, TerminalOperatingSystemCreateDto>();

        CreateMap<TerminalTypeDto, TerminalTypeUpdateViewModel>();
        CreateMap<TerminalTypeUpdateViewModel, TerminalTypeUpdateDto>();
        CreateMap<TerminalTypeCreateViewModel, TerminalTypeCreateDto>();

        CreateMap<TerminalCapacityDto, TerminalCapacityUpdateViewModel>();
        CreateMap<TerminalCapacityUpdateViewModel, TerminalCapacityUpdateDto>();
        CreateMap<TerminalCapacityCreateViewModel, TerminalCapacityCreateDto>();

        CreateMap<OperatorBillerDto, OperatorBillerUpdateViewModel>();
        CreateMap<OperatorBillerUpdateViewModel, OperatorBillerUpdateDto>();
        CreateMap<OperatorBillerCreateViewModel, OperatorBillerCreateDto>();

        CreateMap<ActorPaymentMethodDto, ActorPaymentMethodUpdateViewModel>();
        CreateMap<ActorPaymentMethodUpdateViewModel, ActorPaymentMethodUpdateDto>();
        CreateMap<ActorPaymentMethodCreateViewModel, ActorPaymentMethodCreateDto>();

        CreateMap<ActorMenuLineDto, ActorMenuLineUpdateViewModel>();
        CreateMap<ActorMenuLineUpdateViewModel, ActorMenuLineUpdateDto>();
        CreateMap<ActorMenuLineCreateViewModel, ActorMenuLineCreateDto>();

        CreateMap<AuthChallengeDto, AuthChallengeUpdateViewModel>();
        CreateMap<AuthChallengeUpdateViewModel, AuthChallengeUpdateDto>();
        CreateMap<AuthChallengeCreateViewModel, AuthChallengeCreateDto>();

        CreateMap<TerminalDto, TerminalUpdateViewModel>()
            .ForMember(dest => dest.ActorName, opt => opt.Ignore())
            .ForMember(dest => dest.ActorCode, opt => opt.Ignore())
            .ForMember(dest => dest.ActorDescription, opt => opt.Ignore())
            .ForMember(dest => dest.ActorIsActive, opt => opt.Ignore());

        CreateMap<TerminalWithActorDto, TerminalUpdateViewModel>()
            .ForMember(dest => dest.ActorName, opt => opt.MapFrom(src => src.Actor.Name))
            .ForMember(dest => dest.ActorCode, opt => opt.MapFrom(src => src.Actor.Code))
            .ForMember(dest => dest.ActorDescription, opt => opt.MapFrom(src => src.Actor.Description))
            .ForMember(dest => dest.ActorIsActive, opt => opt.MapFrom(src => src.Actor.IsActive))
            .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src => src.Terminal.ActorId))
            .ForMember(dest => dest.PdvId, opt => opt.MapFrom(src => src.Terminal.PdvId))
            .ForMember(dest => dest.TerminalBrandId, opt => opt.MapFrom(src => src.Terminal.TerminalBrandId))
            .ForMember(dest => dest.TerminalModelId, opt => opt.MapFrom(src => src.Terminal.TerminalModelId))
            .ForMember(dest => dest.TerminalOsId, opt => opt.MapFrom(src => src.Terminal.TerminalOsId))
            .ForMember(dest => dest.TerminalTypeId, opt => opt.MapFrom(src => src.Terminal.TerminalTypeId))
            .ForMember(dest => dest.TerminalCapacityId, opt => opt.MapFrom(src => src.Terminal.TerminalCapacityId))
            .ForMember(dest => dest.TerminalStatusId, opt => opt.MapFrom(src => src.Terminal.TerminalStatusId))
            .ForMember(dest => dest.SerialNumber, opt => opt.MapFrom(src => src.Terminal.SerialNumber))
            .ForMember(dest => dest.MacAddress, opt => opt.MapFrom(src => src.Terminal.MacAddress))
            .ForMember(dest => dest.IpAddress, opt => opt.MapFrom(src => src.Terminal.IpAddress))
            .ForMember(dest => dest.InstallationDate, opt => opt.MapFrom(src => src.Terminal.InstallationDate))
            .ForMember(dest => dest.LastActivity, opt => opt.MapFrom(src => src.Terminal.LastActivity))
            .ForMember(dest => dest.BatteryLevel, opt => opt.MapFrom(src => src.Terminal.BatteryLevel))
            .ForMember(dest => dest.SignalStrength, opt => opt.MapFrom(src => src.Terminal.SignalStrength))
            .ForMember(dest => dest.Temperature, opt => opt.MapFrom(src => src.Terminal.Temperature))
            .ForMember(dest => dest.Uptime, opt => opt.MapFrom(src => src.Terminal.Uptime))
            .ForMember(dest => dest.LastRebootTime, opt => opt.MapFrom(src => src.Terminal.LastRebootTime))
            .ForMember(dest => dest.ConfigurationHash, opt => opt.MapFrom(src => src.Terminal.ConfigurationHash))
            .ForMember(dest => dest.Imprint, opt => opt.MapFrom(src => src.Terminal.Imprint))
            .ForMember(dest => dest.PublicKey, opt => opt.MapFrom(src => src.Terminal.PublicKey))
            .ForMember(dest => dest.ParentActorId, opt => opt.MapFrom(src => src.Terminal.ParentActorId))
            .ForMember(dest => dest.ExternalTerminalId, opt => opt.MapFrom(src => src.Terminal.ExternalTerminalId));

        CreateMap<TerminalUpdateViewModel, TerminalUpdateDto>();
        CreateMap<TerminalCreateViewModel, CreateTerminalWithActorDto>();

        CreateMap<BillDto, BillUpdateViewModel>();
        CreateMap<BillUpdateViewModel, BillUpdateDto>();
        CreateMap<BillCreateViewModel, BillCreateDto>();

        CreateMap<PaymentMethodDto, PaymentMethodUpdateViewModel>();
        CreateMap<PaymentMethodUpdateViewModel, PaymentMethodUpdateDto>();
        CreateMap<PaymentMethodCreateViewModel, PaymentMethodCreateDto>();

        CreateMap<ReceiptDto, ReceiptUpdateViewModel>();
        CreateMap<ReceiptUpdateViewModel, ReceiptUpdateDto>();
        CreateMap<ReceiptCreateViewModel, ReceiptCreateDto>();

        CreateMap<ActorRelationTypeDto, ActorRelationTypeUpdateViewModel>();
        CreateMap<ActorRelationTypeUpdateViewModel, ActorRelationTypeUpdateDto>();
        CreateMap<ActorRelationTypeCreateViewModel, ActorRelationTypeCreateDto>();

        CreateMap<ActorRelationDto, ActorRelationUpdateViewModel>();
        CreateMap<ActorRelationUpdateViewModel, ActorRelationUpdateDto>();
        CreateMap<ActorRelationCreateViewModel, ActorRelationCreateDto>();

        CreateMap<PaymentDto, PaymentUpdateViewModel>();
        CreateMap<PaymentUpdateViewModel, PaymentUpdateDto>();
        CreateMap<PaymentCreateViewModel, PaymentCreateDto>();

        //CreateMap<BillGroupDto, BillGroupUpdateViewModel>();
        //CreateMap<BillGroupUpdateViewModel, BillGroupUpdateDto>();
        //CreateMap<BillGroupCreateViewModel, BillGroupCreateDto>();

        CreateMap<FormDto, FormUpdateViewModel>();
        CreateMap<FormUpdateViewModel, FormUpdateDto>();
        CreateMap<FormCreateViewModel, FormCreateDto>();

        CreateMap<FormLineDto, FormLineUpdateViewModel>();
        CreateMap<FormLineUpdateViewModel, FormLineUpdateDto>();
        CreateMap<FormLineCreateViewModel, FormLineCreateDto>();

        CreateMap<RefundDto, RefundUpdateViewModel>();
        CreateMap<RefundUpdateViewModel, RefundUpdateDto>();
        CreateMap<RefundCreateViewModel, RefundCreateDto>();

        CreateMap<UserActorAssignmentDto, UserActorAssignmentUpdateViewModel>();
        CreateMap<UserActorAssignmentUpdateViewModel, UserActorAssignmentUpdateDto>();
        CreateMap<UserActorAssignmentCreateViewModel, UserActorAssignmentCreateDto>();

        CreateMap<PaymentModeDto, PaymentModeUpdateViewModel>();
        CreateMap<PaymentModeUpdateViewModel, PaymentModeUpdateDto>();
        CreateMap<PaymentModeCreateViewModel, PaymentModeCreateDto>();

        CreateMap<ActorPaymentModeDto, ActorPaymentModeUpdateViewModel>();
        CreateMap<ActorPaymentModeUpdateViewModel, ActorPaymentModeUpdateDto>();
        CreateMap<ActorPaymentModeCreateViewModel, ActorPaymentModeCreateDto>();
    }
}