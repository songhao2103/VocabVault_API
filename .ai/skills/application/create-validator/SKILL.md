# Skill: T?o Validator

## M?c ?ích
T?o FluentValidation validator cho command/query.

## Tham kh?o
- `VocabVault.Application/Features/Auth/Validators/LoginCommandValidator.cs`
- `VocabVault.Application/Common/ValidationBehavior.cs`
- `VocabVault.Application/DependencyInjection.cs`

## Quy trình
1. ??c request properties và xác ??nh input rules.
2. T?o validator trong `Features/<Feature>/Validators`.
3. Dùng `RuleFor`, message rõ ràng và nh?t quán ngôn ng? hi?n t?i.
4. Không t? ??ng ký validator th? công; assembly scan ?ã ???c c?u hình.
5. Ki?m tra `ValidationBehavior` tr? `ValidationError` ?úng property name.

## Quy t?c
Validator x? lý input validation, không ch?a business orchestration ho?c truy c?p DbContext. Business invariant v?n ph?i ???c b?o v? ? Domain.

## Validation
Ki?m tra empty, format, length, message, cancellation c?a pipeline và build.

## Tránh
Duplicate validation không c?n thi?t, g?i external service trong validator ho?c ném exception cho validation thông th??ng.