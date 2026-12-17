using MediatR;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Venues;

namespace TixHub.Application.Venues.Commands.CreateVenue;

public sealed class CreateVenueCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateVenueCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateVenueCommand request, CancellationToken ct)
    {
        var result = Venue.Create(request.OrganizerId, request.Name, request.Address,
            request.City, request.Capacity);

        if (result.IsFailure) return Result.Failure<Guid>(result.Error);

        db.Venues.Add(result.Value);
        await db.SaveChangesAsync(ct);
        return result.Value.Id;
    }
}
