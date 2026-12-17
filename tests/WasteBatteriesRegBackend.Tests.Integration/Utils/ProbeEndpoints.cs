using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace WasteBatteriesRegBackend.Tests.Integration.Utils;

// The registration API has no feature routes yet. These paths exist only in the
// test host so the exception handler and bad-request binding can still be exercised.
// They are middleware rather than endpoints: mapping routes from a startup filter
// is ignored once the minimal host has built its endpoint data source.
internal static class ProbeEndpoints
{
    public const string ThrowPath = "/__probe/throw";
    public const string BindPath = "/__probe/bind";

    public static void Add(IServiceCollection services) =>
        services.AddSingleton<IStartupFilter, ProbeStartupFilter>();

    private sealed class ProbeStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);

            app.Use(async (context, pipeline) =>
            {
                if (context.Request.Path.Equals(ThrowPath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("secret boom");
                }

                if (context.Request.Path.Equals(BindPath, StringComparison.OrdinalIgnoreCase)
                    && HttpMethods.IsPost(context.Request.Method))
                {
                    try
                    {
                        var body = await context.Request.ReadFromJsonAsync<ProbeBody>(context.RequestAborted);
                        await Results.Ok(body?.Counter).ExecuteAsync(context);
                        return;
                    }
                    catch (BadHttpRequestException)
                    {
                        throw;
                    }
                    catch (JsonException exception)
                    {
                        throw new BadHttpRequestException(
                            "Failed to read the request body as JSON.",
                            exception);
                    }
                }

                await pipeline(context);
            });
        };
    }

    private sealed class ProbeBody
    {
        public int Counter { get; init; }
    }
}
