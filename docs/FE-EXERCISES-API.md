# Tài liệu tích hợp FE: Exercises API (bài tập ôn từ)

Contract các API sinh bài tập, làm bài và xem lại lịch sử. Quy ước chung (envelope, lỗi validation, `401` body rỗng) giống `docs/FE-VOCABULARY-API.md` mục 1.

## 1. Tổng quan

```
GET  /api/exercises/types                      → màn chọn dạng bài
POST /api/exercises/sessions                   → sinh bài, nhận toàn bộ đề
POST /api/exercises/questions/{id}/answer      → nộp từng câu, nhận kết quả và đáp án ngay
   (lặp tới khi session.status = "Completed")
GET  /api/exercises/sessions, /sessions/{id}   → lịch sử, làm tiếp, xem lại
```

- Bài được sinh từ các từ trong sổ của người dùng hiện tại và được lưu ngay khi sinh. Tải lại trang thì dùng `GET /sessions/{id}` để làm tiếp.
- **Đáp án không có trong đề.** Nó chỉ xuất hiện trong `question.result` sau khi câu đã trả lời hoặc bị báo lỗi. Riêng `Flashcard` có sẵn mặt sau trong `content`.
- Có thể trả lời các câu theo thứ tự bất kỳ.
- Đề là bản chụp: sửa hoặc xóa từ sau đó không làm đổi bài đã sinh.

### Quyền

| Quyền | Dùng cho |
|---|---|
| `Exercise.Use` | Mọi API trong tài liệu này; thiếu thì trả `403` |
| `AiAssistant.Use` | Thêm cho `FillBlank`, `TranslateSentence`, `MakeSentence` |

## 2. Các dạng bài

| `type` | Bài tập | `content` | Cách nộp |
|---|---|---|---|
| `Flashcard` | Lật thẻ, tự đánh giá | `word`, `partOfSpeech`, `ipa?`, `meaning`, `englishDefinition?`, `exampleEnglish?`, `exampleVietnamese?` | `answer`: `"remembered"` hoặc `"forgotten"` |
| `MeaningChoice` | Nhìn từ, chọn nghĩa | `word`, `partOfSpeech`, `options[]` (2–4 lựa chọn) | `answer`: `id` của lựa chọn |
| `MatchPairs` | Nối từ với nghĩa | `left[]` (từ), `right[]` (nghĩa), 4–5 cặp | `pairs`: `[{ leftId, rightId }]` |
| `TypeWord` | Nhìn nghĩa, gõ từ | `meaning`, `partOfSpeech` | `answer`: từ |
| `Dictation` | Nghe, gõ lại | `audioUrl`, `accent` (`US`/`UK`) | `answer`: từ nghe được |
| `WordForm` | Chia dạng từ | `word`, `formType` | `answer`: dạng từ |
| `FillBlank` | Điền từ vào câu | `sentence` (chỗ trống là `___`), `meaning`, `partOfSpeech` | `answer`: từ, đúng dạng trong câu |
| `TranslateSentence` | Dịch Việt sang Anh | `vietnameseText`, `requiredWord`, `partOfSpeech`, `meaning` | `answer`: câu tiếng Anh |
| `MakeSentence` | Đặt câu | `word`, `partOfSpeech`, `meaning` | `answer`: câu tiếng Anh |

- `options`, `left`, `right` đều là mảng `{ "id": string, "text": string }`, đã xáo trộn sẵn. Coi `id` là chuỗi bất kỳ.
- `formType`: `ThirdPersonSingular`, `PastSimple`, `PastParticiple`, `PresentParticiple`, `Plural`, `Comparative`, `Superlative`.
- Khi so đáp án gõ tay, server bỏ qua hoa/thường và khoảng trắng thừa. FE không cần tự chuẩn hóa.

## 3. Kiểu dữ liệu

