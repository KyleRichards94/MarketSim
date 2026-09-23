using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.UserProtfolios.Update;

public class UpdateUserPortfolioInteractor(IProfileRepository profileRepository) : IRequestHandler<UpdateUserPortfolioInputPort, Result>
{

    #region - - - Fields - - -

    private static Error ProfileNotFoundError(string args) => Error.NotFound("profile.profile_not_found", args);

    #endregion

    #region - - - Methods - - - 

    public async Task<Result> Handle(UpdateUserPortfolioInputPort request, CancellationToken cancellationToken)
    {
        var _Profile = await profileRepository.GetProfileByUserIdAsync(request.UserID, cancellationToken);

        if(_Profile is null)
            return Result.Failure(ProfileNotFoundError($"User with ID, [{request.UserID}] yeilded no results"));

        if(request.FirstName is not null)
           _Profile.FirstName = request.FirstName;
        if(request.LastName is not null)
            _Profile.LastName = request.LastName;
        if(request.Bio is not null)
            _Profile.Bio = request.Bio;

        await profileRepository.UpdateProfileAsync(_Profile, cancellationToken);

        return Result.Success();
    }

    #endregion
   
}