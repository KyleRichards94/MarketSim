using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Features.Users.Create;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.ChangePassword
{

    public sealed class ChangePasswordInteractor(IPasswordHasher passwordHasher, IUserRepository userRepository, IDateTime dateTime, IMarketSimDbContext marketSimDbContext) : IRequestHandler<ChangePasswordInputPort, Result>
    {

        public async Task<Result> Handle(ChangePasswordInputPort request, CancellationToken cancellationToken)
        {
            var _User = await userRepository.FindByIDAsync(request.UserId, cancellationToken);

            if (_User == null)
                return Result.Failure(new Error(ErrorType.NotFound, "marketsim_change_password", "User does not exist"));

            if(passwordHasher.Verify(request.CurrentPassword, _User.PasswordHash ?? string.Empty))
            {
                _User.PasswordHash = passwordHasher.Hash(request.NewPassword);
                _User.LastUpdated = dateTime.UtcNow();
                await marketSimDbContext.SaveChangesAsync();

                return Result.Success();    
            }

            return Result.Failure(new Error(ErrorType.Unauthorized, "marketsim_change_password", "password is incorrect"));
        }

    }

}
