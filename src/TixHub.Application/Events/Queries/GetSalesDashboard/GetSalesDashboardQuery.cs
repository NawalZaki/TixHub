using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetSalesDashboard;

/// <summary>US-12.1 + US-12.2: Organizer sees tickets sold, revenue by category and per day.</summary>
public sealed record GetSalesDashboardQuery(Guid OrganizerId, Guid EventId)
    : IRequest<Result<SalesDashboardResponse>>;

public sealed record CategorySales(string CategoryName, int TicketsSold, decimal Revenue);
public sealed record DailySales(DateOnly Date, int TicketsSold, decimal Revenue);

public sealed record SalesDashboardResponse(
    Guid EventId,
    string EventTitle,
    int TotalTicketsSold,
    decimal TotalRevenue,
    IReadOnlyList<CategorySales> ByCategory,
    IReadOnlyList<DailySales> ByDay);
