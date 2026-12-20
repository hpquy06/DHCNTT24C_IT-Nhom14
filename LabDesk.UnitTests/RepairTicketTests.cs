using System.Reflection;
using LabDesk.Domain.Entities;
using LabDesk.Domain.Enums;
using LabDesk.Domain.Exceptions;

namespace LabDesk.UnitTests;

public class RepairTicketTests
{
    private const int AdminId = 1;
    private const int TechnicianId = 20;
    private const int OtherUserId = 99;

    private static RepairTicket NewTicket() =>
        new("Broken mouse", "No signal", TicketPriority.Urgent, 1, 10);

    private static void Advance(RepairTicket ticket, TicketStatus next)
    {
        var userId = next is TicketStatus.InProgress or TicketStatus.Resolved
            ? TechnicianId
            : AdminId;
        int? technician = next == TicketStatus.Assigned ? TechnicianId : null;

        ticket.TransitionTo(next, userId, $"to {next}", technician);
    }

    private static RepairTicket TicketAt(TicketStatus target)
    {
        var ticket = NewTicket();
        var path = new[]
        {
            TicketStatus.Assigned, TicketStatus.InProgress,
            TicketStatus.Resolved, TicketStatus.Closed
        };

        foreach (var step in path)
        {
            if (ticket.Status == target) break;
            Advance(ticket, step);
        }
        return ticket;
    }

    private static void SetDeadline(RepairTicket ticket, DateTime deadline) =>
        typeof(RepairTicket)
            .GetProperty(nameof(RepairTicket.Deadline),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(ticket, deadline);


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


    [Fact]
    public void Full_workflow_pending_to_closed_succeeds()
    {
        var ticket = NewTicket();
        Assert.Equal(TicketStatus.Pending, ticket.Status);

        ticket.TransitionTo(TicketStatus.Assigned, AdminId, "Assign", TechnicianId);
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
        Assert.Equal(TechnicianId, ticket.TechnicianId);

        ticket.TransitionTo(TicketStatus.InProgress, TechnicianId, "Start");
        Assert.Equal(TicketStatus.InProgress, ticket.Status);

        ticket.TransitionTo(TicketStatus.Resolved, TechnicianId, "Fixed");
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.NotNull(ticket.ResolvedAt);

        ticket.TransitionTo(TicketStatus.Closed, AdminId, "Confirmed");
        Assert.Equal(TicketStatus.Closed, ticket.Status);
    }

    [Fact]
    public void Full_workflow_records_one_history_entry_per_transition()
    {
        var ticket = TicketAt(TicketStatus.Closed);

        var histories = ticket.Histories.ToList();
        Assert.Equal(4, histories.Count);

        Assert.Equal(
            new[]
            {
                (TicketStatus.Pending, TicketStatus.Assigned),
                (TicketStatus.Assigned, TicketStatus.InProgress),
                (TicketStatus.InProgress, TicketStatus.Resolved),
                (TicketStatus.Resolved, TicketStatus.Closed)
            },
            histories.Select(h => (h.FromStatus, h.ToStatus)).ToArray());
    }

    [Fact]
    public void History_stores_note_and_user_who_made_the_change()
    {
        var ticket = NewTicket();

        ticket.TransitionTo(TicketStatus.Assigned, AdminId, "Assign to Tech A", TechnicianId);

        var history = Assert.Single(ticket.Histories);
        Assert.Equal("Assign to Tech A", history.Note);
        Assert.Equal(AdminId, history.ChangedByUserId);
    }

    public static IEnumerable<object[]> InvalidTransitions()
    {
        var valid = new HashSet<(TicketStatus, TicketStatus)>
        {
            (TicketStatus.Pending, TicketStatus.Assigned),
            (TicketStatus.Assigned, TicketStatus.InProgress),
            (TicketStatus.InProgress, TicketStatus.Resolved),
            (TicketStatus.Resolved, TicketStatus.Closed)
        };

        foreach (var from in Enum.GetValues<TicketStatus>())
            foreach (var to in Enum.GetValues<TicketStatus>())
                if (!valid.Contains((from, to)))
                    yield return new object[] { from, to };
    }

    [Theory]
    [MemberData(nameof(InvalidTransitions))]
    public void Invalid_transition_is_rejected_and_ticket_is_unchanged(
        TicketStatus from, TicketStatus to)
    {
        var ticket = TicketAt(from);
        var historyBefore = ticket.Histories.Count;

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(to, TechnicianId, "Invalid", TechnicianId));

        Assert.Equal(from, ticket.Status);
        Assert.Equal(historyBefore, ticket.Histories.Count);
    }

