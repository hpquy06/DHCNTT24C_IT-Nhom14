namespace LabDesk.Application.DTOs;

public record CreateTicketRequest(
    int ComputerId,
    string Title,
    string Description,
    string Priority = "Normal" // Low, Normal, Urgent
);

public record UpdateTicketStatusRequest(
    string Status,      // Assigned, InProgress, Resolved, Closed
    string? Note,
    int? TechnicianId
);

public record TicketResponse(
    int Id,
    string Title,
    string Description,
    string Priority,
    string Status,
    int ComputerId,
    int ReporterId,
    int? TechnicianId,
    DateTime CreatedAt,
    DateTime Deadline,
    DateTime? ResolvedAt,
    bool IsOverdue
);