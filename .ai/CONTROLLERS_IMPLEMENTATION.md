# VocabVault API Contract

## M?c ?ích

Tài li?u này dành cho FE và AI sinh code tích h?p API. Ch? mô t? API contract và m?i liên h? d? li?u; không ??c t? nghi?p v? chi ti?t.

## Quy ??c chung

- API prefix: `/api`.
- Identifier dùng UUID/GUID.
- Request/response dùng `application/json`.
- Tr? login, m?i endpoint yêu c?u:

```http
Authorization: Bearer <accesstoken>
```

- Base controller m?c ??nh yêu c?u JWT authentication.

## Response envelope

Thành công:

```json
{
  "success": true,
  "data": {},
  "error": null,
  "statusCode": 200
}
```

Th?t b?i:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Role.NotFound",
    "message": "Role was not found.",
    "details": null
  },
  "statusCode": 404
}
```

| Field | Ki?u | Ý ngh?a |
|---|---|---|
| `success` | `boolean` | K?t qu? request |
| `data` | `object`, `array` ho?c `null` | Payload thành công |
| `error` | `object` ho?c `null` | Payload l?i |
| `statusCode` | `number` | HTTP status code |
| `error.code` | `string` | Mã l?i ?n ??nh |
| `error.message` | `string` | N?i dung l?i |
| `error.details` | `object` ho?c `null` | Chi ti?t validation n?u có |

Status code hi?n dùng: `200`, `400`, `401`, `403`, `404`, `409`, `422`.

## Models

### `PermissionDto`

```json
{
  "id": "guid",
  "code": "string",
  "name": "string",
  "resource": "string",
  "action": "string",
  "description": "string ho?c null"
}
```

### `RoleDto`

```json
{
  "id": "guid",
  "code": "string",
  "name": "string",
  "description": "string ho?c null",
  "permissions": ["PermissionDto"]
}
```

### `UserRoleDto`

```json
{
  "roleId": "guid",
  "code": "string",
  "name": "string",
  "description": "string ho?c null"
}
```

### `LoginDto`

```json
{
  "accesstoken": "string",
  "refreshToken": "string",
  "userInfo": {
    "id": "guid",
    "email": {},
    "phoneNumber": {},
    "userName": "string ho?c null",
    "avatar": "string ho?c null",
    "isLocked": false
  }
}
```

Gi? nguyên spelling `accesstoken` theo contract hi?n t?i; không t? ??i thành `accessToken`.

## Authentication API

### `POST /api/auth/login`

Không yêu c?u Bearer token.

Request body:

```json
{
  "email": "user@example.com",
  "password": "string"
}
```

Response `data`: `LoginDto`.

Endpoint refresh token ch?a có trong controller hi?n t?i.

## Permissions API

| Method | Route | Response `data` |
|---|---|---|
| `GET` | `/api/permissions` | `PermissionDto[]` |
| `GET` | `/api/permissions/resource/{resource}` | `PermissionDto[]` |

`resource` là `string` path parameter.

## Roles API

| Method | Route | Response `data` |
|---|---|---|
| `GET` | `/api/roles` | `RoleDto[]` |
| `GET` | `/api/roles/{id}` | `RoleDto` |
| `GET` | `/api/roles/{id}/permissions` | `PermissionDto[]` |
| `POST` | `/api/roles/{roleId}/permissions/{permissionId}` | `boolean` |
| `DELETE` | `/api/roles/{roleId}/permissions/{permissionId}` | `boolean` |

Các parameter `id`, `roleId`, `permissionId` là `Guid`.

## User access API

Base route: `/api/users`.

### User list

#### `GET /api/users`

Auth: b?t bu?c.

Response `data`: `UserDto[]`.

```json
[
  {
    "id": "guid",
    "email": "user@example.com",
    "phoneNumber": "string ho?c null",
    "userName": "string ho?c null",
    "avatar": "string ho?c null",
    "isLocked": false
  }
]
```

API không tr? v? `password`.

| Method | Route | Response `data` |
|---|---|---|
| `GET` | `/api/users/{userId}/roles` | `UserRoleDto[]` |
| `GET` | `/api/users/{userId}/permissions` | `PermissionDto[]` |
| `GET` | `/api/users/{userId}/effective-permissions` | `PermissionDto[]` |
| `POST` | `/api/users/{userId}/roles/{roleId}` | `boolean` |
| `DELETE` | `/api/users/{userId}/roles/{roleId}` | `boolean` |
| `POST` | `/api/users/{userId}/permissions/{permissionId}` | `boolean` |
| `DELETE` | `/api/users/{userId}/permissions/{permissionId}` | `boolean` |

`userId`, `roleId`, `permissionId` ??u là `Guid`.

## M?i liên h? d? li?u

```text
User
 ??? UserRole ?????> Role
 ?                     ??? RolePermission ?????> Permission
 ??? UserPermission ???????????????????????????> Permission
```

- M?t `User` có th? có nhi?u `Role` qua quan h? user-role.
- M?t `Role` có th? có nhi?u `Permission` qua quan h? role-permission.
- M?t `User` có th? có permission tr?c ti?p qua quan h? user-permission.
- `/effective-permissions` là danh sách permission hi?u l?c c?a user, g?m permission tr?c ti?p và permission thông qua role.
- `Permission` ???c mô t? b?i `code`, `resource`, `action`.
- `RoleDto.permissions` là permission thu?c role.

## H??ng d?n cho AI sinh code FE

T?o các model generic/t??ng ?ng:

- `ApiResponse<T>`
- `ApiErrorResponse`
- `Permission`
- `Role`
- `UserRole`
- `LoginResponse`
- `UserInfo`

Tách API client theo nhóm:

- `AuthApi`: login.
- `PermissionsApi`: list và filter theo resource.
- `RolesApi`: list, detail, permissions, assign/remove permission.
- `UserAccessApi`: roles, direct permissions, effective permissions, assign/remove role và permission.

API client ch? nên:

1. Xây d?ng URL và HTTP method.
2. G?i path parameter/body.
3. G?n Bearer token b?ng interceptor/middleware.
4. Deserialize `ApiResponse<T>`.
5. Tr? l?i theo `error.code`, `error.message`, `error.details`.

Không t? thêm endpoint ho?c suy di?n nghi?p v? ch?a có trong tài li?u này.

## Endpoint ch?a có

- Refresh/revoke refresh token.
- Logout.
- CRUD role.
- CRUD permission.
- Danh sách user.
- Pagination, sorting, filtering.
- Policy/permission c? th? trên t?ng endpoint.

## Checklist

- [ ] ?úng HTTP method và route.
- [ ] ?úng tên field, ??c bi?t `accesstoken`.
- [ ] Bearer token ???c g?i cho endpoint yêu c?u authentication.
- [ ] GUID ???c dùng cho các identifier.
- [ ] Payload ???c ??c t? `data`.
- [ ] L?i ???c ??c t? `error`.
- [ ] Không t?o thêm API ho?c nghi?p v? ngoài contract.
