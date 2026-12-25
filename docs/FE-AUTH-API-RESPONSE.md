# Tài liệu tích hợp FE: Authentication và Base API Response

Tài liệu mô tả các endpoint xác thực (đăng ký, đăng nhập, đăng nhập bằng Google, làm mới token, đăng xuất) và format response chung của toàn bộ API.

| Method | Endpoint | Mục đích | Cần access token |
|---|---|---|---|
| POST | `/api/Auth/register` | Đăng ký tài khoản, nhận access token + refresh token như login | Không |
| POST | `/api/Auth/login` | Đăng nhập, nhận access token + refresh token | Không |
| POST | `/api/Auth/google` | Đăng nhập bằng Google, tự tạo tài khoản ở lần đầu (mục 12) | Không |
| POST | `/api/Auth/refresh` | Đổi refresh token lấy cặp token mới | Không |
| POST | `/api/Auth/logout` | Thu hồi refresh token | Không |

Tài liệu liên quan: `docs/FE-PERMISSION-API.md`, `docs/FE-VOCABULARY-API.md`, `docs/FE-AI-ASSISTANT-API.md`.

## 1. Quy ước chung

Base URL khi chạy local: `http://localhost:5244` hoặc `https://localhost:7170`. JSON dùng camelCase.

Header:

```http
Content-Type: application/json
Accept: application/json
```

Endpoint cần đăng nhập thì thêm:

```http
Authorization: Bearer <accessToken>
```

Không gửi token qua query string. Không log, không đưa token vào URL, telemetry hay thông báo lỗi.

## 2. Cấu trúc base response

Mọi response (thành công, lỗi nghiệp vụ, lỗi validation, 401/403 từ middleware xác thực, lỗi 500) đều bọc trong `ApiResponse`.

### Thành công

```json
{
  "success": true,
  "data": {},
  "error": null,
  "statusCode": 200
}
```

### Thất bại

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Error.Code",
    "message": "Mô tả lỗi",
    "details": null
  },
  "statusCode": 400
}
```

| Property | Kiểu | Ý nghĩa |
|---|---|---|
| `success` | `boolean` | `true` khi thành công |
| `data` | `any \| null` | Payload khi thành công, `null` khi lỗi |
| `error.code` | `string` | Mã ổn định để FE rẽ nhánh xử lý |
| `error.message` | `string` | Thông báo tiếng Việt, dùng để hiển thị |
| `error.details` | `object \| null` | Lỗi theo từng field, chỉ có khi validation lỗi |
| `statusCode` | `number` | Trùng với HTTP status |

FE rẽ nhánh theo `error.code`, không theo `error.message` vì message có thể thay đổi.

Ngoại lệ duy nhất: body JSON sai cú pháp (không parse được) sẽ bị ASP.NET Core trả `400` dạng `ProblemDetails`, không có `success`/`error`. FE cần fallback theo HTTP status nếu không đọc được `error`.

## 3. Đăng ký

```http
POST /api/Auth/register
```

Không cần header `Authorization`. Đăng ký thành công thì user được đăng nhập luôn: response giống hệt login, FE lưu token như sau khi login.

### Request

```json
{
  "email": "user@example.com",
  "userName": "Nguyễn Văn A",
  "password": "your-password",
  "confirmPassword": "your-password"
}
```

Validation:

- `email`: bắt buộc, đúng định dạng email, tối đa 255 ký tự.
- `userName`: bắt buộc, tên hiển thị, tối đa 150 ký tự (khoảng trắng ở đầu/cuối bị cắt bỏ). Không cần là duy nhất.
- `password`: bắt buộc, tối thiểu 8 ký tự.
- `confirmPassword`: bắt buộc, phải trùng với `password`.

### Response thành công: `200 OK`

`data` có cùng cấu trúc với response đăng nhập (mục 4): `accesstoken`, `refreshToken`, `userInfo`. Tài khoản mới có `userName` là tên đã nhập, `phoneNumber` và `avatar` là `null`, `isLocked` là `false`, và được gán role mặc định `User`.

```json
{
  "success": true,
  "data": {
    "accesstoken": "<jwt-access-token>",
    "refreshToken": "<refresh-token>",
    "userInfo": {
      "id": "00000000-0000-0000-0000-000000000000",
      "email": { "value": "user@example.com" },
      "phoneNumber": null,
      "userName": "Nguyễn Văn A",
      "avatar": null,
      "isLocked": false
    }
  },
  "error": null,
  "statusCode": 200
}
```

### Lỗi

| HTTP | `error.code` | Khi nào |
|---:|---|---|
| 400 | `Validation.Failed` | Email sai định dạng, thiếu tên, mật khẩu quá ngắn, hoặc nhập lại mật khẩu không khớp (xem `error.details`) |
| 400 | `Auth.InvalidEmail` | Email qua được validation nhưng không hợp lệ theo quy tắc của hệ thống (hiếm gặp) |
| 409 | `Auth.EmailAlreadyExists` | Email đã được đăng ký |

Ví dụ khi nhập lại mật khẩu không khớp:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Validation.Failed",
    "message": "Dữ liệu không hợp lệ",
    "details": {
      "ConfirmPassword": ["Mật khẩu nhập lại không khớp."]
    }
  },
  "statusCode": 400
}
```

