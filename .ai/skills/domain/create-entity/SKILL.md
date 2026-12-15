# Skill: T?o Entity

## Mô t?
T?o ho?c m? r?ng entity trong `VocabVault.Domain` theo base class và lifecycle hi?n có.

## Khi s? d?ng
Dùng khi c?n thêm model nghi?p v? có identity và state lâu dài.

## Tham kh?o
- `VocabVault.Domain/Aggregates/User/User.cs`
- `VocabVault.Domain/Common/Abstractions/BaseEntity.cs`
- `VocabVault.Domain/Common/Abstractions/FullAuditedEntity.cs`

## Quy trình
1. Xác ??nh entity có c?n audit/soft delete hay ch? c?n `BaseEntity<TKey>`.
2. Xác ??nh key type th?c t?; không m?c ??nh `int`.
3. ??t entity trong `Domain/Aggregates/<Area>`.
4. Dùng private setter và constructor/factory ?? b?o v? invariant.
5. Ch? ??a behavior nghi?p v? vào entity khi behavior thu?c domain.
6. N?u persist, ph?i h?p v?i Skill EF configuration.

## Quy t?c
Entity không ???c ph? thu?c EF Core, MediatR, ASP.NET Core ho?c Infrastructure. Không thêm aggregate interface m?i n?u repository ch?a có convention ?ó.

## Output
Entity compile ???c, có invariant rõ ràng và không làm thay ??i entity không liên quan.

## Validation
Ki?m tra namespace, key type, private setters, nullability, audit/soft delete và build.

## Tránh
Public setter cho state nghi?p v?, g?i database trong entity, ho?c t?o abstraction ch? ?? phù h?p template.