# Skill: Implement Domain Behavior

## M?c ?ích
Thêm hành vi nghi?p v? vào entity thay vì ??t business rule trong controller ho?c repository.

## Tham kh?o
`VocabVault.Domain/Aggregates/Auth/RefreshToken.cs` là reference t?t nh?t cho factory method, computed state và transition method.

## Quy trình
1. ??c entity và use case liên quan tr??c khi s?a.
2. Xác ??nh invariant và state transition.
3. Dùng factory method n?u kh?i t?o c?n logic.
4. Dùng method nghi?p v? nh? `Revoke` thay vì public setter.
5. Tr? v? value ho?c Result ch? khi phù h?p pattern hi?n t?i.
6. C?p nh?t EF configuration n?u state m?i c?n persist.

## Quy t?c
Domain không g?i repository, logger, HTTP ho?c service infrastructure. Không t?o domain event vì repository hi?n ch?a có c? ch? domain event.

## Validation
Test/ki?m tra tr?ng thái h?p l?, idempotency, nullability, persistence mapping và build.

## Tránh
??a orchestration vào entity ho?c dùng `DateTime.UtcNow` m?i n?u component ?ã có `TimeProvider` ? infrastructure.