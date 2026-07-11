using MarketSimApi.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.ChangePassword
{

    // this endpoint could be a packet sniffers wet dream. 
    public sealed record ChangePasswordInputPort(Guid UserId, string CurrentPassword, string NewPassword) : IRequest<Result>;
}
