using FluentValidation;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed class UpdateSessionDefinitionValidator : AbstractValidator<UpdateSessionDefinitionInputPort>
{
    public UpdateSessionDefinitionValidator()
    {
        RuleFor(inputPort => inputPort.ID).NotEmpty();
        RuleFor(inputPort => inputPort.Definition).SetValidator(new UpsertSessionDefinitionValidator());
    }
}
