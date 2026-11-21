using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.PaymentModes;
using AutoMapper;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Refunds;
using CMIBills.Payment.Services.Dtos.Grpc.Bill;
using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Shared;
using System;
using Volo.Abp.AutoMapper;
using Volo.Abp.Guids;

namespace CMIBills.Payment.ObjectMapping;

public class PaymentApplicationAutoMapperProfile : Profile
{
    public PaymentApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
        * Alternatively, you can split your mapping configurations
        * into multiple profile classes for a better organization. */

        CreateMap<PaymentMethod, PaymentMethodDto>();

        CreateMap<Receipt, ReceiptDto>();

        CreateMap<CMIBills.Payment.Payments.Payment, PaymentDto>();
        CreateMap<CMIBills.Payment.Payments.Payment, PaymentExcelDto>();

        CreateMap<ActorPaymentMethod, ActorPaymentMethodDto>();

        // ?? Add this mapping
        CreateMap<CMIBills.Payment.Payments.Payment, PaymentCreateDto>()
            .ForMember(dest => dest.Reference, opt => opt.MapFrom(src => src.Reference))
            .ForMember(dest => dest.ExternalRef, opt => opt.MapFrom(src => src.ExternalRef))
            .ForMember(dest => dest.PaymentStatus, opt => opt.MapFrom(src => src.PaymentStatus))
            .ForMember(dest => dest.TotalAmount, opt => opt.MapFrom(src => src.TotalAmount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.Currency))
            .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => src.PaymentMethod))
            .ForMember(dest => dest.PaymentMode, opt => opt.MapFrom(src => src.PaymentMode))
            .ForMember(dest => dest.FailureReason, opt => opt.MapFrom(src => src.FailureReason))
            .ForMember(dest => dest.TransactionRef, opt => opt.MapFrom(src => src.TransactionRef))
            .ForMember(dest => dest.TerminalRef, opt => opt.MapFrom(src => src.TerminalRef))
            .ForMember(dest => dest.TerminalId, opt => opt.MapFrom(src => src.TerminalId))
            .ForMember(dest => dest.TransactionId, opt => opt.MapFrom(src => src.TransactionId))
            .ForMember(dest => dest.PaymentChannel, opt => opt.MapFrom(src => src.PaymentChannel))
            .ForMember(dest => dest.OperatorCode, opt => opt.MapFrom(src => src.OperatorCode))
            // map the extra fields
            .ForMember(dest => dest.Articles, opt => opt.MapFrom(src => src.Articles))
            .ForMember(dest => dest.Store, opt => opt.MapFrom(src => src.Store))
            .ForMember(dest => dest.PdvCode, opt => opt.MapFrom(src => src.PdvCode))
            .ForMember(dest => dest.CashierId, opt => opt.MapFrom(src => src.CashierId))
            .ForMember(dest => dest.QrCode, opt => opt.MapFrom(src => src.QrCode))
            .ForMember(dest => dest.SerialNumber, opt => opt.MapFrom(src => src.SerialNumber))
            .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.OrderId))
            .ForMember(dest => dest.CreancierId, opt => opt.MapFrom(src => src.CreancierId))
            .ForMember(dest => dest.CreanceId, opt => opt.MapFrom(src => src.CreanceId))
            .ForMember(dest => dest.RefReglement, opt => opt.MapFrom(src => src.RefReglement))
            .ForMember(dest => dest.CodeReconciliation, opt => opt.MapFrom(src => src.CodeReconciliation))
            .ForMember(dest => dest.IsTotal, opt => opt.MapFrom(src => src.IsTotal));

        // ======================
        // gRPC ? DTO Mappings
        // ======================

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

        // --------------------------------------------------------------------------------------------
        // Every Guid.Parse below is reading a proto3 STRING off the wire, and proto3 spells "absent"
        // as the empty string — Guid.Parse("") is a FormatException, which inside a map becomes an
        // AutoMapperMappingException and leaves as a 500. Most sites here already guarded; thirteen did
        // not, and on 2026-09-15 ParentCompanyId was the one that mattered: operator 789 has no parent
        // company, so MerchantConfiguration sent "" and declare-payment died on the way back in — the
        // mirror of the null that killed it on the way out.
        //
        // Guid.Empty is this file's existing convention for an absent id (see the PDV and Actor maps
        // above); the nullable destinations keep returning null.
        // --------------------------------------------------------------------------------------------
        CreateMap<GetOperatorByCodeResponse, OperatorCompleteInfo>()
            .ForMember(d => d.OperatorId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.Id) ? Guid.Empty : Guid.Parse(s.Id)))
            .ForMember(d => d.TenantId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.TenantId) ? (Guid?)null : Guid.Parse(s.TenantId)))
            .ForMember(d => d.ActorId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ActorId) ? Guid.Empty : Guid.Parse(s.ActorId)))
            .ForMember(d => d.ActorTypeId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ActorTypeId) ? Guid.Empty : Guid.Parse(s.ActorTypeId)))
            .ForMember(d => d.OperatorTypeId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.OperatorTypeId) ? Guid.Empty : Guid.Parse(s.OperatorTypeId)))
            .ForMember(d => d.ParentCompanyId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ParentCompanyId) ? Guid.Empty : Guid.Parse(s.ParentCompanyId)))
            .ForMember(d => d.LicenseExpiryDate, opt => opt.MapFrom(s => s.LicenseExpiryDate.ToDateTime()));

        CreateMap<GetBillerByCodeResponse, BillerCompleteInfo>()
            .ForMember(d => d.BillerId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.Id) ? Guid.Empty : Guid.Parse(s.Id)))
            .ForMember(d => d.TenantId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.TenantId) ? (Guid?)null : Guid.Parse(s.TenantId)))
            .ForMember(d => d.ActorId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ActorId) ? Guid.Empty : Guid.Parse(s.ActorId)))
            .ForMember(d => d.ActorTypeId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ActorTypeId) ? Guid.Empty : Guid.Parse(s.ActorTypeId)))
            .ForMember(d => d.ParentActorId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.ParentActorId) ? Guid.Empty : Guid.Parse(s.ParentActorId)))
            .ForMember(d => d.ContractStartDate, opt => opt.MapFrom(s => s.ContractStartDate.ToDateTime()))
            .ForMember(d => d.ContractEndDate, opt => opt.MapFrom(s => s.ContractEndDate.ToDateTime()))
            .ForMember(d => d.CreditLimit, opt => opt.MapFrom(s => (decimal)s.CreditLimit))
            .ForMember(d => d.CommissionRate, opt => opt.MapFrom(s => (decimal)s.CommissionRate));

        CreateMap<GetBillByCodeResponse, BillCompleteInfo>()
            .ForMember(d => d.BillId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.Id) ? Guid.Empty : Guid.Parse(s.Id)))
            .ForMember(d => d.TenantId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.TenantId) ? (Guid?)null : Guid.Parse(s.TenantId)))
            .ForMember(d => d.BillerId, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.BillerId) ? Guid.Empty : Guid.Parse(s.BillerId)))
            .ForMember(d => d.SyncDate, opt => opt.MapFrom(s => s.SyncDate.ToDateTime()));

        CreateMap<CMIBills.Payment.Payments.Payment, PaymentHistoryDto>()
                .ForMember(dest => dest.ExtraProperties, opt => opt.MapFrom(src => src.ExtraProperties));

        CreateMap<Refund, RefundDto>();
        CreateMap<Refund, RefundExcelDto>();

        CreateMap<FormResponse, FormCompleteInfo>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.Id) ? Guid.Empty : Guid.Parse(src.Id)))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title ?? string.Empty))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description ?? string.Empty))
            .ForMember(dest => dest.BillId, opt => opt.MapFrom(src =>
                !string.IsNullOrEmpty(src.BillId) ? Guid.Parse(src.BillId) : (Guid?)null))
            .ForMember(dest => dest.FormType, opt => opt.MapFrom(src => src.FormType ?? (int?)null))
            .ForMember(dest => dest.Version, opt => opt.MapFrom(src => src.Version))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.Layout, opt => opt.MapFrom(src => src.Layout ?? (int?)null))
            .ForMember(dest => dest.SubmitButtonText, opt => opt.MapFrom(src => src.SubmitButtonText ?? string.Empty))
            .ForMember(dest => dest.CancelButtonText, opt => opt.MapFrom(src => src.CancelButtonText ?? string.Empty))
            .ForMember(dest => dest.ShowProgressBar, opt => opt.MapFrom(src => src.ShowProgressBar))
            .ForMember(dest => dest.SubmissionLimit, opt => opt.MapFrom(src => src.SubmissionLimit ?? string.Empty))
            .ForMember(dest => dest.ConcurrencyStamp, opt => opt.MapFrom(src => src.ConcurrencyStamp))
            .ForMember(dest => dest.FormLines, opt => opt.MapFrom(src => src.FormLines))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src =>
                src.CreationTime != null ? src.CreationTime.ToDateTime() : DateTime.MinValue))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src =>
                !string.IsNullOrEmpty(src.CreatorId) ? Guid.Parse(src.CreatorId) : (Guid?)null))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src =>
                src.LastModificationTime != null ? (DateTime?)src.LastModificationTime.ToDateTime() : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src =>
                !string.IsNullOrEmpty(src.LastModifierId) ? Guid.Parse(src.LastModifierId) : (Guid?)null));

        // Map FormLineResponse (Proto) to FormLineCompleteInfo (Client DTO)
        CreateMap<FormLineResponse, FormLineCompleteInfo>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.FormId, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.FormId) ? Guid.Empty : Guid.Parse(src.FormId)))
            .ForMember(dest => dest.Label, opt => opt.MapFrom(src => src.Label))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.FieldType, opt => opt.MapFrom(src => src.FieldType))
            .ForMember(dest => dest.IsRequired, opt => opt.MapFrom(src => src.IsRequired))
            .ForMember(dest => dest.Placeholder, opt => opt.MapFrom(src => src.Placeholder ?? string.Empty))
            .ForMember(dest => dest.Order, opt => opt.MapFrom(src => src.Order))
            .ForMember(dest => dest.DefaultValue, opt => opt.MapFrom(src => src.DefaultValue ?? string.Empty))
            .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.HelpText ?? string.Empty))
            .ForMember(dest => dest.IsVisible, opt => opt.MapFrom(src => src.IsVisible))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Icon ?? string.Empty))
            .ForMember(dest => dest.IsReadOnly, opt => opt.MapFrom(src => src.IsReadOnly))
            .ForMember(dest => dest.MaxLength, opt => opt.MapFrom(src => src.MaxLength))
            .ForMember(dest => dest.MinLength, opt => opt.MapFrom(src => src.MinLength))
            .ForMember(dest => dest.MaxValue, opt => opt.MapFrom(src => (decimal)src.MaxValue))
            .ForMember(dest => dest.MinValue, opt => opt.MapFrom(src => (decimal)src.MinValue))
            .ForMember(dest => dest.Step, opt => opt.MapFrom(src => (decimal)src.Step))
            .ForMember(dest => dest.Regex, opt => opt.MapFrom(src => src.Regex ?? string.Empty))
            .ForMember(dest => dest.OptionsJson, opt => opt.MapFrom(src => src.OptionsJson ?? string.Empty))
            .ForMember(dest => dest.OptionsUrl, opt => opt.MapFrom(src => src.OptionsUrl ?? string.Empty))
            .ForMember(dest => dest.StorageType, opt => opt.MapFrom(src => src.StorageType))
            .ForMember(dest => dest.SystemKey, opt => opt.MapFrom(src => src.SystemKey ?? string.Empty))
            .ForMember(dest => dest.CreationTime, opt => opt.MapFrom(src =>
                src.CreationTime != null ? src.CreationTime.ToDateTime() : DateTime.MinValue))
            .ForMember(dest => dest.CreatorId, opt => opt.MapFrom(src =>
                !string.IsNullOrEmpty(src.CreatorId) ? Guid.Parse(src.CreatorId) : (Guid?)null))
            .ForMember(dest => dest.LastModificationTime, opt => opt.MapFrom(src =>
                src.LastModificationTime != null ? (DateTime?)src.LastModificationTime.ToDateTime() : null))
            .ForMember(dest => dest.LastModifierId, opt => opt.MapFrom(src =>
                !string.IsNullOrEmpty(src.LastModifierId) ? Guid.Parse(src.LastModifierId) : (Guid?)null))
            .ForMember(dest => dest.IsInfoToShow, opt => opt.MapFrom(src => src.IsInfoToShow));

        CreateMap<SystemKeyResponse, SystemKeyInfo>();

        CreateMap<TimeoutConfig, TimeoutConfigDto>();
        CreateMap<TimeoutConfig, TimeoutConfigCacheItem>().ReverseMap();

        CreateMap<PaymentMode, PaymentModeDto>();

        CreateMap<ActorPaymentMode, ActorPaymentModeDto>();
        CreateMap<ActorPaymentMode, ActorPaymentModeExcelDto>();
    }
}