using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.Create
{

    public sealed class CreateUserInteractor(IUserRepository userRepository, IDateTime dateTime) : IRequestHandler<CreateUserInputPort, Result>
    {

        private readonly IUserRepository UserRepository;
        private readonly IDateTime DateTime;

        private static readonly Error UserExists = Error.Unexpected("user.user_already_exists", "User with provided Username or Email already exists.");

        public async Task<Result> Handle(CreateUserInputPort request, CancellationToken cancellationToken)
        {
            if (await this.UserRepository.DoesUserExistAsync(request.UserName, request.Email, cancellationToken))
                return Result.Failure(UserExists);

            var _User = new User()
            {
                ID = Guid.NewGuid(),
                UserName = request.UserName,
                Email = request.Email,
                Created = this.DateTime.UtcNow(),
            };
            await this.UserRepository.CreateUserAsync(_User, cancellationToken);

            return Result.Created(nameof(_User));
        }

    }

}
