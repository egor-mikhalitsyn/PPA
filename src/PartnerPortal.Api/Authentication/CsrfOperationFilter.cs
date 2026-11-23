using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PartnerPortal.Api.Authentication;

public sealed class CsrfOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod is "GET" or "HEAD" or "OPTIONS") return;
        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-CSRF-TOKEN", In = ParameterLocation.Header, Required = true,
            Description = "Token from GET /api/auth/csrf. Cookies are sent by the browser; obtain a fresh token after login.",
            Schema = new OpenApiSchema { Type = "string" }
        });
    }
}
