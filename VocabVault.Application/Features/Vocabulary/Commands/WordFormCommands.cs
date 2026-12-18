using MediatR;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Vocabulary.Commands;

public sealed record AddWordFormCommand(Guid WordId, string FormType, string FormText, string? Note)
    : IRequest<Result<WordFormDto>>;
public sealed record UpdateWordFormCommand(Guid FormId, string FormType, string FormText, string? Note)
    : IRequest<Result<WordFormDto>>;
public sealed record DeleteWordFormCommand(Guid FormId) : IRequest<Result<bool>>;

public sealed record AddWordPronunciationCommand(Guid FormId, string Accent, string Ipa, string? AudioUrl, string? AudioSource)
    : IRequest<Result<WordPronunciationDto>>;
public sealed record UpdateWordPronunciationCommand(Guid PronunciationId, string Accent, string Ipa, string? AudioUrl, string? AudioSource)
    : IRequest<Result<WordPronunciationDto>>;
public sealed record DeleteWordPronunciationCommand(Guid PronunciationId) : IRequest<Result<bool>>;
