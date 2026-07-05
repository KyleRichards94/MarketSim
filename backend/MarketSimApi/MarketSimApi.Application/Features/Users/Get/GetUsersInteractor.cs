using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Get;

public sealed class GetUsersInteractor(IUserRepository userRepository) : IRequestHandler<GetUsersInputPort, Result<GetUsersResponse>>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;

    #endregion

    #region - - - Methods - - -

    private static Error NoUsersError(string args) => Error.NotFound("users.users_not_found", args);

    public async Task<Result<GetUsersResponse>> Handle(GetUsersInputPort request, CancellationToken cancellationToken)
    {
        var IDs = request.IDs ?? new List<Guid>();

        if (request.ID.HasValue)
            IDs.Add(request.ID.Value);

        IEnumerable<User> _Users = default!;
        if (IDs.Any())
            _Users = await this.UserRepository.FindByIDsAsync(IDs, cancellationToken);
        else
            _Users = await this.UserRepository.AllUsersAsync(cancellationToken);

        if (!_Users.Any())
            return NoUsersError($"Users with IDs, [{String.Join(", ", IDs)}] yeilded no results");

        List<GetUserResponseBody> _ResponseBody = new();
        foreach (User user in _Users)
            _ResponseBody.Add(new(user.UserName, user.Email, user.Created, user.LastUpdated, user.Roles.Select(c => c.Name).ToList()));

        return new GetUsersResponse(_ResponseBody);
    }

    #endregion
}
