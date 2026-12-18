using MediatR;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Vocabulary.Commands;

public sealed record AddWordSenseCommand(
    Guid WordId,
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition,
    int? SenseOrder,
    string? Note) : IRequest<Result<WordSenseDto>>;

public sealed record UpdateWordSenseCommand(
    Guid SenseId,
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition,
    int? SenseOrder,
    string? Note) : IRequest<Result<WordSenseDto>>;

public sealed record DeleteWordSenseCommand(Guid SenseId) : IRequest<Result<bool>>;

public sealed record AddWordExampleCommand(Guid SenseId, string EnglishText, string? VietnameseText, string? Note)
    : IRequest<Result<WordExampleDto>>;
public sealed record UpdateWordExampleCommand(Guid ExampleId, string EnglishText, string? VietnameseText, string? Note)
    : IRequest<Result<WordExampleDto>>;
public sealed record DeleteWordExampleCommand(Guid ExampleId) : IRequest<Result<bool>>;