## 4. Đăng nhập

```http
POST /api/Auth/login
```

### Request

```json
{
  "email": "user@example.com",
  "password": "your-password"
}
```

Validation:

- `email`: bắt buộc, đúng định dạng email.
- `password`: bắt buộc, tối thiểu 8 ký tự.

### Response thành công: `200 OK`

```json
{
  "success": true,
  "data": {
    "accesstoken": "<jwt-access-token>",
    "refreshToken": "<refresh-token>",
    "userInfo": {
      "id": "00000000-0000-0000-0000-000000000000",
      "email": { "value": "user@example.com" },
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

Lưu ý:

- Tên property là `accesstoken` (chữ `t` thường), không phải `accessToken`.
- `email` và `phoneNumber` là value object, giá trị nằm trong property `value`.

### Lỗi

| HTTP | `error.code` | Khi nào |
|---:|---|---|
| 400 | `Validation.Failed` | Email/mật khẩu không hợp lệ về định dạng |
| 401 | `Auth.InvalidCredentials` | Sai email hoặc sai mật khẩu (API cố ý không phân biệt hai trường hợp) |
| 403 | `Auth.UserLocked` | Tài khoản bị khóa |

## 5. Làm mới token

```http
POST /api/Auth/refresh
```

Không cần header `Authorization`, vì endpoint này thường được gọi đúng lúc access token đã hết hạn.

### Request

```json
{
  "refreshToken": "<refresh-token>"
}
```

### Response thành công: `200 OK`

```json
{
  "success": true,
  "data": {
    "accesstoken": "<jwt-access-token-moi>",
    "refreshToken": "<refresh-token-moi>"
  },
  "error": null,
  "statusCode": 200
}
```

**Quan trọng: refresh token chỉ dùng được một lần (rotation).** Sau mỗi lần refresh thành công, refresh token cũ bị thu hồi. FE phải lưu đè **cả hai** token mới.

Nếu một refresh token đã bị đổi rồi mà vẫn được gửi lên lần nữa, server coi là token bị đánh cắp và **thu hồi toàn bộ phiên đăng nhập của user** trên mọi thiết bị. Vì vậy FE không được gọi refresh song song bằng cùng một token (xem mục 8).

### Lỗi

| HTTP | `error.code` | Khi nào | FE xử lý |
|---:|---|---|---|
| 400 | `Validation.Failed` | Thiếu `refreshToken` | Coi như phiên hết hạn |
| 401 | `Auth.InvalidRefreshToken` | Token không tồn tại, hết hạn, đã bị thu hồi hoặc bị dùng lại | Xóa token, chuyển về trang login |
| 403 | `Auth.UserLocked` | Tài khoản bị khóa sau khi đăng nhập | Xóa token, báo tài khoản bị khóa |

## 6. Đăng xuất

```http
POST /api/Auth/logout
```

Không cần header `Authorization`, gọi được kể cả khi access token đã hết hạn.

### Request

```json
{
  "refreshToken": "<refresh-token>"
}
```

### Response: `200 OK`

```json
{
  "success": true,
  "data": true,
  "error": null,
  "statusCode": 200
}
```

Endpoint luôn trả thành công kể cả khi token không tồn tại hoặc đã bị thu hồi trước đó. Chỉ trả `400 Validation.Failed` khi thiếu `refreshToken`.

Sau khi gọi, FE xóa cả access token và refresh token ở local. Kể cả khi request logout lỗi mạng, FE vẫn xóa token local.

Lưu ý: access token là JWT nên **không thu hồi được**; nó vẫn dùng được tới khi hết hạn. Logout chỉ chặn việc lấy access token mới.

## 7. Lỗi xác thực và phân quyền ở các endpoint khác

| HTTP | `error.code` | Ý nghĩa | FE xử lý |
|---:|---|---|---|
| 401 | `Auth.Unauthenticated` | Thiếu access token, token sai, hoặc **token hết hạn** | Gọi `/api/Auth/refresh` rồi gửi lại request (mục 8) |
| 403 | `Auth.Forbidden` | Token hợp lệ nhưng không có quyền | Báo không có quyền. **Không** refresh, không logout |

Ví dụ 401 khi access token hết hạn:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Auth.Unauthenticated",
    "message": "Bạn chưa đăng nhập hoặc token không hợp lệ.",
    "details": null
  },
  "statusCode": 401
}
```

