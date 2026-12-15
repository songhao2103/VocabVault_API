# Skill: Result và Error

## M?c ?ích
Dùng ?úng Result pattern khi implement application use case.

## Tham kh?o
- `VocabVault.Domain/Common/Results/Result.cs`
- `VocabVault.Domain/Common/Results/Error.cs`
- `VocabVault.Domain/Common/Results/ValidationError.cs`
- `VocabVault.Api/Extensions/ResultExtensions.cs`

## Quy t?c
- Thành công: `Result.Success()` ho?c `Result<T>.Success(value)`.
- Th?t b?i: `Result.Failure(new Error(...))`.
- Validation pipeline t?o `ValidationError`.
- Ch?n `ErrorType` ?úng v?i HTTP mapping hi?n t?i.
- Không ??c `Value` khi `IsFailure`.

## Quy trình
??c caller và API mapping tr??c, ??t error code ?n ??nh, gi? message rõ ràng, r?i ki?m tra response mapping.

## Tránh
T?o Result abstraction th? hai, dùng exception cho not-found/conflict, ho?c tr? null thay cho Result khi use case có failure.