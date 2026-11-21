// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of the Payment entity's terminal/actor columns: what a payment carries at
// creation and what actually round-trips through the database
// (Entities/Payments/Payment.cs, Payment.Extended.cs, PaymentManager.cs, Data/PaymentDbContext.cs).
//
// These tests describe the behaviour of the CURRENT code and are expected to be GREEN. A failure
// means either a real regression or a deliberate change that must be reviewed and re-recorded here.
//
// This is where OperatorCode / MerchantCode / SerialNumber are asserted, because PaymentHistoryDto
// has no member for any of them — they are simply not observable through the history or
// by-reference endpoints.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.Payment.Data;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentTerminalColumnsCharacterizationTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid Terminal = Guid.Parse("e0000000-0000-0000-0000-000000000001");

        [Fact]
        public async Task Characterization_Payment_RoundTripsTerminalIdTerminalRefOperatorCodeAndPdvCodeExactlyAsConstructed()
        {
            var id = Guid.NewGuid();
            var payment = new Payment.Payments.Payment(
                id: id,
                reference: "REF_" + id,
                totalAmount: 1234.50m,
                paymentStatus: PaymentStatus.Initiated,
                currency: "504",
                paymentMethod: PaymentMethodCodes.CARD,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                transactionRef: "TOK-1",
                terminalRef: "TERM001",
                terminalId: Terminal,
                store: "STORE001",
                pdvCode: "PDV001",
                cashierId: "C1",
                qrCode: "QR",
                serialNumber: "SN-1",
                orderId: "O1",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                paymentChannel: "9",
                operatorCode: "OP001",
                merchantCode: "MERCH001");

            await InsertPaymentAsync(payment);

            // Re-read in a FRESH unit of work: everything below survived the mapping, not just the
            // in-memory object graph.
            var reloaded = await ReadPaymentAsync(id);

            reloaded.TerminalId.ShouldBe(Terminal);
            reloaded.TerminalRef.ShouldBe("TERM001");
            reloaded.OperatorCode.ShouldBe("OP001");
            reloaded.PdvCode.ShouldBe("PDV001");
            reloaded.MerchantCode.ShouldBe("MERCH001");
            reloaded.SerialNumber.ShouldBe("SN-1");
            reloaded.PaymentChannel.ShouldBe("9");
            reloaded.Store.ShouldBe("STORE001");
            reloaded.CashierId.ShouldBe("C1");
            reloaded.OrderId.ShouldBe("O1");
            reloaded.CreancierId.ShouldBe("CRED001");
            reloaded.CreanceId.ShouldBe("CREANCE001");
            reloaded.TransactionRef.ShouldBe("TOK-1");
            reloaded.TotalAmount.ShouldBe(1234.50m);
            reloaded.Currency.ShouldBe("504");
            reloaded.PaymentMethod.ShouldBe("1");
            reloaded.PaymentMode.ShouldBe("TPE_PUSH");
            reloaded.PaymentStatus.ShouldBe(PaymentStatus.Initiated);
            reloaded.Articles.ShouldBeEmpty();
            reloaded.IsTotal.ShouldBe(true);        // constructor default when the arg is null
            reloaded.TenantId.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_Payment_PaymentStatusIsPersistedAsItsSTRINGName()
        {
            var id = Guid.NewGuid();
            await InsertPaymentAsync(NewPayment("REF-STR", Terminal, PaymentStatus.Initiated, id: id));

            var stored = await WithUnitOfWorkAsync(async () =>
            {
                var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
                var connection = db.Database.GetDbConnection();
                await using var command = connection.CreateCommand();
                command.CommandText = @"SELECT ""PaymentStatus"" FROM ""Payments"" WHERE ""Id"" = $id";
                var parameter = command.CreateParameter();
                parameter.ParameterName = "$id";
                parameter.Value = id; // bound as a GUID so it matches how EF wrote the column
                command.Parameters.Add(parameter);
                return (string?)await command.ExecuteScalarAsync();
            });

            // HasConversion<string>() — not the enum's numeric value.
            stored.ShouldBe("Initiated");
        }

        [Fact]
        public async Task Characterization_PaymentManagerCreate_LeavesPdvCodeStoreAndMerchantCodeNull()
        {
            var created = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<PaymentManager>().CreateAsync(
                    reference: "REF-M",
                    totalAmount: 100m,
                    terminalRef: "TERM001",
                    terminalId: Terminal,
                    operatorCode: "OP001",
                    paymentChannel: "9"));

            var reloaded = await ReadPaymentAsync(created.Id);

            // The manager sets only the PaymentBase block...
            reloaded.TerminalId.ShouldBe(Terminal);
            reloaded.TerminalRef.ShouldBe("TERM001");
            reloaded.OperatorCode.ShouldBe("OP001");
            reloaded.PaymentChannel.ShouldBe("9");

            // ...and passes eight literal nulls for the Payment-derived block. Consequence: a payment
            // created this way is invisible to every PdvCode-keyed lookup, while still being readable
            // by reference to any caller whose scope contains its terminal.
            reloaded.Store.ShouldBeNull();
            reloaded.PdvCode.ShouldBeNull();
            reloaded.CashierId.ShouldBeNull();
            reloaded.QrCode.ShouldBeNull();
            reloaded.SerialNumber.ShouldBeNull();
            reloaded.OrderId.ShouldBeNull();
            reloaded.CreancierId.ShouldBeNull();
            reloaded.CreanceId.ShouldBeNull();
            reloaded.MerchantCode.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_PaymentManagerCreate_RejectsANonPositiveAmount()
        {
            var ex = await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<PaymentManager>().CreateAsync(
                    reference: "REF-ZERO", totalAmount: 0m, terminalId: Terminal)));

            ex.Code.ShouldBe("PAYMENT_INVALID_AMOUNT");
            ex.Message.ShouldBe("Payment amount must be strictly positive.");
        }

        [Fact]
        public void Characterization_Payment_NullReference_ThrowsArgumentNullExceptionBeforeAnyPersistence()
        {
            var ex = Should.Throw<ArgumentNullException>(() =>
                new Payment.Payments.Payment(id: Guid.NewGuid(), reference: null!, totalAmount: 100m));

            // Check.NotNull — a plain ArgumentNullException, NOT a BusinessException.
            ex.ParamName.ShouldBe("reference");
        }

        [Fact]
        public async Task Characterization_Payment_ArticlesRoundTripThroughTheJsonColumn()
        {
            var id = Guid.NewGuid();
            var payment = NewPayment("REF-ART", Terminal, id: id);
            payment.Articles = new List<CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati.ImpayeParam>
            {
                new() { IdArticle = "ART-1", PrixTTC = 1500m, TypeArticle = 0 },
                new() { IdArticle = "ART-2", PrixTTC = 1000m, TypeArticle = 0 }
            };

            await InsertPaymentAsync(payment);
            var reloaded = await ReadPaymentAsync(id);

            reloaded.Articles.Count.ShouldBe(2);
            reloaded.Articles[0].IdArticle.ShouldBe("ART-1");
            reloaded.Articles[0].PrixTTC.ShouldBe(1500m);
            reloaded.Articles[1].IdArticle.ShouldBe("ART-2");
        }
    }
}
