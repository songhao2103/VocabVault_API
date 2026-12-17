# VocabVault -- Implementation Specification: Personal Vocabulary

> **Mục đích:** Tài liệu đặc tả chức năng và yêu cầu triển khai module
> Personal Vocabulary trong dự án VocabVault.
>
> **Nguyên tắc ưu tiên tuyệt đối:** Source code hiện tại của dự án là
> nguồn sự thật về kiến trúc, cấu trúc thư mục, naming convention, base
> classes, abstraction, cách cấu hình EF Core, xử lý kết quả,
> validation, authentication, authorization, DI và cách viết API. Tài
> liệu này chỉ mô tả nghiệp vụ, mô hình dữ liệu mong muốn và các API cần
> có. Không được ép source code phải thay đổi để khớp với ví dụ hoặc
> cách tổ chức trong tài liệu này.

---

# 1. Vai trò và nguyên tắc thực thi

Bạn là AI coding agent được giao triển khai chức năng **Personal
Vocabulary** cho dự án VocabVault.

## 1.1. Quy tắc bắt buộc: đọc và tuân thủ dự án trước

Trước khi chỉnh sửa hoặc tạo bất kỳ file code nào:

1.  Đọc cấu trúc solution và các project hiện có.
2.  Đọc các module tương tự đã được triển khai trong dự án.
3.  Xác định chính xác cách dự án hiện thực:
    - Domain Entity, Aggregate Root, Base Entity và Auditing.
    - Value Object và các kiểu dữ liệu dùng chung.
    - Repository và Unit of Work.
    - DbContext, Entity Configuration và cách khai báo DbSet.
    - MediatR Command/Query, Handler và DTO.
    - Controller, route, API response và Result pattern.
    - Validation và exception handling.
    - Dependency Injection.
    - Authentication, current user và cách lấy UserId.
    - Soft delete, timestamp, ID generation và transaction.
    - Quy ước đặt tên, namespace, folder và cách viết test.
4.  Tìm các chức năng gần giống để tái sử dụng cách triển khai đang có.
5.  Lập kế hoạch file cần tạo/sửa và mô tả ngắn gọn trước khi triển khai
    nếu môi trường làm việc hỗ trợ trao đổi kế hoạch.

**Không được mặc định** dự án có một cấu trúc folder, class, interface
hoặc pattern cụ thể chỉ vì tài liệu này có ví dụ minh họa.

## 1.2. Thứ tự ưu tiên khi có khác biệt

Khi tài liệu và source code không thống nhất, áp dụng thứ tự:

1.  Kiến trúc và quy ước đang được áp dụng nhất quán trong source code.
2.  Các abstraction/base class hiện có của dự án.
3.  Các yêu cầu nghiệp vụ và ràng buộc dữ liệu trong tài liệu này.
4.  Ví dụ code hoặc tên folder minh họa trong tài liệu này.

Nếu dự án dùng tên khác hoặc tổ chức khác nhưng đáp ứng cùng mục đích,
hãy dùng cách của dự án.

Ví dụ:

- Nếu dự án đã có `FullAuditedEntity<TKey>`, không tự tạo một
  BaseEntity khác.
- Nếu dự án đã có generic repository và UnitOfWork, không tạo thêm
  repository infrastructure trùng lặp.
- Nếu dự án đã có Result pattern, phải dùng Result pattern hiện tại.
- Nếu dự án dùng `Ardalis.Result`, `MediatR`, FluentValidation hoặc
  abstraction tương đương, hãy theo đúng cách dự án đang sử dụng.
- Nếu dự án đã có cơ chế lấy current user, không lấy UserId trực tiếp
  từ request body.
- Nếu dự án đã có quy ước cấu hình EF Core, không tự tạo một kiểu
  configuration khác.
- Không đổi kiến trúc, đổi framework, đổi package hoặc refactor các
  module không liên quan.

## 1.3. Phạm vi thay đổi

Chỉ thay đổi những phần cần thiết để triển khai Personal Vocabulary.

Không được: - Tự ý đổi cấu trúc solution. - Tự ý đổi tên project,
namespace hoặc folder hiện tại. - Tạo thêm tầng kiến trúc. - Tạo
abstraction chỉ để phục vụ một thao tác CRUD đơn giản nếu dự án không có
convention đó. - Sửa các chức năng Auth, User, Role, Permission hoặc
module khác nếu không thực sự cần thiết. - Thêm package mới nếu các
package hiện tại đã đáp ứng yêu cầu. - Tự ý thêm dữ liệu mẫu hoặc seed
từ vựng. - Tự ý thay đổi database schema của module khác.

