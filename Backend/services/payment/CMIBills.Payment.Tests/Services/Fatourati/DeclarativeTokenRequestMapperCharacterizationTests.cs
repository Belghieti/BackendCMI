// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle": the declarative token-generation mapper.
//
// MapFromDeclarePaymentRequestToGenerateTokenRequestDto carries NO AquereurID: declarative token
// generation goes to the Aggregator, not to Fatourati. The Fatourati AquereurID for a declarative
// payment appears LATER, in ProcessDeclarativePaymentWithMethodAsync => MapPaymentToFatouratiRequest,
// by which point Payment.OperatorCode already holds the client-supplied string
// (PaymentsAppService.Extended.cs:1674).
//
// This file pins the mapper's guard ORDER, because that order is what decides which error a caller
// sees when a declarative request is malformed — and because a future refactor that starts routing
// AquereurID through here must be visible.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// Production under test:
//   services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs:420-581
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using CMIBills.Payment.Consts;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.Payments;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class DeclarativeTokenRequestMapperCharacterizationTests
    {
        [Fact]
        public void Characterization_DeclareMapper_NullRequest_ThrowsArgumentNullExceptionForRequestFirst()
        {
            // request is checked before form, which is checked before systemKeys: with ALL THREE null
            // the reported parameter is "request".
            var ex = Should.Throw<ArgumentNullException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    null!, null!, null!, null!));

            ex.ParamName.ShouldBe("request");
        }

        [Fact]
        public void Characterization_DeclareMapper_NullForm_ThrowsArgumentNullExceptionForForm()
        {
            var ex = Should.Throw<ArgumentNullException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    NewRequest(), null!, null!, null!));

            ex.ParamName.ShouldBe("form");
        }

        [Fact]
        public void Characterization_DeclareMapper_NullSystemKeys_ThrowsArgumentNullExceptionForSystemKeys()
        {
            var ex = Should.Throw<ArgumentNullException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    NewRequest(), NewForm(), null!, null!));

            ex.ParamName.ShouldBe("systemKeys");
        }

        [Fact]
        public void Characterization_DeclareMapper_FormValidationErrors_ThrowCodedBusinessExceptionWithSemicolonJoinedErrors()
        {
            var form = new FormCompleteInfo
            {
                FormLines = new List<FormLineCompleteInfo>
                {
                    new FormLineCompleteInfo { Name = "cin", Label = "CIN", IsActive = true, IsRequired = true },
                    new FormLineCompleteInfo { Name = "tel", Label = "Telephone", IsActive = true, IsRequired = true }
                }
            };

            var request = NewRequest();
            request.FormValues = new List<FormValueDto>();

            var ex = Should.Throw<BusinessException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    request, form, new List<SystemKeyInfo>(), null!));

            ex.Code.ShouldBe(PaymentErrorCodes.VALIDATION_FORM_VALIDATION_FAILED);
            ex.Message.ShouldBe("Form validation failed");
            ex.Data["Errors"].ShouldBe("Field 'CIN' is required.; Field 'Telephone' is required.");
        }

        [Fact]
        public void Characterization_DeclareMapper_InactiveFormLines_AreNotValidated()
        {
            var form = new FormCompleteInfo
            {
                FormLines = new List<FormLineCompleteInfo>
                {
                    new FormLineCompleteInfo { Name = "cin", Label = "CIN", IsActive = false, IsRequired = true },
                    NewAmountLine("abc-not-a-number")
                }
            };

            var request = NewRequest();
            request.FormValues = new List<FormValueDto>
            {
                new FormValueDto { Name = "amount", Value = "abc-not-a-number" }
            };

            // The inactive required line produced no validation error, so execution reached the
            // amount parse and failed there instead.
            var ex = Should.Throw<BusinessException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    request, form, NewAmountSystemKeys(), null!));

            ex.Code.ShouldBe("Invalid amount value: abc-not-a-number");
        }

        [Fact]
        public void Characterization_DeclareMapper_UnparsableArticleAmount_PutsTheHumanTextInTheErrorCode_NotTheMessage()
        {
            var form = new FormCompleteInfo
            {
                FormLines = new List<FormLineCompleteInfo> { NewAmountLine("not-a-number") }
            };

            var request = NewRequest();
            request.FormValues = new List<FormValueDto>
            {
                new FormValueDto { Name = "amount", Value = "not-a-number" }
            };

            var ex = Should.Throw<BusinessException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    request, form, NewAmountSystemKeys(), null!));

            // RECORDED AS-IS: production calls `new BusinessException($"Invalid amount value: {amount}")`,
            // and BusinessException's FIRST positional parameter is `code`, not `message`. So the
            // human-readable text is published as the ERROR CODE, and Message stays at the framework
            // default. A caller matching on Code sees an unbounded, value-dependent code string.
            ex.Code.ShouldBe("Invalid amount value: not-a-number");
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");
        }

        [Fact]
        public void Characterization_DeclareMapper_MissingArticleAmount_ReportsAnEmptyAmountInTheErrorCode()
        {
            var form = new FormCompleteInfo
            {
                FormLines = new List<FormLineCompleteInfo> { NewAmountLine(defaultValue: null) }
            };

            var request = NewRequest();
            request.FormValues = new List<FormValueDto>();

            var ex = Should.Throw<BusinessException>(
                () => FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    request, form, NewAmountSystemKeys(), null!));

            ex.Code.ShouldBe("Invalid amount value: ");
        }

        [Fact]
        public void Characterization_DeclareMapper_HappyPath_CarriesNoAquereurId_AndUsesTheAggregatorPaymentMode()
        {
            var form = new FormCompleteInfo
            {
                FormLines = new List<FormLineCompleteInfo> { NewAmountLine("250.75") }
            };

            var request = NewRequest();
            request.FormValues = new List<FormValueDto>
            {
                new FormValueDto { Name = "amount", Value = "250.75" }
            };

            var biller = new BillerCompleteInfo { IsCancelable = true, IsAutoConfirmed = true };

            var dto = FatouratiRequestMapper.MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                request, form, NewAmountSystemKeys(), biller);

            dto.TotalAmount.ShouldBe(250.75m);
            dto.Items.Count.ShouldBe(1);
            dto.Items[0].Amount.ShouldBe(250.75m);
            dto.Items[0].Id.ShouldBe(request.BillCode);
            dto.Items[0].Due.ShouldBe(false);

            dto.PaymentType.ShouldBe("TOTAL");
            dto.Language.ShouldBe("fr");
            dto.Currency.ShouldBe("504");
            dto.CountryCode.ShouldBe("MA");
            dto.CashierId.ShouldBe(request.TerminalCode);
            dto.isCancellable.ShouldBe(true);
            dto.AutoConfirmPayment.ShouldBe(1);

            // PaymentMode "1" (CARD) maps to the aggregator's TPE, and no QR code is requested.
            dto.PaymentMode.ShouldBe(PaymentModesAggregator.TPE);
            dto.GenerateQrCode.ShouldBe(false);

            // OrderId is a freshly generated 15-digit numeric string.
            dto.OrderId.ShouldMatch("^[0-9]{15}$");
        }

        #region Fixtures

        private static DeclarePaymentRequest NewRequest()
        {
            return new DeclarePaymentRequest
            {
                OperatorCode = "987",
                PaymentMode = PaymentMethodCodes.CARD,
                TerminalCode = "TRM-1",
                BillerCode = "9999",
                BillCode = "06",
                PdvCode = "PDV001",
                FormValues = new List<FormValueDto>()
            };
        }

        private static FormCompleteInfo NewForm()
        {
            return new FormCompleteInfo { FormLines = new List<FormLineCompleteInfo>() };
        }

        private static FormLineCompleteInfo NewAmountLine(string? defaultValue)
        {
            return new FormLineCompleteInfo
            {
                Name = "amount",
                Label = "Montant",
                IsActive = true,
                IsRequired = false,
                SystemKey = SystemKeys.ArticleAmount,
                DefaultValue = defaultValue!
            };
        }

        private static List<SystemKeyInfo> NewAmountSystemKeys()
        {
            return new List<SystemKeyInfo>
            {
                new SystemKeyInfo { Key = SystemKeys.ArticleAmount, DisplayName = "Montant" }
            };
        }

        #endregion
    }
}
