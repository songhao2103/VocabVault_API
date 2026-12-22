# Tài liệu tích hợp FE: AI Assistant API

Các API dùng AI (Google Gemini) để dịch từ, kiểm tra từ/câu và hỗ trợ soạn sổ từ vựng. Server gọi AI; FE **không** gọi Gemini trực tiếp và không cần API key. Các API không ghi DB (`quick-lookup` chỉ đọc sổ từ).

Tất cả yêu cầu đăng nhập và permission `AiAssistant.Use`; riêng `quick-lookup` cần thêm `Vocabulary.View`. Cách lấy permission của người dùng: `docs/FE-PERMISSION-API.md`.

| Method | Endpoint | Mục đích |
|---|---|---|
| POST | `/api/ai/translate-word` | Dịch một từ/cụm từ như từ điển |
| POST | `/api/ai/translate-text` | Dịch một câu/đoạn văn |
| POST | `/api/ai/quick-lookup` | Tra nhanh text bôi đen (app desktop): tra sổ từ trước, chưa có mới gọi AI |
| POST | `/api/ai/check-word` | Kiểm tra chính tả một từ tiếng Anh |
| POST | `/api/ai/check-sentence` | Chấm câu tiếng Anh người học viết |
| POST | `/api/ai/check-sense` | Kiểm tra từ loại, nghĩa tiếng Việt, định nghĩa tiếng Anh của một nghĩa |
| POST | `/api/ai/check-translation` | Kiểm tra bản dịch câu ví dụ |
| POST | `/api/ai/check-word-form` | Kiểm tra một dạng từ (ví dụ `went` có phải V3 của `go`) |
| POST | `/api/ai/suggest-word-forms` | Gợi ý các dạng từ để tự điền |
| POST | `/api/ai/ask` | Hỏi AI tự do về một ô nhập liệu |

Tài liệu liên quan: `docs/FE-AUTH-API-RESPONSE.md` (đăng nhập, envelope), `docs/FE-VOCABULARY-API.md` (sổ từ vựng), `docs/FE-PERMISSION-API.md` (permission).

## 1. Quy ước chung

Base URL khi chạy local: `http://localhost:5244` hoặc `https://localhost:7170`. JSON dùng camelCase cho cả request và response.

Header cho mọi request:

```http
Authorization: Bearer <accessToken>
Content-Type: application/json
Accept: application/json
```

`accessToken` lấy từ `POST /api/Auth/login`. Không gửi token qua query string hay body.

### 1.1. Response envelope

Mọi response đều bọc trong `ApiResponse`. FE đọc `success` trước, thành công thì lấy `data`, thất bại thì lấy `error`.

Thành công (HTTP 200):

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
    "code": "Ai.RateLimited",
    "message": "Dịch vụ AI đang vượt hạn mức sử dụng, vui lòng thử lại sau.",
    "details": null
  },
  "statusCode": 429
}
```

Lỗi validation (HTTP 400) có `error.code = "Validation.Failed"`. Khi đó `error.details` là object, key là tên field viết PascalCase như trong C# (ví dụ `Text`, `Sentence`), value là mảng thông báo tiếng Việt:

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "Validation.Failed",
    "message": "Dữ liệu không hợp lệ",
    "details": {
      "Text": ["Từ cần dịch không được để trống."]
    }
  },
  "statusCode": 400
}
```

> Khi thiếu hoặc hết hạn token, middleware JWT trả `401` với body rỗng, **không** theo `ApiResponse`. FE cần kiểm tra HTTP status trước khi parse body.

## 2. Các chức năng AI Assistant cho FE

Các API AI là công cụ hỗ trợ học, không ghi vào DB. FE tự gọi API sổ từ vựng nếu muốn lưu kết quả. Bảng dưới gợi ý các chức năng FE có thể xây dựng.

Quyền: các API AI yêu cầu permission `AiAssistant.Use`. FE ẩn toàn bộ nút AI khi `hasPermission('AiAssistant.Use')` là `false` (xem `docs/FE-PERMISSION-API.md` mục 2.1); nếu vẫn gọi, server trả `403 Auth.Forbidden`.

Quy ước gợi ý sửa (áp dụng cho `check-sense`, `check-translation`, `check-word-form`, `ask`): trường gợi ý (`suggested*`, `correctedText`) là `null` khi không có gì để sửa, có giá trị khi có đề xuất. FE chỉ hiện nút "Áp dụng" khi trường đó khác `null`; bấm thì thay giá trị ô tương ứng.

| Chức năng | API dùng | Mô tả ngắn |
|---|---|---|
| 3.1. Tra từ nhanh (từ điển) | `translate-word` | Ô tra cứu, nhập từ tiếng Anh → nghĩa, phiên âm, ví dụ |
| 3.2. Tra từ trong ngữ cảnh | `translate-word` + `context` | Bôi đen/bấm vào một từ trong câu → nghĩa đúng với câu đó |
| 3.3. Dịch ngược Việt → Anh | `translate-word` (`vi` → `en`) | Nhập nghĩa tiếng Việt → tìm từ tiếng Anh tương ứng |
| 3.4. Tự điền form thêm từ | `translate-word` + `POST /api/words` | Nhập từ → AI điền sẵn nghĩa, loại từ, phiên âm, ví dụ → người dùng sửa rồi lưu |
| 3.5. Kiểm tra chính tả trước khi lưu | `check-word` | "Có phải bạn muốn nhập …?" khi người dùng gõ sai |
| 3.6. Luyện đặt câu với từ vựng | `check-sentence` + `targetWord` | Người dùng đặt câu với từ đang học → AI chấm và chỉ lỗi |
| 3.7. Kiểm tra ngữ pháp câu tự do | `check-sentence` | Người dùng dán câu bất kỳ → câu đã sửa, lỗi, bản dịch |
| 3.8. Kiểm tra câu ví dụ trước khi lưu | `check-sentence` | Kiểm tra câu ví dụ người dùng tự viết cho một nghĩa |
| 3.9. Kiểm tra một nghĩa trong form | `check-sense` | Kiểm tra ô "Từ loại", "Nghĩa tiếng Việt", "Định nghĩa tiếng Anh" |
| 3.10. Kiểm tra bản dịch câu ví dụ | `check-translation` | Kiểm tra ô "Tiếng Việt" của câu ví dụ |
| 3.11. Kiểm tra và tự điền dạng từ | `check-word-form`, `suggest-word-forms` | Mục "Dạng từ & phát âm" |
| 3.12. Hỏi AI về một ô nhập liệu | `ask` | Nút "Hỏi AI" cạnh mỗi ô |

