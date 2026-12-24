# VocabVault -- Giải pháp: Bài tập ôn luyện từ vựng

Trạng thái: **đã triển khai bước 1–3** (9 dạng bài). Bước 4 (lịch nhắc ôn) chưa làm.
Contract cho FE: `docs/FE-EXERCISES-API.md`.

## 1. Mục tiêu

- Người dùng yêu cầu thì hệ thống mới sinh bài tập, lấy từ **các từ đã có** trong sổ từ của chính họ.
- Hai chế độ: **một dạng bài** hoặc **trộn nhiều dạng**.
- Lưu lại bài đã làm để xem lại, làm tiếp và biết từ nào còn yếu.
- Dùng AI ở những dạng cần câu mới hoặc cần chấm câu tự viết; các dạng khác do code tự sinh.

Chưa làm trong phạm vi này: chấm phát âm, lịch nhắc ôn (spaced repetition), xếp hạng giữa người dùng.

## 2. Các quyết định chính

| Vấn đề | Quyết định | Lý do |
|---|---|---|
| Lưu đề | Lưu bản chụp đề và đáp án khi sinh | Sửa hoặc xóa từ sau đó không làm sai lịch sử |
| Một dạng / trộn | Chung một luồng, khác nhau ở danh sách `types` | Không phải viết hai lần phần chấm và lịch sử |
| Từ nào làm được dạng nào | Truy vấn từ dữ liệu hiện có, **không thêm cột vào `words`** | Cột đánh dấu dễ lệch khi nghĩa, ví dụ, audio thay đổi |
| Chọn từ | Server chọn, AI không chọn | Ưu tiên được từ hay sai, lâu chưa ôn |
| Chấm bài | Chấm ngay từng câu, tại server | Phản hồi ngay; client không giữ đáp án |

## 3. Các dạng bài

Mỗi dạng chỉ lấy những từ thỏa điều kiện dữ liệu.

| `type` | Bài tập | Điều kiện của từ | Sinh đề | Chấm | Bước |
|---|---|---|---|---|---|
| `MeaningChoice` | Nhìn từ, chọn nghĩa | Có nghĩa | Code | Code | 1 |
| `TypeWord` | Nhìn nghĩa, gõ từ | Có nghĩa | Code | Code | 1 |
| `Flashcard` | Lật thẻ | Có nghĩa | Code | Người học tự báo | 2 |
| `Dictation` | Nghe, gõ lại | Có `AudioUrl` riêng hoặc audio dùng chung đã sẵn sàng (`pronunciation_audios`) | Code | Code | 2 |
| `WordForm` | Chia dạng từ | Có `WordForm` khác `Base`, `Singular`, `Positive` | Code | Code | 2 |
| `MatchPairs` | Nối từ với nghĩa | Có nghĩa; cần từ 4 từ | Code | Code | 2 |
| `FillBlank` | Điền từ vào câu | Có nghĩa | Ví dụ trong sổ, thiếu thì AI | Code | 3 |
| `MakeSentence` | Đặt câu với từ | Có nghĩa | Code | AI | 3 |
| `TranslateSentence` | Dịch câu Việt sang Anh | Có nghĩa | Ví dụ trong sổ, thiếu thì AI | AI | 3 |

Các dạng còn lại (đồng/trái nghĩa, sắp xếp câu, câu hỏi tình huống, viết đoạn...) thêm sau theo cùng cấu trúc.

## 4. Luồng xử lý

### 4.1. Sinh bài

1. Nhận `types`, `topicId?`, `count`.
2. Lấy các từ của người dùng thỏa điều kiện của dạng bài (và thuộc topic, nếu có).
3. Xếp ưu tiên: từ hay sai, từ chưa ôn, từ lâu chưa ôn. Chọn ngẫu nhiên trong nhóm ưu tiên cao để các lần làm không giống nhau.
4. Phân dạng cho từng từ:
   - **Một dạng:** mọi từ dùng dạng đó.
   - **Trộn:** chia đều các dạng, mỗi từ nhận một dạng mà nó đủ dữ liệu; xếp dễ trước, khó sau.
5. Sinh đề theo từng dạng, lưu DB, trả đề **không kèm đáp án**.

Khi thiếu dữ liệu hoặc AI lỗi:

