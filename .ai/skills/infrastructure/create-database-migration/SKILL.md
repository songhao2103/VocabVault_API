# Skill: T?o Database Migration

## M?c ?ích
??ng b? thay ??i domain/mapping v?i PostgreSQL schema.

## Tham kh?o
- `VocabVault.Infrastructure/Persistence/Migrations/20261212194151_InitialCreate.cs`
- `VocabVault.Infrastructure/Persistence/Migrations/20261213195347_AddRefreshTokens.cs`
- `VocabVault.Infrastructure/Persistence/ApplicationDbContext.cs`

## Quy trình
1. Build tr??c khi t?o migration.
2. Ki?m tra entity configuration, converters, indexes và query filter.
3. T?o migration b?ng EF tooling v?i `VocabVault.Api` là startup project và Infrastructure là project ch?a context/migrations.
4. Review migration th? công, ??c bi?t destructive changes.
5. Build l?i và ki?m tra snapshot.

## Quy t?c
Không s?a migration ?ã deploy ?? thay ??i l?ch s?. Không ??a secret vào migration. Không t?o migration ch? ?? che l?i mapping.

## Validation
Migration compile ???c, snapshot nh?t quán, schema change ?úng yêu c?u và có rollback strategy n?u destructive.