---

# 2. Mục tiêu nghiệp vụ

Xây dựng một sổ từ vựng tiếng Anh cá nhân. Người dùng tự thêm từ mình
muốn học, sau đó có thể bổ sung nghĩa, ví dụ, dạng biến đổi, phát âm,
quan hệ từ và chủ đề.

Đây **không phải** hệ thống import toàn bộ từ điển hoặc quản lý một bộ
từ điển dùng chung ở giai đoạn này.

Mỗi từ thuộc về một người dùng cụ thể.

Các nguyên tắc nghiệp vụ:

1.  Một từ tiếng Anh gốc được lưu thành một `Word`.
2.  Một `Word` có thể có nhiều nghĩa (`WordSense`).
3.  Một nghĩa có thể có nhiều câu ví dụ (`WordExample`).
4.  Một `Word` có nhiều dạng biến đổi (`WordForm`).
5.  Một `WordForm` có thể có nhiều cách phát âm (`WordPronunciation`).
6.  Một `Word` có thể liên kết với nhiều từ khác qua `WordRelation`.
7.  Một `Word` có thể thuộc nhiều chủ đề (`Topic`).
8.  Các dạng như `went`, `gone`, `going`, `reads` không được tạo thành
    Word riêng nếu chúng chỉ là dạng biến đổi của từ gốc.
9.  Từ đồng nghĩa/trái nghĩa là quan hệ từ vựng, không phải dạng biến
    đổi.
10. Người dùng chỉ được đọc và chỉnh sửa dữ liệu thuộc quyền sở hữu của
    mình, trừ khi source code hiện tại có cơ chế multi-tenant/user
    ownership khác cần được tuân thủ.

---

# 3. Mô hình dữ liệu cần triển khai

Thiết kế nghiệp vụ gồm 8 bảng:

1.  `Words`
2.  `WordSenses`
3.  `WordExamples`
4.  `WordForms`
5.  `WordPronunciations`
6.  `WordRelations`
7.  `Topics`
8.  `WordTopics`

Tên bảng, tên entity, kiểu ID, kiểu property và cách đặt tên thực tế
phải tuân thủ convention trong dự án. Các tên dưới đây là tên nghiệp vụ
tham chiếu, không phải yêu cầu đổi tên source code hiện tại.

## 3.1. Words

Lưu từ tiếng Anh gốc và chủ sở hữu của từ.

Các trường nghiệp vụ:

---

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Dùng kiểu ID thống nhất
với dự án

UserId Người sở hữu từ Bắt buộc, lấy từ
current user

Text Từ tiếng Anh gốc Bắt buộc

Slug Chuỗi chuẩn hóa để tìm Bắt buộc nếu phù hợp
kiếm/kiểm tra trùng convention

Note Ghi chú cá nhân Không bắt buộc

CreatedAt Thời điểm tạo Theo auditing hiện có

UpdatedAt Thời điểm cập nhật Theo auditing hiện có

IsDeleted Trạng thái xóa mềm Theo base
entity/soft-delete hiện
có

---

Ràng buộc:

- Không cho phép cùng một User sở hữu nhiều Word có cùng `Slug` sau
  khi chuẩn hóa.
- Không được coi các Word của hai User khác nhau là trùng nhau.
- Cần xử lý trường hợp khác biệt chữ hoa/chữ thường và khoảng trắng
  khi chuẩn hóa từ.
- Nếu dự án có global query filter cho soft delete, tuân thủ cơ chế
  đó.
- Không tự tạo các trường auditing nếu Base Entity hiện tại đã cung
  cấp.

## 3.2. WordSenses

Lưu các nghĩa của một từ. Một từ có thể có nhiều nghĩa và nhiều loại từ.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
WordId FK đến Word Bắt buộc
PartOfSpeech Loại từ Bắt buộc
VietnameseMeaning Nghĩa tiếng Việt Bắt buộc
EnglishDefinition Định nghĩa tiếng Anh Không bắt buộc
SenseOrder Thứ tự hiển thị Bắt buộc, có giá trị mặc định hợp lý
Note Ghi chú Không bắt buộc

Ví dụ từ `book`:

- Noun: quyển sách.
- Verb: đặt trước, đặt chỗ.

Một từ có thể có nhiều nghĩa trong cùng một PartOfSpeech.

## 3.3. WordExamples

