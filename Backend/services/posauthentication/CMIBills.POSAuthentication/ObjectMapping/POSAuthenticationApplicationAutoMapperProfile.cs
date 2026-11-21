using AutoMapper;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Actors;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Enums;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using CMIBills.POSAuthentication.Shared;
using CMIBills.POSAuthentication.Terminals;
using Google.Protobuf.WellKnownTypes;
using System;
using Volo.Abp.AutoMapper;

namespace CMIBills.POSAuthentication.ObjectMapping;

public class POSAuthenticationApplicationAutoMapperProfile : Profile
{
    public POSAuthenticationApplicationAutoMapperProfile()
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

        CreateMap<AuthChallenge, AuthChallengeDto>();

        // MULTI-MERCHANT (S3.3): HostedTerminals has no counterpart on the entity - the merchants on a
        // box are a separate read, attached by TerminalsAppService.GetListAsync. Ignored explicitly so
        // the mapping says so rather than relying on "no source member, therefore untouched".
        CreateMap<Terminal, TerminalDto>()
            .ForMember(dest => dest.HostedTerminals, opt => opt.Ignore())
            // Pin the entity BillGroupId -> DTO BillGroupID mapping explicitly. The names differ only in
            // casing, so AutoMapper's case-insensitive convention wires them today - but that makes it a
            // silent READ-GAP the moment strict/validated mapping is enabled. Explicit here so the rename
            // (BillGroupID -> BillGroupId, a JSON-contract change) can be deferred without risk.
            .ForMember(dest => dest.BillGroupID, opt => opt.MapFrom(src => src.BillGroupId));