```ts
type ExerciseType =
  | "Flashcard" | "MeaningChoice" | "MatchPairs" | "TypeWord" | "Dictation"
  | "WordForm" | "FillBlank" | "TranslateSentence" | "MakeSentence";

interface ExerciseTypeInfo {
  type: ExerciseType;
  requiresAi: boolean;
  isAllowed: boolean;       // false: thiếu quyền AI, nên khóa lựa chọn
  availableWords: number;   // số từ đủ dữ liệu cho dạng này
  minWords: number;         // availableWords < minWords thì chắc chắn không sinh được
}

interface Session {
  id: string;
  mode: "Single" | "Mixed";
  type: ExerciseType | null;      // null khi mode = "Mixed"
  topicId: string | null;
  status: "InProgress" | "Completed" | "Abandoned";
  requestedCount: number;         // số câu đã yêu cầu
  totalQuestions: number;         // số câu thực tế, có thể ít hơn
  answeredCount: number;          // không tính câu bị báo lỗi
  correctCount: number;
  reportedCount: number;
  createdAt: string;
  completedAt: string | null;
}

interface SessionDetail { session: Session; questions: Question[] }

interface Question {
  id: string;
  order: number;                  // từ 1
  type: ExerciseType;
  source: "Vault" | "Ai";         // "Ai": câu do AI viết
  content: object;                // theo bảng mục 2
  result: QuestionResult | null;  // null = chưa trả lời
}

interface QuestionResult {
  isCorrect: boolean | null;      // null khi bị báo lỗi trước lúc trả lời
  score: number | null;           // 0 đến 1
  isReported: boolean;
  submitted: { answer: string | null; pairs: Pair[] | null; skipped: boolean } | null;
  answerKey: AnswerKey;
  feedback: Feedback | null;      // chỉ có ở TranslateSentence, MakeSentence
  wordIds: string[];              // dùng để mở chi tiết từ
  answeredAt: string | null;
}

interface Pair { leftId: string; rightId: string }

interface AnswerKey {             // trường không dùng là null
  acceptedAnswers: string[] | null;  // TypeWord, Dictation, WordForm, FillBlank; [0] là đáp án chính
  correctOptionId: string | null;    // MeaningChoice
  pairs: Pair[] | null;              // MatchPairs
  sampleAnswer: string | null;       // TranslateSentence: câu mẫu, không phải đáp án duy nhất
  translation: string | null;        // FillBlank: bản dịch của câu, có thể null
  audioAttribution: {                // Dictation: nguồn audio
    author: string | null; license: string; licenseUrl: string | null; sourceUrl: string;
  } | null;
}

interface Feedback {
  grammarCorrect: boolean;
  meaningCorrect: boolean;
  wordUsedCorrectly: boolean;
  correctedAnswer: string;
  issues: { original: string; suggestion: string; explanation: string }[];
  comment: string;                // tiếng Việt
}
```

`Flashcard` và `MakeSentence` có mọi trường trong `answerKey` là `null`.

## 4. API

### 4.1. Danh sách dạng bài

`GET /api/exercises/types?topicId={uuid?}` → `data: ExerciseTypeInfo[]`, xếp từ dễ đến khó.

### 4.2. Sinh bài

`POST /api/exercises/sessions` → `data: SessionDetail`

```jsonc
{ "types": ["TypeWord"], "topicId": null, "count": 10 }                 // một dạng
{ "types": ["MeaningChoice", "TypeWord"], "topicId": null, "count": 10 } // trộn các dạng đã chọn
{ "types": [], "topicId": null, "count": 10 }                           // trộn mọi dạng được phép
```

| Trường | Quy tắc |
|---|---|
| `types` | Không trùng nhau; rỗng hoặc `null` là trộn tất cả |
| `topicId` | Chỉ lấy từ thuộc chủ đề; `null` là lấy mọi từ |
| `count` | 1–20, mặc định 10. Với `MatchPairs`, mỗi câu gồm 4–5 từ |

Lưu ý:
- **Có thể nhận ít câu hơn yêu cầu.** Khi `totalQuestions < requestedCount`, nên báo "Chỉ đủ dữ liệu cho N câu". Mỗi từ chỉ xuất hiện một lần trong một phiên.
- Với `FillBlank` và `TranslateSentence`, server có thể gọi AI nên mất vài giây hoặc lâu hơn khi AI chậm. Hãy hiện loading và khóa nút để không tạo hai phiên.
- Phiên trộn xếp câu dễ trước, khó sau.

Ví dụ `data`:

```json
{
  "session": {
    "id": "5d0c…", "mode": "Single", "type": "TypeWord", "topicId": null, "status": "InProgress",
    "requestedCount": 10, "totalQuestions": 1, "answeredCount": 0, "correctCount": 0, "reportedCount": 0,
    "createdAt": "2026-12-25T02:00:00Z", "completedAt": null
  },
  "questions": [
    {
      "id": "a71e…", "order": 1, "type": "TypeWord", "source": "Vault",
      "content": { "meaning": "miễn cưỡng", "partOfSpeech": "Adjective" },
      "result": null
    }
  ]
}
```

### 4.3. Nộp câu trả lời

`POST /api/exercises/questions/{questionId}/answer` → `data: { question: Question, session: Session }`

```jsonc
{ "answer": "reluctant" }                                // hầu hết các dạng
{ "pairs": [{ "leftId": "6f33…", "rightId": "B" }] }     // MatchPairs
{ "skip": true }                                         // nút "Không biết": tính sai, xem đáp án
```

