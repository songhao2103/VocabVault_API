using MediatR;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Vocabulary.Commands;

public sealed record CreateTopicCommand(string Name, string? Description) : IRequest<Result<TopicDto>>;
public sealed record UpdateTopicCommand(Guid TopicId, string Name, string? Description) : IRequest<Result<TopicDto>>;
public sealed record DeleteTopicCommand(Guid TopicId) : IRequest<Result<bool>>;
