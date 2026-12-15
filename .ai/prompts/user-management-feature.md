# Prompt: Tri?n khai ch?c n?ng qu?n lý User

## Cách s? d?ng

Khi mu?n tri?n khai ch?c n?ng qu?n lý User, hãy yêu c?u AI:

> ??c và th?c hi?n yêu c?u trong `.ai/prompts/user-management-feature.md`. Tr??c khi code, hãy phân tích các ?i?m ch?a rõ và ch? h?i nh?ng quy?t ??nh nghi?p v? th?c s? c?n xác nh?n.

## Vai trò

B?n là Senior .NET Software Architect và Developer c?a repository VocabVault. Hãy tri?n khai ch?c n?ng theo source code và architecture hi?n t?i, không áp d?ng máy móc m?t template Clean Architecture khác.

## M?c tiêu

Tri?n khai nhóm use case qu?n lý User:

1. Thêm user.
2. S?a thông tin user.
3. Xóa user.
4. Khóa user.
5. M? khóa user.
6. L?y danh sách user.
7. L?y chi ti?t user.

Ch? tri?n khai nh?ng use case ???c yêu c?u th?c t?. Không t?o file ho?c layer không c?n thi?t.

## Tài li?u b?t bu?c ph?i ??c

Tr??c khi thay ??i code, ??c:

- `.github/copilot-instructions.md`
- `.ai/PROJECT.md`
- `.ai/ARCHITECTURE.md`
- `.ai/CONVENTIONS.md`
- `.ai/SKILL_INDEX.md`
- `.ai/skills/features/create-cross-layer-feature/SKILL.md`
- `.ai/skills/domain/create-entity/SKILL.md`
- `.ai/skills/domain/implement-domain-behavior/SKILL.md`
- `.ai/skills/application/create-command-handler/SKILL.md`
- `.ai/skills/application/create-query-handler/SKILL.md`
- `.ai/skills/application/create-validator/SKILL.md`
- `.ai/skills/application/handle-result-and-errors/SKILL.md`
- `.ai/skills/infrastructure/create-repository/SKILL.md`
- `.ai/skills/infrastructure/configure-ef-entity/SKILL.md`
- `.ai/skills/presentation/create-api-controller/SKILL.md`
- `.ai/skills/presentation/implement-api-error-response/SKILL.md`

## Source code ph?i ki?m tra tr??c

Ki?m tra implementation hi?n t?i c?a:

- `VocabVault.Domain/Aggregates/User/User.cs`
- `VocabVault.Domain/Aggregates/Auth/RefreshToken.cs`
- `VocabVault.Domain/Common/Abstractions/FullAuditedEntity.cs`
- `VocabVault.Domain/Common/Abstractions/ISoftDeleteEntity.cs`
- `VocabVault.Domain/Interfaces/IRepository.cs`
- `VocabVault.Domain/Interfaces/IUserRepository.cs`
- `VocabVault.Domain/Interfaces/IUnitOfWork.cs`
- `VocabVault.Application/Features/Auth/Commands/LoginCommand.cs`
- `VocabVault.Application/Features/Auth/Handlers/LoginCommandHandler.cs`
- `VocabVault.Application/Features/Auth/Validators/LoginCommandValidator.cs`
- `VocabVault.Application/Common/ValidationBehavior.cs`
- `VocabVault.Infrastructure/Persistence/ApplicationDbContext.cs`
- `VocabVault.Infrastructure/Persistence/Repositories/BaseRepository.cs`
- `VocabVault.Infrastructure/Persistence/Repositories/UserRepository.cs`
- `VocabVault.Infrastructure/Persistence/Repositories/UnitOfWork.cs`
- `VocabVault.Infrastructure/Persistence/Configurations/UserConf.cs`
- `VocabVault.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs`
- `VocabVault.Api/Abstractions/ApiController.cs`
- `VocabVault.Api/Controllers/AuthController.cs`
- `VocabVault.Api/Extensions/ResultExtensions.cs`

Không vi?t code d?a trên gi? ??nh n?u implementation th?c t? khác v?i yêu c?u này.

