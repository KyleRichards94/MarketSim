using FluentValidation;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

public sealed class CreateSessionDefinitionValidator : AbstractValidator<CreateSessionDefinitionInputPort>
{
    public CreateSessionDefinitionValidator()
    {
        RuleFor(inputPort => inputPort.Definition).SetValidator(new UpsertSessionDefinitionValidator());
    }
}
