# Skill: T?o Command Handler

## M?c ?ích
T?o m?t write use case dùng MediatR và Result pattern.

## Tham kh?o
- `VocabVault.Application/Features/Auth/Commands/LoginCommand.cs`
- `VocabVault.Application/Features/Auth/Handlers/LoginCommandHandler.cs`
- `VocabVault.Application/Features/Auth/Validators/LoginCommandValidator.cs`
- `VocabVault.Application/Common/ValidationBehavior.cs`

## Quy trình
1. ??c feature t??ng t? và xác ??nh layer b? ?nh h??ng.
2. T?o command trong `Features/<Feature>/Commands` v?i `IRequest<Result<T>>`.
3. T?o handler trong `Handlers`, inject abstraction, không inject DbContext.
4. Propagate `CancellationToken` t?i m?i thao tác I/O m?i.
5. T?o DTO và mapping th? công khi c?n.
6. Tr? `Error` cho not found/conflict/authorization; không dùng exception cho flow nghi?p v?.
7. Ki?m tra persistence boundary và `IUnitOfWork` n?u use case ghi d? li?u.

## Quy t?c
Application ch? ph? thu?c Domain và các application abstractions. Không thêm AutoMapper ho?c service layer không c?n thi?t.

## Validation
Ki?m tra MediatR registration, validator scan, Result type, cancellation, error mapping và build.

## Tránh
G?i EF Core tr?c ti?p, tr? entity t? API, nu?t exception ho?c b? qua vi?c l?u thay ??i.