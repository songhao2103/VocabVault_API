using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault_API.Extensions;

public class AuthorizeOperationFilter : IOperationFilter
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

        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });

        // Ghi các quyền cần có vào mô tả endpoint
        var permissions = metadata.OfType<HasPermissionAttribute>()
            .Select(x => x.PermissionCode)
            .Distinct()
            .ToArray();

        if (permissions.Length == 0) return;

        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden" });
        var requirement = $"**Yêu cầu quyền:** {string.Join(", ", permissions.Select(x => $"`{x}`"))}";
        operation.Description = string.IsNullOrWhiteSpace(operation.Description)
            ? requirement
            : $"{operation.Description}\n\n{requirement}";
    }
}
