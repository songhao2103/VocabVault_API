# Skill: T?o Repository

## M?c ?ích
Thêm persistence abstraction và implementation theo boundary hi?n t?i.

## Tham kh?o
- `VocabVault.Domain/Interfaces/IRepository.cs`
- `VocabVault.Domain/Interfaces/IUserRepository.cs`
- `VocabVault.Infrastructure/Persistence/Repositories/BaseRepository.cs`
- `VocabVault.Infrastructure/Persistence/Repositories/UserRepository.cs`
- `VocabVault.Infrastructure/DependencyInjection.cs`

## Quy trình
1. Xác ??nh use case có th?t s? c?n repository riêng không.
2. T?o interface trong `Domain/Interfaces`.
3. K? th?a `IRepository<TEntity>` n?u phù h?p.
4. T?o implementation trong `Infrastructure/Persistence/Repositories`.
5. K? th?a `BaseRepository<TEntity>` n?u không có behavior ??c bi?t.
6. ??ng ký scoped trong Infrastructure ho?c b?o ??m reflection registration nh?n di?n ???c.
7. Ki?m tra key type; `GetByIdAsync` hi?n nh?n `int` trong khi nhi?u entity dùng `Guid`.

## Quy t?c
Interface không ???c tham chi?u EF Core. Implementation m?i ???c tham chi?u DbContext. Không tr? entity infrastructure-specific ra API.

## Validation
Ki?m tra query filter soft delete, cancellation, DI registration, save boundary và build.

## Tránh
T?o repository r?ng không c?n thi?t, g?i `SaveChanges` ?n trong t?ng method ho?c s?a generic contract ngoài ph?m vi feature.