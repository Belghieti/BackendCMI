// A device must never be told about a payment it cannot yet read.
//
// THE INCIDENT, from the .132 log:
//
//   14:54:15  POST /api/payment/initiate   starts
//   14:54:16  payment row created          (inside the open transaction)
//   14:54:17  PUSH sent to the device
//   14:54:20  device calls GET {ref}/details/1
//   14:54:21  -> 403 PAYMENT_NOT_FOUND     the row is not visible to that connection yet
//   14:54:22  initiate finishes (7.4s)     COMMIT happens here
//   14:54:59  device retries               -> 200
//
// The call site already said "Persist before notifying external system" and used autoSave: true.
// That is a FLUSH, not a commit: under the ambient transaction the rows are written and stay
// invisible to every other connection until the request ends. The device is simply faster than the
// server - three seconds against seven.
//
// These tests pin the ORDERING RULE rather than one call site, because the same shape was present at
// all five push sites. They exercise the real helper through a stand-in unit of work, so what is
// asserted is when the push runs relative to the commit, not a re-description of it.
using System;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.Payment.Payments;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.Uow;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PushAfterCommitTests : TerminalKeyedReadCharacterizationBase
    {
        /// <summary>
        /// Invokes the real <c>PushAfterCommitAsync</c>. It is private on purpose - it is an internal
        /// ordering rule, not API - and reflecting on it is a better trade than widening the surface
        /// to test it.
        /// </summary>
        private static async Task PushAfterCommitAsync(
            PaymentsAppService sut, string kind, string reference, Func<Task> push)
        {
            var method = typeof(PaymentsAppService).GetMethod(
                "PushAfterCommitAsync", BindingFlags.NonPublic | BindingFlags.Instance);

            method.ShouldNotBeNull("PushAfterCommitAsync was renamed or removed - if pushes stopped " +
                                   "being deferred, the .132 race is back");

            await (Task)method!.Invoke(sut, new object?[] { kind, reference, push })!;
        }

        private IUnitOfWorkManager Uow => ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        /// <summary>
        /// THE RULE, both halves in one test because the whole point is the ORDER: queued while the
        /// transaction is open (the row it describes is invisible to every other connection at that
        /// moment), sent once it commits.
        /// </summary>
        [Fact]
        public async Task ThePushIsQueuedUntilTheTransactionCommits_ThenSent()
        {
            var sut = CreateSut();
            var sent = false;

            using (var uow = Uow.Begin(requiresNew: true))
            {
                await PushAfterCommitAsync(sut, "PaymentPush/Card", "REF_x",
                    () => { sent = true; return Task.CompletedTask; });

                sent.ShouldBeFalse(
                    "sent inside the transaction, a device acting on this push would read a payment " +
                    "that does not exist yet - exactly the .132 incident");

                await uow.CompleteAsync();
            }

            sent.ShouldBeTrue(
                "deferring a push into oblivion would be a worse bug than sending it early");
        }

        /// <summary>
        /// A push that fails AFTER the commit must not become the caller's error. The payment is
        /// committed and real, so answering a failure would be a worse lie than the one being fixed -
        /// the device recovers by polling, and the failure is logged as an alertable event.
        /// </summary>
        [Fact]
        public async Task APushThatFailsAfterTheCommit_DoesNotFailTheRequest()
        {
            var sut = CreateSut();

            using var uow = Uow.Begin(requiresNew: true);

            await PushAfterCommitAsync(sut, "PaymentPush/Card", "REF_x",
                () => throw new InvalidOperationException("ntfy is down"));

            await Should.NotThrowAsync(uow.CompleteAsync());
        }

        /// <summary>
        /// With no ambient transaction there is nothing to wait for, and deferring would DROP the
        /// push. Pinned because the null-unit-of-work path is the one a reader assumes is unreachable.
        /// </summary>
        [Fact]
        public async Task WithNoTransactionInFlight_ThePushIsSentImmediately()
        {
            var sut = CreateSut();
            var sent = false;

            await PushAfterCommitAsync(sut, "PaymentStatus", "REF_x",
                () => { sent = true; return Task.CompletedTask; });

            sent.ShouldBeTrue("nothing was hidden, so deferring would only lose the push");
        }
    }
}