| Tình huống | Một dạng | Trộn |
|---|---|---|
| Không đủ từ | Sinh ít câu hơn, trả cả số yêu cầu và số thực tế | Như bên trái |
| AI lỗi | Giữ các câu không cần AI | Thay bằng dạng khác trong danh sách đã chọn |
| Không sinh được câu nào | Trả lỗi, không lưu phiên | Như bên trái |

### 4.2. Trả lời

1. Tải câu hỏi theo `id` và người dùng hiện tại.
2. Từ chối nếu câu đã được trả lời hoặc phiên đã kết thúc.
3. Chấm. Nếu AI lỗi thì **không lưu gì**, trả lỗi để người dùng nộp lại.
4. Lưu câu trả lời, điểm, nhận xét; cập nhật `word_progress`.
5. Hết câu thì chuyển phiên sang `Completed`.
6. Trả kết quả kèm đáp án đúng.

### 4.3. Quy tắc chấm bằng code

- Bỏ qua hoa/thường, khoảng trắng thừa ở đầu, cuối và giữa.
- `TypeWord`: nếu nhiều từ trong sổ có cùng nghĩa đang hỏi, chấp nhận tất cả.
- `WordForm`: chấp nhận mọi `FormText` cùng `FormType` của từ đó.
- `MatchPairs`: điểm theo tỷ lệ cặp nối đúng; chỉ tính là đúng khi đúng hết.

## 5. Dùng AI

Dùng `IAiTextGenerator.GenerateJsonAsync<T>` có sẵn. Mỗi dạng có một prompt cố định.

**Sinh câu:** gửi tất cả từ cần câu mới của một dạng trong **một** lần gọi.

AI viết câu hoàn chỉnh kèm bản dịch; **server tự thay từ bằng `___`**. Cùng một prompt phục vụ cả điền từ và dịch câu (`ExercisePrompts.WriteSentences*`).

**Server kiểm tra trước khi dùng**, câu không đạt thì bỏ:
- `id` nằm trong danh sách đã gửi và không lặp.
- Câu chứa đúng một lần từ gốc hoặc một `FormText` của từ.
- Có bản dịch, độ dài không quá 300 ký tự.

Server không phát hiện được hết lỗi về nghĩa, ví dụ câu có hai đáp án cùng hợp lý. Vì vậy có chức năng **báo câu lỗi**: câu bị báo không tính vào điểm và tiến độ.

**Chấm câu:** `MakeSentence` và `TranslateSentence` dùng prompt chấm riêng thay vì `CheckSentenceQuery`, vì prompt cũ không nhận nghĩa đang học. AI trả ba tiêu chí: ngữ pháp, nghĩa, cách dùng từ; đúng khi đạt cả ba.

## 6. Dữ liệu

Bốn bảng mới, không sửa bảng từ vựng.

### `exercise_sessions` -- một lần làm bài

| Cột | Ghi chú |
|---|---|
| `Id`, `UserId` | |
| `Mode` | `Single` / `Mixed`, server tự xác định |
| `Type?` | Có giá trị khi `Single`, để lọc lịch sử |
| `TopicId?` | |
| `Status` | `InProgress` / `Completed` / `Abandoned` |
| `RequestedCount`, `TotalQuestions`, `AnsweredCount`, `CorrectCount`, `ReportedCount` | |
| `CompletedAt?` | Thời điểm bắt đầu dùng `CreatedAt` có sẵn |

Index: `(UserId, CreatedAt)`.

### `exercise_questions` -- từng câu và câu trả lời

| Cột | Ghi chú |
|---|---|
| `Id`, `SessionId`, `QuestionOrder`, `Type` | Unique `(SessionId, QuestionOrder)` |
| `Content` (jsonb) | Phần người học thấy: câu hỏi, lựa chọn, URL audio |
| `AnswerKey` (jsonb) | Đáp án, chỉ trả về sau khi đã trả lời |
| `Source` | `Vault` / `Ai` |
| `SubmittedAnswer?` (jsonb), `IsCorrect?`, `Score?` (0--1) | |
| `Feedback?` (jsonb) | Nhận xét của AI |
| `AnsweredAt?`, `IsReported` | |

### `exercise_question_words` -- câu hỏi dùng những từ nào

`QuestionId`, `WordId`, `WordSenseId?`, `IsCorrect?`. Cần bảng riêng vì `MatchPairs` dùng nhiều từ trong một câu.
`WordSenseId` đặt `SetNull`, vì nghĩa bị xóa cứng khi người dùng xóa. `Word` là xóa mềm nên FK không bị ảnh hưởng.

### `word_progress` -- mức độ thuộc từ

