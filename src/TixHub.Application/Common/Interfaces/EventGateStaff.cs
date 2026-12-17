namespace TixHub.Application.Common.Interfaces;

/// <summary>Read model for Event ↔ GateStaff assignment join table.</summary>
public sealed class EventGateStaff
{
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
}
