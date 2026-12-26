using MediatR;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Vocabulary.Commands;

public sealed record CreateWordCommand(
    string Text,
    string? Note,
    IReadOnlyCollection<CreateWordSenseInput>? Senses,
    IReadOnlyCollection<CreateWordFormInput>? Forms,
    IReadOnlyCollection<Guid>? TopicIds,
    int? Popularity = null) : IRequest<Result<WordDetailDto>>;

public sealed record UpdateWordCommand(Guid WordId, string Text, string? Note, int? Popularity = null)
    : IRequest<Result<WordDetailDto>>;
public sealed record SetWordLearnedCommand(Guid WordId, bool IsLearned) : IRequest<Result<bool>>;
public sealed record DeleteWordCommand(Guid WordId) : IRequest<Result<bool>>;

public sealed record AddWordRelationCommand(Guid WordId, Guid TargetWordId, string RelationType, string? Note)
    : IRequest<Result<WordRelationDto>>;
public sealed record RemoveWordRelationCommand(Guid WordId, Guid RelationId) : IRequest<Result<bool>>;

public sealed record AssignWordTopicsCommand(Guid WordId, IReadOnlyCollection<Guid> TopicIds)
    : IRequest<Result<IReadOnlyCollection<TopicDto>>>;
public sealed record RemoveWordTopicCommand(Guid WordId, Guid TopicId) : IRequest<Result<bool>>;
