# VocabVault AI Coding Instructions

## B?t bu?c tr??c khi thay ??i code

1. ??c `.ai/PROJECT.md` ?? hi?u công ngh? và c?u trúc project.
2. ??c `.ai/ARCHITECTURE.md` ?? hi?u dependency direction và layer boundaries.
3. ??c `.ai/CONVENTIONS.md` ?? tuân th? naming, async, Result và error conventions.
4. ??c `.ai/SKILL_INDEX.md`.
5. Ch? ??c các `SKILL.md` liên quan tr?c ti?p ??n task.
6. Ki?m tra implementation hi?n có tr??c khi vi?t code; không suy ?oán theo Clean Architecture template chung.

## Quy t?c ch?n Skill

- Domain entity: `.ai/skills/domain/create-entity/SKILL.md`
- Value object: `.ai/skills/domain/create-value-object/SKILL.md`
- Domain behavior: `.ai/skills/domain/implement-domain-behavior/SKILL.md`
- Command/handler: `.ai/skills/application/create-command-handler/SKILL.md`
- Query/handler: `.ai/skills/application/create-query-handler/SKILL.md`
- Validator: `.ai/skills/application/create-validator/SKILL.md`
- Result/error: `.ai/skills/application/handle-result-and-errors/SKILL.md`
- Repository: `.ai/skills/infrastructure/create-repository/SKILL.md`
- EF configuration: `.ai/skills/infrastructure/configure-ef-entity/SKILL.md`
- Migration: `.ai/skills/infrastructure/create-database-migration/SKILL.md`
- Infrastructure service: `.ai/skills/infrastructure/implement-infrastructure-service/SKILL.md`
- Authentication: `.ai/skills/infrastructure/configure-authentication/SKILL.md`
- API controller: `.ai/skills/presentation/create-api-controller/SKILL.md`
- API errors: `.ai/skills/presentation/implement-api-error-response/SKILL.md`
- Feature xuyên layer: `.ai/skills/features/create-cross-layer-feature/SKILL.md`
- Testing: `.ai/skills/testing/add-tests-safely/SKILL.md`

## Nguyên t?c tri?n khai

- Xác ??nh business requirement và các layer b? ?nh h??ng tr??c khi code.
- Tái s? d?ng abstraction và implementation hi?n có.
- Không t?o pattern, library ho?c abstraction m?i n?u repository ch?a c?n.
- Domain không ph? thu?c Application, Infrastructure ho?c API.
- Application không ph? thu?c Infrastructure ho?c API.
- API không truy c?p tr?c ti?p DbContext ho?c repository.
- Dùng MediatR cho use case hi?n có.
- Dùng FluentValidation cho request validation.
- Dùng `Result`, `Result<T>`, `Error` và `ValidationError` hi?n có.
- Dùng `CancellationToken` cho các thao tác I/O m?i.
- Không dùng exception làm flow thông th??ng cho l?i nghi?p v?.
- Không s?a các file không liên quan.
- Không sao chép secret, password ho?c connection string th?t vào code m?i.
- N?u convention hi?n t?i mâu thu?n ho?c ch?a rõ và ?nh h??ng ??n thi?t k?, nêu rõ v?n ?? tr??c khi t? ch?n gi?i pháp.

## Sau khi thay ??i

- Ch?y build solution khi có th?.
- Ch?y test liên quan n?u test project t?n t?i.
- Ki?m tra namespace, dependency direction, nullable warnings và DI registration.
- V?i thay ??i EF Core, ki?m tra configuration, converter, migration và snapshot.
- Báo cáo các file ?ã thay ??i.
- Báo cáo build/test ?ã ch?y và k?t qu?.
- Báo cáo các v?n ?? còn t?n t?i ho?c quy?t ??nh c?n ng??i dùng xác nh?n.
