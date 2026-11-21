// ---------------------------------------------------------------------------------------------------
// SECURITY REGRESSION. CachedTerminalConfigurationService must NOT be a remote service.
//
// It inherits ApplicationService only to reuse the base plumbing; it is an internal collaborator behind
// the gated TerminalConfigurationController. Without [RemoteService(false)] ABP's conventional-controller
// convention published EVERY public method on it as an ANONYMOUS HTTP endpoint, and two of them shipped:
//
//   GET  /api/merchantconfiguration/cached-terminal-configuration/by-terminal-id/{id}
//        -> 200 with no token, returning the terminal's SerialNumber (the SoftPOS device code used to
//           log in), its ntfy server URL + topic, and the merchant identity behind the box.
//   POST /api/merchantconfiguration/cached-terminal-configuration/invalidate-cache/{id}
//        -> 200 with no token: an anonymous cache-eviction write.
//
// This test fails on the code as it stood before the fix. It is reflection-only (no server, no DB), so it
// runs in the MenuTests suite and guards the attribute against a well-meaning refactor that drops it.
// ---------------------------------------------------------------------------------------------------

using System.Linq;
using System.Reflection;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.TpeConfiguration
{
    public class CachedTerminalConfigurationNotRemoteTests
    {
        /// <summary>
        /// The attribute IS the fix. ABP reads <see cref="RemoteServiceAttribute"/> to decide whether a
        /// service is published as HTTP API; <c>IsEnabled == false</c> is what keeps both routes off the
        /// wire. Pinned by reflection so it cannot be silently removed.
        /// </summary>
        [Fact]
        public void CachedTerminalConfigurationService_IsNotExposedAsARemoteService()
        {
            var attr = typeof(CachedTerminalConfigurationService)
                .GetCustomAttribute<RemoteServiceAttribute>(inherit: false);

            attr.ShouldNotBeNull(
                "CachedTerminalConfigurationService must carry [RemoteService(false)] - without it ABP " +
                "publishes its methods as anonymous HTTP endpoints, leaking the SoftPOS device code.");
            attr!.IsEnabled.ShouldBeFalse(
                "[RemoteService] is present but enabled - the service is still exposed anonymously.");
        }

        /// <summary>
        /// The reason the attribute matters: these methods are public, so without the opt-out each one is
        /// a route. Naming them keeps the test honest about exactly what would be exposed.
        /// </summary>
        [Fact]
        public void TheMethodsThatWouldOtherwiseBeAnonymousRoutes_StillExist()
        {
            var methods = typeof(CachedTerminalConfigurationService)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => m.Name)
                .ToList();

            methods.ShouldContain("GetByTerminalIdAsync");   // the reader that leaked the device code
            methods.ShouldContain("InvalidateCacheAsync");   // the anonymous write
        }
    }
}