    [Fact]
    public void Closed_ticket_is_final()
    {
        var ticket = TicketAt(TicketStatus.Closed);

        foreach (var status in Enum.GetValues<TicketStatus>())
        {
            Assert.Throws<BusinessRuleException>(() =>
                ticket.TransitionTo(status, AdminId, "Reopen?", TechnicianId));
        }
        Assert.Equal(TicketStatus.Closed, ticket.Status);
    }


    [Fact]
    public void Assign_without_technician_is_rejected()
    {
        var ticket = NewTicket();

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(TicketStatus.Assigned, AdminId, "Assign"));
    }

    [Fact]
    public void Assign_without_technician_leaves_ticket_unchanged()
    {
        var ticket = NewTicket();

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(TicketStatus.Assigned, AdminId, "Assign"));

        Assert.Equal(TicketStatus.Pending, ticket.Status);
        Assert.Null(ticket.TechnicianId);
        Assert.Empty(ticket.Histories);
    }

    [Fact]
    public void Only_assigned_technician_can_resolve()
    {
        var ticket = TicketAt(TicketStatus.InProgress);

        Assert.Throws<BusinessRuleException>(() =>
            ticket.TransitionTo(TicketStatus.Resolved, OtherUserId, "Fixed"));

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Title_is_required()
    {
        Assert.Throws<BusinessRuleException>(() =>
            new RepairTicket("  ", "desc", TicketPriority.Low, 1, 10));
    }


    [Theory]
    [InlineData(TicketPriority.Urgent, 4)]
    [InlineData(TicketPriority.Normal, 24)]
    [InlineData(TicketPriority.Low, 48)]
    public void Deadline_depends_on_priority(TicketPriority priority, int expectedHours)
    {
        var ticket = new RepairTicket("Title", "desc", priority, 1, 10);

        Assert.Equal(TimeSpan.FromHours(expectedHours), ticket.Deadline - ticket.CreatedAt);
    }

    [Fact]
    public void Ticket_before_deadline_is_not_overdue()
    {
        var ticket = NewTicket();

        ticket.CheckAndMarkOverdue(ticket.Deadline.AddMinutes(-1));

        Assert.False(ticket.IsOverdue);
    }

    [Fact]
    public void Ticket_exactly_at_deadline_is_not_overdue()
    {
        var ticket = NewTicket();

        ticket.CheckAndMarkOverdue(ticket.Deadline);

        Assert.False(ticket.IsOverdue);
    }

    [Fact]
    public void Overdue_flag_stays_true_once_set()
    {
        var ticket = NewTicket();
        ticket.CheckAndMarkOverdue(ticket.Deadline.AddHours(1));

        ticket.CheckAndMarkOverdue(ticket.Deadline.AddHours(-1));

        Assert.True(ticket.IsOverdue);
    }

    [Theory]
    [InlineData(TicketStatus.Resolved)]
    [InlineData(TicketStatus.Closed)]
    public void Finished_ticket_is_never_marked_overdue(TicketStatus finished)
    {
        var ticket = TicketAt(finished);

        ticket.CheckAndMarkOverdue(ticket.Deadline.AddDays(10));

        Assert.False(ticket.IsOverdue);
    }

    [Fact]
    public void Resolving_after_deadline_marks_ticket_overdue()
    {
        var ticket = TicketAt(TicketStatus.InProgress);
        SetDeadline(ticket, DateTime.UtcNow.AddHours(-1));

        ticket.TransitionTo(TicketStatus.Resolved, TechnicianId, "Fixed late");

        Assert.True(ticket.IsOverdue);
    }

    [Fact]
    public void Resolving_before_deadline_does_not_mark_ticket_overdue()
    {
        var ticket = TicketAt(TicketStatus.InProgress);

        ticket.TransitionTo(TicketStatus.Resolved, TechnicianId, "Fixed on time");

        Assert.False(ticket.IsOverdue);
    }
}