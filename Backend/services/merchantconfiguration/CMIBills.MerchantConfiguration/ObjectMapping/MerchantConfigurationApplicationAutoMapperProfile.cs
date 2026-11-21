using AutoMapper;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.FormLines;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.OperatorBillers;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.Forms;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;
using Google.Protobuf.WellKnownTypes;
using System;
using Volo.Abp.AutoMapper;

namespace CMIBills.MerchantConfiguration.ObjectMapping;

public class MerchantConfigurationApplicationAutoMapperProfile : Profile
{
    public MerchantConfigurationApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
        * Alternatively, you can split your mapping configurations
        * into multiple profile classes for a better organization. */

        // --------------------------------------------------------------------------------------------
        // proto3 has no null string. Assigning null to a generated message's string property throws
        // ArgumentNullException("value") INSIDE the map, so the whole gRPC call dies unhandled, the
        // interceptor turns it into StatusCode.Internal, and the caller reports its upstream as down.
        // On 2026-09-15 that is how operator 789 (DGSN 789) killed declare-payment for SoftPOS
        // 18000023 — the one live operator whose ParentCompanyId is NULL, mapped into
        // GetOperatorByCodeResponse.ParentCompanyId, answered PAYMENT_DIRECTORY_UNAVAILABLE / 503 as
        // though MerchantConfiguration were down. It was up; one nullable column was empty.
        //
        // Every DTO -> protobuf map below therefore carries AddTransform<string>(s => s ?? ""), which
        // is per-map (DTO-to-DTO and entity-to-DTO maps keep their null semantics untouched) and
        // per-member-type, so it also covers the next nullable column someone adds. "" is not a
        // stand-in for null here: in proto3 it IS how an absent string travels, and it is what every
        // consumer in this platform already reads as absent.
        // --------------------------------------------------------------------------------------------

        CreateMap<ActorType, ActorTypeDto>();

        CreateMap<OperatorType, OperatorTypeDto>();

        CreateMap<PdvType, PdvTypeDto>();

        CreateMap<TerminalStatus, TerminalStatusDto>();

        CreateMap<Actor, ActorDto>();

        CreateMap<Biller, BillerDto>();

        CreateMap<Operator, OperatorDto>();

        CreateMap<PointsOfService, PointsOfServiceDto>();

        CreateMap<TerminalBrand, TerminalBrandDto>();

        CreateMap<TerminalModel, TerminalModelDto>();

        CreateMap<TerminalOperatingSystem, TerminalOperatingSystemDto>();

        CreateMap<TerminalType, TerminalTypeDto>();

        CreateMap<TerminalCapacity, TerminalCapacityDto>();

        CreateMap<OperatorBiller, OperatorBillerDto>();

        CreateMap<ActorPaymentMethod, ActorPaymentMethodDto>();

        CreateMap<CMIBills.MerchantConfiguration.ActorMenuLines.ActorMenuLine, CMIBills.MerchantConfiguration.ActorMenuLines.ActorMenuLineDto>();

        CreateMap<ActorRelationType, ActorRelationTypeDto>();

        CreateMap<ActorRelation, ActorRelationDto>();

        // New Maps

