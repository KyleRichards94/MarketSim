using FluentValidation;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Common.Validation
{
    public static class EmailRules
    {

        public static IRuleBuilderOptions<T, string> Email<T>(this IRuleBuilder<T, string> ruleBuilder)
        {
            return ruleBuilder
                    .NotEmpty()
                    .Must(IsValidEmail)
                        .WithMessage("Must be a valid Email");
        }

        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;

            var detector = new EmailAddressAttribute();
            return detector.IsValid(email);
        }

    }
}
