# Tài liệu tích hợp FE: Personal Vocabulary API

Tài liệu mô tả contract các API Sổ từ vựng cá nhân (Personal Vocabulary) để FE triển khai màn hình danh sách từ, chi tiết từ, thêm/sửa/xóa từ và các thành phần con.

Quy ước chung (base response, đăng nhập, token) xem thêm `docs/FE-AUTH-API-RESPONSE.md`.

---

## 1. Quy ước chung

- Base path: `/api`. Không có version trong URL.
- Mọi endpoint trong tài liệu này **bắt buộc đăng nhập**:

  ```http
  Authorization: Bearer <accesstoken>
  Content-Type: application/json
  ```

- JSON dùng **camelCase**. ID là UUID dạng chuỗi.
- Thời gian (`createdAt`, `updatedAt`) là UTC, định dạng ISO 8601, ví dụ `"2026-12-17T16:22:30.123456Z"`.
- **FE không gửi `userId`.** Server lấy người dùng từ token; mọi dữ liệu trả về chỉ thuộc người dùng hiện tại.
- Các trường dạng chuỗi được server tự `trim`. Với `text` của từ, khoảng trắng liên tiếp được gộp lại (`"  Look   up "` → `"Look up"`).
- Các giá trị danh mục (mục 3) **không phân biệt hoa/thường** khi gửi lên (`"verb"` được chấp nhận), server luôn trả về dạng chuẩn (`"Verb"`).

### 1.1. Response envelope

Thành công (`200 OK`):

```json
{
  "success": true,
  "data": { },
  "error": null,
  "statusCode": 200
}
```

Thất bại:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Word.NotFound",
    "message": "Không tìm thấy từ vựng.",
    "details": null
  },
  "statusCode": 404
}
```

Mọi API thành công đều trả `200`, kể cả tạo mới và xóa (không dùng `201`/`204`). Các API xóa trả `data: true`.

### 1.2. HTTP status và cách xử lý

| Status | Khi nào | FE nên làm |
|---|---|---|
| `200` | Thành công | Dùng `data` |
| `400` | Dữ liệu không hợp lệ (`error.code = "Validation.Failed"`) | Hiển thị lỗi theo field từ `error.details` |
| `401` | Thiếu/hết hạn token | Chuyển về màn đăng nhập. **Lưu ý:** 401 do token sai/hết hạn trả **body rỗng**, không có envelope |
| `404` | Không tìm thấy, **hoặc dữ liệu thuộc người dùng khác** | Thông báo "không tìm thấy", quay lại danh sách |
| `409` | Trùng dữ liệu (từ đã có, form Base đã có, quan hệ đã có) | Hiển thị `error.message` |
| `500` | Lỗi server (`error.code = "Server.Error"`) | Thông báo lỗi chung |

Server cố ý trả `404` (không phải `403`) khi truy cập dữ liệu của người khác để không lộ sự tồn tại của bản ghi.

### 1.3. Lỗi validation (`400`)

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Validation.Failed",
    "message": "Dữ liệu không hợp lệ",
    "details": {
      "PartOfSpeech": [
        "PartOfSpeech phải là một trong: Noun, Verb, Adjective, Adverb, Pronoun, Preposition, Conjunction, Interjection, Determiner."
      ],
      "Senses[0].VietnameseMeaning": ["VietnameseMeaning không được để trống."]
    }
  },
  "statusCode": 400
}
```

Lưu ý khi map lỗi vào form:

- Key trong `details` là **PascalCase** (`"PartOfSpeech"`, không phải `"partOfSpeech"`). FE nên so khớp không phân biệt hoa/thường.
- Lỗi của phần tử lồng nhau có dạng `"Senses[0].Examples[1].EnglishText"`, `"Forms[2].Pronunciations[0].Ipa"`.
- Message đã là tiếng Việt, có thể hiển thị trực tiếp.

**Trường hợp đặc biệt:** nếu body thiếu hẳn một trường bắt buộc (ví dụ không gửi `text`) hoặc JSON sai cú pháp, ASP.NET trả `400` theo định dạng `ValidationProblemDetails` **không có envelope**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Text": ["The Text field is required."] }
}
```

Để tránh trường hợp này, FE luôn gửi đủ các trường bắt buộc (gửi chuỗi rỗng `""` nếu người dùng chưa nhập, server sẽ trả lỗi validation theo envelope chuẩn). HTTP client nên xử lý được cả hai dạng body `400`.

---

## 2. Mô hình dữ liệu

```text
Word (từ gốc, thuộc 1 người dùng)
 ├── senses[]          nghĩa của từ
 │     └── examples[]  câu ví dụ của từng nghĩa
 ├── forms[]           dạng biến đổi (read / reads / reading / read / read)
 │     └── pronunciations[]  phát âm của từng dạng (US / UK)
 ├── topics[]          chủ đề (của hệ thống hoặc do người dùng tự tạo)
 └── relations[]       quan hệ với từ khác (đồng nghĩa, trái nghĩa, ...)
