using AutoMapper;
using CMIBills.Notification.Contracts;
using CMIBills.Notification.Data;
using CMIBills.Notification.Grpc;
using Google.Protobuf.WellKnownTypes;

namespace CMIBills.Notification.ObjectMapping;

public class NotificationApplicationAutoMapperProfile : Profile
{
    public NotificationApplicationAutoMapperProfile()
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

        CreateMap<UserNotificationSettings, UserNotificationSettingsDto>();
        CreateMap<CreateUserNotificationSettingsDto, UserNotificationSettings>()
            .IgnoreAllPropertiesWithAnInaccessibleSetter()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreationTime, opt => opt.Ignore())
            .ForMember(dest => dest.CreatorId, opt => opt.Ignore())
            .ForMember(dest => dest.LastModificationTime, opt => opt.Ignore())
            .ForMember(dest => dest.LastModifierId, opt => opt.Ignore());
        CreateMap<UpdateUserNotificationSettingsDto, UserNotificationSettings>()
            .IgnoreAllPropertiesWithAnInaccessibleSetter()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreationTime, opt => opt.Ignore())
            .ForMember(dest => dest.CreatorId, opt => opt.Ignore())
            .ForMember(dest => dest.LastModificationTime, opt => opt.Ignore())
            .ForMember(dest => dest.LastModifierId, opt => opt.Ignore());


        // Request to DTO mappings
        CreateMap<CreateUserNotificationSettingsRequest, CreateUserNotificationSettingsDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
            .ForMember(dest => dest.NtfyUri, opt => opt.MapFrom(src => src.NtfyUri))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive));

        CreateMap<UpdateUserNotificationSettingsRequest, UpdateUserNotificationSettingsDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
            .ForMember(dest => dest.NtfyUri, opt => opt.MapFrom(src => src.NtfyUri))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive));

        CreateMap<SendNotificationRequest, SendNotificationDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title))
            .ForMember(dest => dest.Message, opt => opt.MapFrom(src => src.Message))
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => MapNotificationType(src.Type)))
            .ForMember(dest => dest.ImageUrl, opt => opt.MapFrom(src => src.ImageUrl != null ? src.ImageUrl : null))
            .ForMember(dest => dest.ExternalLink, opt => opt.MapFrom(src => src.ExternalLink != null ? src.ExternalLink : null))
            .ForMember(dest => dest.IsDeferred, opt => opt.MapFrom(src => src.IsDeferred));

        CreateMap<GetUserNotificationSettingsListRequest, GetUserNotificationSettingsInput>()
            .ForMember(dest => dest.SkipCount, opt => opt.MapFrom(src => src.SkipCount))
            .ForMember(dest => dest.MaxResultCount, opt => opt.MapFrom(src => src.MaxResultCount))
            .ForMember(dest => dest.Sorting, opt => opt.MapFrom(src => src.Sorting != null ? src.Sorting : null))
            .ForMember(dest => dest.Filter, opt => opt.MapFrom(src => src.Filter != null ? src.Filter : null));

        // DTO to Response mappings
        CreateMap<UserNotificationSettingsDto, UserNotificationSettingsResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
            .ForMember(dest => dest.NtfyUri, opt => opt.MapFrom(src => src.NtfyUri))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.CreationTime.ToUniversalTime())))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src => src.CreatorId.HasValue ? src.CreatorId.Value.ToString() : null))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src => src.LastModificationTime.HasValue
                ? Timestamp.FromDateTime(src.LastModificationTime.Value.ToUniversalTime())
                : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src => src.LastModifierId.HasValue ? src.LastModifierId.Value.ToString() : null));

        // Entity to Response mappings (alternative)
        CreateMap<UserNotificationSettings, UserNotificationSettingsResponse>().AddTransform<string>(s => s ?? string.Empty)
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id.ToString()))
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
            .ForMember(dest => dest.NtfyUri, opt => opt.MapFrom(src => src.NtfyUri))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src => Timestamp.FromDateTime(src.CreationTime.ToUniversalTime())))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src => src.CreatorId.HasValue ? src.CreatorId.Value.ToString() : null))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src => src.LastModificationTime.HasValue
                ? Timestamp.FromDateTime(src.LastModificationTime.Value.ToUniversalTime())
                : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src => src.LastModifierId.HasValue ? src.LastModifierId.Value.ToString() : null));
    }

    private static NotificationType MapNotificationType(NotificationTypeProto protoType)
    {
        return protoType switch
        {
            NotificationTypeProto.Text => NotificationType.Text,
            NotificationTypeProto.Image => NotificationType.Image,
            NotificationTypeProto.Link => NotificationType.Link,
            NotificationTypeProto.Deferred => NotificationType.Deferred,
            _ => NotificationType.Text
        };
    }

    private static NotificationTypeProto MapNotificationTypeToProto(NotificationType type)
    {
        return type switch
        {
            NotificationType.Text => NotificationTypeProto.Text,
            NotificationType.Image => NotificationTypeProto.Image,
            NotificationType.Link => NotificationTypeProto.Link,
            NotificationType.Deferred => NotificationTypeProto.Deferred,
            _ => NotificationTypeProto.Text
        };
    }
}