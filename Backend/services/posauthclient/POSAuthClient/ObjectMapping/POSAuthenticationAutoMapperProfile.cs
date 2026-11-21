//using AutoMapper;
//using CMIBills.Authentication.POS.Models;
//using CMIBills.POSAuthentication;
//using System;
//using System.Linq;

//namespace CMIBills.Authentication.POS.ObjectMapping
//{
//    public class POSAuthenticationAutoMapperProfile : Profile
//    {
//        public POSAuthenticationAutoMapperProfile()
//        {
//            CreateMap<ValidateSessionResponse, SessionValidationResult>()
//                .ForMember(dest => dest.ExpiresAt, opt => opt.MapFrom(src => 
//                    src.ExpiresAt != null ? src.ExpiresAt.ToDateTime() : (DateTime?)null))
//                .ForMember(dest => dest.AuthenticatedAt, opt => opt.MapFrom(src => 
//                    src.AuthenticatedAt != null ? src.AuthenticatedAt.ToDateTime() : (DateTime?)null))
//                .ForMember(dest => dest.Permissions, opt => opt.MapFrom(src => src.Permissions.ToList()))
//                .ForMember(dest => dest.SessionData, opt => opt.MapFrom(src => 
//                    src.SessionData.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)));
//        }
//    }
//}