        CreateMap<PdvCompleteInfo, PdvInfoDto>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.PdvId.ToString()))
                .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src => src.TenantId.HasValue ? src.TenantId.ToString() : string.Empty))
                .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src => src.ActorId.ToString()))
                .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId.ToString()))
                .ForMember(dest => dest.PdvTypeId, opt => opt.MapFrom(src => src.PdvTypeId.ToString()))
                .ForMember(dest => dest.ParentActorId, opt => opt.MapFrom(src => src.ParentActorId.ToString()))
                .ForMember(dest => dest.MaxDailyLimit, opt => opt.MapFrom(src => (double)src.MaxDailyLimit))
                .ForMember(dest => dest.MaxMonthlyLimit, opt => opt.MapFrom(src => (double)src.MaxMonthlyLimit))
                .ForMember(dest => dest.CurrentDailyVolume, opt => opt.MapFrom(src => (double)src.CurrentDailyVolume))
                .ForMember(dest => dest.CurrentMonthlyVolume, opt => opt.MapFrom(src => (double)src.CurrentMonthlyVolume))
                // New Maps:
                .ForMember(dest => dest.BillGroupId, opt => opt.MapFrom(src => src.BillGroupId ?? string.Empty))
                .ForMember(dest => dest.PrintMode, opt => opt.MapFrom(src => (int)src.PrintMode))
                .ForMember(dest => dest.PrintReceiptTypes, opt => opt.MapFrom(src => src.PrintReceiptTypes));
        // DTO to gRPC Response mapping

        CreateMap<PdvInfoDto, GetPdvByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
                .ForMember(dest => dest.LastMaintenanceDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.LastMaintenanceDate.ToUniversalTime())))
                .ForMember(dest => dest.NextMaintenanceDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.NextMaintenanceDate.ToUniversalTime())))
                //New mappings
                .ForMember(dest => dest.BillGroupId, opt => opt.MapFrom(src => src.BillGroupId ?? string.Empty))
                .ForMember(dest => dest.PrintMode, opt => opt.MapFrom(src => src.PrintMode))
                .ForMember(dest => dest.PrintReceiptTypes, opt => opt.MapFrom(src => src.PrintReceiptTypes ?? string.Empty));

        CreateMap<Bill, BillDto>();

        CreateMap<OperatorCompleteInfo, OperatorInfoDto>()
         .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.OperatorId.ToString()))
         .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src => src.TenantId.HasValue ? src.TenantId.ToString() : string.Empty))
         .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src => src.ActorId.ToString()))
         .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId.ToString()))
         .ForMember(dest => dest.OperatorTypeId, opt => opt.MapFrom(src => src.OperatorTypeId.ToString()))
         .ForMember(dest => dest.ParentCompanyId, opt => opt.MapFrom(src => src.ParentCompanyId.ToString()));

        CreateMap<BillerCompleteInfo, BillerInfoDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.BillerId.ToString()))
            .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src => src.TenantId.HasValue ? src.TenantId.ToString() : string.Empty))
            .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src => src.ActorId.ToString()))
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId.ToString()))
            .ForMember(dest => dest.ParentActorId, opt => opt.MapFrom(src => src.ParentActorId.ToString()))
            .ForMember(dest => dest.CreditLimit, opt => opt.MapFrom(src => (double)src.CreditLimit))
            .ForMember(dest => dest.CommissionRate, opt => opt.MapFrom(src => (double)src.CommissionRate));

        CreateMap<BillCompleteInfo, BillInfoDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.BillId.ToString()))
            .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src => src.TenantId.HasValue ? src.TenantId.ToString() : string.Empty))
            .ForMember(dest => dest.BillerId, opt => opt.MapFrom(src => src.BillerId.ToString()));

        // InfoDto to gRPC Response mappings
        CreateMap<OperatorInfoDto, GetOperatorByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.LicenseExpiryDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.LicenseExpiryDate.ToUniversalTime())));

        CreateMap<BillerInfoDto, GetBillerByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.ContractStartDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.ContractStartDate.ToUniversalTime())))
            .ForMember(dest => dest.ContractEndDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.ContractEndDate.ToUniversalTime())));

        CreateMap<BillInfoDto, GetBillByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.SyncDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.SyncDate.ToUniversalTime())));

        // Actor DTO -> gRPC Response
        CreateMap<ActorDto, ActorResponse>().AddTransform<string>(s => s ?? string.Empty);

        // ActorType DTO -> gRPC Response
        CreateMap<ActorTypeDto, GetActorTypeByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Label, opt => opt.MapFrom(src => src.Label))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp));

        // TerminalType DTO -> gRPC Response
        CreateMap<TerminalTypeDto, GetTerminalTypeByIdResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.Category, opt => opt.MapFrom(src => src.Category))
            .ForMember(dest => dest.SupportedOperations, opt => opt.MapFrom(src => src.SupportedOperations))
            .ForMember(dest => dest.SecurityFeatures, opt => opt.MapFrom(src => src.SecurityFeatures))
            .ForMember(dest => dest.ConnectivityRequirements, opt => opt.MapFrom(src => src.ConnectivityRequirements))
            .ForMember(dest => dest.PowerRequirements, opt => opt.MapFrom(src => src.PowerRequirements))
            .ForMember(dest => dest.EnvironmentalRequirements, opt => opt.MapFrom(src => src.EnvironmentalRequirements))
            .ForMember(dest => dest.ComplianceStandards, opt => opt.MapFrom(src => src.ComplianceStandards))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp));

        CreateMap<Biller, BillerWithActorDto>();
        CreateMap<Operator, OperatorWithActorDto>();
        CreateMap<PointsOfService, PointsOfServiceWithActorDto>();

        CreateMap<BillGroup, BillGroupDto>();
        CreateMap<BillGroup, BillGroupExcelDto>();

        CreateMap<Form, FormDto>();
        CreateMap<Form, FormExcelDto>();

        CreateMap<FormLine, FormLineDto>();

        // (duplicate CreateMap<Form, FormDto>() removed - it was declared twice in this same
        //  profile, which AssertConfigurationIsValid refuses as a collision risk)

        CreateMap<MenuLine, MenuLineDto>();
        CreateMap<MenuLine, MenuLineExcelDto>();

        CreateMap<BillCreateWithBillerCodeDto, Bill>()
            .ForMember(dest => dest.BillerId, opt => opt.Ignore()) // Will set manually
            .ForMember(dest => dest.TenantId, opt => opt.Ignore())
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreationTime, opt => opt.Ignore())
            .ForMember(dest => dest.CreatorId, opt => opt.Ignore())
            .ForMember(dest => dest.LastModificationTime, opt => opt.Ignore())
            .ForMember(dest => dest.LastModifierId, opt => opt.Ignore())
            .ForMember(dest => dest.DeletionTime, opt => opt.Ignore())
            .ForMember(dest => dest.DeleterId, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.Ignore())
            .ForMember(dest => dest.ExtraProperties, opt => opt.Ignore());

        CreateMap<BillerDto, BillerWithActorDto>()
            .ForMember(dest => dest.Actor, opt => opt.Ignore());

        // Needed to map actor billers to grouped billers
        CreateMap<BillerWithActorDto, BillerWithActorAndWithBillsDto>()
            .ForMember(dest => dest.Bills, opt => opt.Ignore())
            .ForMember(dest => dest.TotalBills, opt => opt.Ignore());

        // Optional but recommended
        CreateMap<Biller, BillerWithActorAndWithBillsDto>()
            .IncludeBase<Biller, BillerWithActorDto>()
            .ForMember(dest => dest.Bills, opt => opt.Ignore())
            .ForMember(dest => dest.TotalBills, opt => opt.Ignore());

        CreateMap<FormDto, FormResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.BillId, opt => opt.MapFrom(src => src.BillId.HasValue ? src.BillId.Value.ToString() : null))
            .ForMember(dest => dest.FormType, opt => opt.MapFrom(src => src.FormType.HasValue ? (int)src.FormType.Value : (int?)null))
            .ForMember(dest => dest.Layout, opt => opt.MapFrom(src => src.Layout.HasValue ? (int)src.Layout.Value : (int?)null))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src => src.CreatorId.HasValue ? src.CreatorId.Value.ToString() : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src => src.LastModifierId.HasValue ? src.LastModifierId.Value.ToString() : null))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src => Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(src.CreationTime.ToUniversalTime())))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src => src.LastModificationTime.HasValue
                ? Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(src.LastModificationTime.Value.ToUniversalTime())
                : null));

        // Map FormLineDto to FormLineResponse
        CreateMap<FormLineDto, FormLineResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.FormId, opt => opt.MapFrom(src => src.FormId.ToString()))
            .ForMember(dest => dest.FieldType, opt => opt.MapFrom(src => (int)src.FieldType))
            .ForMember(dest => dest.StorageType, opt => opt.MapFrom(src => (int)src.StorageType))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src => src.CreatorId.HasValue ? src.CreatorId.Value.ToString() : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src => src.LastModifierId.HasValue ? src.LastModifierId.Value.ToString() : null))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src => Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(src.CreationTime.ToUniversalTime())))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src => src.LastModificationTime.HasValue
                ? Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(src.LastModificationTime.Value.ToUniversalTime())
                : null));

        CreateMap<SystemKeyDto, SystemKeyResponse>().AddTransform<string>(s => s ?? string.Empty);

        CreateMap<UserActorAssignment, UserActorAssignmentDto>();
        CreateMap<UserActorAssignment, UserActorAssignmentExcelDto>();

        // FatouratiSystemKey: NEVER expose EncryptedSecretKey via DTO
        CreateMap<FatouratiSystemKey, FatouratiSystemKeyDto>();

        

        CreateMap<UserAccessCacheDto, GetUserAccessTreeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId.ToString()))
            .ForMember(dest => dest.OperatorIds, opt => opt.MapFrom(src => src.OperatorIds.Select(id => id.ToString())))
            .ForMember(dest => dest.PdvIds, opt => opt.MapFrom(src => src.PdvIds.Select(id => id.ToString())))
            .ForMember(dest => dest.TerminalIds, opt => opt.MapFrom(src => src.TerminalIds.Select(id => id.ToString())))
            .ForMember(dest => dest.AssignedActorType, opt => opt.MapFrom(src => src.AssignedActorType.HasValue ? (ActorTypeGrpc)src.AssignedActorType.Value : ActorTypeGrpc.Unknown))
            .ForMember(dest => dest.CalculatedAt, opt => opt.MapFrom(src => Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(src.CalculatedAt.ToUniversalTime())))
            .ForMember(dest => dest.IsEmpty, opt => opt.MapFrom(src => src.OperatorIds.Count == 0 && src.PdvIds.Count == 0 && src.TerminalIds.Count == 0))
            .ForMember(dest => dest.AccessTokenTtlMinutes, opt => opt.MapFrom(src => src.AccessTokenTtlMinutes))
            .ForMember(dest => dest.RefreshTokenTtlMinutes, opt => opt.MapFrom(src => src.RefreshTokenTtlMinutes));


    }
}