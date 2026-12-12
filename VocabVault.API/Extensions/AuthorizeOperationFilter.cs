using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace VocabVault_API.Extensions;

public class AuthorizeOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;

        // AllowAnonymous luôn được ưu tiên
        if (metadata?.OfType<IAllowAnonymous>().Any() == true)
            return;

        // Chỉ thêm JWT security cho endpoint có Authorize
        if (metadata?.OfType<IAuthorizeData>().Any() != true)
            return;

        operation.Security ??= new List<OpenApiSecurityRequirement>();

        operation.Security.Add(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
    }
}