### 2.1. Tra từ nhanh (từ điển)

- Màn/ô tra cứu: người dùng nhập từ, bấm "Tra" (hoặc debounce ≥ 500 ms sau khi ngừng gõ; không gọi theo từng phím vì AI có hạn mức).
- Gọi `translate-word` với `{ text }` (mặc định `en` → `vi`).
- Hiển thị: `text`, danh sách `pronunciations` (nhãn `US`/`UK` + IPA), mỗi `sense` là một khối gồm loại từ, `meaning`, `definition`, các `examples`, cuối cùng là `note`.
- Nút "Lưu vào sổ từ" → xem 2.4.
- Có thể gọi `GET /api/words?search=<text>` song song để báo "Từ này đã có trong sổ" nếu trùng.

### 2.2. Tra từ trong ngữ cảnh

- Trong màn đọc câu ví dụ / đoạn văn, người dùng bấm hoặc bôi đen một từ → popup tra từ.
- Gửi `text` = từ được chọn, `context` = cả câu chứa từ. AI đặt nghĩa hợp ngữ cảnh lên `senses[0]`.
- Popup nên chỉ hiển thị nổi bật `senses[0]`, các nghĩa khác thu gọn ("Xem thêm nghĩa").

### 2.3. Dịch ngược Việt → Anh

- Gửi `sourceLanguage: "vi"`, `targetLanguage: "en"`, `text` = từ tiếng Việt (ví dụ `"chạy"`).
- Khi đó `senses[].meaning` là từ tiếng Anh, `examples[].source` là câu tiếng Việt, `examples[].translation` là câu tiếng Anh.
- `pronunciations` có thể rỗng. Kết quả chiều này **không** map thẳng sang form thêm từ (xem 2.4); nếu muốn lưu, FE lấy `meaning` tiếng Anh và gọi lại `translate-word` chiều `en` → `vi`.

### 2.4. Tự điền form thêm từ

Luồng đề xuất:

1. Người dùng nhập từ trong form "Thêm từ" và bấm "Điền bằng AI".
2. (Tùy chọn) Gọi `check-word`; nếu `isValid = false` thì hỏi người dùng có dùng `correctedText` không (xem 2.5).
3. Gọi `translate-word` chiều `en` → `vi`.
4. Map kết quả vào form theo bảng dưới, cho phép người dùng sửa/bỏ bớt nghĩa, ví dụ.
5. Gọi `POST /api/words` (xem `FE-VOCABULARY-API.md` mục 5.4). Nếu trả `409 Word.Duplicate` thì báo từ đã có trong sổ.

| Kết quả `translate-word` | Field của `POST /api/words` |
|---|---|
| `text` | `text` |
| `note` | `note` |
| `senses[i].partOfSpeech` | `senses[i].partOfSpeech` |
| `senses[i].meaning` | `senses[i].vietnameseMeaning` |
| `senses[i].definition` | `senses[i].englishDefinition` |
| `i + 1` | `senses[i].senseOrder` |
| `senses[i].examples[j].source` | `senses[i].examples[j].englishText` |
| `senses[i].examples[j].translation` | `senses[i].examples[j].vietnameseText` |
| `text` | `forms[0].formText` với `formType: "Base"` |
| `pronunciations[k].accent` / `.ipa` | `forms[0].pronunciations[k].accent` / `.ipa` |

```typescript
function toCreateWordRequest(t: WordTranslationDto) {
  return {
    text: t.text,
    note: t.note,
    senses: t.senses.map((s, i) => ({
      partOfSpeech: s.partOfSpeech,
      vietnameseMeaning: s.meaning,
      englishDefinition: s.definition,
      senseOrder: i + 1,
      note: null,
      examples: s.examples.map(e => ({ englishText: e.source, vietnameseText: e.translation, note: null })),
    })),
    forms: [{
      formType: 'Base',
      formText: t.text,
      note: null,
      pronunciations: t.pronunciations.map(p => ({ accent: p.accent, ipa: p.ipa, audioUrl: null, audioSource: null })),
    }],
    topicIds: null,
  };
}
```

Lưu ý:

- Chỉ map khi `sourceLanguage = "en"` và `targetLanguage = "vi"`.
- Hiếm khi AI trả `partOfSpeech`/`accent` ngoài danh mục (xem `FE-VOCABULARY-API.md` mục 3). FE nên lọc bỏ hoặc bắt người dùng chọn lại trước khi lưu, nếu không `POST /api/words` sẽ trả `400`.
- `translate-word` không trả các dạng từ khác (`PastSimple`, `Plural`…). Để điền luôn mục Dạng từ, gọi thêm `suggest-word-forms` với `partsOfSpeech` lấy từ `senses[].partOfSpeech` (xem 2.11), rồi nối kết quả vào sau `forms[0]` (dạng `Base`).

