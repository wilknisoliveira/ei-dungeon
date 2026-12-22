using System.Net;
using System.Text;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Infrastructure.Services;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Infrastructure;

public sealed class StripeAccountClosureTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Closure_ExpiresOpenCheckoutsBeforeCancellingSubscriptions(bool checkoutCompletesDuringExpiration)
    {
        var steps = new Queue<(string Method, string Path, HttpStatusCode Status, string Reply)>();
        steps.Enqueue(("GET", "/v1/checkout/sessions", HttpStatusCode.OK,
            """{"object":"list","data":[{"id":"cs_pending","object":"checkout.session","status":"open"}],"has_more":false}"""));
        steps.Enqueue(("POST", "/v1/checkout/sessions/cs_pending/expire", checkoutCompletesDuringExpiration
            ? HttpStatusCode.BadRequest : HttpStatusCode.OK, checkoutCompletesDuringExpiration
            ? """{"error":{"type":"invalid_request_error","message":"Session cannot be expired."}}"""
            : """{"id":"cs_pending","object":"checkout.session","status":"expired"}"""));
        if (checkoutCompletesDuringExpiration)
            steps.Enqueue(("GET", "/v1/checkout/sessions/cs_pending", HttpStatusCode.OK,
                """{"id":"cs_pending","object":"checkout.session","status":"complete","subscription":"sub_active"}"""));
        steps.Enqueue(("GET", "/v1/subscriptions", HttpStatusCode.OK,
            """{"object":"list","data":[{"id":"sub_active","object":"subscription","status":"active"},{"id":"sub_closed","object":"subscription","status":"canceled"}],"has_more":false}"""));
        steps.Enqueue(("GET", "/v1/subscriptions/sub_active", HttpStatusCode.OK,
            """{"id":"sub_active","object":"subscription","status":"active"}"""));
        steps.Enqueue(("DELETE", "/v1/subscriptions/sub_active", HttpStatusCode.OK,
            """{"id":"sub_active","object":"subscription","status":"canceled"}"""));
        using var client = new HttpClient(new StripeHandler(steps));
        var service = CreateService(client);

        await service.CloseAccountAsync("cus_test", default);

        steps.Should().BeEmpty();
    }

    [Fact]
    public async Task Closure_OnStripeFailure_ReturnsRetryableApplicationError()
    {
        var steps = new Queue<(string, string, HttpStatusCode, string)>();
        steps.Enqueue(("GET", "/v1/checkout/sessions", HttpStatusCode.ServiceUnavailable,
            """{"error":{"type":"api_error","message":"private Stripe diagnostics"}}"""));
        using var client = new HttpClient(new StripeHandler(steps));
        Func<Task> close = () => CreateService(client).CloseAccountAsync("cus_test", default);

        var error = await close.Should().ThrowAsync<AccountBillingClosureException>();
        error.Which.Message.Should().NotContain("private Stripe diagnostics");
        steps.Should().BeEmpty();
    }

    private static StripeCheckoutService CreateService(HttpClient client) => new(
        Options.Create(new StripeOptions { SecretKey = "sk_test_fixture" }), new Stripe.SystemNetHttpClient(client, 0));

    private sealed class StripeHandler(Queue<(string Method, string Path, HttpStatusCode Status, string Reply)> steps)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var expected = steps.Dequeue();
            request.Method.Method.Should().Be(expected.Method);
            request.RequestUri!.AbsolutePath.Should().Be(expected.Path);
            if (expected.Path is "/v1/checkout/sessions" or "/v1/subscriptions")
            {
                request.RequestUri.Query.Should().Contain("customer=cus_test");
                request.RequestUri.Query.Should().Contain(expected.Path == "/v1/subscriptions" ? "status=all" : "status=open");
            }
            return Task.FromResult(new HttpResponseMessage(expected.Status)
            {
                Content = new StringContent(expected.Reply, Encoding.UTF8, "application/json")
            });
        }
    }
}