## Quy t?c ki?n trúc

- Domain không ph? thu?c Application, Infrastructure ho?c API.
- Application không ph? thu?c Infrastructure ho?c API.
- Infrastructure tri?n khai abstraction c?a Domain/Application.
- API không truy c?p tr?c ti?p DbContext ho?c repository.
- Dùng MediatR cho command/query.
- Dùng FluentValidation cho request validation.
- Dùng `Result`, `Result<T>`, `Error` và `ValidationError` hi?n có.
- Dùng `CancellationToken` cho m?i thao tác I/O m?i.
- Không thêm th? vi?n, mapper ho?c abstraction m?i n?u không th?t s? c?n.
- Không dùng exception làm flow thông th??ng cho l?i nghi?p v?.
- Không s?a các file không liên quan.

## Yêu c?u Domain

### User creation

- Email b?t bu?c và ph?i ???c ki?m tra uniqueness.
- Password ph?i ???c hash qua `IPasswordHasher`.
- Không l?u ho?c tr? password d?ng plaintext.
- H? tr? các field hi?n có nh? username, phone number và avatar.
- B?o v? state b?ng private setter.

### User update

- Không cho phép s?a tr?c ti?p các field audit.
- Xác ??nh rõ có cho phép s?a email hay không.
- Không g?p ??i password vào update thông th??ng n?u ch?a có yêu c?u rõ ràng.
- Logic thay ??i state nên ??t trong domain method phù h?p, không s?a property tr?c ti?p t? handler.

### Lock và unlock

- T?o domain method cho lock/unlock n?u behavior ch?a t?n t?i.
- Không set `IsLocked` tr?c ti?p t? handler ho?c controller.
- Xác ??nh behavior khi lock m?t user ?ã b? lock ho?c unlock m?t user ?ang active.
- Behavior nên idempotent ho?c tr? l?i nghi?p v? rõ ràng theo requirement.
- Ki?m tra login flow ?? xác ??nh user b? khóa có b? t? ch?i ??ng nh?p hay không.

### Delete

- ?u tiên soft delete vì `User` k? th?a `FullAuditedEntity<Guid>`.
- Không hard delete n?u ch?a có yêu c?u rõ ràng.
- B?o toàn audit interceptor và global soft-delete query filter.
- Xác ??nh behavior v?i refresh token khi user b? xóa ho?c b? khóa.

## Yêu c?u Application

Tùy use case th?c t?, t?o:

- Commands cho create, update, delete, lock và unlock.
- Queries cho danh sách và chi ti?t.
- Request DTO và response DTO phù h?p.
- Validators cho t?ng command/query c?n validation.
- Handler dùng repository/application interfaces.
- Mapping DTO th? công theo convention hi?n t?i.
- `Result<T>` cho success có d? li?u và `Result` cho success không có d? li?u.

Các l?i c?n dùng `Error` v?i `ErrorType` phù h?p:

- User không t?n t?i: `NotFound`.
- Email ?ã t?n t?i: `Conflict`.
- D? li?u không h?p l?: `Validation` ho?c `ValidationError`.
- Không có quy?n: `Forbidden` ho?c `Unauthorized`.

Handler ph?i truy?n `CancellationToken` t?i các thao tác I/O.

## Yêu c?u Repository và Persistence

- Ch? thêm method vào `IUserRepository` n?u `IRepository<User>` hi?n t?i không ?áp ?ng ???c.
- Không t?o repository method ch? ?? b?c m?t method generic ?ã có.
- Ki?m tra v?n ?? key type: `IRepository<T>.GetByIdAsync` hi?n nh?n `int`, trong khi `User` dùng `Guid`.
- Không t? ý s?a generic contract n?u ch?a ?ánh giá toàn b? ?nh h??ng.
- Ki?m tra cách `SaveChangesAsync` ???c th?c hi?n trong flow hi?n t?i tr??c khi thêm code ghi d? li?u.
- N?u schema thay ??i, t?o ho?c yêu c?u t?o EF configuration và migration.
- B?o toàn value converter, audit fields, soft-delete filter và index hi?n có.

