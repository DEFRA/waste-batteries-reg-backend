using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Text;
using System.Text.Json;
using WasteBatteriesRegBackend.Tests.Integration.Utils;

namespace WasteBatteriesRegBackend.Tests.Integration.Utils.Logging;

public class ExceptionLoggingHandlerTests
{
    [Fact]
    public async Task Get_WhenEndpointThrows_ReturnsProblemDetailsWithoutExceptionMessage()
    {
        const string exceptionMessage = "secret boom";
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new TestApplicationFactory();
        using var client = factory.CreateAuthenticatedClient();

        var response = await client.GetAsync(ProbeEndpoints.ThrowPath, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.Equal("An error occurred while processing your request.", problem.Title);
        Assert.DoesNotContain(exceptionMessage, body);
    }

    [Fact]
    public async Task Post_WhenBodyDoesNotBindInProduction_ReturnsBadRequestProblemDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new TestApplicationFactory().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            // Production has no Jwt section, and Program reads it before test configuration is applied.
            builder.UseSetting("Jwt:MetadataAddress", "https://idp.test/.well-known/openid-configuration");
            builder.UseSetting("Jwt:Audience", "test-audience");
        });
        using var client = factory.CreateAuthenticatedClient();

        var response = await client.PostAsync(
            ProbeEndpoints.BindPath,
            new StringContent("""{"counter":"not-a-number"}""", Encoding.UTF8, "application/json"),
            cancellationToken);
        var problem = JsonSerializer.Deserialize<ProblemDetails>(
            await response.Content.ReadAsStringAsync(cancellationToken),
            JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal("Bad request", problem.Title);
        Assert.Contains("JSON", problem.Detail);
    }

    private sealed class TestApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestAuthentication();
            builder.ConfigureServices(ProbeEndpoints.Add);
        }
    }
}
