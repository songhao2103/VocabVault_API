# Tài li?u tích h?p FE: Authentication và Base API Response

Tài li?u này mô t? contract hi?n t?i c?a API ?? client FE g?i API và x? lý response th?ng nh?t.

## 1. Base URL và format JSON

Các controller dùng route:

```text
/api/{controller}
```

Ví d? `AuthController` có endpoint:

```text
POST /api/Auth/login
```

ASP.NET Core ?ang s? d?ng JSON camelCase m?c ??nh. FE nên g?i và ??c JSON theo camelCase.

Request header thông th??ng:

```http
Content-Type: application/json
Accept: application/json
```

V?i endpoint yêu c?u ??ng nh?p, thêm:

```http
Authorization: Bearer <accessToken>
```

Không g?i token ? query string ho?c trong request body.

## 2. ??ng nh?p

### Endpoint

```http
POST /api/Auth/login
```

Endpoint login cho phép anonymous, không c?n `Authorization`.

### Request body

```json
{
  "email": "user@example.com",
  "password": "your-password"
}
```

Validation hi?n t?i:

- `email` b?t bu?c và ph?i ?úng ??nh d?ng email.
- `password` b?t bu?c và có t?i thi?u 8 ký t?.

### Success response

HTTP status: `200 OK`

Response có d?ng:

```json
{
  "success": true,
  "data": {
    "accesstoken": "<jwt-access-token>",
    "refreshToken": "<refresh-token>",
    "userInfo": {
      "id": "00000000-0000-0000-0000-000000000000",
      "email": {
        "value": "user@example.com"
      },
      "phoneNumber": null,
      "userName": "user",
      "avatar": null,
      "isLocked": false
    }
  },
  "error": null,
  "statusCode": 200
}
```

L?u ý:

- Tên property hi?n t?i là `accesstoken` (không ph?i `accessToken`) do property C# ?ang là `Accesstoken`. FE nên dùng ?úng tên này.
- `refreshToken` ???c tr? v? cùng login response.
- `email` và `phoneNumber` là value object. V?i c?u hình serializer hi?n t?i, FE c?n ki?m tra giá tr? trong property `value` thay vì gi? ??nh ?ây là chu?i tr?c ti?p.
- Access token ch?a các claim `sub`, `jti` và `email`; token ???c ki?m tra issuer, audience, lifetime và signing key ? API.

### L?u token phía FE

Sau khi login thành công:

1. L?y `data.accesstoken` ?? g?i các endpoint protected.
2. G?i token ? header `Authorization: Bearer <token>` cho m?i request protected.
3. Không log ho?c ??a access token/refresh token vào telemetry, URL ho?c thông báo l?i.
4. Khi logout, FE nên xóa token local. Hi?n t?i repository ch?a có endpoint refresh/revoke token ???c expose ?? FE g?i.

Ví d?:

```http
GET /api/SomeResource
Authorization: Bearer eyJ...
```

## 3. C?u trúc base response

### Thành công

T?t c? k?t qu? thành công ???c map v? `ApiResponse<T>`:

```json
{
  "success": true,
  "data": {},
  "error": null,
  "statusCode": 200
}
```

Contract:

| Property | Ki?u | Ý ngh?a |
|---|---|---|
| `success` | `boolean` | `true` khi use case thành công |
| `data` | `object \| array \| primitive \| null` | Payload thành công |
| `error` | `object \| null` | Luôn `null` khi thành công |
| `statusCode` | `number` | HTTP status t??ng ?ng |

FE nên ki?m tra c? HTTP status và `success`; không nên ch? d?a vào HTTP status.

### Th?t b?i

