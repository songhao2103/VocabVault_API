# Ki?n trúc VocabVault

## Dependency direction

```text
Api ??> Infrastructure ??> Application ??> Domain
 \??????????????> Application
```

`Domain` không ???c ph? thu?c vào project khác. `Application` ch? ph? thu?c `Domain`. `Infrastructure` tri?n khai các abstraction c?a `Domain` và `Application`. `Api` là composition root và không ch?a business logic.

## Domain

Entity s? d?ng `BaseEntity<TKey>`, `AuditableEntity<TKey>` ho?c `FullAuditedEntity<TKey>` tùy nhu c?u. Property nghi?p v? th??ng có `private set`. Domain behavior ??t trên entity; không t?o service ho?c abstraction n?u ch?a c?n.

Value object hi?n t?i là sealed record v?i constructor private và static factory. N?u value object ???c persist, c?n t?o EF converter và ??ng ký trong `ApplicationDbContext.ConfigureConventions`.

## Application

Use case s? d?ng MediatR. Command/query n?m trong `Features/<Feature>/{Commands|Queries}`. Handler n?m trong `Handlers`, validator n?m trong `Validators`, DTO n?m trong `Dtos`.

Handler tr? v? `Result<T>` ho?c `Result`. L?i nghi?p v? dùng `Error`, không dùng exception làm flow thông th??ng. Handler ???c phép ph? thu?c repository interfaces trong `Domain` và application interfaces trong `Application`, không ???c ph? thu?c EF Core ho?c ASP.NET Core.

## Infrastructure

Repository interface ??t trong `Domain/Interfaces`; implementation ??t trong `Infrastructure/Persistence/Repositories`. Entity configuration ??t trong `Infrastructure/Persistence/Configurations` và ???c scan t? ??ng.

`ApplicationDbContext` s? d?ng PostgreSQL, value converters, soft-delete query filter và audit interceptor.

## API

Controller k? th?a `VocabVault.Api/Abstractions/ApiController.cs`, g?i request qua MediatR và dùng `FromResult`. Controller không truy c?p DbContext ho?c repository tr?c ti?p.

`ResultExtensions` là n?i ánh x? `ErrorType` sang HTTP status code. Exception ngoài d? ki?n ???c x? lý b?i `GlobalExceptionHandler`.

## Không ???c suy ?oán

Repository hi?n ch?a có domain events, caching, background jobs, messaging, mapping library ho?c test project. Không t?o các abstraction này ch? vì template Clean Architecture th??ng có chúng.

## Các b?t nh?t c?n b?o toàn và ghi nh?n

- M?t s? namespace API dùng `VocabVault_API` thay vì `VocabVault.Api`.
- `IRepository<T>.GetByIdAsync` nh?n `int`, trong khi entity hi?n t?i dùng `Guid`.
- Lu?ng l?u thay ??i trong handler hi?n ch?a nh?t quán v? vi?c g?i `IUnitOfWork.SaveChangesAsync`.
- Không có test project trong repository hi?n t?i.
