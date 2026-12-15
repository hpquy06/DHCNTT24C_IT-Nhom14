using LabDesk.Domain.Enums;
using LabDesk.Domain.Exceptions;

namespace LabDesk.Domain.Entities;

public class RepairTicket
{
    private readonly List<TicketHistory> _histories = new();
    public IReadOnlyCollection<TicketHistory> Histories => _histories.AsReadOnly();

    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime Deadline { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public bool IsOverdue { get; private set; }
    public int ComputerId { get; private set; }
    public int ReporterId { get; private set; }
    public int? TechnicianId { get; private set; }

    private RepairTicket() { }

    public RepairTicket(string title, string description,
        TicketPriority priority, int computerId, int reporterId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleException("Title is required.");

        Title = title;
        Description = description;
        Priority = priority;
        ComputerId = computerId;
        ReporterId = reporterId;
        Status = TicketStatus.Pending;
        CreatedAt = DateTime.UtcNow;

        var hours = priority switch
        {
            TicketPriority.Urgent => 4,
            TicketPriority.Low => 48,
            _ => 24
        };
        Deadline = CreatedAt.AddHours(hours);
    }

    public void TransitionTo(TicketStatus next, int userId,
        string note, int? technicianId = null)
    {
        var isValid = (Status, next) switch
        {
            (TicketStatus.Pending, TicketStatus.Assigned) => true,
            (TicketStatus.Assigned, TicketStatus.InProgress) => true,
            (TicketStatus.InProgress, TicketStatus.Resolved) => true,
            (TicketStatus.Resolved, TicketStatus.Closed) => true,
            _ => false
        };
        if (!isValid)
            throw new BusinessRuleException($"Cannot change {Status} to {next}.");

        if (next == TicketStatus.Assigned)
        {
            if (technicianId is null)
                throw new BusinessRuleException("Technician is required.");
            TechnicianId = technicianId;
        }

        if ((next == TicketStatus.InProgress || next == TicketStatus.Resolved)
            && userId != TechnicianId)
            throw new BusinessRuleException("Only the assigned technician can do this.");

        var now = DateTime.UtcNow;
        CheckAndMarkOverdue(now);
        if (next == TicketStatus.Resolved)
            ResolvedAt = now;

        _histories.Add(new TicketHistory(Status, next, note, userId));
        Status = next;
    }

    public void CheckAndMarkOverdue(DateTime now)
    {
        if (Status != TicketStatus.Resolved && Status != TicketStatus.Closed
            && now > Deadline)
            IsOverdue = true;
    }
}