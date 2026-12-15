# Skill: T?o Feature Xuyên Các Layer

## M?c ?ích
?i?u ph?i m?t business feature hoàn ch?nh t? Domain ??n API, ch? t?o layer th?c s? c?n.

## Quy trình b?t bu?c
1. ??c `PROJECT.md`, `ARCHITECTURE.md`, `CONVENTIONS.md` và implementation g?n nh?t.
2. Làm rõ business requirement, invariant, authorization và response contract.
3. L?p danh sách layer b? ?nh h??ng tr??c khi s?a.
4. T?o/s?a Domain entity ho?c behavior tr??c.
5. T?o Application command/query, handler, DTO và validator.
6. T?o repository contract/implementation và EF configuration n?u c?n persistence.
7. T?o migration n?u schema thay ??i.
8. T?o API controller/endpoint dùng MediatR và Result mapping.
9. Không t?o abstraction không c?n thi?t.
10. Build, ch?y test hi?n có và review diff.

## Dependency rules
Domain không ph? thu?c layer khác; Application không ph? thu?c Infrastructure/API; API không truy c?p persistence tr?c ti?p.

## Reference
- `VocabVault.Application/Features/Auth/`
- `VocabVault.Api/Controllers/AuthController.cs`
- `VocabVault.Infrastructure/Persistence/`

## Output
B? file nh? nh?t nh?ng hoàn ch?nh, báo cáo changed files, validation ?ã ch?y và unresolved issues.

## Tránh
Sao chép toàn b? CRUD template, s?a unrelated files, thêm MediatR/EF abstraction m?i ho?c b? qua ambiguity ?ã ghi nh?n.