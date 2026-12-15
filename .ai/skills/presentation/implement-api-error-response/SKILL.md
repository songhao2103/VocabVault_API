# Skill: API Error Response

## M?c ?ích
M? r?ng error-to-HTTP mapping theo Result pattern và ProblemDetails.

## Tham kh?o
- `VocabVault.Api/Extensions/ResultExtensions.cs`
- `VocabVault.Api/Extensions/GlobalExceptionHandler.cs`
- `VocabVault.Domain/Common/Results/Error.cs`

## Quy trình
1. Xác ??nh `ErrorType` và status code mong mu?n.
2. Tái s? d?ng `ResultExtensions`; không t?o mapper th? hai.
3. Dùng `ValidationProblemDetails` cho `ValidationError`.
4. Dùng `ProblemDetails` cho l?i nghi?p v? khác.
5. Gi? `GlobalExceptionHandler` cho exception ngoài d? ki?n.

## Validation
Ki?m tra success, validation, unauthorized, forbidden, not-found, conflict và fallback response. ??m b?o không l? stack trace ho?c secret.

## Tránh
Tr? 200 cho failure, nu?t exception, ho?c thay ??i global mapping ?? ph?c v? m?t endpoint duy nh?t.