Lưu câu ví dụ cho một nghĩa cụ thể.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
WordSenseId FK đến WordSense Bắt buộc
EnglishText Câu tiếng Anh Bắt buộc
VietnameseText Bản dịch tiếng Việt Không bắt buộc
Note Ghi chú Không bắt buộc

Ví dụ:

Với `book` -- nghĩa danh từ: - `I read a book every day.` -- Tôi đọc một
quyển sách mỗi ngày.

Với `book` -- nghĩa động từ: - `I want to book a hotel.` -- Tôi muốn đặt
một phòng khách sạn.

Không liên kết Example trực tiếp với Word vì ví dụ cần gắn đúng nghĩa
đang minh họa.

## 3.4. WordForms

Lưu các dạng hình thái của từ.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
WordId FK đến Word Bắt buộc
FormType Loại dạng biến đổi Bắt buộc
FormText Nội dung dạng từ Bắt buộc
Note Ghi chú Không bắt buộc

Mỗi Word nên có một form `Base` đại diện cho dạng gốc để cách quản lý
phát âm được thống nhất.

Ví dụ với `read`:

FormType FormText

---

Base read
ThirdPersonSingular reads
PresentParticiple reading
PastSimple read
PastParticiple read

Ví dụ với `go`:

FormType FormText

---

Base go
ThirdPersonSingular goes
PresentParticiple going
PastSimple went
PastParticiple gone

Ví dụ với `beautiful`:

FormType FormText

---

Positive beautiful
Comparative more beautiful
Superlative most beautiful

Ràng buộc và lưu ý:

- Không tạo unique `(WordId, FormText)`: `read` có thể xuất hiện ở
  Base, PastSimple và PastParticiple.
- Có thể cân nhắc unique `(WordId, FormType)` nếu nghiệp vụ quyết định
  mỗi loại chỉ có một giá trị. Nếu muốn hỗ trợ nhiều biến thể hợp lệ,
  không áp dụng unique này.
- Không sử dụng tên thì như `PresentSimple` hoặc `PastContinuous` làm
  FormType. Đây là cấu trúc ngữ pháp, không phải dạng hình thái của
  từ.
- Không bắt buộc mọi loại từ phải có đủ mọi FormType. Chỉ lưu những
  dạng phù hợp.

## 3.5. WordPronunciations

Lưu phát âm của từng dạng từ.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
WordFormId FK đến WordForm Bắt buộc
Accent Giọng phát âm, ví dụ US/UK Bắt buộc
IPA Phiên âm IPA Bắt buộc
AudioUrl Đường dẫn file âm thanh Không bắt buộc
AudioSource Nguồn âm thanh Không bắt buộc

Quan hệ: `WordForm 1-N WordPronunciation`.

Ví dụ `read`:

- Base `read`: /riːd/
- PastSimple `read`: /red/
- PastParticiple `read`: /red/

Một WordForm có thể có nhiều pronunciation, ví dụ US và UK.

Không đặt Pronunciation trực tiếp ở Word vì cùng spelling có thể có phát
âm khác nhau tùy dạng từ.

## 3.6. WordRelations

Lưu quan hệ giữa hai Word.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
SourceWordId Từ nguồn Bắt buộc
TargetWordId Từ đích Bắt buộc
RelationType Loại quan hệ Bắt buộc
Note Ghi chú Không bắt buộc

Các loại quan hệ ban đầu:

- `Synonym`: đồng nghĩa.
- `Antonym`: trái nghĩa.
- `Related`: liên quan.
- `Derived`: phái sinh.
- `Variant`: biến thể chính tả.

Ví dụ:

- beautiful -- pretty: Synonym.
- hot -- cold: Antonym.
- color -- colour: Variant.

Ràng buộc:

- Không cho phép SourceWordId bằng TargetWordId.
- Kiểm tra cả hai Word đều thuộc quyền sở hữu của User hiện tại.
- Tránh lưu quan hệ trùng lặp.
- Với quan hệ hai chiều như Synonym/Antonym, chọn một quy tắc lưu nhất
  quán. Có thể chuẩn hóa cặp ID để chỉ lưu một bản ghi, sau đó truy
  vấn và hiển thị ở cả hai phía.
- Thiết kế ban đầu quản lý quan hệ ở cấp Word. Chưa cần mở rộng theo
  từng Sense trừ khi nghiệp vụ phát sinh.

## 3.7. Topics

Lưu danh mục chủ đề.

Field Ý nghĩa Yêu cầu

---

