// The AutoMapper configuration must be valid, and a TEST has to say so before a deploy does.
//
// THE INCIDENT THIS EXISTS FOR. Adding LogoPath to the Bill ENTITY made
// `BillCreateWithBillerCodeDto -> Bill` invalid: a destination member with no source. AutoMapper
// validates its configuration when the mapper is first RESOLVED, which in this service is on the
// first request - so the build was clean, every unit test was green, and the deployed service then
// answered 500 to every endpoint that touches the mapper, not only the one using the new field.
//
// The whole service went down for one nullable string column. This turns that into a red test.
using AutoMapper;
using CMIBills.MerchantConfiguration.ObjectMapping;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.ObjectMapping
{
    public class AutoMapperConfigurationTests
    {
        /// <summary>
        /// Exactly what ABP does when it first resolves IMapper, done here instead of in production.
        /// AssertConfigurationIsValid names every unmapped destination member, so its failure message
        /// is itself the fix.
        /// </summary>
        [Fact]
        public void TheApplicationProfile_IsValid()
        {
            // This AutoMapper version takes the config action alone.
            var configuration = new MapperConfiguration(
                cfg => cfg.AddProfile<MerchantConfigurationApplicationAutoMapperProfile>());

            Should.NotThrow(() => configuration.AssertConfigurationIsValid(),
                "an entity gained a property with no source on some dto that maps INTO it. " +
                "AutoMapper validates on first resolve - in production that is the first request, " +
                "and every endpoint touching the mapper answers 500, not only the new one.");
        }
    }
}
