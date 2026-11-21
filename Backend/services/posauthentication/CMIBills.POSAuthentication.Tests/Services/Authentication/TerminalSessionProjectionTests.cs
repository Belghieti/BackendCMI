// ---------------------------------------------------------------------------------------------------
// The back-office sessions list (écart 5) returns a PROJECTION of SessionTokenInfo, and the reason is
// the whole test file: SessionTokenInfo.Token is the session token, in clear. Serialising that object
// over an HTTP read would hand every live session token of a terminal to anyone holding the terminal
// read permission — impersonation, not a listing.
//
// A comment saying "don't add the token" does not survive the next person adding a field. These tests
// do: the first fails on any property whose name looks like a credential, the second fails if a field
// is added to TerminalSessionDto without a deliberate decision to add it here too.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Reflection;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class TerminalSessionProjectionTests
    {
        private static PropertyInfo[] DtoProperties =>
            typeof(TerminalSessionDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        [Fact]
        public void TheSessionDto_CarriesNothingThatLooksLikeACredential()
        {
            var forbidden = new[] { "token", "secret", "password", "claim", "fingerprint", "key" };

            var offenders = DtoProperties
                .Where(p => forbidden.Any(f => p.Name.Contains(f, StringComparison.OrdinalIgnoreCase)))
                .Select(p => p.Name)
                .ToList();

            offenders.ShouldBeEmpty(
                "TerminalSessionDto is returned to the back office; a property named like a credential "
                + "means one is being published: " + string.Join(", ", offenders));
        }

        [Fact]
        public void TheSessionDto_IsExactlyTheAgreedFieldSet()
        {
            // Pinned deliberately. Growing this list is fine — doing it without noticing is not, because
            // the fields NOT here (Token, Claims, Metadata, HardwareFingerprint) are the ones that must
            // never travel.
            var expected = new[]
            {
                nameof(TerminalSessionDto.Id),
                nameof(TerminalSessionDto.TerminalId),
                nameof(TerminalSessionDto.Status),
                nameof(TerminalSessionDto.SessionType),
                nameof(TerminalSessionDto.Scope),
                nameof(TerminalSessionDto.OpenedAt),
                nameof(TerminalSessionDto.ExpiresAt),
                nameof(TerminalSessionDto.LastUsedAt),
                nameof(TerminalSessionDto.UsageCount),
                nameof(TerminalSessionDto.IpAddress),
                nameof(TerminalSessionDto.UserAgent),
                nameof(TerminalSessionDto.TrustLevel),
                nameof(TerminalSessionDto.IsHardwareAuthenticated)
            };

            DtoProperties.Select(p => p.Name).OrderBy(n => n)
                .ShouldBe(expected.OrderBy(n => n));
        }

        [Fact]
        public void SessionType_IsTheKindOfSession_AndIsNotNamedAfterTheToken()
        {
            // It maps from SessionTokenInfo.TokenType and holds "Standard" / "Temporary". Renamed on
            // the way out so the guard above needs no exception for it.
            typeof(TerminalSessionDto).GetProperty("TokenType").ShouldBeNull();
            new TerminalSessionDto { SessionType = "Standard" }.SessionType.ShouldBe("Standard");
        }

    }
}
