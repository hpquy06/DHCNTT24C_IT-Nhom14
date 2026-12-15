using LabDesk.Domain.Enums;

namespace LabDesk.Domain.Entities;

public class TicketHistory
{
    public int Id { get; private set; }
    public int RepairTicketId { get; private set; } // EF Core tự gán
    public TicketStatus FromStatus { get; private set; }
    public TicketStatus ToStatus { get; private set; }
    public string Note { get; private set; } = "";
    public int ChangedByUserId { get; private set; }
    public DateTime ChangedAt { get; private set; }

    private TicketHistory() { }

    internal TicketHistory(TicketStatus from, TicketStatus to, string note, int userId)
    {
        FromStatus = from;
        ToStatus = to;
        Note = note;
        ChangedByUserId = userId;
        ChangedAt = DateTime.UtcNow;
    }
}