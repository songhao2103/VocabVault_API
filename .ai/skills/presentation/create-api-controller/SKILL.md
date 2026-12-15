# Skill: T?o API Controller

## M?c ?ích
T?o HTTP boundary nh?t quán v?i controller ??ng nh?p hi?n t?i.

## Tham kh?o
- `VocabVault.Api/Controllers/AuthController.cs`
- `VocabVault.Api/Abstractions/ApiController.cs`
- `VocabVault.Api/Extensions/ResultExtensions.cs`

## Quy trình
1. Xác ??nh command/query và request DTO.
2. T?o controller trong `Api/Controllers`.
3. K? th?a `ApiController` ?? có route, authorization và mediator.
4. G?n HTTP verb/route rõ ràng.
5. Nh?n `CancellationToken`, g?i request qua `_mediator`.
6. Tr? `FromResult(result)`.
7. Dùng `[AllowAnonymous]` ch? khi business requirement cho phép.

## Quy t?c
Controller không ch?a business logic, DbContext, repository ho?c mapping ph?c t?p. Gi? namespace theo convention hi?n t?i và không t? nhân r?ng l?i `VocabVault_API` n?u file m?i không b? ràng bu?c.

## Validation
Ki?m tra route, auth, model binding, cancellation, Result mapping, status code và build.