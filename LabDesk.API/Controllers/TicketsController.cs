using System.Security.Claims;
using LabDesk.Application.DTOs;
using LabDesk.Domain.Entities;
using LabDesk.Domain.Enums;
using LabDesk.Domain.Exceptions;
using LabDesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LabDesk.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly LabDeskDbContext _context;

    public TicketsController(LabDeskDbContext context)
    {
        _context = context;
    }

    // 1. Lấy danh sách Ticket (Admin/Technician thấy hết, Reporter chỉ thấy của mình)
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = User.FindFirstValue(ClaimTypes.Role);

        var query = _context.RepairTickets.AsQueryable();

        if (role == UserRole.Reporter.ToString() && int.TryParse(userIdClaim, out var reporterId))
        {
            query = query.Where(t => t.ReporterId == reporterId);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TicketStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(t => t.Status == parsedStatus);
        }

        var tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketResponse(
                t.Id,
                t.Title,
                t.Description,
                t.Priority.ToString(),
                t.Status.ToString(),
                t.ComputerId,
                t.ReporterId,
                t.TechnicianId,
                t.CreatedAt,
                t.Deadline,
                t.ResolvedAt,
                t.IsOverdue
            ))
            .ToListAsync();

        return Ok(tickets);
    }

    // 2. Tạo phiếu báo hỏng mới
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var reporterId))
            return Unauthorized("Không xác định được người dùng.");

        var computerExists = await _context.Computers.AnyAsync(c => c.Id == request.ComputerId);
        if (!computerExists)
            return NotFound(new { message = "Không tìm thấy máy tính." });

        if (!Enum.TryParse<TicketPriority>(request.Priority, true, out var priority))
            return BadRequest(new { message = "Priority không hợp lệ." });

        try
        {
            var ticket = new RepairTicket(
                request.Title,
                request.Description,
                priority,
                request.ComputerId,
                reporterId
            );

            _context.RepairTickets.Add(ticket);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAll), new { id = ticket.Id }, new
            {
                ticket.Id,
                ticket.Title,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                ticket.CreatedAt,
                ticket.Deadline
            });
        }
        catch (BusinessRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // 3. Cập nhật trạng thái xử lý (Chỉ Admin và Technician được phép)
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,Technician")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateTicketStatusRequest request)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var ticket = await _context.RepairTickets
            .Include(t => t.Histories)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket == null)
            return NotFound(new { message = "Không tìm thấy phiếu báo hỏng." });

        if (!Enum.TryParse<TicketStatus>(request.Status, true, out var newStatus))
            return BadRequest(new { message = "Trạng thái không hợp lệ." });

        try
        {
            var oldStatus = ticket.Status;
            var note = request.Note ?? $"Chuyển trạng thái từ {oldStatus} sang {newStatus}";

            // Nếu chuyển sang Assigned mà không truyền TechnicianId thì gán chính người thao tác
            var technicianId = request.TechnicianId ?? (newStatus == TicketStatus.Assigned ? userId : null);

            ticket.TransitionTo(newStatus, userId, note, technicianId);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                ticket.Id,
                OldStatus = oldStatus.ToString(),
                NewStatus = ticket.Status.ToString(),
                ticket.TechnicianId,
                ticket.ResolvedAt,
                ticket.IsOverdue
            });
        }
        catch (BusinessRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}