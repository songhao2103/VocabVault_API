using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal static class VocabularyErrors
{
    public static readonly Error Unauthenticated =
        new("Auth.Unauthenticated", "Không xác định được người dùng hiện tại.", ErrorType.Unauthorized);

    // Dữ liệu của User khác cũng trả NotFound để không lộ sự tồn tại của bản ghi.
    public static readonly Error WordNotFound = new("Word.NotFound", "Không tìm thấy từ vựng.", ErrorType.NotFound);
    public static readonly Error TargetWordNotFound = new("WordRelation.TargetNotFound", "Không tìm thấy từ đích.", ErrorType.NotFound);
    public static readonly Error SenseNotFound = new("WordSense.NotFound", "Không tìm thấy nghĩa của từ.", ErrorType.NotFound);
    public static readonly Error ExampleNotFound = new("WordExample.NotFound", "Không tìm thấy câu ví dụ.", ErrorType.NotFound);
    public static readonly Error FormNotFound = new("WordForm.NotFound", "Không tìm thấy dạng từ.", ErrorType.NotFound);
    public static readonly Error PronunciationNotFound = new("WordPronunciation.NotFound", "Không tìm thấy phát âm.", ErrorType.NotFound);
    public static readonly Error RelationNotFound = new("WordRelation.NotFound", "Không tìm thấy quan hệ từ.", ErrorType.NotFound);
    public static readonly Error WordTopicNotAssigned = new("WordTopic.NotAssigned", "Từ chưa được gán chủ đề này.", ErrorType.NotFound);

    public static readonly Error WordDuplicate =
        new("Word.Duplicate", "Từ này đã có trong sổ từ vựng của bạn.", ErrorType.Conflict);
    public static readonly Error BaseFormExists =
        new("WordForm.BaseExists", "Từ này đã có form Base.", ErrorType.Conflict);
    public static readonly Error RelationDuplicate =
        new("WordRelation.Duplicate", "Quan hệ này đã tồn tại.", ErrorType.Conflict);

    public static readonly Error TopicDuplicate =
        new("Topic.Duplicate", "Chủ đề này đã tồn tại.", ErrorType.Conflict);
    public static readonly Error TopicSystemReadOnly =
        new("Topic.SystemReadOnly", "Không thể sửa hoặc xóa chủ đề của hệ thống.", ErrorType.Forbidden);

    public static Error TopicNotFound(IEnumerable<Guid> ids) =>
        new("Topic.NotFound", $"Không tìm thấy chủ đề: {string.Join(", ", ids)}.", ErrorType.NotFound);
}

internal static class VocabularyMappings
{
    public static WordSummaryDto ToSummaryDto(Word x)
    {
        var senses = x.Senses.OrderBy(s => s.SenseOrder).ToArray();
        return new(
            x.Id, x.Text, x.Slug, x.Note, x.Popularity, x.IsLearned,
            senses.Select(s => s.PartOfSpeech).Distinct().ToArray(),
            senses.Select(s => s.VietnameseMeaning).ToArray(),
            x.CreatedAt, x.UpdatedAt);
    }

    public static WordDetailDto ToDetailDto(Word x, IReadOnlyCollection<TopicDto> topics, IReadOnlyCollection<WordRelationDto> relations)
        => new(
            x.Id, x.Text, x.Slug, x.Note, x.Popularity, x.IsLearned, x.CreatedAt, x.UpdatedAt,
            x.Senses.OrderBy(s => s.SenseOrder).ThenBy(s => s.CreatedAt).Select(ToDto).ToArray(),
            x.Forms.OrderBy(f => FormTypeOrder(f.FormType)).ThenBy(f => f.CreatedAt).Select(ToDto).ToArray(),
            topics,
            relations);

    public static WordSenseDto ToDto(WordSense x)
        => new(x.Id, x.WordId, x.PartOfSpeech, x.VietnameseMeaning, x.EnglishDefinition, x.SenseOrder, x.Note,
            x.Examples.OrderBy(e => e.CreatedAt).Select(ToDto).ToArray());

    public static WordExampleDto ToDto(WordExample x)
        => new(x.Id, x.WordSenseId, x.EnglishText, x.VietnameseText, x.Note);

    public static WordFormDto ToDto(WordForm x)
        => new(x.Id, x.WordId, x.FormType, x.FormText, x.Note,
            x.Pronunciations.OrderBy(p => p.Accent).ThenBy(p => p.CreatedAt).Select(ToDto).ToArray());

    public static WordPronunciationDto ToDto(WordPronunciation x)
        => new(x.Id, x.WordFormId, x.Accent, x.Ipa, x.AudioUrl, x.AudioSource);

    public static TopicDto ToDto(Topic x) => new(x.Id, x.Name, x.Slug, x.Description, x.IsSystem);

    public static WordRelationDto ToDto(WordRelation x, Guid viewingWordId, string relatedWordText)
        => new(x.Id, x.RelationType, x.GetOtherWordId(viewingWordId), relatedWordText, x.SourceWordId == viewingWordId, x.Note);

    private static int FormTypeOrder(string formType)
    {
        var index = WordFormType.All.ToList().IndexOf(formType);
        return index < 0 ? int.MaxValue : index;
    }
}

internal static class WordDetailLoader
{
    /// <summary>Tải chi tiết Word thuộc userId, kèm Topics và Relations (bỏ qua quan hệ tới từ đã xóa).</summary>
    public static async Task<Result<WordDetailDto>> LoadAsync(
        IWordRepository words,
        IUnitOfWork unitOfWork,
        IPronunciationAudioLookup audio,
        Guid wordId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var word = await words.GetOwnedDetailAsync(wordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        var topics = word.WordTopics
            .Select(x => x.Topic)
            .OrderBy(x => x.Name)
            .Select(VocabularyMappings.ToDto)
            .ToArray();

        var relations = await unitOfWork.Repository<WordRelation>()
            .FindAsync(x => x.SourceWordId == wordId || x.TargetWordId == wordId, cancellationToken);

        var relatedIds = relations.Select(x => x.GetOtherWordId(wordId)).ToHashSet();
        var relatedWords = relatedIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await words.FindAsync(x => relatedIds.Contains(x.Id) && x.UserId == userId, cancellationToken))
                .ToDictionary(x => x.Id, x => x.Text);

        var relationDtos = relations
            .Where(x => relatedWords.ContainsKey(x.GetOtherWordId(wordId)))
            .OrderBy(x => x.RelationType)
            .ThenBy(x => relatedWords[x.GetOtherWordId(wordId)])
            .Select(x => VocabularyMappings.ToDto(x, wordId, relatedWords[x.GetOtherWordId(wordId)]))
            .ToArray();

        var detail = VocabularyMappings.ToDetailDto(word, topics, relationDtos);
        return detail with { Forms = await audio.WithSharedAudioAsync(detail.Forms, cancellationToken) };
    }
}
