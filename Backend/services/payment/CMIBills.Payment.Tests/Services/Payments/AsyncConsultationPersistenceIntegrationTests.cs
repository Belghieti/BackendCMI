using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.BackgroundJobs.PaymentStatuses;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Uow;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// REAL-DB proof for the async status-consultation persistence. The mocked unit tests verify the
    /// unit-of-work COMMIT CONTRACT; this test runs the actual <see cref="PaymentStatusHandler"/> against
    /// the real repository + real <see cref="IUnitOfWorkManager"/> (only the deps the REGLEE/ANNULEE paths
    /// never touch are mocked), seeds a Pending payment, drives the branch the background job takes when
    /// the auto step-check finds the transaction settled/cancelled, then RE-READS the row from the DB in a
    /// fresh unit of work — asserting the resolved status was actually PERSISTED. This is the exact
    /// behaviour a client reported as "status not updating".
    /// </summary>
    public class AsyncConsultationPersistenceIntegrationTests : PaymentIntegrationTestBase
    {
        // Real repo + real UoW manager (the genuine DB write path); mock only the unused collaborators.
        private PaymentStatusHandler CreateHandler() => new(
            ServiceProvider.GetRequiredService<IPaymentRepository>(),
            new Mock<IFatouratiApiClient>().Object,
            new Mock<IBackgroundJobManager>().Object,
            new Mock<IConfiguration>().Object,
            new Mock<ILogger<PaymentStatusHandler>>().Object,
            new Mock<IPaymentOperationExecutor>().Object,
            ServiceProvider.GetRequiredService<IUnitOfWorkManager>());

        private static Payment.Payments.Payment NewPendingPayment(Guid id) =>
            new(
                id: id,
                reference: "REF-" + id,
                totalAmount: 1000m,
                externalRef: "EXT-" + id,
                paymentStatus: PaymentStatus.Pending,
                currency: "504",
                paymentMethod: PaymentMethodCodes.FATOURATI,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                pdvCode: "PDV001",
                terminalId: Guid.NewGuid(),
                terminalRef: "TERM001",
                operatorCode: "OP001",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                store: "STORE001",
                merchantCode: "MERCH001",
                refTxSysPmt: "P-AUTH-1");

        private static PaymentStatusConsultationJobArgs Args(Payment.Payments.Payment p) => new()
        {
            PaymentId = p.Id,
            PaymentRef = p.Reference,
            FatouratiTxRef = p.ExternalRef,
            CurrentStep = 1,
            MaxSteps = 5,
            StepDelaysSeconds = new List<int> { 0, 60, 180 },
            TimeoutConfig = new TimeoutConfigDto { AsyncEnabled = true, AsyncStepDelaysJson = "[0,60,180]" },
            PaymentMethod = PaymentMethodCodes.FATOURATI,
            Pdv = new PdvCompleteInfo { ActorId = Guid.NewGuid(), ActorCode = "PDV001" },
            OriginalInput = new UpdatePaymentStatusDto { PaymentRef = p.Reference }
        };

        private static TransactionStatusResponseDto Status(string statut) =>
            new() { Statut = statut, CodeReconciliation = "REC", RefReglement = "REF" };

        private async Task SeedPendingAsync(Guid id) =>
            await WithUnitOfWorkAsync(async () =>
                await ServiceProvider.GetRequiredService<IPaymentRepository>().InsertAsync(NewPendingPayment(id), autoSave: true));

        private Task<PaymentStatus?> ReadStatusAsync(Guid id) =>
            WithUnitOfWorkAsync(async () =>
                (await ServiceProvider.GetRequiredService<IPaymentRepository>().GetAsync(id)).PaymentStatus);

        [Fact]
        public async Task Reglee_found_by_async_consultation_is_PERSISTED_as_Completed_in_the_db()
        {
            var id = Guid.NewGuid();
            await SeedPendingAsync(id);
            (await ReadStatusAsync(id)).ShouldBe(PaymentStatus.Pending); // sanity, before

            // Load like the background job does (one context), then run the handler which opens its own
            // committing unit of work — exactly the path that must persist.
            var payment = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IPaymentRepository>().GetAsync(id));
            var shouldContinue = await CreateHandler().HandleStatusResponseAsync(payment, Status(TransactionStatus.REGLEE), Args(payment));
            shouldContinue.ShouldBeFalse();

            // RE-READ from the database: the resolved status must have persisted.
            (await ReadStatusAsync(id)).ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task Annulee_found_by_async_consultation_is_PERSISTED_as_Rejected_in_the_db()
        {
            var id = Guid.NewGuid();
            await SeedPendingAsync(id);

            var payment = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IPaymentRepository>().GetAsync(id));
            await CreateHandler().HandleStatusResponseAsync(payment, Status(TransactionStatus.ANNULEE), Args(payment)); // annulation not allowed -> Rejected

            (await ReadStatusAsync(id)).ShouldBe(PaymentStatus.Rejected);
        }
    }
}