- `answer` tối đa 1000 ký tự.
- `MatchPairs`: được nộp thiếu cặp, cặp thiếu tính là sai. `score` theo tỷ lệ cặp đúng; `isCorrect` chỉ `true` khi đúng hết. Hai từ cùng nghĩa nối chéo nhau vẫn đúng, nên **khi tô màu từng cặp hãy so `text` của `right`, không so `rightId`**.
- `TranslateSentence`, `MakeSentence` do AI chấm, mất vài giây. Đúng khi đạt cả ba tiêu chí trong `feedback`; `score` là số tiêu chí đạt chia 3 (0, 0.33, 0.67, 1).
- **AI lỗi (`429`, `503`) thì câu vẫn chưa được trả lời.** Giữ nguyên nội dung đã nhập và cho nộp lại.
- Khi câu cuối được trả lời, `session.status` thành `"Completed"`. Dùng `question` và `session` trong response để cập nhật state, không cần tải lại.

### 4.4. Báo câu lỗi

`POST /api/exercises/questions/{questionId}/report` (không có body) → `data: { question, session }`

Dùng khi đề hoặc kết quả chấm sai. Câu bị báo không tính vào điểm và tiến độ. Gọi được cả trước, sau khi trả lời và khi phiên đã kết thúc; gọi lại không có tác dụng thêm. Không hoàn tác được. Nếu đó là câu cuối chưa trả lời, phiên chuyển sang `Completed`.

### 4.5. Bỏ dở

`POST /api/exercises/sessions/{sessionId}/abandon` (không có body) → `data: Session`

Sau đó không trả lời tiếp được. Người dùng chỉ rời trang để làm sau thì **không** gọi API này. Có thể có nhiều phiên `InProgress` cùng lúc.

### 4.6. Lịch sử

`GET /api/exercises/sessions?pageIndex=1&pageSize=20&type=&status=`

```ts
data: { items: Session[]; pageIndex: number; pageSize: number; totalCount: number; totalPages: number }
```

Mới nhất trước, `pageSize` tối đa 100. Lọc `type` chỉ trả phiên một dạng, không gồm phiên trộn.

### 4.7. Chi tiết phiên

`GET /api/exercises/sessions/{sessionId}` → `data: SessionDetail`. Câu có `result = null` là câu chưa làm.

## 5. Mã lỗi

| `error.code` | HTTP | Khi nào | FE nên làm |
|---|---|---|---|
| `Validation.Failed` | 400 | Sai `types`, `count`, `pageSize`... | Hiện `error.details` |
| `Exercise.InvalidAnswer` | 400 | Bỏ trống, `id` không có trong đề, nối trùng | Hiện `error.message`; câu vẫn mở. `details` là `null` |
| `Exercise.AiPermissionRequired` | 403 | Chọn dạng AI mà thiếu quyền | Khóa dạng có `isAllowed = false` |
| `Exercise.SessionNotFound` | 404 | Không có hoặc của người khác | Về danh sách |
| `Exercise.QuestionNotFound` | 404 | Như trên | Về danh sách |
| `Exercise.QuestionClosed` | 409 | Câu đã trả lời hoặc đã báo lỗi | Tải lại phiên |
| `Exercise.SessionClosed` | 409 | Phiên đã kết thúc | Tải lại phiên |
| `Exercise.NotEnoughWords` | 422 | Không sinh được câu nào | Gợi ý thêm từ hoặc chọn dạng khác |
| `Ai.RateLimited` | 429 | Hết hạn mức AI | Cho thử lại sau |
| `Ai.Unavailable`, `Ai.NotConfigured`, `Ai.InvalidResponse` | 503 | AI lỗi | Cho thử lại |
| `Ai.ContentBlocked` | 422 | AI từ chối nội dung | Đề nghị viết câu khác |

## 6. Gợi ý màn hình

1. **Chọn bài:** gọi `GET /types` (gọi lại khi đổi chủ đề). Khóa dạng có `isAllowed = false` hoặc `availableWords < minWords`. Thêm nút "Ôn tổng hợp" gửi `types: []`.
2. **Làm bài:** chọn component theo `question.type`. Mỗi câu có nút "Không biết" (`skip`) và "Báo câu lỗi".
3. **Sau khi nộp:** hiện đúng/sai, đáp án từ `answerKey`, `feedback` nếu có, và link tới từ qua `wordIds`.
4. **Kết quả:** điểm là `correctCount / (totalQuestions - reportedCount)`; tránh chia cho 0 khi mọi câu đều bị báo lỗi.
5. **Dictation:** phát bằng `new Audio(content.audioUrl)`. Sau khi trả lời, nếu có `audioAttribution` thì phải hiện nguồn theo giấy phép Creative Commons. Không hiện nguồn trước đó, vì thông tin này nằm trong đáp án.
