using AutoMapper;
using CMIBills.Authentication.POS.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace POSAuthClient;

public class POSAuthClientAutoMapperProfile : Profile
{
    public POSAuthClientAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
         * Alternatively, you can split your mapping configurations
         * into multiple profile classes for a better organization. */

        // CreateMap<ValidateSessionResponse, SessionValidationResult>()
        //         .ForMember(d => d.Success, o => o.MapFrom(s => s.Success))
        //         .ForMember(d => d.SessionToken, o => o.MapFrom(s => s.SessionToken ?? string.Empty))
        //         .ForMember(d => d.ExpiresAt, o => o.MapFrom(s => s.ExpiresAt != null ? s.ExpiresAt.ToDateTime() : (DateTime?)null))
        //         .ForMember(d => d.Permissions, o => o.MapFrom(s => s.Permissions != null ? s.Permissions.ToList() : new List<string>()))
        //         .ForMember(d => d.ErrorCode, o => o.MapFrom(s => s.ErrorCode ?? string.Empty))
        //         .ForMember(d => d.ErrorMessage, o => o.MapFrom(s => s.ErrorMessage ?? string.Empty))
        //         .ForMember(d => d.TrustLevel, o => o.MapFrom(s => s.TrustLevel ?? string.Empty))
        //         .ForMember(d => d.AuthenticatedAt, o => o.MapFrom(s => s.AuthenticatedAt != null ? s.AuthenticatedAt.ToDateTime() : (DateTime?)null))
        //         .ForMember(d => d.SessionId, o => o.MapFrom(s => s.SessionId ?? string.Empty))
        //         .ForMember(d => d.SessionData, o => o.MapFrom(s => s.SessionData != null
        //                                                 ? s.SessionData.ToDictionary(kv => kv.Key, kv => kv.Value)
        //                                                 : new Dictionary<string, string>()))
        //         .ForMember(d => d.NextAction, o => o.MapFrom(s => s.NextAction ?? string.Empty));

    }
}
