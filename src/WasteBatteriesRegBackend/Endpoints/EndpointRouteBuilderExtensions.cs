using System.Diagnostics.CodeAnalysis;

namespace WasteBatteriesRegBackend.Endpoints;

[ExcludeFromCodeCoverage]
public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        // Registration endpoints are added here. Submit and obligations register
        // their feature groups from this same method.
        return app;
    }
}
