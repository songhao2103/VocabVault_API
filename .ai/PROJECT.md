# VocabVault — T?ng quan d? án

## Công ngh?

- .NET 9 và ASP.NET Core Web API.
- Entity Framework Core 9 v?i PostgreSQL.
- MediatR 12 cho CQRS.
- FluentValidation 11 cho validation.
- JWT Bearer cho authentication.
- BCrypt.Net-Next cho password hashing.
- Serilog và Seq cho logging.

## C?u trúc project

- `VocabVault.Domain`: entity, value object, Result, Error và repository contracts.
- `VocabVault.Application`: command, handler, validator, DTO và application interfaces.
- `VocabVault.Infrastructure`: EF Core, repository implementations, authentication và infrastructure services.
- `VocabVault.Api`: controller, HTTP mapping, exception handler và composition root.

## Feature organization

Application feature hi?n ???c t? ch?c theo feature, ví d?:

```text
VocabVault.Application/Features/Auth/
??? Commands/
??? Handlers/
??? Validators/
??? Dtos/
```

## Quy trình x? lý request

1. API controller nh?n request và g?i command/query qua MediatR.
2. FluentValidation ch?y qua `ValidationBehavior`.
3. Handler g?i domain abstractions và application interfaces.
4. Infrastructure cung c?p repository, persistence và external service implementations.
5. Handler tr? v? `Result` ho?c `Result<T>`.
6. API chuy?n Result thành HTTP response qua `ResultExtensions`.

## Feature tham kh?o

Feature hoàn ch?nh hi?n có là ??ng nh?p:

- `VocabVault.Application/Features/Auth/Commands/LoginCommand.cs`
- `VocabVault.Application/Features/Auth/Handlers/LoginCommandHandler.cs`
- `VocabVault.Application/Features/Auth/Validators/LoginCommandValidator.cs`
- `VocabVault.Api/Controllers/AuthController.cs`
