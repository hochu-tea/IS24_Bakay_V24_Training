using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;

namespace TrainingModule.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttendanceController : ControllerBase
{
    private readonly TrainingDbContext _context;
    public AttendanceController(TrainingDbContext context) => _context = context;

    [HttpGet("group/{groupId}")]
    public async Task<ActionResult> ByGroup(int groupId)
    {
        var list = await _context.Attendances
            .Include(a => a.Enrollment).ThenInclude(e => e.User)
            .Where(a => a.Enrollment.GroupId == groupId)
            .OrderByDescending(a => a.Date)
            .ToListAsync();
        return Ok(list.Select(a => new { a.Date, a.Status, a.Note, Student = a.Enrollment.User.FullName }));
    }

    [HttpPost]
    public async Task<ActionResult<Attendance>> Mark(Attendance att)
    {
        if (att.EnrollmentId == 0) return BadRequest(new { message = "Укажите EnrollmentId" });
        _context.Attendances.Add(att);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(ByGroup), att);
    }
}