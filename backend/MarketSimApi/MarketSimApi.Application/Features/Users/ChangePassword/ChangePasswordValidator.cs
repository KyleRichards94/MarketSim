using FluentValidation;
using MarketSimApi.Application.Common.Validation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.ChangePassword
{
    public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordInputPort>
    {
        public ChangePasswordValidator()
        {

            _ = RuleFor(x => x.CurrentPassword)
                .Password();

            _ = RuleFor(x => x.NewPassword)
                .Password();
        }
    }
}
