using FluentValidation;

namespace TixHub.Application.Orders.Commands.CreateReservation;

public sealed class CreateReservationCommandValidator : AbstractValidator<CreateReservationCommand>
{
    private const int MaxSeats = 6; // BR-3

    public CreateReservationCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.SeatIds)
            .NotEmpty().WithMessage("At least one seat must be selected.")
            .Must(s => s.Count <= MaxSeats)
            .WithMessage($"Cannot reserve more than {MaxSeats} seats at once.")
            .Must(s => s.Distinct().Count() == s.Count)
            .WithMessage("Duplicate seat IDs are not allowed.");
    }
}
