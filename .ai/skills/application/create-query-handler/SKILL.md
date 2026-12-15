# Skill: T?o Query Handler

## M?c ?ích
T?o read use case theo MediatR và Result pattern.

## L?u ý
Repository hi?n ch?a có query handler reference hoàn ch?nh. Không ???c t? suy ?oán pagination, specification ho?c projection convention.

## Quy trình
1. ??c `IRepository<T>` và repository c? th? tr??c.
2. Xác ??nh DTO/read model và yêu c?u filter, sort, pagination.
3. N?u yêu c?u ch?a rõ, h?i l?i tr??c khi ch?n abstraction m?i.
4. T?o query và handler trong feature t??ng ?ng.
5. Dùng `AsNoTracking` ch? khi abstraction hi?n có cho phép ho?c thay ??i repository có ch? ?ích.
6. Tr? `Result<T>` và map not found b?ng `Error` n?u nghi?p v? yêu c?u.

## Tham kh?o
- `VocabVault.Domain/Interfaces/IRepository.cs`
- `VocabVault.Application/Features/Auth/Handlers/LoginCommandHandler.cs`

## Validation
Ki?m tra query không mutate state, cancellation, key type, DTO exposure, performance c? b?n và build.

## Tránh
T?o paging abstraction m?i không có yêu c?u, tr? `IQueryable` ra API ho?c truy c?p DbContext t? Application.