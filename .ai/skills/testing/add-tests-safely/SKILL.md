# Skill: Thêm Test An Toàn

## M?c ?ích
Xác ??nh test strategy tr??c khi thêm test vì repository hi?n ch?a có test project.

## Quy trình
1. Tìm test project và test framework tr??c; không gi? ??nh xUnit/NUnit/MSTest.
2. N?u ch?a có, ?? xu?t framework, project name và scope thay vì t? t?o âm th?m khi requirement ch?a rõ.
3. Domain test ?u tiên entity/value object behavior.
4. Handler test mock repository/application interfaces và ki?m tra Result/error.
5. Repository test ch? c?n khi có behavior ngoài generic base.
6. Integration test ph?i xác ??nh database strategy, migrations và cleanup.
7. Ch?y test liên quan và build.

## Reference
- `VocabVault.Domain/Aggregates/Auth/RefreshToken.cs`
- `VocabVault.Domain/Common/ValueObjects/Email.cs`
- `VocabVault.Application/Features/Auth/Handlers/LoginCommandHandler.cs`

## Quy t?c
Test không ???c ph? thu?c secret th?t ho?c database production. Không ??a test-only dependency vào production project.

## Output
Test có tên mô t? behavior, báo cáo framework/command ?ã dùng và các gi?i h?n n?u ch?a có test infrastructure.