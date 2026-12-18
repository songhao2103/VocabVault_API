# Tài liệu tích hợp FE: Permission của tôi

Tài liệu gồm 1 endpoint lấy danh sách permission của người dùng đang đăng nhập, dùng để ẩn/hiện chức năng trên FE.

| Method | Endpoint | Mục đích |
|---|---|---|
| GET | `/api/users/me/permissions` | Lấy danh sách permission của người dùng đang đăng nhập |

Tài liệu liên quan: `docs/FE-AUTH-API-RESPONSE.md` (đăng nhập, envelope), `docs/FE-AI-ASSISTANT-API.md` (API AI, cần permission `AiAssistant.Use`).

## 1. Quy ước chung

Base URL khi chạy local: `http://localhost:5244` hoặc `https://localhost:7170`. JSON dùng camelCase.

Header:

```http
Authorization: Bearer <accessToken>
Accept: application/json
```

`accessToken` lấy từ `POST /api/Auth/login`. Không gửi token qua query string hay body.

Mọi response đều bọc trong `ApiResponse`. FE đọc `success` trước, thành công thì lấy `data`, thất bại thì lấy `error`:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "User.NotFound",
    "message": "...",
    "details": null
  },
  "statusCode": 404
}
```

> Khi thiếu hoặc hết hạn token, middleware JWT trả `401` với body rỗng, **không** theo `ApiResponse`. FE cần kiểm tra HTTP status trước khi parse body.

## 2. Permission của người dùng hiện tại — `GET /api/users/me/permissions`

Trả về danh sách permission hiệu lực của người dùng đang đăng nhập. Server tự lấy `UserId` từ claim `sub` trong token, FE không truyền `userId`.

Permission hiệu lực = permission từ các role của user + permission được gán trực tiếp, không trùng lặp. Thứ tự trong mảng không cố định.

Request: không có body, không có query.

```http
GET /api/users/me/permissions
Authorization: Bearer <accessToken>
```

Response `200`, `data` là mảng `PermissionDto`:

```json
{
  "success": true,
  "data": [
    {
      "id": "3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90",
      "code": "User.View",
      "name": "View users",
      "resource": "User",
      "action": "View",
      "description": "View users."
    },
    {
      "id": "9b1d2e4f-0a6c-4c3b-8e7d-1f2a3b4c5d6e",
      "code": "Vocabulary.Create",
      "name": "Create vocabulary",
      "resource": "Vocabulary",
      "action": "Create",
      "description": null
    }
  ],
  "error": null,
  "statusCode": 200
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `id` | string (GUID) | Id của permission |
| `code` | string | Mã permission, FE dùng để ẩn/hiện chức năng |
| `name` | string | Tên hiển thị |
| `resource` | string | Tài nguyên được cấp quyền |
| `action` | string | Hành động trên tài nguyên |
| `description` | string \| null | Mô tả thêm |

`code` có dạng `<Resource>.<Action>`, ví dụ `User.View`, `Vocabulary.Create`. Danh sách đầy đủ nằm trong `VocabVault.Application/Common/Authorization/PermissionCodes.cs`; `id` và `name` trong ví dụ chỉ minh họa.

| HTTP | `error.code` | Khi nào |
|---|---|---|
| 401 | (body rỗng) | Thiếu token, token sai hoặc hết hạn |
| 401 | `Auth.Unauthenticated` | Token hợp lệ nhưng không đọc được `UserId` |
| 404 | `User.NotFound` | User trong token không còn tồn tại |
| 500 | `Server.Error` | Lỗi không xác định phía server |

### 2.1. Cách FE sử dụng

- Gọi ngay sau khi đăng nhập thành công (và khi tải lại app mà còn token), lưu tập `code` vào store (ví dụ `Set<string>`).
- Viết helper `hasPermission(code)` / `hasAnyPermission(codes)` để ẩn/hiện menu, route guard, nút hành động.
- Gọi lại khi đăng nhập lại hoặc refresh token, vì admin có thể đổi quyền bất kỳ lúc nào.
- Ẩn chức năng trên FE chỉ là trải nghiệm; backend vẫn là nơi kiểm soát quyền thật.
- Ví dụ: các nút AI chỉ hiện khi `hasPermission('AiAssistant.Use')` (xem `docs/FE-AI-ASSISTANT-API.md`).

```typescript
const res = await api.get<ApiResponse<PermissionDto[]>>('/api/users/me/permissions');
const permissions = new Set(res.data.data?.map(p => p.code) ?? []);
const hasPermission = (code: string) => permissions.has(code);
```

## 3. TypeScript tham khảo

```typescript
export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: { code: string; message: string; details: Record<string, string[]> | null } | null;
  statusCode: number;
}

export interface PermissionDto {
  id: string;
  code: string;
  name: string;
  resource: string;
  action: string;
  description: string | null;
}
```
