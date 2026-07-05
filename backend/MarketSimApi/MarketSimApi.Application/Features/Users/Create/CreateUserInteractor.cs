using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Create;

public sealed class CreateUserInteractor(IUserRepository userRepository, IPasswordHasher passwordHasher, IDateTime dateTime) : IRequestHandler<CreateUserInputPort, Result>
{
    #region - - - Fields - - -

    private readonly IUserRepository UserRepository = userRepository;
    private readonly IPasswordHasher PasswordHasher = passwordHasher;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error UserExists = Error.Conflict("user.user_already_exists", "User with provided Username or Email already exists.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(CreateUserInputPort request, CancellationToken cancellationToken)
    {
        if (await this.UserRepository.DoesUserExistAsync(request.UserName, request.Email, cancellationToken))
            return Result.Failure(UserExists);

        var _User = new User()
        {
            ID = Guid.NewGuid(),
            UserName = request.UserName,
            Email = request.Email,
            PasswordHash = this.PasswordHasher.Hash(request.Password),
            Created = this.DateTime.UtcNow(),
        };
        await this.UserRepository.CreateUserAsync(_User, cancellationToken);

        return Result.Success();
    }

    #endregion
}