```

Một số quy tắc nghiệp vụ FE cần biết:

- **Không tạo Word riêng cho dạng biến đổi.** `went`, `gone`, `going` là `forms` của `go`.
- Câu ví dụ gắn với **nghĩa** (`sense`), không gắn trực tiếp với từ.
- Phát âm gắn với **dạng từ** (`form`), vì cùng cách viết có thể đọc khác nhau: `read` (Base) = `/riːd/`, `read` (PastSimple) = `/red/`.
- Mỗi từ có **tối đa một form `Base`**. Khi tạo từ mà không gửi form `Base`, server tự tạo form `Base` với `formText` = `text`. Các loại form khác được phép có nhiều bản ghi (ví dụ PastSimple `dreamed` và `dreamt`).
- Cùng `formText` có thể xuất hiện ở nhiều `formType` khác nhau.
- Khi đổi `text` của từ, nếu form `Base` đang trùng với `text` cũ thì server cập nhật form `Base` theo.

---

## 3. Danh mục giá trị (enum)

FE nên khai báo các danh sách này dưới dạng constant để hiển thị dropdown. Giá trị gửi lên server là chuỗi tiếng Anh ở cột "Value".

### 3.1. `partOfSpeech`

| Value | Gợi ý hiển thị |
|---|---|
| `Noun` | Danh từ (n) |
| `Verb` | Động từ (v) |
| `Adjective` | Tính từ (adj) |
| `Adverb` | Trạng từ (adv) |
| `Pronoun` | Đại từ (pron) |
| `Preposition` | Giới từ (prep) |
| `Conjunction` | Liên từ (conj) |
| `Interjection` | Thán từ (interj) |
| `Determiner` | Từ hạn định (det) |

### 3.2. `formType`

| Value | Gợi ý hiển thị | Thường dùng cho |
|---|---|---|
| `Base` | Dạng gốc | Mọi từ (duy nhất mỗi từ) |
| `ThirdPersonSingular` | Ngôi 3 số ít (V-s/es) | Động từ |
| `PastSimple` | Quá khứ (V2) | Động từ |
| `PastParticiple` | Quá khứ phân từ (V3) | Động từ |
| `PresentParticiple` | Hiện tại phân từ (V-ing) | Động từ |
| `Singular` | Số ít | Danh từ |
| `Plural` | Số nhiều | Danh từ |
| `Positive` | Nguyên cấp | Tính từ/trạng từ |
| `Comparative` | So sánh hơn | Tính từ/trạng từ |
| `Superlative` | So sánh nhất | Tính từ/trạng từ |

### 3.3. `accent`

`US`, `UK`

### 3.4. `relationType`

| Value | Ý nghĩa | Có hướng? |
|---|---|---|
| `Synonym` | Đồng nghĩa | Không |
| `Antonym` | Trái nghĩa | Không |
| `Related` | Liên quan | Không |
| `Derived` | Phái sinh (từ nguồn → từ đích) | **Có** |
| `Variant` | Biến thể chính tả (color / colour) | Không |

### 3.5. `audioSource`

`Manual`, `ExternalApi`, `Generated` (không bắt buộc)

### 3.6. `popularity`

Số nguyên 1–5, hoặc `null` khi chưa được đánh giá.

| Value | Gợi ý hiển thị |
|---|---|
| `5` | Rất phổ biến |
| `4` | Phổ biến |
| `3` | Khá phổ biến |
| `2` | Ít gặp |
| `1` | Hiếm gặp |

### 3.7. TypeScript gợi ý

```ts
export const PARTS_OF_SPEECH = ['Noun', 'Verb', 'Adjective', 'Adverb', 'Pronoun',
  'Preposition', 'Conjunction', 'Interjection', 'Determiner'] as const;
export const FORM_TYPES = ['Base', 'ThirdPersonSingular', 'PastSimple', 'PastParticiple',
  'PresentParticiple', 'Singular', 'Plural', 'Positive', 'Comparative', 'Superlative'] as const;
export const ACCENTS = ['US', 'UK'] as const;
export const RELATION_TYPES = ['Synonym', 'Antonym', 'Related', 'Derived', 'Variant'] as const;
export const AUDIO_SOURCES = ['Manual', 'ExternalApi', 'Generated'] as const;

export type PartOfSpeech = typeof PARTS_OF_SPEECH[number];
export type FormType = typeof FORM_TYPES[number];
export type Accent = typeof ACCENTS[number];
export type RelationType = typeof RELATION_TYPES[number];
export type AudioSource = typeof AUDIO_SOURCES[number];
```

---

## 4. Response models

```ts
export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: { code: string; message: string; details: Record<string, string[]> | null } | null;
  statusCode: number;
}