Id Khóa chính Bắt buộc
Name Tên chủ đề Bắt buộc
Slug Chuỗi chuẩn hóa Bắt buộc
Description Mô tả Không bắt buộc

Ví dụ:

- Business
- Technology
- Travel
- Education
- Food
- Daily Life

Topics là danh mục dùng chung hay riêng theo User cần được quyết định
dựa trên cấu trúc và định hướng hiện tại của dự án. Với phạm vi ban đầu,
có thể dùng danh mục chung được quản lý bởi hệ thống. Không tự ý thêm
UserId vào Topics nếu không có yêu cầu.

## 3.8. WordTopics

Bảng liên kết N-N giữa Word và Topic.

Field Ý nghĩa

---

WordId FK đến Word
TopicId FK đến Topic

Sử dụng khóa chính composite `(WordId, TopicId)` nếu phù hợp với
convention EF Core của dự án.

Một Word có thể thuộc nhiều Topic và một Topic có thể có nhiều Word.

---

# 4. Quan hệ tổng thể

```text
Word
 ├── WordSenses (1-N)
 │     └── WordExamples (1-N)
 │
 ├── WordForms (1-N)
 │     └── WordPronunciations (1-N)
 │
 ├── WordRelations (N-N self reference)
 │
 └── WordTopics (N-N)
       └── Topic
```

Các navigation nghiệp vụ cần được thể hiện đầy đủ theo cách dự án đang
cấu hình:

- Word có collection Senses.
- Word có collection Forms.
- WordSense có reference Word và collection Examples.
- WordExample có reference WordSense.
- WordForm có reference Word và collection Pronunciations.
- WordPronunciation có reference WordForm.
- WordRelation có reference SourceWord và TargetWord.
- WordTopic có reference Word và Topic.
- Topic có collection WordTopics nếu convention dự án sử dụng
  navigation hai chiều.

Không tạo navigation hoặc relationship chỉ để giống ví dụ nếu dự án có
quy ước khác, nhưng phải đảm bảo mapping và quan hệ database đúng.

---

# 5. Static Types / Constants

Các danh mục cố định nên được biểu diễn theo convention của dự án. Nếu
dự án đang sử dụng static class chứa constant string thì tiếp tục sử
dụng cách đó. Không tự tạo bảng lookup cho các danh mục dưới đây nếu
không có lý do nghiệp vụ.

## 5.1. PartOfSpeech

Các giá trị khởi đầu:

- `Noun`
- `Verb`
- `Adjective`
- `Adverb`
- `Pronoun`
- `Preposition`
- `Conjunction`
- `Interjection`
- `Determiner`

## 5.2. WordFormType

Các giá trị khởi đầu:

- `Base`
- `ThirdPersonSingular`
- `PastSimple`
- `PastParticiple`
- `PresentParticiple`
- `Singular`
- `Plural`
- `Positive`
- `Comparative`
- `Superlative`

## 5.3. AccentType

- `US`
- `UK`

## 5.4. WordRelationType

- `Synonym`
- `Antonym`
- `Related`
- `Derived`
- `Variant`

## 5.5. AudioSource

Các giá trị gợi ý:

- `Manual`
- `ExternalApi`
- `Generated`

Các giá trị trên là danh mục khởi đầu. Có thể mở rộng khi cần, nhưng
phải đảm bảo validation và dữ liệu lưu trong database nhất quán.

---

# 6. API cần triển khai

Triển khai theo cách tổ chức API hiện tại của dự án. Nếu dự án đang sử
dụng Controller + MediatR Command/Query thì tiếp tục theo convention đó.
Không tự tạo một kiểu API architecture mới.

Tất cả API phải: - Yêu cầu xác thực theo cơ chế hiện có. - Lấy UserId từ
current user/authentication context, không tin UserId do client gửi
lên. - Kiểm tra quyền sở hữu Word trước khi đọc/sửa/xóa. - Dùng
Result/response pattern hiện tại. - Có validation theo cơ chế hiện
tại. - Dùng cancellation token theo convention hiện có. - Không trả dữ
liệu thuộc User khác. - Không để client truyền các trường auditing hoặc
ownership để ghi đè dữ liệu hệ thống.

## 6.1. Tạo Word -- có thể gửi kèm dữ liệu con

```http
POST /api/v1/words
```

Mục tiêu:

- Tạo một Word mới.
- Cho phép request chỉ có thông tin cơ bản.
- Đồng thời hỗ trợ gửi kèm Senses, Examples, Forms, Pronunciations và
  TopicIds.