L?i nghi?p v?/validation ???c map v?:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Error.Code",
    "message": "Mô t? l?i",
    "details": null
  },
  "statusCode": 400
}
```

Contract c?a `error`:

| Property | Ki?u | Ý ngh?a |
|---|---|---|
| `code` | `string` | Mã ?n ??nh ?? FE phân nhánh x? lý |
| `message` | `string` | Thông báo hi?n th? ho?c fallback |
| `details` | `object \| null` | Chi ti?t validation theo field |

Không nên dùng `message` làm mã ?i?u ki?n vì message có th? thay ??i ho?c ???c localize.

## 4. HTTP status và cách x? lý l?i

| HTTP status | `ErrorType`/ngu?n l?i | Cách FE nên x? lý |
|---:|---|---|
| `200` | Success | ??c `data` |
| `400` | `Validation` | Hi?n th? l?i field t? `error.details` |
| `401` | `Unauthorized` ho?c JWT challenge | Xóa access token hi?n t?i, ??a ng??i dùng v? login ho?c th?c hi?n flow refresh n?u FE có flow riêng |
| `403` | `Forbidden` | Hi?n th? không có quy?n truy c?p; không t? ??ng coi là token h?t h?n |
| `404` | `NotFound` | Hi?n th? resource không t?n t?i |
| `409` | `Conflict` | Hi?n th? conflict theo `error.code`/`error.message` |
| `422` | `Failure` ho?c l?i ch?a ???c phân lo?i | Hi?n th? l?i nghi?p v? t?ng quát |
| `500` | Unhandled exception | Hi?n th? l?i h? th?ng t?ng quát, không hi?n th? chi ti?t exception |

Các l?i do `Result` t?o ra dùng cùng envelope `ApiResponse`. Tuy nhiên, `401`/`403` phát sinh tr?c ti?p t? ASP.NET Core authentication/authorization middleware hi?n ch?a có custom response handler; trong m?t s? tr??ng h?p response có th? không có cùng envelope. FE c?n có fallback theo HTTP status tr??c khi parse `error`.

## 5. Validation response

Khi request login không h?p l?, response d? ki?n:

HTTP status: `400 Bad Request`

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Validation.Failed",
    "message": "D? li?u không h?p l?",
    "details": {
      "Email": [
        "Email không ???c ?? tr?ng."
      ],
      "Password": [
        "M?t kh?u ph?i có ít nh?t 8 ký t?."
      ]
    }
  },
  "statusCode": 400
}
```

Tên field trong `details` hi?n theo tên property C# (`Email`, `Password`). FE nên h? tr? mapping không phân bi?t hoa th??ng ho?c map c? th? các tên này.

## 6. Ví d? x? lý phía FE

Pseudo-code:

```text
response = await httpClient.request(...)

if response.status == 401:
    clearAccessToken()
    redirectToLogin()
    return

body = parseJson(response)

if body.success == true:
    return body.data

if body.error.details exists:
    showFieldErrors(body.error.details)
else:
    showMessage(body.error.message)
```

HTTP client interceptor nên:

- T? ??ng g?n `Authorization` cho request protected.
- Không g?n token cho `/api/Auth/login`.
- X? lý `401` t?p trung ?? tránh m?i màn hình t? redirect khác nhau.
- Có fallback khi server tr? `401`/`403` không theo `ApiResponse`.

## 7. C?u hình JWT liên quan ??n FE

API xác th?c token d?a trên các c?u hình server-side:

- `Issuer`: ph?i kh?p issuer trong token.
- `Audience`: ph?i kh?p audience trong token.
- `Secret`: ch? l?u ? server, không ??a vào FE.
- `DurationInMinutes`: th?i gian s?ng access token, ???c dùng khi token ???c t?o.

FE không c?n và không ???c bi?t `Secret`. FE ch? nên xem `accesstoken` là opaque token và g?i l?i nguyên v?n.

## 8. Các ?i?m c?n th?ng nh?t tr??c khi FE production

Implementation hi?n t?i có các ?i?m FE c?n bi?t:

1. Ch?a có endpoint refresh/revoke token ???c expose, dù login tr? v? `refreshToken`.
2. Tên property là `accesstoken`; n?u mu?n contract chu?n h?n nên ??i server thành `accessToken` và c?p nh?t FE ??ng th?i.
3. Response `401`/`403` t? middleware ch?a ch?c có cùng base response. N?u FE yêu c?u m?t contract tuy?t ??i th?ng nh?t, API c?n thêm custom JWT challenge/forbidden response.
4. Login handler hi?n t?o access token sau khi tìm th?y user nh?ng ch?a th?y b??c ki?m tra password trong implementation hi?n t?i. C?n x? lý ? backend tr??c khi dùng production; FE không ???c coi vi?c login tr? token là b?ng ch?ng r?ng password ?ã ???c verify ?úng.
5. Không l?u secret, password ho?c token th?t vào source control, log và tài li?u tri?n khai.
