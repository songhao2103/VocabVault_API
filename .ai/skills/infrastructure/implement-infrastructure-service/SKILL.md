# Skill: Implement Infrastructure Service

## M?c ?ích
T?o abstraction ? Application và implementation ? Infrastructure cho hashing, token, current user ho?c external integration.

## Tham kh?o
- `VocabVault.Application/Interfaces/IPasswordHasher.cs`
- `VocabVault.Infrastructure/Services/PasswordHasher.cs`
- `VocabVault.Application/Interfaces/ITokenGenerator.cs`
- `VocabVault.Infrastructure/Services/JwtTokenGenerator.cs`
- `VocabVault.Infrastructure/DependencyInjection.cs`

## Quy trình
1. Xác ??nh capability mà use case c?n.
2. T?o interface t?i thi?u trong `Application/Interfaces`.
3. Implement trong `Infrastructure/Services`.
4. ??ng ký lifetime phù h?p trong `AddInfrastructure`.
5. Không cho Application bi?t package ho?c implementation details.
6. Dùng Options pattern n?u service có c?u hình m?i; không hard-code secret.

## Validation
Ki?m tra dependency direction, lifetime, null configuration, logging, cancellation n?u có I/O và DI build.

## Tránh
??t implementation trong Application, ??c secret tr?c ti?p khi ?ã có options, ho?c t?o service ch? ?? b?c m?t dòng code.