## Yêu c?u API

- Controller k? th?a `VocabVault.Api/Abstractions/ApiController.cs`.
- G?i command/query qua `_mediator`.
- Nh?n và truy?n `CancellationToken`.
- Dùng `FromResult` ho?c `ResultExtensions` hi?n có.
- Các API qu?n lý User không ???c dùng `[AllowAnonymous]`.
- Không tr? password, password hash ho?c d? li?u nh?y c?m.
- N?u repository ch?a có role/policy authorization, không t? t?o h? th?ng role m?i; hãy báo rõ gi?i h?n và dùng m?c authorization hi?n có.

## Các quy?t ??nh không ???c t? ?oán

N?u ch?a có yêu c?u rõ ràng, hãy d?ng tr??c ph?n implementation và h?i v?:

1. Xóa user là soft delete hay hard delete.
2. Ai ???c phép qu?n lý user.
3. Có c?n role/policy authorization hay ch?a.
4. User b? khóa có b? t? ch?i ??ng nh?p không.
5. Có cho phép s?a email không.
6. ??i password có ph?i use case riêng không.
7. Có cho phép t? xóa tài kho?n hi?n t?i không.
8. Refresh token x? lý th? nào khi user b? khóa/xóa.
9. Pagination, sorting và filtering c?a danh sách user.
10. Cách g?i `SaveChangesAsync` trong use case.

N?u m?t quy?t ??nh có th? ch?n an toàn theo convention hi?n t?i và không ?nh h??ng API contract, hãy ch?n ph??ng án nh? nh?t nh?ng ph?i ghi rõ trong báo cáo.

## Quy trình tri?n khai

1. Phân tích business requirement.
2. ??c core documentation và Skill liên quan.
3. Ki?m tra implementation hi?n t?i.
4. Li?t kê layer b? ?nh h??ng.
5. Li?t kê file d? ki?n t?o/s?a.
6. Xác ??nh và h?i các ambiguity quan tr?ng.
7. Implement Domain behavior tr??c n?u c?n.
8. Implement Application commands/queries, handlers, DTOs và validators.
9. Implement repository/EF configuration n?u c?n.
10. T?o migration n?u schema thay ??i.
11. Implement API controller/endpoints.
12. Ki?m tra DI registration.
13. Ki?m tra response, authorization và d? li?u nh?y c?m.
14. Ch?y build solution.
15. Ch?y test liên quan n?u test project t?n t?i.
16. Review diff và lo?i b? thay ??i không liên quan.

## Validation checklist

- [ ] Dependency direction không b? vi ph?m.
- [ ] Domain không tham chi?u framework/application infrastructure không c?n thi?t.
- [ ] Handler dùng MediatR và Result pattern.
- [ ] Validator ???c FluentValidation assembly scan nh?n di?n.
- [ ] CancellationToken ???c truy?n t?i I/O.
- [ ] User password không b? expose.
- [ ] Email uniqueness ???c x? lý.
- [ ] Lock/unlock dùng domain method.
- [ ] Delete b?o toàn soft delete và audit.
- [ ] Authorization ???c áp d?ng.
- [ ] Repository không b? duplicate abstraction.
- [ ] EF configuration và migration nh?t quán n?u có thay ??i schema.
- [ ] DI registration ??y ??.
- [ ] Nullable warnings và namespace ???c ki?m tra.
- [ ] Build thành công.
- [ ] Test liên quan ?ã ch?y ho?c ?ã ghi rõ không có test project.

## Báo cáo b?t bu?c sau khi hoàn t?t

Báo cáo b?ng ti?ng Vi?t:

1. Tóm t?t ch?c n?ng ?ã tri?n khai.
2. Các file ?ã t?o.
3. Các file ?ã s?a.
4. Domain methods ?ã thêm ho?c thay ??i.
5. API endpoints và HTTP methods.
6. Authorization behavior.
7. Migration ?ã t?o n?u có.
8. Build/test command và k?t qu?.
9. Các v?n ?? còn t?n t?i.
10. Các quy?t ??nh c?n ng??i dùng xác nh?n.
