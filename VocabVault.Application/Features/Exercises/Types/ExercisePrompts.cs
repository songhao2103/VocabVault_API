using VocabVault.Application.Features.AiAssistant.Handlers;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.Exercises.Types;

/// <summary>Schema JSON mà AI phải trả về khi viết câu.</summary>
internal sealed record AiSentencesDto(IReadOnlyList<AiSentenceDto> Sentences);

internal sealed record AiSentenceDto(int Id, string Sentence, string Translation);

internal static class ExercisePrompts
{
    public static string WriteSentencesSystem() => $"""
        {AiAssistantPrompts.CommonRules}
        Task: write one English practice sentence for each vocabulary item, used in a fill-in-the-blank or translation exercise.
        Field rules:
        - sentences: exactly one item per input item; id echoes the id of the input item.
        - sentence: a natural English sentence of 6 to 18 words using the word with exactly the given meaning and part of speech.
          It must contain exactly one of the strings in allowedForms, exactly once, spelled exactly as given.
          The context must be specific enough that a learner can infer the word when it is hidden.
          Use simple vocabulary for the rest of the sentence.
        - translation: a natural Vietnamese translation of the sentence.
        """;

    public static string WriteSentencesUser(IReadOnlyList<(Word Word, WordSense Sense)> items) =>
        AiAssistantPrompts.ToJson(new
        {
            items = items.Select((x, index) => new
            {
                id = index + 1,
                word = x.Word.Text,
                partOfSpeech = x.Sense.PartOfSpeech,
                meaning = x.Sense.VietnameseMeaning,
                allowedForms = ExerciseText.AllForms(x.Word)
            })
        });

    private const string FeedbackRules = """
        - correctedAnswer: the corrected, natural English sentence (the original one if nothing is wrong).
        - issues: every real problem (empty array if none). original is the exact wrong fragment, suggestion is the fix,
          explanation is in Vietnamese.
        - comment: short encouraging overall comment in Vietnamese.
        Ignore missing final punctuation and capitalisation. Do not mark something wrong only because of style.
        """;

    public static string GradeSentenceSystem() => $"""
        {AiAssistantPrompts.CommonRules}
        Task: grade an English sentence that a learner wrote to practise a given word.
        Field rules:
        - grammarCorrect: true only if there is no grammar or spelling error.
        - meaningCorrect: true only if it is a complete sentence that makes sense.
        - wordUsedCorrectly: true only if the sentence contains the word (any inflected form is fine) and uses it with
          the given meaning and part of speech.
        {FeedbackRules}
        """;

    public static string GradeSentenceUser(MakeSentenceContent content, string answer) =>
        AiAssistantPrompts.ToJson(new
        {
            word = content.Word,
            partOfSpeech = content.PartOfSpeech,
            meaning = content.Meaning,
            learnerSentence = answer
        });

    public static string GradeTranslationSystem() => $"""
        {AiAssistantPrompts.CommonRules}
        Task: grade a learner's English translation of a Vietnamese sentence.
        sampleTranslation is only one possible answer: accept every translation with the same meaning.
        Field rules:
        - grammarCorrect: true only if there is no grammar or spelling error.
        - meaningCorrect: true if the translation conveys the meaning of the Vietnamese sentence.
        - wordUsedCorrectly: true only if the translation contains requiredWord (any inflected form is fine) used with
          the given meaning.
        {FeedbackRules}
        """;

    public static string GradeTranslationUser(TranslateSentenceContent content, string sampleTranslation, string answer) =>
        AiAssistantPrompts.ToJson(new
        {
            vietnameseSentence = content.VietnameseText,
            requiredWord = content.RequiredWord,
            meaning = content.Meaning,
            sampleTranslation,
            learnerTranslation = answer
        });
}
