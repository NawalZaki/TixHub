using FluentValidation;

namespace TixHub.Application.GateCheckIn.Commands.ScanTicket;

public sealed class ScanTicketCommandValidator : AbstractValidator<ScanTicketCommand>
{
    public ScanTicketCommandValidator()
    {
        RuleFor(x => x.GateStaffId).NotEmpty();
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.GateId).NotEmpty();
        RuleFor(x => x.TicketCode)
            .NotEmpty()
            .MaximumLength(100);
    }
}