Body không phân biệt "hết hạn" với "sai token". Header `WWW-Authenticate` của response hết hạn có chứa `error="invalid_token", error_description="The token expired at ..."`, nhưng FE không cần dựa vào header này: cứ gặp 401 là thử refresh một lần.

Ví dụ 403:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Auth.Forbidden",
    "message": "Bạn không có quyền: Vocabulary.Create.",
    "details": null
  },
  "statusCode": 403
}
```

Thời gian sống:

| Token | Thời hạn |
|---|---|
| Access token | Theo cấu hình `JwtSettings:DurationInMinutes` (dev hiện là 10 phút). Server cho phép trễ thêm tối đa 5 phút (clock skew) |
| Refresh token | 7 ngày kể từ lần login hoặc refresh gần nhất |

## 8. Luồng xử lý gợi ý cho HTTP interceptor

1. Gắn `Authorization: Bearer <accesstoken>` cho mọi request, trừ `/api/Auth/register`, `/api/Auth/login`, `/api/Auth/google`, `/api/Auth/refresh`, `/api/Auth/logout`.
2. Gặp `401` ở endpoint thường:
   - Nếu đang có một request refresh chạy, **chờ nó** thay vì gọi refresh mới.
   - Nếu chưa, gọi `POST /api/Auth/refresh` với refresh token đang lưu.
   - Refresh thành công: lưu đè cả 2 token, gửi lại request ban đầu **một lần**.
   - Refresh thất bại: xóa token, chuyển về login.
3. Request gửi lại mà vẫn `401` thì không refresh nữa, chuyển về login (tránh vòng lặp).
4. Gặp `403`: báo không có quyền, giữ nguyên phiên.

Pseudo-code:

```ts
let refreshing: Promise<boolean> | null = null;

async function request(config, retried = false) {
  const res = await http(withAuth(config));
  if (res.status !== 401 || retried || isAuthEndpoint(config.url)) return res;

  refreshing ??= refreshTokens().finally(() => (refreshing = null));
  const ok = await refreshing;
  if (!ok) {
    clearTokens();
    redirectToLogin();
    return res;
  }
  return request(config, true);
}

async function refreshTokens(): Promise<boolean> {
  const res = await http.post('/api/Auth/refresh', { refreshToken: getRefreshToken() });
  if (!res.ok) return false;
  const { accesstoken, refreshToken } = res.body.data;
  saveTokens(accesstoken, refreshToken);
  return true;
}
```

Nếu app mở nhiều tab, cần đồng bộ việc refresh giữa các tab (ví dụ dùng `BroadcastChannel` hoặc Web Locks API). Nếu không, hai tab có thể cùng gửi một refresh token và làm toàn bộ phiên bị thu hồi.

## 9. Validation response

HTTP `400`:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Validation.Failed",
    "message": "Dữ liệu không hợp lệ",
    "details": {
      "Email": ["Email không được để trống."],
      "Password": ["Mật khẩu phải có ít nhất 8 ký tự."]
    }
  },
  "statusCode": 400
}
```

Key trong `details` theo tên property C# viết hoa chữ đầu (`Email`, `UserName`, `Password`, `ConfirmPassword`, `RefreshToken`, `IdToken`). FE nên map không phân biệt hoa thường.

## 10. Bảng HTTP status tổng hợp

| HTTP | Nguồn | FE xử lý |
|---:|---|---|
| 200 | Thành công | Đọc `data` |
| 400 | `Validation.Failed` | Hiển thị lỗi theo field từ `error.details` |
| 401 | Chưa xác thực / token hết hạn / sai thông tin đăng nhập | Ở endpoint thường: refresh rồi thử lại. Ở login: báo sai thông tin |
| 403 | Không có quyền / tài khoản bị khóa | Báo lỗi, không refresh |
| 404 | Không tìm thấy | Báo resource không tồn tại |
| 409 | Xung đột dữ liệu (ví dụ email đã đăng ký) | Hiển thị theo `error.code` |
| 422 | Lỗi nghiệp vụ chưa phân loại | Hiển thị `error.message` |
| 500 | `Server.Error` | Báo lỗi hệ thống chung |

## 11. Lưu trữ token phía FE

- Không lưu password. Không đưa `Secret` của JWT vào FE.
- Coi `accesstoken` và `refreshToken` là chuỗi opaque, gửi lại nguyên văn.
- Refresh token sống 7 ngày và có giá trị như mật khẩu tạm thời: hạn chế lưu ở nơi script bên thứ ba đọc được.

## 12. Đăng nhập bằng Google

```http
POST /api/Auth/google
```

Không cần header `Authorization`. Dùng chung cho đăng nhập và đăng ký: lần đầu dùng một tài khoản Google, server tự tạo user và gán role mặc định `User`.

