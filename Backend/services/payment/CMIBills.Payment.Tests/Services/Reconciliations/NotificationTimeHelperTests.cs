using System;
using System.Text.Json;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Services.Dtos.Reconciliations;
using Moq;
using Shouldly;
using Volo.Abp.Timing;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Reconciliations
{
    /// <summary>
    /// Time handling for everything CMI sends us or reads back from us.
    /// Storage frame: UTC held as Kind=Unspecified (the columns are "timestamp without time zone").
    /// </summary>
    public class NotificationTimeHelperTests
    {
        #region ToStorageUtc - all four inbound Kinds

        [Fact]
        public void ToStorageUtc_Utc_ShouldKeepTheInstantAndDropTheKind()
        {
            var input = new DateTime(2026, 7, 16, 10, 0, 0, DateTimeKind.Utc);

            var stored = NotificationTimeHelper.ToStorageUtc(input);

            stored.Kind.ShouldBe(DateTimeKind.Unspecified);
            stored.ShouldBe(new DateTime(2026, 7, 16, 10, 0, 0));
        }

        [Fact]
        public void ToStorageUtc_Local_ShouldConvertToUtc()
        {
            var input = new DateTime(2026, 7, 16, 10, 0, 0, DateTimeKind.Local);

            var stored = NotificationTimeHelper.ToStorageUtc(input);

            stored.Kind.ShouldBe(DateTimeKind.Unspecified);
            stored.ShouldBe(input.ToUniversalTime());
        }

        [Fact]
        public void ToStorageUtc_Unspecified_ShouldBeTakenAsAlreadyUtc()
        {
            // A naive timestamp on this contract means UTC; there is nothing better to assume, and
            // guessing "local" would silently shift it.
            var input = new DateTime(2026, 7, 16, 10, 0, 0, DateTimeKind.Unspecified);

            var stored = NotificationTimeHelper.ToStorageUtc(input);

            stored.Kind.ShouldBe(DateTimeKind.Unspecified);
            stored.ShouldBe(input);
        }

        [Fact]
        public void ToStorageUtc_Null_ShouldStayNull()
        {
            NotificationTimeHelper.ToStorageUtc((DateTime?)null).ShouldBeNull();
        }

        [Fact]
        public void ToStorageUtc_LocalAndItsUtcEquivalent_ShouldStoreIdentically()
        {
            // The same instant expressed two ways must land on one value: this is what stops two
            // time frames coexisting in a single column.
            var local = new DateTime(2026, 7, 16, 10, 0, 0, DateTimeKind.Local);

            NotificationTimeHelper.ToStorageUtc(local)
                .ShouldBe(NotificationTimeHelper.ToStorageUtc(local.ToUniversalTime()));
        }

        [Fact]
        public void ToStorageUtc_ShouldNeverThrow_WhateverCmiSends()
        {
            foreach (var kind in new[] { DateTimeKind.Utc, DateTimeKind.Local, DateTimeKind.Unspecified })
            {
                Should.NotThrow(() => NotificationTimeHelper.ToStorageUtc(
                    DateTime.SpecifyKind(new DateTime(2026, 7, 16, 10, 0, 0), kind)));
            }

            Should.NotThrow(() => NotificationTimeHelper.ToStorageUtc(DateTime.MinValue));
            Should.NotThrow(() => NotificationTimeHelper.ToStorageUtc(DateTime.MaxValue));
        }

        #endregion

        #region NowUtc

        [Fact]
        public void NowUtc_ShouldConvertALocalClockToUtc()
        {
            // ABP's Clock returns Kind=Local when AbpClockOptions is not configured, which is the
            // case in this service.
            var localNow = new DateTime(2026, 7, 16, 14, 0, 0, DateTimeKind.Local);
            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(localNow);

            var now = NotificationTimeHelper.NowUtc(clock.Object);

            now.Kind.ShouldBe(DateTimeKind.Unspecified);
            now.ShouldBe(localNow.ToUniversalTime());
        }

        [Fact]
        public void NowUtc_ShouldBeANoOp_IfTheClockIsAlreadyUtc()
        {
            // Stays correct if AbpClockOptions.Kind is ever switched to Utc.
            var utcNow = new DateTime(2026, 7, 16, 13, 0, 0, DateTimeKind.Utc);
            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(utcNow);

            var now = NotificationTimeHelper.NowUtc(clock.Object);

            now.ShouldBe(new DateTime(2026, 7, 16, 13, 0, 0));
        }

        #endregion

        #region ToWireUtc - the "Z" the published contract requires

        [Fact]
        public void ToWireUtc_ShouldSerializeWithTheZSuffix()
        {
            // Columns are "timestamp without time zone", so values come back Unspecified and would
            // serialize with no offset at all.
            var fromDatabase = new DateTime(2026, 7, 16, 10, 22, 31, DateTimeKind.Unspecified);

            JsonSerializer.Serialize(fromDatabase).ShouldBe("\"2026-07-16T10:22:31\"");
            JsonSerializer.Serialize(NotificationTimeHelper.ToWireUtc(fromDatabase))
                .ShouldBe("\"2026-07-16T10:22:31Z\"");
        }

        [Fact]
        public void ToWireUtc_ShouldNotShiftTheValue()
        {
            var fromDatabase = new DateTime(2026, 7, 16, 10, 22, 31);

            var wire = NotificationTimeHelper.ToWireUtc(fromDatabase);

            wire.Kind.ShouldBe(DateTimeKind.Utc);
            wire.TimeOfDay.ShouldBe(fromDatabase.TimeOfDay);
            wire.Date.ShouldBe(fromDatabase.Date);
        }

        [Fact]
        public void ToWireUtc_Null_ShouldStayNull()
        {
            NotificationTimeHelper.ToWireUtc((DateTime?)null).ShouldBeNull();
        }

        #endregion

        #region ToStorageDate - a calendar day, not an instant

        [Fact]
        public void ToStorageDate_ShouldKeepTheDay_AndNeverTimeZoneConvert()
        {
            var midnightUtc = new DateTime(2026, 7, 15, 0, 0, 0, DateTimeKind.Utc);

            var stored = NotificationTimeHelper.ToStorageDate(midnightUtc);

            // Converting this to local time on a negative-offset server would land on the 14th.
            stored!.Value.ShouldBe(new DateTime(2026, 7, 15));
            stored.Value.Kind.ShouldBe(DateTimeKind.Unspecified);
        }

        [Fact]
        public void ToStorageDate_ShouldStripTheTimeOfDay()
        {
            NotificationTimeHelper.ToStorageDate(new DateTime(2026, 7, 15, 23, 59, 59))!
                .Value.ShouldBe(new DateTime(2026, 7, 15));
        }

        [Fact]
        public void ToStorageDate_Null_ShouldStayNull()
        {
            NotificationTimeHelper.ToStorageDate(null).ShouldBeNull();
        }

        #endregion

        #region CalendarDateJsonConverter - businessDate binding

        private static DateTime? BindBusinessDate(string rawJsonValue)
        {
            var json = $"{{\"items\":[],\"businessDate\":{rawJsonValue}}}";

            var dto = JsonSerializer.Deserialize<ReconciliationRequestDto>(
                json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return dto!.BusinessDate;
        }

        [Theory]
        [InlineData("\"2026-07-15\"", "2026-07-15")]
        [InlineData("\"2026-07-15T00:00:00Z\"", "2026-07-15")]
        [InlineData("\"2026-07-16T00:30:00\"", "2026-07-16")]
        // The off-by-one cases: plain DateTime binding converts the offset to server-local time and
        // can land on the previous/next day. A business date is a calendar day, so the day CMI
        // wrote is the day we keep.
        [InlineData("\"2026-07-16T00:30:00+02:00\"", "2026-07-16")]
        [InlineData("\"2026-07-16T23:30:00-05:00\"", "2026-07-16")]
        public void BusinessDate_ShouldBindToTheDayThatWasWritten(string rawJsonValue, string expected)
        {
            BindBusinessDate(rawJsonValue)!.Value.ToString("yyyy-MM-dd").ShouldBe(expected);
        }

        [Fact]
        public void BusinessDate_ShouldBindAsUnspecified()
        {
            BindBusinessDate("\"2026-07-16T00:30:00+02:00\"")!.Value.Kind.ShouldBe(DateTimeKind.Unspecified);
        }

        [Fact]
        public void BusinessDate_PlainDateTimeBinding_WouldHaveShiftedTheDay()
        {
            // Pins the defect the converter exists to prevent: without it, this payload binds to a
            // Kind=Local value whose .Date is a different day on any server east of UTC.
            var naive = JsonSerializer.Deserialize<DateTime>("\"2026-07-16T00:30:00+02:00\"");

            naive.Kind.ShouldBe(DateTimeKind.Local);
            // The converter must not agree with the naive binding on a positive-offset server.
            var bound = BindBusinessDate("\"2026-07-16T00:30:00+02:00\"")!.Value.Date;
            bound.ShouldBe(new DateTime(2026, 7, 16));
        }

        [Fact]
        public void BusinessDate_Null_ShouldBindToNull()
        {
            BindBusinessDate("null").ShouldBeNull();
        }

        [Fact]
        public void BusinessDate_Garbage_ShouldBeRejected_NotSilentlyDefaulted()
        {
            Should.Throw<JsonException>(() => BindBusinessDate("\"not-a-date\""));
        }

        #endregion
    }
}