### 2.5. Kiểm tra chính tả trước khi lưu

- Gọi `check-word` khi người dùng rời ô nhập từ (blur) hoặc trước khi bấm "Lưu".
- `isValid = true`: không hiển thị gì (có thể dùng `partsOfSpeech` để gợi ý sẵn loại từ).
- `isValid = false`: hiển thị "Có phải bạn muốn nhập **`correctedText`**?" kèm các chip `suggestions` để chọn nhanh, và `explanation` dạng tooltip. Vẫn cho phép người dùng giữ nguyên từ đã nhập (tên riêng, từ lóng).

### 2.6. Luyện đặt câu với từ vựng

- Màn ôn tập: hiển thị một từ trong sổ, người dùng tự viết một câu dùng từ đó.
- Gọi `check-sentence` với `sentence` và `targetWord` = từ đang luyện.
- Hiển thị:
  - Kết quả chung: đúng/sai từ `isCorrect`, và từ có được dùng đúng không từ `targetWordUsedCorrectly` + `targetWordFeedback`.
  - Câu gốc, trong đó highlight các đoạn `issues[].original` (màu theo `type`), hover để xem `suggestion` + `explanation`.
  - `correctedSentence`, `translation`, `feedback` (lời nhận xét động viên).
- Có thể cho chấm điểm đơn giản phía FE, ví dụ: đúng hoàn toàn khi `isCorrect && targetWordUsedCorrectly`.
- Nút "Lưu câu này làm ví dụ" → `POST /api/word-senses/{senseId}/examples` với `englishText = correctedSentence`, `vietnameseText = translation`.

### 2.7. Kiểm tra ngữ pháp câu tự do

- Giống 3.6 nhưng không gửi `targetWord`; khi đó `targetWordUsedCorrectly` và `targetWordFeedback` luôn `null`, FE ẩn phần này.

### 2.8. Kiểm tra câu ví dụ trước khi lưu

- Trong form thêm/sửa câu ví dụ, nút "Kiểm tra bằng AI" gọi `check-sentence` với `sentence = englishText` và `targetWord` = từ đang sửa.
- Nếu có lỗi, cho người dùng bấm "Dùng câu đã sửa" để thay `englishText` bằng `correctedSentence`, và điền `vietnameseText` bằng `translation` nếu ô đang trống.

### 2.9. Kiểm tra một nghĩa trong form

- Nút "Kiểm tra bằng AI" ở khối nghĩa gọi `check-sense` với `word`, `partOfSpeech`, `vietnameseMeaning` và `englishDefinition` (nếu ô có giá trị).
- Hiển thị trạng thái từng ô theo `partOfSpeechCorrect`, `meaningCorrect`, `definitionCorrect` (`null` thì không hiển thị gì cho ô định nghĩa).
- Nút "Áp dụng" cạnh từng ô khi `suggestedPartOfSpeech` / `suggestedMeaning` / `suggestedDefinition` khác `null`. Riêng `suggestedMeaning` có thể có cả khi `meaningCorrect = true` (cách diễn đạt sát hơn): hiển thị như gợi ý, không phải lỗi.
- `explanation` hiển thị dạng tooltip hoặc dòng chú thích dưới khối nghĩa.

### 2.10. Kiểm tra bản dịch câu ví dụ

- Trong form câu ví dụ, nút "Kiểm tra bản dịch" gọi `check-translation` với `source = englishText`, `translation = vietnameseText`, `targetWord` = từ đang soạn, `targetMeaning` = `vietnameseMeaning` của nghĩa chứa câu.
- Hiển thị nhãn theo `accuracy`: `Correct` (xanh), `Acceptable` (vàng, "hiểu được nhưng chưa sát"), `Incorrect` (đỏ).
- Highlight `issues[].original` trong ô tiếng Việt (cách tìm giống `check-sentence`, xem cuối 3.3). Mục `Missing` có `original` rỗng: hiển thị dạng danh sách, không highlight.
- Nút "Áp dụng" thay `vietnameseText` bằng `suggestedTranslation` khi khác `null`.
- Chiều Việt → Anh: gửi `sourceLanguage: "vi"`, `targetLanguage: "en"`.

### 2.11. Kiểm tra và tự điền dạng từ

- Mỗi dòng dạng từ có nút kiểm tra gọi `check-word-form` với `baseWord` = từ đang soạn, `formType`, `formText`.
  - `isApplicable = false`: báo loại dạng này không dùng cho từ, gợi ý xóa dòng.
  - `isCorrect = false` và `correctedText` khác `null`: nút "Áp dụng" thay `formText`.
- Nút "Điền dạng từ bằng AI" gọi `suggest-word-forms` (tùy chọn `partsOfSpeech` lấy từ các nghĩa đã nhập). Kết quả không có dạng `Base`; FE bỏ qua dạng đã có trong form (cùng `formType` và `formText`) rồi thêm các dạng còn lại, cho người dùng xóa bớt trước khi lưu.

### 2.12. Hỏi AI về một ô nhập liệu

- Nút "Hỏi AI" cạnh mỗi ô mở ô chat nhỏ. Gửi `question`, `field` = tên ô (xem 3.8), `value` = giá trị hiện tại, `word` = từ đang soạn, `context` = các thông tin đã có của nghĩa đang soạn.
- Hiển thị `answer` dạng văn bản thuần (giữ xuống dòng, không render HTML).
- `suggestedValue` khác `null`: nút "Áp dụng" thay giá trị ô `field`. Khi `field = "General"` không có ô cụ thể, FE có thể ẩn nút này.
- `isOffTopic = true`: hiển thị `answer` (lời từ chối) với kiểu khác, ví dụ màu xám.
- Hiện server chưa giới hạn số câu hỏi theo người dùng; FE vẫn nên khóa nút trong lúc chờ để tránh gửi lặp.