- Toàn bộ dữ liệu trong một request phải được lưu trong cùng
  transaction.
- Nếu bất kỳ phần nào không hợp lệ, không để lại dữ liệu tạo dở.

Request DTO nghiệp vụ tham chiếu:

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
      "examples": [
        {
          "englishText": "I read books every day.",
          "vietnameseText": "Tôi đọc sách mỗi ngày."
        }
      ]
    }
  ],
  "forms": [
    {
      "formType": "Base",
      "formText": "read",
      "pronunciations": [
        {
          "accent": "US",
          "ipa": "/riːd/",
          "audioUrl": null,
          "audioSource": null
        }
      ]
    },
    {
      "formType": "PastSimple",
      "formText": "read",
      "pronunciations": [
        {
          "accent": "US",
          "ipa": "/red/"
        }
      ]
    },
    {
      "formType": "PastParticiple",
      "formText": "read",
      "pronunciations": [
        {
          "accent": "US",
          "ipa": "/red/"
        }
      ]
    }
  ],
  "topicIds": []
}
```

Đây là DTO minh họa nghiệp vụ. Hãy điều chỉnh tên property, nullable,
validation attribute hoặc cấu trúc DTO theo convention hiện tại của dự
án.

Quy trình xử lý:

1.  Lấy UserId hiện tại.
2.  Validate Text và chuẩn hóa Slug.
3.  Kiểm tra từ trùng trong phạm vi User hiện tại.
4.  Validate PartOfSpeech, FormType, Accent và các dữ liệu liên quan.
5.  Kiểm tra các TopicId tồn tại và được phép sử dụng.
6.  Tạo Word và các entity con được gửi lên.
7.  Lưu trong một transaction/UnitOfWork theo cơ chế hiện tại.
8.  Trả response theo chuẩn dự án.

Không bắt buộc người dùng phải gửi đầy đủ tất cả Senses, Forms,
Pronunciations và Examples. Cho phép tạo Word cơ bản rồi bổ sung sau.

## 6.2. Bổ sung Sense cho Word

```http
POST /api/v1/words/{wordId}/senses
```

Request:

```json
{
  "partOfSpeech": "Verb",
  "vietnameseMeaning": "Đọc",
  "englishDefinition": "To look at and understand written words",
  "senseOrder": 1,
  "note": null
}
```

Yêu cầu:

- Kiểm tra Word thuộc User hiện tại.
- Thêm một nghĩa mới vào Word.
- Không cho phép thêm Sense vào Word của User khác.

## 6.3. Bổ sung Form cho Word

```http
POST /api/v1/words/{wordId}/forms
```

Request:

```json
{
  "formType": "PastSimple",
  "formText": "read",
  "note": null
}
```

Yêu cầu:

- Kiểm tra quyền sở hữu Word.
- Validate FormType.
- Cho phép FormText giống với form khác nếu FormType khác nhau.
- Không tự động tạo Word mới từ FormText.

## 6.4. Bổ sung Pronunciation cho WordForm

```http
POST /api/v1/word-forms/{formId}/pronunciations
```

Request:

```json
{
  "accent": "US",
  "ipa": "/red/",
  "audioUrl": null,
  "audioSource": null
}
```

Yêu cầu:

- Kiểm tra Form tồn tại và Word cha thuộc User hiện tại.
- Validate Accent và IPA.
- Cho phép một Form có nhiều pronunciation, ví dụ US và UK.

## 6.5. Bổ sung Example cho WordSense

```http
POST /api/v1/word-senses/{senseId}/examples
```

Request:

```json
{
  "englishText": "I read books every day.",
  "vietnameseText": "Tôi đọc sách mỗi ngày.",
  "note": null
}
```

Yêu cầu:

- Kiểm tra Sense tồn tại và Word cha thuộc User hiện tại.
- EnglishText không được rỗng.
- VietnameseText và Note có thể null.

## 6.6. Bổ sung WordRelation

```http
POST /api/v1/words/{wordId}/relations
```

Request:

```json
{
  "targetWordId": "TARGET_WORD_ID",
  "relationType": "Synonym",
  "note": null
}
```

Yêu cầu:

- Source Word thuộc User hiện tại.
- Target Word tồn tại và cũng thuộc User hiện tại, trừ khi dự án có mô
  hình từ dùng chung được thiết kế rõ ràng.
- Không cho phép tự liên kết một từ với chính nó.
- Validate RelationType.
- Kiểm tra trùng lặp theo quy tắc lưu quan hệ đã chọn.
- Không tự động tạo Target Word nếu không có yêu cầu rõ ràng.

## 6.7. Gán Topic cho Word

```http
POST /api/v1/words/{wordId}/topics
```

Request:

```json
{
  "topicIds": ["TOPIC_ID_1", "TOPIC_ID_2"]
}
```

Yêu cầu:

- Kiểm tra Word thuộc User hiện tại.
- Kiểm tra tất cả TopicId tồn tại và được phép sử dụng.
- Không tạo liên kết trùng.
- Nếu dự án đã có cách quản lý quan hệ N-N thì tuân thủ cách đó.

## 6.8. Các API đọc dữ liệu cần có

Ngoài các API thêm dữ liệu, cần có tối thiểu các API phục vụ sử dụng
chức năng:

### Danh sách Word

```http
GET /api/v1/words
```

Hỗ trợ theo khả năng và convention hiện có:

- Phân trang.
- Tìm kiếm theo Text.
- Lọc theo Topic.
- Lọc theo PartOfSpeech nếu phù hợp.
- Sắp xếp theo CreatedAt hoặc Text.
- Chỉ trả Word thuộc User hiện tại.

### Chi tiết Word

```http
GET /api/v1/words/{wordId}
```

Trả về cấu trúc lồng nhau:

- Thông tin Word.
- Senses và Examples.
- Forms và Pronunciations.
- Topics.
- Relations nếu phù hợp.

Không trả navigation graph không cần thiết hoặc gây vòng lặp JSON.

### Danh sách Topic

```http
GET /api/v1/topics
```

Trả danh sách chủ đề có thể gán cho Word.

## 6.9. Các API cập nhật/xóa

Triển khai các API cập nhật và xóa cho những thành phần sau, theo
convention route và HTTP method của dự án:

- Word.
- WordSense.
- WordExample.
- WordForm.
- WordPronunciation.
- WordRelation.
- Quan hệ Word--Topic.

Có thể dùng các route tham chiếu:

```http
PUT    /api/v1/words/{wordId}
DELETE /api/v1/words/{wordId}

