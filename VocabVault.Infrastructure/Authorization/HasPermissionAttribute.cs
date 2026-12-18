using Microsoft.AspNetCore.Authorization;

namespace VocabVault.Infrastructure.Authorization;

/// <summary>
/// Yêu cầu người dùng có mã quyền chỉ định (xem PermissionCodes).
/// Gắn nhiều attribute = phải có tất cả các quyền.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public HasPermissionAttribute(string permissionCode)
        : base(PolicyPrefix + permissionCode)
    {
        PermissionCode = permissionCode;
    }

    public string PermissionCode { get; }
}
