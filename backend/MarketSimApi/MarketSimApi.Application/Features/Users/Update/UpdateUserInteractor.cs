using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Update;

public sealed class UpdateUserInteractor(IUserRepository userRepository, IDateTime dateTime) : IRequestHandler<UpdateUserInputPort, Result>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error NotFound =
        Error.NotFound("user.not_found", "No user exists with the provided ID.");

    private static readonly Error AlreadyExists =
        Error.Conflict("user.already_exists", "Another user already uses that Username or Email.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(UpdateUserInputPort request, CancellationToken cancellationToken)
    {
        var _User = await this.UserRepository.FindByIDTrackedAsync(request.ID, cancellationToken);

        if (_User is null)
            return Result.Failure(NotFound);

        if (await this.UserRepository.DoesOtherUserExistAsync(request.ID, request.UserName, request.Email, cancellationToken))
            return Result.Failure(AlreadyExists);

        _User.UserName = request.UserName;
        _User.Email = request.Email;

        if (request.FirstName is not null)
            _User.FirstName = request.FirstName;

        if (request.LastName is not null)
            _User.LastName = request.LastName;

        if (request.Bio is not null)
            _User.Bio = request.Bio;

        _User.LastUpdated = this.DateTime.UtcNow();

        await this.UserRepository.UpdateUserAsync(_User, cancellationToken);

        return Result.Success();
    }

    #endregion
}
