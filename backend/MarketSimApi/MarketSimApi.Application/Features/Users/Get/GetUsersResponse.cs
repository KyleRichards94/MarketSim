using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.Get
{
    public sealed record GetUsersResponse(List<GetUserResponseBody> users);

    public sealed record GetUserResponseBody(string username, string email, DateTime createdOn, DateTime lastUpdated, List<string> roles);

}