        // Mapping from gRPC GetPdvByCodeResponse to PdvCompleteInfo
        CreateMap<GetPdvByCodeResponse, PdvCompleteInfo>()
            // PDV Information - Convert string to Guid
            .ForMember(dest => dest.PdvId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.Id) ? Guid.Empty : Guid.Parse(src.Id)))
            .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.TenantId) ? (Guid?)null : Guid.Parse(src.TenantId)))
            .ForMember(dest => dest.PdvTypeId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.PdvTypeId) ? Guid.Empty : Guid.Parse(src.PdvTypeId)))
            .ForMember(dest => dest.OperatingHours, opt => opt.MapFrom(src => src.OperatingHours))
            .ForMember(dest => dest.Timezone, opt => opt.MapFrom(src => src.Timezone))
            .ForMember(dest => dest.MaxDailyLimit, opt => opt.MapFrom(src => (decimal)src.MaxDailyLimit))
            .ForMember(dest => dest.MaxMonthlyLimit, opt => opt.MapFrom(src => (decimal)src.MaxMonthlyLimit))
            .ForMember(dest => dest.CurrentDailyVolume, opt => opt.MapFrom(src => (decimal)src.CurrentDailyVolume))
            .ForMember(dest => dest.CurrentMonthlyVolume, opt => opt.MapFrom(src => (decimal)src.CurrentMonthlyVolume))
            .ForMember(dest => dest.Latitude, opt => opt.MapFrom(src => src.Latitude))
            .ForMember(dest => dest.Longitude, opt => opt.MapFrom(src => src.Longitude))
            .ForMember(dest => dest.GeofenceRadius, opt => opt.MapFrom(src => src.GeofenceRadius))
            .ForMember(dest => dest.MaintenanceSchedule, opt => opt.MapFrom(src => src.MaintenanceSchedule))
            .ForMember(dest => dest.LastMaintenanceDate, opt => opt.MapFrom(src =>
                src.LastMaintenanceDate != null ? src.LastMaintenanceDate.ToDateTime() : DateTime.MinValue))
            .ForMember(dest => dest.NextMaintenanceDate, opt => opt.MapFrom(src =>
                src.NextMaintenanceDate != null ? src.NextMaintenanceDate.ToDateTime() : DateTime.MinValue))
            .ForMember(dest => dest.ParentActorId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.ParentActorId) ? Guid.Empty : Guid.Parse(src.ParentActorId)))

            .ForMember(dest => dest.BillGroupId, opt => opt.MapFrom(src => src.BillGroupId))
            .ForMember(dest => dest.PrintMode, opt => opt.MapFrom(src => (ReceiptPrintMode)src.PrintMode))
            .ForMember(dest => dest.PrintReceiptTypes, opt => opt.MapFrom(src => src.PrintReceiptTypes))


            // Actor Information - Convert string to Guid
            .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.ActorId) ? Guid.Empty : Guid.Parse(src.ActorId)))
            .ForMember(dest => dest.ActorName, opt => opt.MapFrom(src => src.ActorName))
            .ForMember(dest => dest.ActorCode, opt => opt.MapFrom(src => src.ActorCode))
            .ForMember(dest => dest.ActorDescription, opt => opt.MapFrom(src => src.ActorDescription))
            .ForMember(dest => dest.ActorIsActive, opt => opt.MapFrom(src => src.ActorIsActive))

            // Actor Type Information - Convert string to Guid
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.ActorTypeId) ? Guid.Empty : Guid.Parse(src.ActorTypeId)))
            .ForMember(dest => dest.ActorTypeCode, opt => opt.MapFrom(src => src.ActorTypeCode))
            .ForMember(dest => dest.ActorTypeLabel, opt => opt.MapFrom(src => src.ActorTypeLabel))
            .ForMember(dest => dest.ActorTypeDescription, opt => opt.MapFrom(src => src.ActorTypeDescription))
            .ForMember(dest => dest.ActorTypeIsActive, opt => opt.MapFrom(src => src.ActorTypeIsActive));

        // Mapping from domain Terminal to gRPC response GetTerminalByCodeResponse
        CreateMap<Terminal, GetTerminalByCodeResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.ActorId, opt => opt.MapFrom(src => src.ActorId.ToString()))
            // MULTI-MERCHANT (S2.2 / ADR-004): PdvId became Guid? so a Host can say "no merchant of
            // my own". Same hazard as ParentTerminalId below, and the same shape of fix: protobuf
            // string setters reject null, and AutoMapper null-propagates the nullable source member
            // instead of calling Nullable<Guid>.ToString(), so the naive src.PdvId.ToString() hands
            // the setter a null and gRPC GetTerminalByCode throws for every Host.
            .ForMember(dest => dest.PdvId, opt => opt.MapFrom(src =>
                src.PdvId.HasValue ? src.PdvId.Value.ToString() : string.Empty))
            .ForMember(dest => dest.TerminalBrandId, opt => opt.MapFrom(src => src.TerminalBrandId.ToString()))
            .ForMember(dest => dest.TerminalModelId, opt => opt.MapFrom(src => src.TerminalModelId.ToString()))
            .ForMember(dest => dest.TerminalOsId, opt => opt.MapFrom(src => src.TerminalOsId.ToString()))
            .ForMember(dest => dest.TerminalTypeId, opt => opt.MapFrom(src => src.TerminalTypeId.ToString()))
            .ForMember(dest => dest.TerminalCapacityId, opt => opt.MapFrom(src => src.TerminalCapacityId.ToString()))
            .ForMember(dest => dest.TerminalStatusId, opt => opt.MapFrom(src => src.TerminalStatusId.ToString()))
            .ForMember(dest => dest.SerialNumber, opt => opt.MapFrom(src => src.SerialNumber ?? string.Empty))
            .ForMember(dest => dest.MacAddress, opt => opt.MapFrom(src => src.MacAddress ?? string.Empty))
            .ForMember(dest => dest.IpAddress, opt => opt.MapFrom(src => src.IpAddress ?? string.Empty))
            .ForMember(dest => dest.InstallationDate, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.InstallationDate.ToUniversalTime())))
            .ForMember(dest => dest.LastActivity, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.LastActivity.ToUniversalTime())))
            .ForMember(dest => dest.BatteryLevel, opt => opt.MapFrom(src => src.BatteryLevel))
            .ForMember(dest => dest.SignalStrength, opt => opt.MapFrom(src => src.SignalStrength))
            .ForMember(dest => dest.Temperature, opt => opt.MapFrom(src => src.Temperature))
            .ForMember(dest => dest.Uptime, opt => opt.MapFrom(src => src.Uptime))
            .ForMember(dest => dest.LastRebootTime, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.LastRebootTime.ToUniversalTime())))
            .ForMember(dest => dest.ConfigurationHash, opt => opt.MapFrom(src => src.ConfigurationHash ?? string.Empty))
            .ForMember(dest => dest.Imprint, opt => opt.MapFrom(src => src.Imprint ?? string.Empty))
            .ForMember(dest => dest.PublicKey, opt => opt.MapFrom(src => src.PublicKey ?? string.Empty))
            .ForMember(dest => dest.ParentActorId, opt => opt.MapFrom(src => src.ParentActorId.ToString()))
            .ForMember(dest => dest.ExternalTerminalId, opt => opt.MapFrom(src => src.ExternalTerminalId ?? string.Empty))
            .ForMember(dest => dest.BillGroupId, opt => opt.MapFrom(src => src.BillGroupId ?? string.Empty))
            // MULTI-MERCHANT (S2.4), proto field 26. Mapped EXPLICITLY and not left to convention:
            // protobuf string setters reject null, and AutoMapper's default Guid? -> string
            // conversion produces null for an empty parent - which is every terminal today, so the
            // convention would throw on the whole fleet the moment the field was added.
            .ForMember(dest => dest.ParentTerminalId, opt => opt.MapFrom(src =>
                src.ParentTerminalId.HasValue ? src.ParentTerminalId.Value.ToString() : string.Empty));

        // Mapping from AuthenticationResultDto to ValidateSessionResponse
        CreateMap<AuthenticationResultDto, ValidateSessionResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Success, opt => opt.MapFrom(src => src.Success))
            .ForMember(dest => dest.SessionToken, opt => opt.MapFrom(src => src.SessionToken ?? string.Empty))
            .ForMember(dest => dest.ExpiresAt, opt => opt.MapFrom(src => src.ExpiresAt.HasValue ? Timestamp.FromDateTime(src.ExpiresAt.Value.ToUniversalTime()) : null))
            .ForMember(dest => dest.Permissions, opt => opt.MapFrom(src => src.Permissions))
            .ForMember(dest => dest.ErrorCode, opt => opt.MapFrom(src => src.ErrorCode ?? string.Empty))
            .ForMember(dest => dest.ErrorMessage, opt => opt.MapFrom(src => src.ErrorMessage ?? string.Empty))
            .ForMember(dest => dest.TrustLevel, opt => opt.MapFrom(src => src.TrustLevel))
            .ForMember(dest => dest.AuthenticatedAt, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.AuthenticatedAt.ToUniversalTime())))
            .ForMember(dest => dest.SessionId, opt => opt.MapFrom(src => src.SessionId.HasValue ? src.SessionId.Value.ToString() : string.Empty))
            .ForMember(dest => dest.SessionData, opt => opt.MapFrom(src => src.SessionData ?? new Dictionary<string, string>()))
            .ForMember(dest => dest.NextAction, opt => opt.MapFrom(src => src.NextAction ?? string.Empty));

        CreateMap<ActorDto, ActorResponse>().AddTransform<string>(s => s ?? string.Empty);

        // Mapping from gRPC GetActorTypeByCodeResponse -> ActorTypeDto
        CreateMap<GetActorTypeByCodeResponse, ActorTypeDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src =>
                string.IsNullOrEmpty(src.Id) ? Guid.Empty : Guid.Parse(src.Id)))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Label, opt => opt.MapFrom(src => src.Label))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp ?? string.Empty));

        CreateMap<ActorCreateDto, CreateActorRequest>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId.ToString()));

        CreateMap<ActorResponse, ActorDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp));

        CreateMap<ActorUpdateDto, UpdateActorRequest>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId.ToString()))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp ?? ""));

        CreateMap<GetActorsInput, GetActorsListRequest>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.ActorIds, opt => opt.MapFrom(src => src.ActorIds))
            .ForMember(dest => dest.FilterText, opt => opt.MapFrom(src => src.FilterText))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.ActorTypeId, opt => opt.MapFrom(src => src.ActorTypeId));



        //CreateMap<GetActorByIdResponse, ActorDto>()
        //    .ConstructUsing(src => src.Actor) // tell AutoMapper to map from the nested actor
        //    .ForMember(dest => dest, opt => opt.MapFrom(src => src.Actor));


    }
}