`UserId`, `WordId`, `ExerciseType`, `CorrectCount`, `WrongCount`, `LastPracticedAt`. Unique `(WordId, ExerciseType)`.
Tách theo dạng để biết được, ví dụ, người học nhận ra nghĩa nhưng chưa viết được từ.

## 7. API

| Method | Đường dẫn | Việc |
|---|---|---|
| GET | `/api/exercises/types` | Các dạng bài và số từ đủ dữ liệu |
| POST | `/api/exercises/sessions` | Sinh bài |
| GET | `/api/exercises/sessions` | Lịch sử; lọc theo `type`, `status`; phân trang |
| GET | `/api/exercises/sessions/{id}` | Làm tiếp hoặc xem lại |
| POST | `/api/exercises/sessions/{id}/abandon` | Bỏ dở |
| POST | `/api/exercises/questions/{id}/answer` | Nộp và chấm một câu |
| POST | `/api/exercises/questions/{id}/report` | Báo câu lỗi |

Request và response chi tiết: xem `docs/FE-EXERCISES-API.md`.

Ràng buộc: `count` từ 1 đến 20; `types` không trùng và phải là dạng đang hỗ trợ.

## 8. Cấu trúc code

```
VocabVault.Domain/Aggregates/Exercises/
    ExerciseSession.cs            aggregate root: trả lời, tính điểm, kết thúc
    ExerciseQuestion.cs, ExerciseQuestionWord.cs, WordProgress.cs, ExerciseTypes.cs
VocabVault.Domain/Interfaces/IExerciseRepository.cs
VocabVault.Application/Features/Exercises/
    Commands/ Queries/ Handlers/ Validators/ Dtos/
    Types/                        mỗi dạng bài một class
VocabVault.Infrastructure/Persistence/
    Configurations/ (3 file)  Repositories/ExerciseRepository.cs  Migrations/
VocabVault.Api/Controllers/ExercisesController.cs
```

Mỗi dạng bài là một class `IExerciseType` (điều kiện chọn từ, sinh đề, chấm). Thêm dạng mới: thêm hằng số ở `ExerciseTypes`, viết class và đăng ký trong `AddExerciseTypes`; không cần sửa handler, thường cũng không cần migration.

## 9. Bảo mật và các trường hợp cần chú ý

- Mọi truy vấn lọc theo `UserId` từ token; dữ liệu của người khác trả `NotFound`.
- Không trả `AnswerKey` của câu chưa trả lời. Riêng `Flashcard` có mặt sau nằm trong `Content`.
- `Dictation`: file audio dùng chung có tên là hash nên URL không lộ từ. Nguồn audio (có chứa từ) chỉ trả cùng đáp án. Link audio do người dùng tự nhập thì có thể chứa từ.
- Hai request nộp cùng một câu cùng lúc: khóa dòng phiên (`FOR UPDATE`) khi ghi, chỉ một request thành công. Gọi AI nằm ngoài khóa.
- `MeaningChoice` cần 3 đáp án nhiễu, ưu tiên cùng từ loại, không trùng nghĩa đúng. Sổ ít từ thì giảm số lựa chọn, tối thiểu 2.
- Quyền mới `Exercise.Use`, thêm vào `PermissionCodes` và `PermissionCatalog`. Seeder chỉ tự gán cho SuperAdmin, nên **admin phải gán cho role User** thì người dùng thường mới dùng được.

## 10. Các bước triển khai

| Bước | Nội dung | Dùng AI |
|---|---|---|
| 1 | 4 bảng, API sinh/trả lời/lịch sử/bỏ dở, hai chế độ, `MeaningChoice`, `TypeWord` | Không |
| 2 | `Flashcard`, `Dictation`, `WordForm`, `MatchPairs` | Không |
| 3 | `FillBlank`, `MakeSentence`, `TranslateSentence`, báo câu lỗi | Có |
| 4 | Lịch nhắc ôn dựa trên `word_progress` | Không |

Mỗi bước kèm tài liệu API cho FE trong `docs/`.

## 11. Đã quyết định

1. **Quyền dùng AI:** `FillBlank`, `TranslateSentence`, `MakeSentence` cần thêm quyền `AiAssistant.Use`.
2. **Câu AI đã sinh:** không lưu để dùng lại cho phiên sau; mỗi phiên sinh mới.
3. **Phiên làm dở:** cho phép nhiều phiên `InProgress` cùng lúc.
