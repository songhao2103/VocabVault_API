using MediatR;
using VocabVault.Application.Features.Users.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Users.Queries;

public sealed record GetUsersQuery : IRequest<Result<IReadOnlyCollection<UserDto>>>;