### Luồng

1. FE hiển thị nút Google (Google Identity Services) với Client ID của ứng dụng.
2. User chọn tài khoản, Google trả ID token cho FE trong trường `credential`.
3. FE gửi ngay ID token đó lên `POST /api/Auth/google`.
4. Server xác minh token với Google, rồi trả access token + refresh token của hệ thống.
5. Từ đây xử lý giống hệt đăng nhập thường: lưu token, refresh (mục 5), logout (mục 6).

### Request

```json
{
  "idToken": "<google-id-token>"
}
```

- `idToken`: bắt buộc. Là **ID token** (JWT, trường `credential`), không phải access token hay authorization code của Google.
- Không gửi kèm email, tên hay avatar: server chỉ lấy các thông tin này từ token đã xác minh.

### Response thành công: `200 OK`

`data` có cùng cấu trúc với đăng nhập (mục 4).

```json
{
  "success": true,
  "data": {
    "accesstoken": "<jwt-access-token>",
    "refreshToken": "<refresh-token>",
    "userInfo": {
      "id": "00000000-0000-0000-0000-000000000000",
      "email": { "value": "user@gmail.com" },
      "phoneNumber": null,
      "userName": "Nguyễn Văn A",
      "avatar": "https://lh3.googleusercontent.com/...",
      "isLocked": false
    }
  },
  "error": null,
  "statusCode": 200
}
```

- `userName` và `avatar` lấy từ Google khi tạo tài khoản, có thể là `null`. Những lần đăng nhập sau không cập nhật lại từ Google.
- Response không cho biết tài khoản vừa được tạo hay đã có từ trước.

### Lỗi

| HTTP | `error.code` | Khi nào | FE xử lý |
|---:|---|---|---|
| 400 | `Validation.Failed` | Thiếu `idToken` (`error.details.IdToken`) | Báo lỗi, cho user bấm lại nút Google |
| 401 | `Auth.InvalidGoogleToken` | Token sai, hết hạn, được cấp cho Client ID khác, hoặc email Google chưa xác minh | Báo lỗi, cho user bấm lại nút Google. **Không** gọi refresh |
| 403 | `Auth.UserLocked` | Tài khoản bị khóa | Báo tài khoản bị khóa |
| 409 | `Auth.GoogleEmailAlreadyExists` | Email đã thuộc về một tài khoản chưa liên kết Google | Hướng dẫn user đăng nhập bằng mật khẩu |

Ví dụ khi email đã có tài khoản:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Auth.GoogleEmailAlreadyExists",
    "message": "Email này đã có tài khoản. Vui lòng đăng nhập bằng mật khẩu.",
    "details": null
  },
  "statusCode": 409
}
```

### Quy tắc tài khoản

- Server **không tự liên kết** Google vào tài khoản có sẵn khi trùng email. Hiện chưa có API liên kết Google cho user đã đăng nhập.
- Tài khoản tạo bằng Google không có mật khẩu: đăng nhập qua `/api/Auth/login` luôn trả `401 Auth.InvalidCredentials`.
- Nếu đăng ký qua `/api/Auth/register` bằng email của tài khoản Google thì trả `409 Auth.EmailAlreadyExists`.

### Cấu hình FE

- Client ID phải **trùng** với một giá trị trong `GoogleAuth:ClientIds` của server, nếu không mọi token đều bị trả `401 Auth.InvalidGoogleToken`. Lấy giá trị từ team backend.
- Client ID là thông tin công khai. **Không** đưa Client Secret vào FE; luồng này không cần đến nó.
- Origin của FE phải được khai báo trong Google Cloud Console (Authorized JavaScript origins). Khi chạy local, khai báo cả `http://localhost` và `http://localhost:5173`, và mở trang bằng `localhost`, không dùng `127.0.0.1`.

### Ví dụ React

```bash
npm install @react-oauth/google
```

```tsx
import { GoogleLogin, GoogleOAuthProvider } from '@react-oauth/google';

export function GoogleSignInButton() {
  return (
    <GoogleOAuthProvider clientId={GOOGLE_CLIENT_ID}>
      <GoogleLogin
        onSuccess={async ({ credential }) => {
          if (!credential) return showError();
          const res = await http.post('/api/Auth/google', { idToken: credential });
          if (!res.ok) return showError(res.body.error);
          const { accesstoken, refreshToken, userInfo } = res.body.data;
          saveSession(accesstoken, refreshToken, userInfo);
        }}
        onError={() => showError()}
      />
    </GoogleOAuthProvider>
  );
}
```

`http`, `saveSession` và `showError` là hàm của FE, chỉ mang tính minh họa.

Không lưu ID token của Google. Gửi lên server xong thì bỏ, phiên đăng nhập chỉ dùng cặp token của hệ thống.
