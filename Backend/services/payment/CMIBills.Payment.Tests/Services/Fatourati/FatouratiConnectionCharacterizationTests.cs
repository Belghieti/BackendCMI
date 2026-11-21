// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle": the HTTP hop.
//
// The signed envelope's last stop. FatouratiConnection maps four distinct outcomes to three coded
// BusinessExceptions plus a bare TimeoutException, and it decides the request deadline. These are
// the failure branches an AquereurID/MAC change would surface through, so they are pinned here.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// Production under test:
//   services/payment/CMIBills.Payment/HttpCommunications/Fatourati/FatouratiConnection.cs
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.HttpCommunications.Fatourati;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiConnectionCharacterizationTests
    {
        private const string BaseUrl = "http://fatourati.invalid/soap";

        [Fact]
        public async Task Characterization_PostSoap_PostsTheEnvelopeVerbatimToTheConfiguredBaseUrl()
        {
            HttpRequestMessage? seenRequest = null;
            string? seenBody = null;

            var handler = new StubHandler(async (request, _) =>
            {
                seenRequest = request;
                seenBody = await request.Content!.ReadAsStringAsync();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<soap:Envelope>ok</soap:Envelope>")
                };
            });

            var connection = NewConnection(handler, out _);

            var result = await connection.PostSoapAsync("<soap:Envelope>request</soap:Envelope>");

            result.ShouldBe("<soap:Envelope>ok</soap:Envelope>");
            seenBody.ShouldBe("<soap:Envelope>request</soap:Envelope>");
            seenRequest!.Method.ShouldBe(HttpMethod.Post);
            seenRequest!.RequestUri!.ToString().ShouldBe(BaseUrl);
            seenRequest!.Content!.Headers.ContentType!.MediaType.ShouldBe("text/xml");
            seenRequest!.Content!.Headers.ContentType!.CharSet.ShouldBe("utf-8");
            seenRequest!.Content!.Headers.GetValues("SOAPAction").ToArray().ShouldBe(new[] { "" });
        }

        [Fact]
        public async Task Characterization_PostSoap_DefaultTimeout_IsThirtySeconds()
        {
            var handler = new StubHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<ok/>") }));

            var connection = NewConnection(handler, out var client);

            await connection.PostSoapAsync("<x/>");

            client.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task Characterization_PostSoap_ConfiguredSyncTimeout_IsUsedWhenNoOverrideIsPassed()
        {
            var handler = new StubHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<ok/>") }));

            var connection = NewConnection(handler, out var client, syncTimeoutSeconds: 45);

            await connection.PostSoapAsync("<x/>");

            client.Timeout.ShouldBe(TimeSpan.FromSeconds(45));
        }

        [Fact]
        public async Task Characterization_PostSoap_ExplicitTimeoutSeconds_OverridesTheConfiguredDefault()
        {
            var handler = new StubHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<ok/>") }));

            var connection = NewConnection(handler, out var client, syncTimeoutSeconds: 45);

            await connection.PostSoapAsync("<x/>", timeoutSeconds: 7);

            client.Timeout.ShouldBe(TimeSpan.FromSeconds(7));
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        public async Task Characterization_PostSoap_NonSuccessStatus_SurfacesAsUnexpectedError_NotAsHttpError(HttpStatusCode statusCode)
        {
            // RECORDED AS-IS, AND IT IS NOT WHAT THE CODE READS LIKE. PostSoapAsync does throw
            // BusinessException(FATOURATI_CONNECTION_HTTP_ERROR) on a non-2xx response — but that
            // throw sits INSIDE the same try block as the request, so its own
            // `catch (Exception ex)` arm immediately swallows it and re-wraps it as
            // FATOURATI_CONNECTION_UNEXPECTED_ERROR. FATOURATI_CONNECTION_HTTP_ERROR is therefore
            // unreachable today, and the HTTP status code never reaches the caller.
            var handler = new StubHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(statusCode) { Content = new StringContent("boom") }));

            var connection = NewConnection(handler, out _);

            var ex = await Should.ThrowAsync<BusinessException>(() => connection.PostSoapAsync("<x/>"));

            ex.Code.ShouldBe(PaymentErrorCodes.FATOURATI_CONNECTION_UNEXPECTED_ERROR);
            ex.Code.ShouldNotBe(PaymentErrorCodes.FATOURATI_CONNECTION_HTTP_ERROR);
        }

        [Fact]
        public async Task Characterization_PostSoap_HttpRequestException_ThrowsBusinessExceptionWithHttpRequestExceptionCode()
        {
            var handler = new StubHandler((_, _) =>
                Task.FromException<HttpResponseMessage>(new HttpRequestException("dns down")));

            var connection = NewConnection(handler, out _);

            var ex = await Should.ThrowAsync<BusinessException>(() => connection.PostSoapAsync("<x/>"));

            ex.Code.ShouldBe(PaymentErrorCodes.FATOURATI_CONNECTION_HTTP_REQUEST_EXCEPTION);
        }

        [Fact]
        public async Task Characterization_PostSoap_AnyOtherException_IsSwallowedIntoTheUnexpectedErrorCode()
        {
            // The original exception TYPE is lost: only the coded BusinessException escapes.
            var handler = new StubHandler((_, _) =>
                Task.FromException<HttpResponseMessage>(new InvalidOperationException("something else")));

            var connection = NewConnection(handler, out _);

            var ex = await Should.ThrowAsync<BusinessException>(() => connection.PostSoapAsync("<x/>"));

            ex.Code.ShouldBe(PaymentErrorCodes.FATOURATI_CONNECTION_UNEXPECTED_ERROR);
            ex.InnerException.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_PostSoap_Timeout_ThrowsPlainTimeoutException_NotABusinessException()
        {
            var handler = new StubHandler(async (_, cancellationToken) =>
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            var connection = NewConnection(handler, out _);

            var ex = await Should.ThrowAsync<TimeoutException>(
                () => connection.PostSoapAsync("<x/>", timeoutSeconds: 1));

            ex.ShouldNotBeAssignableTo<BusinessException>();
            ex.InnerException.ShouldNotBeNull();
            ex.InnerException!.Message.ShouldBe("Request timed out after 1 seconds");
        }

        #region Wiring helpers

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

            public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
            {
                _handler = handler;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return _handler(request, cancellationToken);
            }
        }

        private static FatouratiConnection NewConnection(
            HttpMessageHandler handler,
            out HttpClient client,
            int? syncTimeoutSeconds = null)
        {
            var httpClient = new HttpClient(handler);
            client = httpClient;

            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(httpClient);

            var settings = new Dictionary<string, string?>
            {
                ["RemoteServices:FatouratiService:BaseUrl"] = BaseUrl
            };

            if (syncTimeoutSeconds.HasValue)
            {
                settings["RemoteServices:FatouratiService:TimeOut:SyncTimeoutSeconds"] =
                    syncTimeoutSeconds.Value.ToString();
            }

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            var localizer = Substitute.For<IStringLocalizer<PaymentResource>>();
            localizer[Arg.Any<string>()]
                .Returns(callInfo => new LocalizedString(callInfo.ArgAt<string>(0), callInfo.ArgAt<string>(0)));
            localizer[Arg.Any<string>(), Arg.Any<object[]>()]
                .Returns(callInfo => new LocalizedString(callInfo.ArgAt<string>(0), callInfo.ArgAt<string>(0)));

            return new FatouratiConnection(
                factory,
                configuration,
                NullLogger<FatouratiConnection>.Instance,
                localizer);
        }

        #endregion
    }
}