PUT    /api/v1/word-senses/{senseId}
DELETE /api/v1/word-senses/{senseId}

PUT    /api/v1/word-examples/{exampleId}
DELETE /api/v1/word-examples/{exampleId}

PUT    /api/v1/word-forms/{formId}
DELETE /api/v1/word-forms/{formId}

PUT    /api/v1/word-pronunciations/{pronunciationId}
DELETE /api/v1/word-pronunciations/{pronunciationId}

DELETE /api/v1/words/{wordId}/relations/{relationId}
DELETE /api/v1/words/{wordId}/topics/{topicId}
```

Nếu route hoặc cách phân chia Command/Query của dự án khác, hãy theo dự
án.

Đối với xóa Word, sử dụng soft delete nếu đó là convention hiện tại. Đảm
bảo dữ liệu con không bị xử lý sai hoặc để lộ qua query.

---

# 7. Quy tắc Domain và Aggregate

Mô hình nghiệp vụ đề xuất:

```text
Word (Aggregate Root)
 ├── WordSense
 │     └── WordExample
 │
 └── WordForm
       └── WordPronunciation
```

Word là Aggregate Root quản lý vòng đời các thành phần:

- WordSense.
- WordExample thông qua WordSense.
- WordForm.
- WordPronunciation thông qua WordForm.

WordRelation và Topic được quản lý độc lập vì có quan hệ với nhiều Word.
WordTopic là bảng liên kết N-N.

Tuy nhiên, cách triển khai Aggregate phải phù hợp với DDD implementation
hiện tại. Không được thay đổi các base class hoặc quy tắc aggregate sẵn
có của dự án.

Nếu dự án đang dùng repository chỉ cho Aggregate Root, hãy tiếp tục cách
đó. Không tạo repository riêng cho từng bảng con nếu không cần thiết.

Các thao tác cập nhật entity con phải bảo đảm entity con thuộc đúng Word
của User hiện tại. Không chỉ truy vấn theo child ID mà bỏ qua ownership
check.

---

# 8. EF Core Configuration và Database Constraints

Tạo Entity Configuration cho các entity mới theo đúng convention hiện
tại.

Cần cấu hình:

- Primary Key.
- Column type và độ dài phù hợp.
- Required/optional.
- Foreign Key.
- Navigation.
- DeleteBehavior.
- Index và unique constraint.
- Precision/length nếu cần.
- Conversion nếu dự án có quy ước riêng cho enum/constant.

Các index/constraint nghiệp vụ đề xuất:

Bảng Index / Constraint

---

Words Unique theo (UserId, Slug), cân nhắc filter soft-deleted
Words Index theo (UserId, CreatedAt)
WordSenses Index WordId
WordExamples Index WordSenseId
WordForms Index WordId
WordPronunciations Index WordFormId
WordRelations Index SourceWordId và RelationType
WordTopics Composite PK/Unique (WordId, TopicId)
Topics Unique Slug nếu Topic là danh mục chung

Chú ý:

- Unique index của Words phải tương thích với soft delete. Nếu hệ
  thống cho phép tạo lại từ sau khi xóa mềm, cân nhắc unique index có
  filter cho bản ghi chưa xóa.
- Không tạo unique `(WordId, FormText)`.
- Không cấu hình cascade delete tùy tiện. Phải xét đến soft delete và
  Aggregate.
- Với WordRelations tự tham chiếu, cấu hình rõ hai FK SourceWordId và
  TargetWordId.
- Migration phải được tạo theo cách dự án hiện đang quản lý migration.
- Không sửa migration cũ đã được áp dụng ở môi trường dùng chung. Tạo
  migration mới.

---

# 9. Validation và bảo vệ dữ liệu

Tối thiểu cần kiểm tra:

## Word

- Text bắt buộc, không chỉ chứa khoảng trắng.
- Chuẩn hóa khoảng trắng và Slug.
- Kiểm tra trùng trong phạm vi User.
- Giới hạn độ dài phù hợp schema.

## WordSense

- PartOfSpeech phải thuộc danh mục hỗ trợ.
- VietnameseMeaning bắt buộc.
- Word phải thuộc User hiện tại.

## WordExample

- EnglishText bắt buộc.
- Sense phải thuộc Word của User hiện tại.

## WordForm

- FormType phải hợp lệ.
- FormText bắt buộc.
- Word phải thuộc User hiện tại.

## WordPronunciation

- Accent phải hợp lệ.
- IPA bắt buộc.
- Form phải thuộc Word của User hiện tại.
- AudioUrl nếu có phải được kiểm tra định dạng phù hợp với quy tắc
  hiện tại của dự án.

## WordRelation

- RelationType phải hợp lệ.
- Source và Target không được giống nhau.
- Cả hai Word phải được phép truy cập.
- Không tạo quan hệ trùng.

## WordTopic

- Word phải thuộc User hiện tại.
- Topic phải tồn tại và được phép sử dụng.
- Không tạo liên kết trùng.

Không chỉ dựa vào frontend để bảo vệ các quy tắc này.

---

# 10. Transaction và cách tạo dữ liệu

API `POST /words` phải hỗ trợ tạo Word và dữ liệu con trong một thao tác
nguyên tử.

Quy trình nghiệp vụ:

1.  Xác định User hiện tại.
2.  Validate request.
3.  Kiểm tra trùng Word.
4.  Kiểm tra Topic.
5.  Khởi tạo Word.
6.  Thêm Senses và Examples.
7.  Thêm Forms và Pronunciations.
8.  Thêm quan hệ Topic.
9.  Persist toàn bộ thay đổi trong một transaction theo cơ chế dự án.
10. Trả response.

Không gọi SaveChanges nhiều lần tùy tiện nếu dự án có UnitOfWork và
transaction abstraction. Không tự tạo transaction infrastructure mới nếu
dự án đã có.

Các API bổ sung từng phần cũng phải đảm bảo ownership và lưu dữ liệu
đúng theo cơ chế hiện tại.

---

# 11. Những phần không nằm trong phạm vi lần triển khai này

Không triển khai trong task này:

- VocabularyReviews.
- VocabularyProgress.
- Spaced Repetition System.
- VocabularyCollections.
- Import hàng loạt từ điển.
- Tự động crawl hoặc đồng bộ dữ liệu từ website từ điển.
- Tích hợp API tra cứu từ vựng bên ngoài.
- Tự động sinh IPA/audio/example.
- Upload và quản lý file audio nếu dự án chưa có yêu cầu storage.
- Phân quyền chi tiết mới cho module nếu hệ thống permission hiện tại
  chưa yêu cầu. Tuy nhiên vẫn phải bảo vệ authentication và ownership
  theo cơ chế hiện có.

Không tự ý mở rộng phạm vi nếu chưa được yêu cầu.

---

# 12. Test cần thực hiện

Tuân thủ framework và cách tổ chức test hiện có.

Tối thiểu cần kiểm tra:

1.  Tạo Word chỉ với Text thành công.
2.  Tạo Word kèm nhiều Sense, Example, Form và Pronunciation thành công.
3.  Không cho một User tạo Word trùng.
4.  Hai User khác nhau có thể có cùng một từ.
5.  `read` có Base, PastSimple và PastParticiple cùng FormText nhưng
    khác FormType.
6.  Pronunciation của Base `read` có thể khác PastSimple `read`.
7.  Một Sense có nhiều Example.
8.  Một Word có nhiều Sense.
9.  Không thể truy cập Word của User khác.
10. Không thể thêm Example vào Sense của User khác.
11. Không thể thêm Pronunciation vào Form của User khác.
12. Không thể tạo Relation tới Word không được phép truy cập.
13. Không thể gán Topic không tồn tại.
14. Không tạo WordTopic trùng.
15. Khi tạo Word kèm dữ liệu con thất bại giữa chừng, không có dữ liệu
    được lưu dở.
16. Soft delete và query filter hoạt động đúng theo convention hiện tại.

---

# 13. Quy trình AI phải thực hiện

Thực hiện theo thứ tự sau:

## Phase 1 -- Khảo sát

- Đọc solution.
- Đọc các module hiện tại.
- Xác định architecture và conventions.
- Xác định cách tạo Entity, Configuration, DbSet, Migration, Command,
  Query, Handler, DTO, Validator, Controller.
- Xác định cách lấy current user và kiểm tra ownership.
- Báo cáo ngắn gọn những convention sẽ tái sử dụng.
- Liệt kê file dự kiến tạo/sửa.

**Không code trước khi hoàn tất khảo sát.**

## Phase 2 -- Domain và Persistence

- Tạo các entity cần thiết.
- Tạo navigation.
- Tạo static constants/types theo convention.
- Tạo EF Core configurations.
- Khai báo DbSet theo cách dự án đang làm.
- Tạo migration.
- Kiểm tra quan hệ, index, constraint và delete behavior.

## Phase 3 -- API tạo và bổ sung dữ liệu

Triển khai:

- Create Word có nested data.
- Add WordSense.
- Add WordForm.
- Add WordPronunciation.
- Add WordExample.
- Add WordRelation.
- Assign Topics.

Tận dụng repository, UnitOfWork, Result, MediatR và validation hiện có.

## Phase 4 -- API truy vấn và cập nhật

Triển khai:

- List Words.
- Get Word detail.
- List Topics.
- Update/Delete Word.
- Update/Delete các entity con.
- Remove Relation.
- Remove Topic assignment.

## Phase 5 -- Kiểm tra

- Build toàn solution.
- Chạy test hiện có và test mới.
- Kiểm tra migration.
- Kiểm tra ownership và các trường hợp truy cập chéo User.
- Sửa lỗi phát sinh do phần triển khai.
- Không sửa các module không liên quan để né lỗi.

## Phase 6 -- Báo cáo kết quả

Sau khi hoàn tất, báo cáo:

1.  Các file đã tạo.
2.  Các file đã sửa.
3.  Các Entity và quan hệ đã triển khai.
4.  Các API đã triển khai.
5.  Migration đã tạo.
6.  Validation và ownership checks đã có.
7.  Build/test status.
8.  Những phần chưa triển khai hoặc cần quyết định thêm.

---

# 14. Tiêu chí hoàn thành

Task chỉ được xem là hoàn thành khi:

- Mô hình dữ liệu phản ánh đúng các quan hệ nghiệp vụ.
- Entity và Configuration tuân thủ cấu trúc dự án.
- Không tạo abstraction hoặc architecture song song.
- API tuân thủ convention hiện tại.
- API không cho phép truy cập dữ liệu của User khác.
- Tạo Word kèm dữ liệu con có tính nguyên tử.
- Các dạng từ và phát âm được quản lý đúng, đặc biệt trường hợp
  `read`.
- Migration được tạo đúng cách.
- Solution build thành công.
- Các test quan trọng chạy thành công hoặc nêu rõ lý do không thể
  chạy.

**Nhắc lại:** Tài liệu này không phải chỉ dẫn để tái cấu trúc dự án. Hãy
triển khai chức năng Personal Vocabulary bên trong kiến trúc hiện có.
Khi một ví dụ hoặc đề xuất trong tài liệu không phù hợp với source code,
giữ nguyên kiến trúc dự án và điều chỉnh phần triển khai để vẫn đáp ứng
nghiệp vụ.
