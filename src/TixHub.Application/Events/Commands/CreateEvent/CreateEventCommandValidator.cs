using FluentValidation;

namespace TixHub.Application.Events.Commands.CreateEvent;

public sealed class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.OrganizerId).NotEmpty();
        RuleFor(x => x.VenueId).NotEmpty();
        RuleFor(x => x.StartsAt).LessThan(x => x.EndsAt)
            .WithMessage("Start time must be before end time.");
        RuleFor(x => x.StartsAt).GreaterThan(DateTime.UtcNow)
            .WithMessage("Event must start in the future.");
    }
}
