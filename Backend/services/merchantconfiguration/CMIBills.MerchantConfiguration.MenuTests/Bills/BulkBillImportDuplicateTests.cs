// ---------------------------------------------------------------------------------------------
// Bulk / CSV bill import: duplicates INSIDE one file.
//
// The import snapshots the existing references once, before the loop, and inserts once, after it. Nothing in
// between could see a reference the same file had already taken, so two rows carrying the same Reference both
// passed validation and both were inserted — while the identical duplicate against the database was correctly
// refused. Found by the 2026-09-09 pattern sweep (finding 3).
//
// Behaviour pinned here: first row wins, later ones are reported and skipped with their own message, and the
// file is not rejected as a whole — the same outcome shape the cross-batch check already produced.
//
// Production under test:
//   services/merchantconfiguration/.../Services/Bills/BillsAppService.Extended.cs (CreateBillsInBulkAsync)
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.POSAuthentication;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.FileParses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Bills
{
    public class BulkBillImportDuplicateTests
    {
        private const string BillerCode = "0001";
        private static readonly Guid BillerId = Guid.NewGuid();

        [Fact]
        public async Task TwoRowsWithTheSameReference_OnlyTheFirstIsInserted()
        {
            var (sut, inserted) = NewSut();

            var result = await sut.CreateBillsInBulkAsync(new List<BillCreateWithBillerCodeDto>
            {
                NewRow("REF-A", "First"),
                NewRow("REF-A", "Second — same reference, same file"),
                NewRow("REF-B", "Distinct"),
            });

            inserted.Count.ShouldBe(2);
            inserted.Select(b => b.Reference).ShouldBe(new[] { "REF-A", "REF-B" }, ignoreOrder: true);

            result.TotalRequested.ShouldBe(3);
            result.FailureCount.ShouldBe(1);

            var refused = result.Items.Single(i => !i.Success);
            refused.Identifier.ShouldBe("REF-A");
            refused.RowNumber.ShouldBe(3); // the SECOND data row — row numbering starts at 2
            refused.ErrorMessage.ShouldContain("earlier row in this import");
        }

        [Fact]
        public async Task ADuplicateAgainstTheDatabase_KeepsItsOwnDistinctMessage()
        {
            // The two refusals must stay distinguishable: one says "somebody already imported this", the other
            // says "this file contradicts itself". An operator fixes them differently.
            var (sut, inserted) = NewSut(existingReferences: new[] { "REF-EXISTS" });

            var result = await sut.CreateBillsInBulkAsync(new List<BillCreateWithBillerCodeDto>
            {
                NewRow("REF-EXISTS", "Already in the database"),
                NewRow("REF-NEW", "Fine"),
                NewRow("REF-NEW", "Duplicate inside the file"),
            });

            inserted.Select(b => b.Reference).ShouldBe(new[] { "REF-NEW" });
            result.FailureCount.ShouldBe(2);

            result.Items.Single(i => i.Identifier == "REF-EXISTS" && !i.Success)
                  .ErrorMessage.ShouldBe("Bill with this reference already exists");
            result.Items.Last(i => i.Identifier == "REF-NEW" && !i.Success)
                  .ErrorMessage.ShouldContain("earlier row in this import");
        }

        [Fact]
        public async Task AFileWithNoDuplicates_IsUnaffected()
        {
            var (sut, inserted) = NewSut();

            var result = await sut.CreateBillsInBulkAsync(new List<BillCreateWithBillerCodeDto>
            {
                NewRow("REF-1", "One"), NewRow("REF-2", "Two"), NewRow("REF-3", "Three"),
            });

            inserted.Count.ShouldBe(3);
            result.FailureCount.ShouldBe(0);
        }

        // ----------------------------------------------------------------------------- fixtures

        private static BillCreateWithBillerCodeDto NewRow(string reference, string name) => new()
        {
            BillerCode = BillerCode,
            Reference = reference,
            ExternalReference = reference,
            Name = name
        };

        /// <summary>
        /// The import over substituted infrastructure: it needs only the existing-reference query, the biller
        /// code map, a mapper and the insert. <paramref name="existingReferences"/> is what the database
        /// already holds.
        /// </summary>
        private static (BillsAppService Sut, List<Bill> Inserted) NewSut(string[]? existingReferences = null)
        {
            var billRepository = Substitute.For<IBillRepository>();
            var billerRepository = Substitute.For<IBillerRepository>();
            var objectMapper = Substitute.For<IObjectMapper>();
            var inserted = new List<Bill>();

            var existing = (existingReferences ?? Array.Empty<string>())
                .Select(r => { var b = NewBill(); b.Reference = r; return b; })
                .ToList();

            billRepository
                .GetListAsync(Arg.Any<Expression<Func<Bill, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var predicate = ci.Arg<Expression<Func<Bill, bool>>>().Compile();
                    return existing.Where(predicate).ToList();
                });

            billerRepository
                .GetBillerIdsByActorCodesAsync(Arg.Any<List<string>>(), Arg.Any<CancellationToken>())
                .Returns(new Dictionary<string, Guid> { [BillerCode] = BillerId });

            objectMapper
                .Map<Bill, BillDto>(Arg.Any<Bill>())
                .Returns(ci => new BillDto { Reference = ci.Arg<Bill>().Reference });

            objectMapper
                .Map<BillCreateWithBillerCodeDto, Bill>(Arg.Any<BillCreateWithBillerCodeDto>())
                .Returns(ci =>
                {
                    var dto = ci.Arg<BillCreateWithBillerCodeDto>();
                    var bill = NewBill();
                    bill.Reference = dto.Reference;
                    bill.Name = dto.Name;
                    return bill;
                });

            billRepository
                .InsertManyAsync(Arg.Any<IEnumerable<Bill>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci => { inserted.AddRange(ci.Arg<IEnumerable<Bill>>()); return Task.CompletedTask; });

            var posGrpc = Substitute.For<POSAuthenticationPublic.POSAuthenticationPublicClient>();
            var pdvRepository = Substitute.For<IPointsOfServiceRepository>();
            var actorRepository = Substitute.For<CMIBills.MerchantConfiguration.Actors.IActorRepository>();
            var actorTypeRepository = Substitute.For<CMIBills.MerchantConfiguration.ActorTypes.IActorTypeRepository>();
            var posAuth = new POSAuthenticationService(posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper);

            var sut = new BillsAppService(
                billRepository,
                new BillManager(billRepository),
                Substitute.For<CMIBills.MerchantConfiguration.Services.Fatourati.IFatouratiGetBillsService>(),
                objectMapper,
                Substitute.For<IPointsOfServicesAppService>(),
                posAuth,
                Substitute.For<IBillGroupsAppService>(),
                billerRepository,
                new PointsOfServiceManager(pdvRepository, actorRepository, actorTypeRepository, posAuth),
                Substitute.For<IFileParserService>(),
                Substitute.For<IServiceScopeFactory>())
            {
                // STEP 2 of the import maps through the ApplicationService's ObjectMapper PROPERTY, which
                // resolves from here rather than from the injected _objectMapper — leave it out and the insert
                // succeeds, the mapping throws, and the catch reports every valid row as a failure.
                LazyServiceProvider = TpeFixtures.LazyServices(services => services.AddSingleton(objectMapper))
            };

            return (sut, inserted);
        }

        private static Bill NewBill()
        {
            var bill = (Bill)Activator.CreateInstance(typeof(Bill), nonPublic: true)!;
            bill.BillerId = BillerId;
            return bill;
        }
    }
}