export interface PagedList<T> {
  items: T[];
  pageIndex: number;   // bắt đầu từ 1
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** Item trong danh sách từ */
export interface WordSummary {
  id: string;
  text: string;
  slug: string;
  note: string | null;
  popularity: number | null;       // 1-5, null: chưa đánh giá
  isLearned: boolean;              // người dùng đánh dấu đã thuộc
  partsOfSpeech: PartOfSpeech[];   // không trùng lặp, theo thứ tự nghĩa
  vietnameseMeanings: string[];    // nghĩa tiếng Việt theo senseOrder
  createdAt: string;
  updatedAt: string | null;
}

/** Chi tiết từ */
export interface WordDetail {
  id: string;
  text: string;
  slug: string;
  note: string | null;
  popularity: number | null;  // 1-5, null: chưa đánh giá
  isLearned: boolean;         // người dùng đánh dấu đã thuộc
  createdAt: string;
  updatedAt: string | null;
  senses: WordSense[];        // sắp theo senseOrder
  forms: WordForm[];          // sắp theo thứ tự formType ở mục 3.2
  topics: Topic[];            // sắp theo name
  relations: WordRelation[];  // sắp theo relationType, rồi relatedWordText
}

export interface WordSense {
  id: string;
  wordId: string;
  partOfSpeech: PartOfSpeech;
  vietnameseMeaning: string;
  englishDefinition: string | null;
  senseOrder: number;
  note: string | null;
  examples: WordExample[];
}

export interface WordExample {
  id: string;
  wordSenseId: string;
  englishText: string;
  vietnameseText: string | null;
  note: string | null;
}

export interface WordForm {
  id: string;
  wordId: string;
  formType: FormType;
  formText: string;
  note: string | null;
  pronunciations: WordPronunciation[];
}

export interface WordPronunciation {
  id: string;
  wordFormId: string;
  accent: Accent;
  ipa: string;
  audioUrl: string | null;
  audioSource: AudioSource | null;
  audioAttribution: AudioAttribution | null; // khác null khi audio do hệ thống tải về
}

export interface AudioAttribution {
  author: string | null;
  license: string;          // ví dụ "CC BY-SA 3.0"
  licenseUrl: string | null;
  sourceUrl: string;        // trang gốc trên Wikimedia Commons
}

export interface WordRelation {
  id: string;
  relationType: RelationType;
  relatedWordId: string;    // từ ở phía bên kia quan hệ
  relatedWordText: string;
  isOutgoing: boolean;      // true: từ đang xem là từ nguồn
  note: string | null;
}

export interface Topic {
  id: string;
  name: string;
  slug: string;
  description: string | null;
  isSystem: boolean;        // true: chủ đề hệ thống, không sửa/xóa được
}
```

Về `relations`:

- Quan hệ được lưu một lần nhưng hiển thị ở **cả hai từ**. Ví dụ tạo `read → peruse (Synonym)` thì chi tiết `peruse` cũng có quan hệ với `read`.
- `relatedWordId` luôn là từ **còn lại** so với từ đang xem.
- `isOutgoing` chỉ có ý nghĩa với `Derived`: `true` nghĩa là "từ đang xem phái sinh ra `relatedWordText`", `false` là chiều ngược lại. Với các loại khác có thể bỏ qua.

---

## 5. Danh sách endpoint

| # | Method | Endpoint | Mô tả | `data` trả về |
|---|---|---|---|---|
| 5.1 | GET | `/api/topics` | Danh sách chủ đề | `Topic[]` |
| 5.2 | GET | `/api/words` | Danh sách từ (phân trang, lọc) | `PagedList<WordSummary>` |
| 5.3 | GET | `/api/words/{wordId}` | Chi tiết từ | `WordDetail` |
| 5.4 | POST | `/api/words` | Tạo từ (kèm dữ liệu con tùy chọn) | `WordDetail` |
| 5.5 | PUT | `/api/words/{wordId}` | Sửa từ | `WordDetail` |
| 5.6 | DELETE | `/api/words/{wordId}` | Xóa từ | `true` |
| 5.7 | POST | `/api/words/{wordId}/senses` | Thêm nghĩa | `WordSense` |
| 5.8 | PUT | `/api/word-senses/{senseId}` | Sửa nghĩa | `WordSense` |
| 5.9 | DELETE | `/api/word-senses/{senseId}` | Xóa nghĩa (kèm ví dụ) | `true` |
| 5.10 | POST | `/api/word-senses/{senseId}/examples` | Thêm ví dụ | `WordExample` |
| 5.11 | PUT | `/api/word-examples/{exampleId}` | Sửa ví dụ | `WordExample` |
| 5.12 | DELETE | `/api/word-examples/{exampleId}` | Xóa ví dụ | `true` |
| 5.13 | POST | `/api/words/{wordId}/forms` | Thêm dạng từ | `WordForm` |
| 5.14 | PUT | `/api/word-forms/{formId}` | Sửa dạng từ | `WordForm` |
| 5.15 | DELETE | `/api/word-forms/{formId}` | Xóa dạng từ (kèm phát âm) | `true` |
| 5.16 | POST | `/api/word-forms/{formId}/pronunciations` | Thêm phát âm | `WordPronunciation` |
| 5.17 | PUT | `/api/word-pronunciations/{pronunciationId}` | Sửa phát âm | `WordPronunciation` |
| 5.18 | DELETE | `/api/word-pronunciations/{pronunciationId}` | Xóa phát âm | `true` |
| 5.19 | POST | `/api/words/{wordId}/relations` | Thêm quan hệ từ | `WordRelation` |
| 5.20 | DELETE | `/api/words/{wordId}/relations/{relationId}` | Xóa quan hệ | `true` |
| 5.21 | POST | `/api/words/{wordId}/topics` | Gán chủ đề | `Topic[]` (toàn bộ chủ đề hiện có của từ) |
| 5.22 | DELETE | `/api/words/{wordId}/topics/{topicId}` | Bỏ gán chủ đề | `true` |
| 5.23 | POST | `/api/topics` | Tạo chủ đề riêng | `Topic` |
| 5.24 | PUT | `/api/topics/{topicId}` | Sửa chủ đề riêng | `Topic` |
| 5.25 | DELETE | `/api/topics/{topicId}` | Xóa chủ đề riêng | `true` |
| 5.26 | PUT | `/api/words/{wordId}/learned` | Đánh dấu đã thuộc/chưa thuộc | `boolean` |
| 5.27 | GET | `/api/dashboard/stats` | Số liệu tổng quan cho dashboard | `DashboardStats` |
| 5.28 | GET | `/api/dashboard/unlearned-words` | Các từ chưa thuộc cho dashboard | `WordSummary[]` |

ID trên route phải là UUID hợp lệ; nếu không, server trả `404` (không có body envelope).

---

### 5.1. Danh sách chủ đề

```http
GET /api/topics
```

Trả về chủ đề hệ thống (`isSystem = true`, dùng chung, chỉ đọc) và chủ đề do chính người dùng tạo (`isSystem = false`), sắp theo `name`. Chủ đề hệ thống hiện có: Business, Daily Life, Education, Food, Technology, Travel.

```json
{
  "success": true,
  "data": [
    { "id": "87b8007b-bfe3-4e94-825f-027bde6b6dda", "name": "Business", "slug": "business", "description": null, "isSystem": true }
  ],
  "error": null,
  "statusCode": 200
}
```

Nếu cache danh sách này phía FE thì cần làm mới sau khi tạo/sửa/xóa chủ đề và khi đổi tài khoản.

### 5.2. Danh sách từ

```http
GET /api/words?pageIndex=1&pageSize=20&search=rea&topicId=...&partOfSpeech=Verb&popularity=5&isLearned=false&sortBy=createdAt&sortDirection=desc
```

| Query | Kiểu | Mặc định | Ràng buộc |
|---|---|---|---|
| `pageIndex` | number | `1` | ≥ 1 |
| `pageSize` | number | `20` | 1–100 |
| `search` | string | – | Tìm theo `text`, không phân biệt hoa/thường, khớp một phần. Tối đa 200 ký tự |
| `topicId` | UUID | – | Chỉ lấy từ thuộc chủ đề này |
| `partOfSpeech` | string | – | Chỉ lấy từ có ít nhất một nghĩa thuộc loại từ này |
| `popularity` | number | – | 1–5. Chỉ lấy từ có đúng độ phổ biến này |
| `isLearned` | boolean | – | `true`: chỉ từ đã thuộc, `false`: chỉ từ chưa thuộc. Bỏ trống: lấy tất cả |
| `sortBy` | string | `createdAt` | `createdAt` hoặc `text`. Chỉ xếp các từ cùng nhóm (xem bên dưới) |
| `sortDirection` | string | `desc` | `asc` hoặc `desc`. Áp dụng cho `sortBy` |
| `timeSort` | string | – | `asc` (cũ nhất trước) hoặc `desc` (mới nhất trước). Có giá trị thì chỉ xếp theo `createdAt`, bỏ qua `sortBy`, `sortDirection` và thứ tự mặc định bên dưới |

Khi không gửi `timeSort`, thứ tự danh sách là:

1. Từ chưa thuộc trước, từ đã thuộc sau.
2. Độ phổ biến từ cao xuống thấp; từ chưa đánh giá (`null`) ở cuối mỗi nhóm.
3. Các từ giống nhau ở hai tiêu chí trên thì xếp theo `sortBy` và `sortDirection`.

Response:

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "4f1c...",
        "text": "read",
        "slug": "read",
        "note": "An irregular verb",
        "popularity": 5,
        "isLearned": false,
        "partsOfSpeech": ["Verb", "Noun"],
        "vietnameseMeanings": ["Đọc", "Sự đọc"],
        "createdAt": "2026-12-17T16:22:30.123456Z",
        "updatedAt": null
      }
    ],
    "pageIndex": 1,
    "pageSize": 20,
    "totalCount": 1,
    "totalPages": 1
  },
  "error": null,
  "statusCode": 200
}
```

Danh sách không chứa ví dụ, dạng từ, phát âm. Muốn xem đầy đủ thì gọi chi tiết (5.3).

### 5.3. Chi tiết từ

```http
GET /api/words/{wordId}
```

Response `data` là `WordDetail`:

```json
{
  "id": "4f1c...",
  "text": "read",
  "slug": "read",
  "note": "An irregular verb",
  "popularity": 5,
  "isLearned": false,
  "createdAt": "2026-12-17T16:22:30.123456Z",
  "updatedAt": null,
  "senses": [
    {
      "id": "a1...", "wordId": "4f1c...",
      "partOfSpeech": "Verb", "vietnameseMeaning": "Đọc",
      "englishDefinition": "To look at and understand written words",
      "senseOrder": 1, "note": null,
      "examples": [
        { "id": "e1...", "wordSenseId": "a1...", "englishText": "I read books every day.", "vietnameseText": "Tôi đọc sách mỗi ngày.", "note": null }
      ]
    }
  ],
  "forms": [
    {
      "id": "f1...", "wordId": "4f1c...", "formType": "Base", "formText": "read", "note": null,
      "pronunciations": [
        { "id": "p1...", "wordFormId": "f1...", "accent": "US", "ipa": "/riːd/", "audioUrl": null, "audioSource": null }
      ]
    },
    {
      "id": "f2...", "wordId": "4f1c...", "formType": "PastSimple", "formText": "read", "note": null,
      "pronunciations": [
        { "id": "p2...", "wordFormId": "f2...", "accent": "US", "ipa": "/red/", "audioUrl": null, "audioSource": null }
      ]
    }
  ],
  "topics": [
    { "id": "8fe1ee6e-...", "name": "Education", "slug": "education", "description": null, "isSystem": true }
  ],
  "relations": [
    { "id": "r1...", "relationType": "Synonym", "relatedWordId": "9b...", "relatedWordText": "peruse", "isOutgoing": true, "note": null }
  ]
}
```

Lỗi: `404 Word.NotFound` (không tồn tại, đã xóa, hoặc thuộc người khác).

### 5.4. Tạo từ

```http
POST /api/words
```

Có thể chỉ gửi `text`, hoặc gửi kèm toàn bộ dữ liệu con. Tất cả được lưu **trong một giao dịch**: nếu có bất kỳ lỗi nào thì không có dữ liệu nào được lưu, FE có thể sửa và gửi lại nguyên request.

Request tối thiểu:

```json
{ "text": "read", "note": null, "senses": null, "forms": null, "topicIds": null }
```

Request đầy đủ:

```json
{
  "text": "read",
  "note": "An irregular verb",
  "senses": [
    {
      "partOfSpeech": "Verb",
      "vietnameseMeaning": "Đọc",
      "englishDefinition": "To look at and understand written words",
      "senseOrder": 1,
      "note": null,
      "examples": [
        { "englishText": "I read books every day.", "vietnameseText": "Tôi đọc sách mỗi ngày.", "note": null }
      ]
    }
  ],
  "forms": [
    {
      "formType": "Base",
      "formText": "read",
      "note": null,
      "pronunciations": [
        { "accent": "US", "ipa": "/riːd/", "audioUrl": null, "audioSource": null },
        { "accent": "UK", "ipa": "/riːd/", "audioUrl": null, "audioSource": null }
      ]
    },
    {
      "formType": "PastSimple",
      "formText": "read",
      "note": null,
      "pronunciations": [ { "accent": "US", "ipa": "/red/", "audioUrl": null, "audioSource": null } ]
    },
    {
      "formType": "PastParticiple",
      "formText": "read",
      "note": null,
      "pronunciations": [ { "accent": "US", "ipa": "/red/", "audioUrl": null, "audioSource": null } ]
    }
  ],
  "topicIds": ["8fe1ee6e-7ae8-4a39-aca8-466decd257a1"]
}
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `text` | Có | Không rỗng, tối đa 200 ký tự |
| `note` | Không | Tối đa 1000 |
| `senses` | Không | Tối đa 50 phần tử. Mỗi phần tử theo bảng ở 5.7, thêm `examples` (tùy chọn) |
| `senses[].senseOrder` | Không | ≥ 1. Bỏ trống thì server tự đánh số tiếp theo |
| `senses[].examples` | Không | Mỗi phần tử theo bảng ở 5.10 |
| `forms` | Không | Tối đa 50 phần tử, **tối đa 1 form `Base`**. Mỗi phần tử theo bảng ở 5.13, thêm `pronunciations` (tùy chọn) |
| `forms[].pronunciations` | Không | Mỗi phần tử theo bảng ở 5.16 |
| `topicIds` | Không | Các UUID chủ đề hợp lệ; trùng lặp được bỏ qua |
| `popularity` | Không | 1–5. Bỏ trống thì server hỏi AI |

Khi không gửi `popularity`, request có thể chậm thêm tối đa khoảng 8 giây để chờ AI. AI lỗi hoặc quá thời gian thì từ **vẫn được lưu** với `popularity: null`. Từ mới luôn có `isLearned: false`.

Response: `WordDetail` của từ vừa tạo (giống 5.3). Nếu không gửi form `Base`, `forms` trong response vẫn có form `Base` do server tự tạo.

Lỗi:

| Status | `error.code` | Khi nào |
|---|---|---|
| 400 | `Validation.Failed` | Dữ liệu không hợp lệ |
| 409 | `Word.Duplicate` | Bạn đã có từ này (so sánh không phân biệt hoa/thường và khoảng trắng: `"Read"`, `" read "` coi như trùng) |
| 404 | `Topic.NotFound` | Có `topicId` không tồn tại |

Hai người dùng khác nhau có thể cùng có từ `read`.

### 5.5. Sửa từ

```http
PUT /api/words/{wordId}
```

```json
{ "text": "read", "note": "Irregular verb" }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `text` | Có | Không rỗng, tối đa 200 |
| `note` | Không | Tối đa 1000. Gửi `null` để xóa ghi chú |
| `popularity` | Không | 1–5. Bỏ trống/`null` thì giữ giá trị cũ; nếu `text` đổi sang từ khác thì server hỏi lại AI |

Chỉ sửa thông tin của từ, không sửa dữ liệu con. Response: `WordDetail`.

Lỗi: `404 Word.NotFound`, `409 Word.Duplicate` (đổi sang một từ đã có), `400`.

### 5.6. Xóa từ

```http
DELETE /api/words/{wordId}
```

Response `data: true`. Sau khi xóa:

- Từ không còn xuất hiện trong danh sách/chi tiết; các nghĩa, dạng từ, ví dụ, phát âm của nó cũng không truy cập được nữa.
- Các quan hệ giữa từ này với từ khác bị xóa (biến mất khỏi chi tiết của từ còn lại).
- Có thể tạo lại từ cùng `text` như một từ mới.

FE nên hỏi xác nhận trước khi xóa. Lỗi: `404 Word.NotFound`.

### 5.7. Thêm nghĩa

```http
POST /api/words/{wordId}/senses
```

```json
{
  "partOfSpeech": "Verb",
  "vietnameseMeaning": "Đọc",
  "englishDefinition": "To look at and understand written words",
  "senseOrder": 1,
  "note": null
}
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `partOfSpeech` | Có | Giá trị ở mục 3.1 |
| `vietnameseMeaning` | Có | Không rỗng, tối đa 500 |
| `englishDefinition` | Không | Tối đa 1000 |
| `senseOrder` | Không | ≥ 1. `null` thì server gán số lớn nhất hiện có + 1 |
| `note` | Không | Tối đa 1000 |

Một từ có thể có nhiều nghĩa cùng `partOfSpeech`. Server không tự sắp xếp lại `senseOrder` của các nghĩa khác; nếu FE có tính năng kéo-thả đổi thứ tự thì gọi 5.8 cho từng nghĩa bị đổi.

Response: `WordSense` (với `examples: []`). Lỗi: `404 Word.NotFound`, `400`.

### 5.8. Sửa nghĩa

```http
PUT /api/word-senses/{senseId}
```

Body giống 5.7. Nếu `senseOrder` là `null` thì giữ nguyên thứ tự cũ. Các trường tùy chọn gửi `null` sẽ bị xóa giá trị.

Response: `WordSense`. Lỗi: `404 WordSense.NotFound`, `400`.

### 5.9. Xóa nghĩa

```http
DELETE /api/word-senses/{senseId}
```

Xóa nghĩa **và toàn bộ câu ví dụ của nghĩa đó**. Response `data: true`. Lỗi: `404 WordSense.NotFound`.

### 5.10. Thêm câu ví dụ

```http
POST /api/word-senses/{senseId}/examples
```

```json
{ "englishText": "I read books every day.", "vietnameseText": "Tôi đọc sách mỗi ngày.", "note": null }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `englishText` | Có | Không rỗng, tối đa 1000 |
| `vietnameseText` | Không | Tối đa 1000 |
| `note` | Không | Tối đa 1000 |

Response: `WordExample`. Lỗi: `404 WordSense.NotFound`, `400`.

### 5.11. Sửa câu ví dụ

```http
PUT /api/word-examples/{exampleId}
```

Body giống 5.10. Response: `WordExample`. Lỗi: `404 WordExample.NotFound`, `400`.

### 5.12. Xóa câu ví dụ

```http
DELETE /api/word-examples/{exampleId}
```

Response `data: true`. Lỗi: `404 WordExample.NotFound`.

### 5.13. Thêm dạng từ

```http
POST /api/words/{wordId}/forms
```

```json
{ "formType": "PastSimple", "formText": "read", "note": null }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `formType` | Có | Giá trị ở mục 3.2 |
| `formText` | Có | Không rỗng, tối đa 200 |
| `note` | Không | Tối đa 1000 |

Thêm dạng từ **không** tạo ra Word mới. Response: `WordForm` (với `pronunciations: []`).

Lỗi: `404 Word.NotFound`, `409 WordForm.BaseExists` (đã có form `Base`), `400`.

Gợi ý UI: khi từ đã có form `Base`, ẩn/disable lựa chọn `Base` trong dropdown.

### 5.14. Sửa dạng từ

```http
PUT /api/word-forms/{formId}
```

Body giống 5.13. Response: `WordForm`. Lỗi: `404 WordForm.NotFound`, `409 WordForm.BaseExists` (đổi sang `Base` khi từ đã có form `Base` khác), `400`.

### 5.15. Xóa dạng từ

```http
DELETE /api/word-forms/{formId}
```

Xóa dạng từ **và toàn bộ phát âm của nó**. Được phép xóa cả form `Base`; sau đó có thể thêm lại form `Base` mới. Response `data: true`. Lỗi: `404 WordForm.NotFound`.

### 5.16. Thêm phát âm

```http
POST /api/word-forms/{formId}/pronunciations
```

```json
{ "accent": "US", "ipa": "/red/", "audioUrl": "https://cdn.example.com/read-past-us.mp3", "audioSource": "Manual" }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `accent` | Có | `US` hoặc `UK` |
| `ipa` | Có | Không rỗng, tối đa 200 |
| `audioUrl` | Không | URL tuyệt đối `http`/`https`, tối đa 1000 |
| `audioSource` | Không | Giá trị ở mục 3.5 |

Một dạng từ có thể có nhiều phát âm (ví dụ cả `US` và `UK`). `audioUrl` là link riêng do người dùng cung cấp; để `null` thì server tự tìm audio.

**Audio tự động:** với phát âm có `audioUrl` là `null`, server tìm và tải MP3 ở chế độ nền theo cặp (`formText`, `accent`), nên response lúc vừa tạo thường vẫn là `null`; gọi lại 5.3 sau đó để lấy link. Khi có audio, server trả `audioUrl` của hệ thống, `audioSource: "ExternalApi"` và `audioAttribution`. Nhiều từ, cụm từ và các từ có nhiều cách đọc (`read`, `record`...) sẽ không có audio. FE có thể gửi lại nguyên `audioUrl` của hệ thống khi sửa phát âm; server không lưu nó thành link riêng.

Response: `WordPronunciation`. Lỗi: `404 WordForm.NotFound`, `400`.

### 5.17. Sửa phát âm

```http
PUT /api/word-pronunciations/{pronunciationId}
```

Body giống 5.16. Response: `WordPronunciation`. Lỗi: `404 WordPronunciation.NotFound`, `400`.

### 5.18. Xóa phát âm

```http
DELETE /api/word-pronunciations/{pronunciationId}
```

Response `data: true`. Lỗi: `404 WordPronunciation.NotFound`.

### 5.19. Thêm quan hệ từ

```http
POST /api/words/{wordId}/relations
```

```json
{ "targetWordId": "9b2e...", "relationType": "Synonym", "note": null }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `targetWordId` | Có | UUID của một từ khác **trong sổ từ vựng của chính người dùng**, khác `wordId` |
| `relationType` | Có | Giá trị ở mục 3.4 |
| `note` | Không | Tối đa 1000 |

Từ đích phải tồn tại sẵn, server không tự tạo. Luồng gợi ý: cho người dùng tìm từ bằng 5.2 (`search`), chọn một kết quả rồi gửi `id` làm `targetWordId`; loại từ đang xem khỏi kết quả.

Response: `WordRelation` nhìn từ phía `wordId` (`isOutgoing: true`).

Lỗi:

| Status | `error.code` | Khi nào |
|---|---|---|
| 400 | `Validation.Failed` | `targetWordId` trùng `wordId`, `relationType` sai |
| 404 | `Word.NotFound` | Từ nguồn không tồn tại |
| 404 | `WordRelation.TargetNotFound` | Từ đích không tồn tại hoặc không thuộc người dùng |
| 409 | `WordRelation.Duplicate` | Quan hệ đã có. Với loại không có hướng, `A–B` và `B–A` coi là trùng; với `Derived`, chiều ngược lại là quan hệ khác |

### 5.20. Xóa quan hệ từ

```http
DELETE /api/words/{wordId}/relations/{relationId}
```

`wordId` có thể là **bất kỳ từ nào trong hai từ** của quan hệ (dùng id của từ đang xem và `relation.id` từ chi tiết). Response `data: true`.

Lỗi: `404 Word.NotFound`, `404 WordRelation.NotFound`.

### 5.21. Gán chủ đề

```http
POST /api/words/{wordId}/topics
```

```json
{ "topicIds": ["8fe1ee6e-7ae8-4a39-aca8-466decd257a1", "ce14f1c4-42a7-477e-bcfe-cec9671947d2"] }
```

| Trường | Bắt buộc | Ràng buộc |
|---|---|---|
| `topicIds` | Có | Ít nhất 1 UUID hợp lệ |

API **chỉ thêm**, không thay thế: chủ đề đã gán thì bỏ qua (gọi lại không lỗi, không tạo trùng); chủ đề không có trong danh sách gửi lên vẫn được giữ. Để bỏ gán dùng 5.22.

Response: `Topic[]` là **toàn bộ** chủ đề hiện tại của từ sau khi gán, FE dùng để cập nhật UI.

Lỗi: `404 Word.NotFound`, `404 Topic.NotFound` (message liệt kê id không tồn tại; khi đó không chủ đề nào được gán), `400`.

Gợi ý cho UI multi-select chủ đề: so sánh danh sách cũ và mới, gọi 5.21 với các chủ đề được thêm và 5.22 cho từng chủ đề bị bỏ.

### 5.22. Bỏ gán chủ đề

```http
DELETE /api/words/{wordId}/topics/{topicId}
```

Response `data: true`. Lỗi: `404 Word.NotFound`, `404 WordTopic.NotAssigned` (từ chưa gán chủ đề này).

### 5.23. Tạo chủ đề

```http
POST /api/topics
```

```json
{ "name": "Phim ảnh", "description": "Từ gặp khi xem phim" }
```

| Trường | Bắt buộc | Quy tắc |
|---|---|---|
| `name` | Có | Tối đa 100 ký tự, không trùng (không phân biệt hoa/thường) với chủ đề hệ thống hoặc chủ đề khác của mình |
| `description` | Không | Tối đa 500 ký tự |

Quyền: `Vocabulary.Create`. Response: `Topic`. Lỗi: `400`, `409 Topic.Duplicate`.

### 5.24. Sửa chủ đề

```http
PUT /api/topics/{topicId}
```

Body và quy tắc giống 5.23; gửi đủ cả hai trường, `description` bỏ trống sẽ bị xóa. Quyền: `Vocabulary.Update`.

Lỗi: `400`, `403 Topic.SystemReadOnly`, `404 Topic.NotFound` (không tồn tại hoặc của người khác), `409 Topic.Duplicate`.

### 5.25. Xóa chủ đề

```http
DELETE /api/topics/{topicId}
```

Quyền: `Vocabulary.Delete`. Response `data: true`. Lỗi: `403 Topic.SystemReadOnly`, `404 Topic.NotFound`.

Xóa hẳn, không khôi phục được. **Từ vựng không bị xóa**, chỉ mất liên kết với chủ đề này. Lịch sử bài tập vẫn còn, `topicId` của các phiên liên quan chuyển thành `null`. FE nên hỏi xác nhận trước khi xóa.

### 5.26. Đánh dấu đã thuộc

```http
PUT /api/words/{wordId}/learned
```

```json
{ "isLearned": true }
```

`isLearned` bắt buộc; gửi `false` để bỏ đánh dấu. Response `data` là trạng thái mới (`true`/`false`). Lỗi: `404 Word.NotFound`.

### 5.27. Số liệu dashboard

```http
GET /api/dashboard/stats
```

```json
{ "totalWords": 120, "unlearnedWords": 45, "newWords": 8 }
```

`newWords` là số từ được thêm trong 7 ngày gần nhất (tính lùi từ hiện tại, không theo tuần lịch), gồm cả từ đã thuộc. Người dùng chưa có từ nào thì cả ba số bằng `0`.

### 5.28. Từ chưa thuộc trên dashboard

```http
GET /api/dashboard/unlearned-words?limit=10
```

`limit` từ `1` đến `50`, mặc định `10`; ngoài khoảng này trả `400 Validation.Failed`. Response `data` là mảng `WordSummary` (không phân trang), xếp theo `createdAt` tăng dần (từ thêm lâu nhất trước). Muốn xem toàn bộ thì dùng `GET /api/words?isLearned=false&timeSort=asc`.

Dữ liệu 5.27 và 5.28 được server cache tối đa 5 phút và tự làm mới khi người dùng thêm/sửa/xóa từ, đánh dấu đã thuộc hoặc thay đổi nghĩa. FE chỉ cần gọi lại API sau các thao tác đó.

---

## 6. Bảng mã lỗi

| `error.code` | Status | Ý nghĩa |
|---|---|---|
| `Validation.Failed` | 400 | Dữ liệu không hợp lệ, xem `error.details` |
| `Auth.Unauthenticated` | 401 | Không xác định được người dùng từ token |
| `Word.NotFound` | 404 | Từ không tồn tại / đã xóa / của người khác |
| `WordSense.NotFound` | 404 | Nghĩa không tồn tại / không thuộc người dùng |
| `WordExample.NotFound` | 404 | Câu ví dụ không tồn tại / không thuộc người dùng |
| `WordForm.NotFound` | 404 | Dạng từ không tồn tại / không thuộc người dùng |
| `WordPronunciation.NotFound` | 404 | Phát âm không tồn tại / không thuộc người dùng |
| `WordRelation.NotFound` | 404 | Quan hệ không tồn tại hoặc không liên quan tới `wordId` |
| `WordRelation.TargetNotFound` | 404 | Từ đích không tồn tại / không thuộc người dùng |
| `Topic.NotFound` | 404 | Có chủ đề không tồn tại / của người khác |
| `Topic.SystemReadOnly` | 403 | Không được sửa/xóa chủ đề hệ thống |
| `Topic.Duplicate` | 409 | Đã có chủ đề trùng tên |
| `WordTopic.NotAssigned` | 404 | Từ chưa được gán chủ đề này |
| `Word.Duplicate` | 409 | Người dùng đã có từ này |
| `WordForm.BaseExists` | 409 | Từ đã có form `Base` |
| `WordRelation.Duplicate` | 409 | Quan hệ đã tồn tại |
| `Server.Error` | 500 | Lỗi không mong đợi |

FE nên điều hướng logic theo `error.code`, không theo `error.message` (message có thể thay đổi).

---

## 7. Gợi ý luồng màn hình

### 7.1. Danh sách từ

1. Gọi `GET /api/topics` một lần để có bộ lọc chủ đề.
2. Gọi `GET /api/words` với các tham số lọc. Nên debounce ô tìm kiếm (~300ms) và reset `pageIndex = 1` khi đổi bộ lọc.
3. Mỗi item hiển thị `text`, `partsOfSpeech`, `vietnameseMeanings`.

### 7.2. Thêm từ nhanh

1. Form chỉ có `text`, `note` → `POST /api/words`.
2. Nếu `409 Word.Duplicate`: báo "Từ này đã có" và có thể gợi ý mở từ đó (tìm bằng `GET /api/words?search=<text>`).
3. Thành công: điều hướng sang màn chi tiết bằng `data.id`; có thể dùng luôn `data` (là `WordDetail`) mà không cần gọi lại 5.3.

### 7.3. Thêm từ đầy đủ (một lần lưu)

Dùng một form lớn gồm nghĩa/ví dụ/dạng từ/phát âm/chủ đề, gửi một request `POST /api/words`. Khi lỗi `400`, map `error.details` (ví dụ `Senses[0].Examples[1].EnglishText`) vào đúng ô nhập; không có dữ liệu nào bị lưu dở nên người dùng chỉ cần sửa và gửi lại.

### 7.4. Màn chi tiết / chỉnh sửa từng phần

- Tải `GET /api/words/{id}`.
- Mỗi thao tác thêm/sửa trả về đúng object vừa thay đổi; FE cập nhật state cục bộ (thay hoặc chèn phần tử theo `id`) thay vì tải lại toàn bộ.
  - Thêm nghĩa → chèn `WordSense` vào `senses`, sắp lại theo `senseOrder`.
  - Thêm ví dụ → chèn vào `senses[x].examples` với `x` có `id === data.wordSenseId`.
  - Thêm phát âm → chèn vào `forms[x].pronunciations` với `x` có `id === data.wordFormId`.
  - Gán chủ đề → thay toàn bộ `topics` bằng `data`.
- Sau khi sửa `text` (5.5) hoặc thêm/xóa quan hệ, có thể dùng `WordDetail` trả về hoặc gọi lại 5.3.
- Khi nhận `404` ở bất kỳ thao tác nào trên màn chi tiết: dữ liệu có thể đã bị xóa ở tab/thiết bị khác → tải lại chi tiết; nếu chi tiết cũng `404` thì quay về danh sách.

### 7.5. Phát âm

Nếu `audioUrl` có giá trị, hiển thị nút phát âm (`new Audio(audioUrl).play()`). Nếu không, đọc bằng `speechSynthesis` của trình duyệt với `lang` là `en-US` hoặc `en-GB` theo `accent`. Hiển thị phát âm theo từng form, nhóm theo `accent`.

Khi `audioAttribution` khác `null`, giấy phép Creative Commons yêu cầu hiển thị nguồn: tác giả, giấy phép (kèm `licenseUrl`) và link `sourceUrl`, ví dụ trong tooltip hoặc mục "Nguồn audio".
