# Skill: T?o Value Object

## Mô t?
T?o value object d?ng immutable trong Domain và persistence conversion n?u value object ???c l?u b?ng EF Core.

## Tham kh?o
- `VocabVault.Domain/Common/ValueObjects/Email.cs`
- `VocabVault.Domain/Common/ValueObjects/PhoneNumber.cs`
- `VocabVault.Infrastructure/Persistence/Converters/EmailConverter.cs`
- `VocabVault.Infrastructure/Persistence/ApplicationDbContext.cs`

## Quy trình
1. Xác ??nh equality và invariant c?a value.
2. T?o `sealed record`, constructor private và static `Create`.
3. Dùng exception argument cho invalid value theo convention hi?n t?i.
4. T?o converter trong Infrastructure n?u property ???c persist.
5. ??ng ký converter trong `ConfigureConventions`.

## Quy t?c
Value object không ph? thu?c Infrastructure ho?c EF Core. Không thêm converter n?u value object không ???c persist.

## Validation
Ki?m tra trim/normalization, nullability, equality, converter và migration model.

## Tránh
Cho phép mutable state, public constructor, ho?c t?o validation framework dependency trong Domain.