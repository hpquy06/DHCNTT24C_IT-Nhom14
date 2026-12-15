using LabDesk.Domain.Entities;
using LabDesk.Domain.Enums;
using LabDesk.Domain.Exceptions;

namespace LabDesk.UnitTests;

public class RepairTicketTests
{
    private static RepairTicket NewTicket() =>
        new("Broken mouse", "No signal", TicketPriority.Urgent, 1, 10);

    [Fact]
    public void New_ticket_is_pending()
    {
        var ticket = NewTicket();

        Assert.Equal(TicketStatus.Pending, ticket.Status);
    }

    [Fact]
    public void Cannot_skip_from_pending_to_resolved()
    {
        var ticket = NewTicket();

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(TicketStatus.Resolved, 20, "Done"));
    }

    [Fact]
    public void Only_assigned_technician_can_start()
    {
        var ticket = NewTicket();
        ticket.TransitionTo(TicketStatus.Assigned, 1, "Assign", 20);

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(TicketStatus.InProgress, 99, "Start"));
    }

    [Fact]
    public void Ticket_past_deadline_is_overdue()
    {
        var ticket = NewTicket();

        ticket.CheckAndMarkOverdue(ticket.Deadline.AddMinutes(1));

        Assert.True(ticket.IsOverdue);
    }
}