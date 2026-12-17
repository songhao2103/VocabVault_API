using MediatR;
using VocabVault.Application.Features.Users.Dtos;
using VocabVault.Application.Features.Users.Queries;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Users.Handlers;

internal sealed class GetUsersQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetUsersQuery, Result<IReadOnlyCollection<UserDto>>>
{
    public async Task<Result<IReadOnlyCollection<UserDto>>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var users = await unitOfWork.Repository<User>().GetAllAsync(cancellationToken);

        return users
            .Select(user => new UserDto(
                user.Id,
                user.Email.Value,
                user.PhoneNumber?.Value,
                user.UserName,
                user.Avatar,
                user.IsLocked))
            .ToArray();
    }
}