### 2.13. Lưu ý chung khi tích hợp AI

- Mỗi lần gọi mất khoảng 1–10 giây. Hiển thị loading, khóa nút để chặn bấm lặp, dùng `AbortController` để hủy khi người dùng đóng popup/đổi từ.
- Không gọi AI theo từng phím gõ. Có thể cache kết quả phía FE theo key (`text` + ngôn ngữ + `context`) trong phiên làm việc để giảm số lần gọi.
- Nội dung chữ (nghĩa, giải thích, nhận xét) do AI sinh nên có thể khác nhau giữa hai lần gọi cùng đầu vào. Ví dụ response trong tài liệu chỉ minh họa cấu trúc.
- Server đã tự thử lại khi gọi AI gặp lỗi tạm thời; FE không cần retry tự động, chỉ cần nút "Thử lại".
- Tất cả `explanation`, `feedback`, `note` đều bằng tiếng Việt, hiển thị trực tiếp được.

## 3. Chi tiết API AI

### 3.1. Dịch từ — `POST /api/ai/translate-word`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `text` | string | Có | 1–100 ký tự |
| `sourceLanguage` | string | Không | `en` hoặc `vi`, mặc định `en` |
| `targetLanguage` | string | Không | `en` hoặc `vi`, mặc định `vi`; phải khác `sourceLanguage` |
| `context` | string | Không | Câu chứa từ, tối đa 1000 ký tự; AI ưu tiên nghĩa hợp ngữ cảnh |

```json
{
  "text": "run",
  "sourceLanguage": "en",
  "targetLanguage": "vi",
  "context": "She runs a small bakery."
}
```

Response `200`:

```json
{
  "success": true,
  "data": {
    "text": "run",
    "sourceLanguage": "en",
    "targetLanguage": "vi",
    "pronunciations": [
      { "accent": "US", "ipa": "/rʌn/" },
      { "accent": "UK", "ipa": "/rʌn/" }
    ],
    "senses": [
      {
        "partOfSpeech": "Verb",
        "meaning": "điều hành, quản lý",
        "definition": "to be in charge of a business or organization",
        "examples": [
          { "source": "She runs a small bakery.", "translation": "Cô ấy điều hành một tiệm bánh nhỏ." }
        ]
      },
      {
        "partOfSpeech": "Verb",
        "meaning": "chạy",
        "definition": "to move fast on foot",
        "examples": []
      }
    ],
    "note": "Nghĩa 'điều hành' thường đi với tân ngữ là doanh nghiệp, tổ chức."
  },
  "error": null,
  "statusCode": 200
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `text` | string | Từ ở dạng gốc, đã sửa chính tả |
| `sourceLanguage`, `targetLanguage` | string | Mã ngôn ngữ đã chuẩn hóa |
| `pronunciations[]` | array | Có thể rỗng |
| `pronunciations[].accent` | string | `US` hoặc `UK` |
| `pronunciations[].ipa` | string | Phiên âm IPA |
| `senses[]` | array | Tối đa 5 nghĩa, nghĩa phổ biến (hoặc hợp ngữ cảnh) đứng đầu |
| `senses[].partOfSpeech` | string | `Noun`, `Verb`, `Adjective`, `Adverb`, `Pronoun`, `Preposition`, `Conjunction`, `Interjection`, `Determiner` |
| `senses[].meaning` | string | Nghĩa ngắn bằng ngôn ngữ đích |
| `senses[].definition` | string \| null | Định nghĩa tiếng Anh |
| `senses[].examples[]` | array | 0–2 câu ví dụ, mỗi câu có `source` (ngôn ngữ nguồn) và `translation` (ngôn ngữ đích) |
| `note` | string \| null | Ghi chú cách dùng bằng tiếng Việt |

### 3.2. Kiểm tra từ — `POST /api/ai/check-word`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `text` | string | Có | 1–100 ký tự |

```json
{ "text": "recieve" }
```

Response `200`:

```json
{
  "success": true,
  "data": {
    "isValid": false,
    "correctedText": "receive",
    "suggestions": ["receive", "relieve"],
    "partsOfSpeech": ["Verb"],
    "explanation": "Sai chính tả: quy tắc 'i trước e, trừ sau c'."
  },
  "error": null,
  "statusCode": 200
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `isValid` | boolean | `true` nếu từ đúng chính tả và có thật |
| `correctedText` | string \| null | Từ đúng nhiều khả năng nhất; luôn `null` khi `isValid = true` |
| `suggestions` | string[] | Tối đa 5 từ gợi ý, không trùng, có thể rỗng |
| `partsOfSpeech` | string[] | Loại từ của từ (đã sửa), cùng danh mục như `partOfSpeech` ở trên |
| `explanation` | string | Giải thích ngắn bằng tiếng Việt |

### 3.3. Kiểm tra câu — `POST /api/ai/check-sentence`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `sentence` | string | Có | 1–1000 ký tự |
| `targetWord` | string | Không | Tối đa 100 ký tự |

```json
{
  "sentence": "He have recieved the letter yesterday.",
  "targetWord": "receive"
}
```

Response `200`:

```json
{
  "success": true,
  "data": {
    "isCorrect": false,
    "correctedSentence": "He received the letter yesterday.",
    "issues": [
      {
        "type": "Grammar",
        "original": "have recieved",
        "suggestion": "received",
        "explanation": "Có 'yesterday' nên dùng quá khứ đơn, không dùng hiện tại hoàn thành."
      },
      {
        "type": "Spelling",
        "original": "recieved",
        "suggestion": "received",
        "explanation": "Viết đúng là 'received'."
      }
    ],
    "targetWordUsedCorrectly": true,
    "targetWordFeedback": "Dùng đúng nghĩa 'nhận', chỉ sai thì và chính tả.",
    "translation": "Anh ấy đã nhận lá thư hôm qua.",
    "feedback": "Ý câu rõ ràng, chú ý thêm về thì nhé!"
  },
  "error": null,
  "statusCode": 200
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `isCorrect` | boolean | `true` khi không có lỗi nào ngoài loại `Style` |
| `correctedSentence` | string | Câu đã sửa; bằng câu gốc nếu câu đã đúng |
| `issues[]` | array | Danh sách lỗi, có thể rỗng |
| `issues[].type` | string | `Grammar`, `Spelling`, `WordChoice`, `Punctuation` hoặc `Style` |
| `issues[].original` | string | Đoạn sai trong câu gốc, dùng để highlight |
| `issues[].suggestion` | string | Đoạn sửa |
| `issues[].explanation` | string | Giải thích bằng tiếng Việt |
| `targetWordUsedCorrectly` | boolean \| null | `null` khi không gửi `targetWord` |
| `targetWordFeedback` | string \| null | `null` khi không gửi `targetWord` |
| `translation` | string | Bản dịch tiếng Việt của câu đã sửa |
| `feedback` | string | Nhận xét chung bằng tiếng Việt |

`Style` chỉ là gợi ý cho câu tự nhiên hơn, nên câu có thể `isCorrect = true` mà `issues` vẫn có mục `Style`. FE nên hiển thị các mục này dưới dạng gợi ý, không phải lỗi.

Khi highlight, `issues[].original` có thể xuất hiện nhiều lần hoặc (hiếm) không khớp chính xác với câu gốc; FE nên tìm theo lần xuất hiện đầu tiên và bỏ qua highlight nếu không tìm thấy.

### 3.4. Kiểm tra một nghĩa — `POST /api/ai/check-sense`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `word` | string | Có | 1–100 ký tự |
| `partOfSpeech` | string | Có | Danh mục PartOfSpeech (không phân biệt hoa/thường) |
| `vietnameseMeaning` | string | Có | 1–500 ký tự |
| `englishDefinition` | string | Không | Tối đa 1000 ký tự |

```json
{
  "word": "run",
  "partOfSpeech": "Adjective",
  "vietnameseMeaning": "điều khiển",
  "englishDefinition": "to be in charge of a business"
}
```

Response `200` (`data`):

```json
{
  "isCorrect": false,
  "partOfSpeechCorrect": false,
  "suggestedPartOfSpeech": "Verb",
  "meaningCorrect": true,
  "suggestedMeaning": "điều hành, quản lý",
  "definitionCorrect": true,
  "suggestedDefinition": null,
  "explanation": "'run' với nghĩa này là động từ. Nghĩa 'điều khiển' chấp nhận được, nhưng 'điều hành' sát hơn khi nói về doanh nghiệp."
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `isCorrect` | boolean | Server tính: `partOfSpeechCorrect && meaningCorrect && definitionCorrect !== false` |
| `partOfSpeechCorrect` | boolean | Từ loại có hợp với từ và nghĩa không |
| `suggestedPartOfSpeech` | string \| null | Từ loại đúng, luôn nằm trong danh mục; `null` khi `partOfSpeechCorrect = true` |
| `meaningCorrect` | boolean | Nghĩa đúng hoặc chấp nhận được; đồng nghĩa/khác cách diễn đạt vẫn là đúng |
| `suggestedMeaning` | string \| null | Nghĩa đề xuất; có thể có cả khi `meaningCorrect = true`. Không bao giờ trùng giá trị đã gửi |
| `definitionCorrect` | boolean \| null | `null` khi không gửi `englishDefinition` |
| `suggestedDefinition` | string \| null | Định nghĩa đã sửa; chỉ có khi `definitionCorrect = false` |
| `explanation` | string | Giải thích ngắn bằng tiếng Việt |

### 3.5. Kiểm tra bản dịch câu — `POST /api/ai/check-translation`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `source` | string | Có | Câu gốc, 1–1000 ký tự |
| `translation` | string | Có | Bản dịch người dùng viết, 1–1000 ký tự |
| `sourceLanguage` | string | Không | `en` hoặc `vi`, mặc định `en` |
| `targetLanguage` | string | Không | `en` hoặc `vi`, mặc định `vi`; phải khác `sourceLanguage` (lỗi nằm ở key `TargetLanguage`) |
| `targetWord` | string | Không | Từ đang học, tối đa 100 ký tự |
| `targetMeaning` | string | Không | Nghĩa đang gắn với câu, tối đa 500 ký tự |

```json
{
  "source": "She runs a small bakery.",
  "translation": "Cô ấy chạy một tiệm bánh nhỏ.",
  "targetWord": "run",
  "targetMeaning": "điều hành"
}
```

Response `200` (`data`):

```json
{
  "isCorrect": false,
  "accuracy": "Acceptable",
  "suggestedTranslation": "Cô ấy điều hành một tiệm bánh nhỏ.",
  "issues": [
    {
      "type": "Meaning",
      "original": "chạy",
      "suggestion": "điều hành",
      "explanation": "Trong câu này 'runs' mang nghĩa điều hành, không phải chạy bộ."
    }
  ],
  "targetWordTranslatedCorrectly": false,
  "explanation": "Bản dịch hiểu được nhưng dịch sai nghĩa của 'run'."
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `isCorrect` | boolean | `true` khi và chỉ khi `accuracy = "Correct"` |
| `accuracy` | string | `Correct` (đúng), `Acceptable` (hiểu được nhưng chưa sát/chưa tự nhiên), `Incorrect` (sai nghĩa) |
| `suggestedTranslation` | string \| null | Bản dịch đề xuất; luôn `null` khi `Correct` (hiếm khi cũng `null` ở mức khác) |
| `issues[]` | array | Có thể rỗng |
| `issues[].type` | string | `Meaning`, `Missing` (thiếu ý), `Extra` (thừa ý), `Grammar`, `Unnatural` (không tự nhiên) |
| `issues[].original` | string | Đoạn trong `translation`, dùng để highlight; chuỗi rỗng với `Missing` |
| `issues[].suggestion` | string | Đoạn sửa |
| `issues[].explanation` | string | Giải thích bằng tiếng Việt |
| `targetWordTranslatedCorrectly` | boolean \| null | `null` khi không gửi `targetWord` |
| `explanation` | string | Nhận xét chung bằng tiếng Việt |

### 3.6. Kiểm tra dạng từ — `POST /api/ai/check-word-form`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `baseWord` | string | Có | 1–100 ký tự |
| `formType` | string | Có | Danh mục FormType: `Base`, `ThirdPersonSingular`, `PastSimple`, `PastParticiple`, `PresentParticiple`, `Singular`, `Plural`, `Positive`, `Comparative`, `Superlative` |
| `formText` | string | Có | 1–200 ký tự |

```json
{ "baseWord": "go", "formType": "PastParticiple", "formText": "went" }
```

Response `200` (`data`):

```json
{
  "isCorrect": false,
  "isApplicable": true,
  "correctedText": "gone",
  "explanation": "'went' là quá khứ đơn (V2); quá khứ phân từ (V3) của 'go' là 'gone'."
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `isCorrect` | boolean | `formText` có đúng là dạng `formType` của `baseWord` không; luôn `false` khi `isApplicable = false` |
| `isApplicable` | boolean | `false` khi loại dạng không áp dụng cho từ, ví dụ `Comparative` của động từ `go` |
| `correctedText` | string \| null | Dạng đúng; `null` khi đã đúng hoặc khi không áp dụng |
| `explanation` | string | Giải thích bằng tiếng Việt |

### 3.7. Gợi ý dạng từ — `POST /api/ai/suggest-word-forms`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `text` | string | Có | 1–100 ký tự |
| `partsOfSpeech` | string[] | Không | Mỗi phần tử thuộc danh mục PartOfSpeech; chỉ gợi ý dạng của các từ loại này |

```json
{ "text": "go", "partsOfSpeech": ["Verb"] }
```

Response `200` (`data`):

```json
{
  "forms": [
    { "formType": "ThirdPersonSingular", "formText": "goes", "pronunciations": [{ "accent": "US", "ipa": "/ɡoʊz/" }] },
    { "formType": "PastSimple", "formText": "went", "pronunciations": [{ "accent": "US", "ipa": "/went/" }] },
    { "formType": "PastParticiple", "formText": "gone", "pronunciations": [{ "accent": "US", "ipa": "/ɡɔːn/" }] },
    { "formType": "PresentParticiple", "formText": "going", "pronunciations": [] }
  ]
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `forms[]` | array | Có thể rỗng (ví dụ giới từ). Không bao giờ có `Base` |
| `forms[].formType` | string | Luôn thuộc danh mục FormType. Có thể lặp lại khi từ có nhiều dạng (ví dụ `dreamed`/`dreamt`) |
| `forms[].formText` | string | Dạng từ; không trùng cặp `formType` + `formText` |
| `forms[].pronunciations[]` | array | Có thể rỗng; `accent` luôn là `US` hoặc `UK`, mỗi accent tối đa một mục |

Các phần tử có thể map thẳng vào `forms[]` của `POST /api/words` (thêm `note: null`, và `audioUrl: null`, `audioSource: null` cho từng phát âm).

### 3.8. Hỏi AI về một ô nhập liệu — `POST /api/ai/ask`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `question` | string | Có | 1–500 ký tự |
| `field` | string | Có | `Text`, `PartOfSpeech`, `VietnameseMeaning`, `EnglishDefinition`, `SenseNote`, `ExampleEnglish`, `ExampleVietnamese`, `FormText`, `Ipa`, `WordNote`, `General` |
| `value` | string | Không | Giá trị hiện tại của ô, tối đa 1000 ký tự |
| `word` | string | Không | Từ đang soạn, tối đa 100 ký tự |
| `context` | object | Không | `{ partOfSpeech?, vietnameseMeaning?, englishDefinition?, exampleEnglish? }`; tối đa lần lượt 50, 500, 1000, 1000 ký tự |

```json
{
  "question": "Câu này dùng 'run' có tự nhiên không?",
  "field": "ExampleEnglish",
  "value": "She runs a small bakery.",
  "word": "run",
  "context": { "partOfSpeech": "Verb", "vietnameseMeaning": "điều hành" }
}
```

Response `200` (`data`):

```json
{
  "answer": "Rất tự nhiên. 'run a business/shop/bakery' là collocation phổ biến với nghĩa điều hành.",
  "suggestedValue": null,
  "isOffTopic": false
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `answer` | string | Văn bản thuần bằng tiếng Việt (không HTML), tối đa 1000 ký tự |
| `suggestedValue` | string \| null | Giá trị đề xuất để thay vào ô `field`; `null` khi không có gợi ý, khi trùng `value`, hoặc khi `isOffTopic = true` |
| `isOffTopic` | boolean | `true` khi câu hỏi không liên quan tới học tiếng Anh; khi đó `answer` là lời từ chối lịch sự |

Lỗi validation của `context` có key dạng `Context.VietnameseMeaning`.

### 3.9. Dịch câu / đoạn văn — `POST /api/ai/translate-text`

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `text` | string | Có | 1–1000 ký tự |
| `sourceLanguage` | string | Không | `en` hoặc `vi`, mặc định `en` |
| `targetLanguage` | string | Không | `en` hoặc `vi`, mặc định `vi`; phải khác `sourceLanguage` |
| `domain` | string | Không | Lĩnh vực để AI dùng đúng thuật ngữ (ví dụ `Công nghệ thông tin`), tối đa 100 ký tự |

```json
{ "text": "The build failed because a dependency was missing.", "domain": "Công nghệ thông tin" }
```

Response `200` (`data`):

```json
{
  "text": "The build failed because a dependency was missing.",
  "translation": "Bản build bị lỗi vì thiếu một dependency (thư viện phụ thuộc).",
  "sourceLanguage": "en",
  "targetLanguage": "vi",
  "note": "\"build\" ở đây là quá trình biên dịch/đóng gói mã nguồn."
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `text` | string | Nội dung gốc (đã trim) |
| `translation` | string | Bản dịch; giữ nguyên code, lệnh, đường dẫn, URL, tên sản phẩm |
| `note` | string \| null | Giải thích thuật ngữ / thành ngữ khó, bằng tiếng Việt |

### 3.10. Tra nhanh text bôi đen — `POST /api/ai/quick-lookup`

Dùng cho app desktop (bôi đen text ở ứng dụng bất kỳ rồi nhấn phím tắt). Luôn dịch chiều `en` → `vi`.
Cần permission `AiAssistant.Use` **và** `Vocabulary.View`.

| Field | Kiểu | Bắt buộc | Ràng buộc |
|---|---|---|---|
| `text` | string | Có | 1–1000 ký tự |
| `domain` | string | Không | Lĩnh vực ưu tiên khi chọn nghĩa, tối đa 100 ký tự; mặc định Công nghệ thông tin |

Cách server xử lý:

1. Gộp khoảng trắng; bỏ dấu câu, ngoặc, dấu nháy ở hai đầu.
2. Nếu còn **tối đa 5 từ và tối đa 100 ký tự** thì coi là từ/cụm từ (`kind = "Word"`):
   - Tìm trong sổ từ của người dùng: `slug` trùng, hoặc một dạng từ (`WordForm.formText`) trùng, không phân biệt hoa thường
     (bôi đen `running` sẽ khớp từ `run` nếu `run` đã lưu dạng `running`).
   - Có thì trả dữ liệu trong sổ (`source = "Vault"`), **không gọi AI**.
   - Không có thì gọi AI (như `translate-word`, kèm `domain`). Nếu AI đưa từ về dạng gốc (`running` → `run`) và dạng gốc đã có trong sổ
     thì trả bản trong sổ.
3. Dài hơn thì coi là câu (`kind = "Text"`): dịch bằng AI như `translate-text`; không lưu được vào sổ.

```json
{ "text": "deploy" }
```

Response `200` (`data`):

```json
{
  "kind": "Word",
  "source": "Ai",
  "wordId": null,
  "canSave": true,
  "word": {
    "text": "deploy",
    "sourceLanguage": "en",
    "targetLanguage": "vi",
    "pronunciations": [ { "accent": "US", "ipa": "/dɪˈplɔɪ/" } ],
    "senses": [
      {
        "partOfSpeech": "Verb",
        "meaning": "triển khai (phần mềm)",
        "definition": "to install and start running software on a server",
        "examples": [ { "source": "We deploy every Friday.", "translation": "Chúng tôi triển khai vào mỗi thứ Sáu." } ]
      }
    ],
    "note": null
  },
  "translation": null
}
```

| Field | Kiểu | Mô tả |
|---|---|---|
| `kind` | string | `Word` (từ/cụm từ, lưu được) hoặc `Text` (câu/đoạn, chỉ dịch) |
| `source` | string | `Vault` (lấy từ sổ từ) hoặc `Ai` (AI vừa dịch) |
| `wordId` | guid \| null | Id từ trong sổ khi `source = "Vault"` |
| `canSave` | boolean | `true` khi `kind = "Word"` và từ chưa có trong sổ |
| `word` | object \| null | Cùng cấu trúc `data` của `translate-word` (mục 3.1); có khi `kind = "Word"` |
| `translation` | object \| null | Cùng cấu trúc `data` của `translate-text` (mục 3.9); có khi `kind = "Text"` |

Lưu từ: map `word` sang `POST /api/words` như mục 2.4. Nếu trả `409 Word.Duplicate` thì coi như từ đã có trong sổ.

## 4. Mã lỗi và cách xử lý

FE nên hiển thị `error.message` (đã là tiếng Việt) và rẽ nhánh theo `error.code`.

| HTTP | `error.code` | FE nên làm |
|---|---|---|
| 400 | `Validation.Failed` | Hiển thị lỗi dưới ô nhập theo key trong `error.details` |
| 401 | (body rỗng) | Refresh token hoặc chuyển về màn đăng nhập |
| 403 | `Auth.Forbidden` | Người dùng không có permission `AiAssistant.Use`; ẩn các nút AI |
| 422 | `Ai.ContentBlocked` | Báo nội dung không xử lý được, yêu cầu nhập nội dung khác; không tự thử lại |
| 429 | `Ai.RateLimited` | Báo thử lại sau vài giây; không tự thử lại liên tục |
| 503 | `Ai.Unavailable` | Cho phép người dùng bấm thử lại |
| 503 | `Ai.InvalidResponse` | Cho phép người dùng bấm thử lại |
| 503 | `Ai.NotConfigured` | Lỗi cấu hình server; báo tính năng AI tạm ngưng |
| 500 | `Server.Error` | Báo lỗi chung |

Nếu AI trả kết quả sai cấu trúc hoặc giá trị ngoài danh mục ở các trường bắt buộc (`accuracy`, `suggestedPartOfSpeech`), server trả `503 Ai.InvalidResponse`. Các phần tử lẻ sai danh mục trong `issues[]`, `forms[]`, `pronunciations[]` bị server bỏ đi thay vì báo lỗi.

> Chưa có giới hạn số lần gọi theo người dùng (mã `Ai.QuotaExceeded` chưa triển khai). `429 Ai.RateLimited` chỉ xảy ra khi nhà cung cấp AI quá tải.

## 5. TypeScript tham khảo

```typescript
export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: { code: string; message: string; details: Record<string, string[]> | null } | null;
  statusCode: number;
}

export type PartOfSpeech =
  | 'Noun' | 'Verb' | 'Adjective' | 'Adverb' | 'Pronoun'
  | 'Preposition' | 'Conjunction' | 'Interjection' | 'Determiner';

export interface TranslateWordRequest {
  text: string;
  sourceLanguage?: 'en' | 'vi';
  targetLanguage?: 'en' | 'vi';
  context?: string;
}

export interface WordTranslationDto {
  text: string;
  sourceLanguage: string;
  targetLanguage: string;
  pronunciations: { accent: 'US' | 'UK' | string; ipa: string }[];
  senses: {
    partOfSpeech: PartOfSpeech | string;
    meaning: string;
    definition: string | null;
    examples: { source: string; translation: string }[];
  }[];
  note: string | null;
}

export interface CheckWordRequest {
  text: string;
}

export interface WordCheckDto {
  isValid: boolean;
  correctedText: string | null;
  suggestions: string[];
  partsOfSpeech: string[];
  explanation: string;
}

export interface CheckSentenceRequest {
  sentence: string;
  targetWord?: string;
}

export type SentenceIssueType = 'Grammar' | 'Spelling' | 'WordChoice' | 'Punctuation' | 'Style';

export interface SentenceCheckDto {
  isCorrect: boolean;
  correctedSentence: string;
  issues: {
    type: SentenceIssueType;
    original: string;
    suggestion: string;
    explanation: string;
  }[];
  targetWordUsedCorrectly: boolean | null;
  targetWordFeedback: string | null;
  translation: string;
  feedback: string;
}

export type WordFormType =
  | 'Base' | 'ThirdPersonSingular' | 'PastSimple' | 'PastParticiple' | 'PresentParticiple'
  | 'Singular' | 'Plural' | 'Positive' | 'Comparative' | 'Superlative';

export interface CheckSenseRequest {
  word: string;
  partOfSpeech: PartOfSpeech;
  vietnameseMeaning: string;
  englishDefinition?: string | null;
}

export interface SenseCheckDto {
  isCorrect: boolean;
  partOfSpeechCorrect: boolean;
  suggestedPartOfSpeech: PartOfSpeech | null;
  meaningCorrect: boolean;
  suggestedMeaning: string | null;
  definitionCorrect: boolean | null;
  suggestedDefinition: string | null;
  explanation: string;
}

export interface CheckTranslationRequest {
  source: string;
  translation: string;
  sourceLanguage?: 'en' | 'vi';
  targetLanguage?: 'en' | 'vi';
  targetWord?: string | null;
  targetMeaning?: string | null;
}

export type TranslationAccuracy = 'Correct' | 'Acceptable' | 'Incorrect';
export type TranslationIssueType = 'Meaning' | 'Missing' | 'Extra' | 'Grammar' | 'Unnatural';

export interface TranslationCheckDto {
  isCorrect: boolean;
  accuracy: TranslationAccuracy;
  suggestedTranslation: string | null;
  issues: {
    type: TranslationIssueType;
    original: string;
    suggestion: string;
    explanation: string;
  }[];
  targetWordTranslatedCorrectly: boolean | null;
  explanation: string;
}

export interface CheckWordFormRequest {
  baseWord: string;
  formType: WordFormType;
  formText: string;
}

export interface WordFormCheckDto {
  isCorrect: boolean;
  isApplicable: boolean;
  correctedText: string | null;
  explanation: string;
}

export interface SuggestWordFormsRequest {
  text: string;
  partsOfSpeech?: PartOfSpeech[] | null;
}

export interface WordFormSuggestionsDto {
  forms: {
    formType: Exclude<WordFormType, 'Base'>;
    formText: string;
    pronunciations: { accent: 'US' | 'UK'; ipa: string }[];
  }[];
}

export type AskAiField =
  | 'Text' | 'PartOfSpeech' | 'VietnameseMeaning' | 'EnglishDefinition' | 'SenseNote'
  | 'ExampleEnglish' | 'ExampleVietnamese' | 'FormText' | 'Ipa' | 'WordNote' | 'General';

export interface AskAiRequest {
  question: string;
  field: AskAiField;
  value?: string | null;
  word?: string | null;
  context?: {
    partOfSpeech?: string | null;
    vietnameseMeaning?: string | null;
    englishDefinition?: string | null;
    exampleEnglish?: string | null;
  } | null;
}

export interface AiAnswerDto {
  answer: string;
  suggestedValue: string | null;
  isOffTopic: boolean;
}
```
