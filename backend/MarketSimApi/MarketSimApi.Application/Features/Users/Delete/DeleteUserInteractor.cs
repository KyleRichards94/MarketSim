using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Delete;

public sealed class DeleteUserInteractor(IUserRepository userRepository) : IRequestHandler<DeleteUserInputPort, Result>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;

    private static readonly Error NotFound =
        Error.NotFound("user.not_found", "No user exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(DeleteUserInputPort request, CancellationToken cancellationToken)
    {
        var _User = await this.UserRepository.FindByIDTrackedAsync(request.ID, cancellationToken);

        if (_User is null)
            return Result.Failure(NotFound);

        // TODO(USR-6): guard against deleting the last Admin before going to prod.
        await this.UserRepository.DeleteUserAsync(_User, cancellationToken);

        return Result.Success();
    }

    #endregion
}
