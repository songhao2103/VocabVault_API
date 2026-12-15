# Skill: C?u hình Authentication

## M?c ?ích
M? r?ng JWT authentication/authorization mà không phá v? pipeline hi?n t?i.

## Tham kh?o
- `VocabVault.Infrastructure/Authentication/JwtDependencyInjection.cs`
- `VocabVault.Infrastructure/Authentication/JwtOptions.cs`
- `VocabVault.Infrastructure/Services/JwtTokenGenerator.cs`
- `VocabVault.Api/Abstractions/ApiController.cs`
- `VocabVault.Api/Program.cs`

## Quy trình
1. Xác ??nh claims, policy ho?c scheme c?n thêm.
2. C?u hình options b?ng `AddOptions`, validation và `ValidateOnStart`.
3. ??ng ký authentication trong Infrastructure.
4. G?n `[AllowAnonymous]`, `[Authorize]` ho?c policy t?i API boundary.
5. Ki?m tra th? t? middleware: authentication tr??c authorization.

## Quy t?c
Không ki?m tra JWT th? công trong handler/controller. Không commit secret. Không n?i l?ng authorization ch? ?? endpoint ch?y.

## Validation
Ki?m tra issuer, audience, lifetime, signing key, policy behavior, unauthenticated/forbidden response và configuration startup.