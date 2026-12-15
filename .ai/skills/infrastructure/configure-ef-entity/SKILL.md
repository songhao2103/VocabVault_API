# Skill: C?u hình EF Core Entity

## M?c ?ích
T?o mapping riêng cho entity và b?o toàn audit, soft delete, converter.

## Tham kh?o
- `VocabVault.Infrastructure/Persistence/Configurations/UserConf.cs`
- `VocabVault.Infrastructure/Persistence/Configurations/RefreshTokenConf.cs`
- `VocabVault.Infrastructure/Persistence/Configurations/Abstractions/FullAuditedEntityConfiguration.cs`
- `VocabVault.Infrastructure/Persistence/ApplicationDbContext.cs`

## Quy trình
1. T?o `internal class <Entity>Conf` trong `Persistence/Configurations`.
2. Implement/k? th?a configuration phù h?p.
3. G?i `base.Configure(builder)` n?u k? th?a base configuration.
4. C?u hình table, key, required, max length, index và relationship.
5. Không ??ng ký th? công n?u `ApplyConfigurationsFromAssembly` ?ã ??.
6. T?o migration khi schema thay ??i.

## Quy t?c
Mapping n?m trong Infrastructure. Không thêm EF attributes vào Domain n?u không c?n. Value object ph?i dùng converter ?ã ???c ??ng ký.

## Validation
Ki?m tra table name, index uniqueness, nullability, audit fields, soft-delete filter và migration snapshot.

## Tránh
B? qua base configuration ho?c t?o mapping mâu thu?n v?i private setters.