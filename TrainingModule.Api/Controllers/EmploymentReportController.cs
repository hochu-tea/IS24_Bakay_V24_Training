using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingModule.Data;

namespace TrainingModule.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmploymentReportController : ControllerBase
{
    private readonly TrainingDbContext _context;
    public EmploymentReportController(TrainingDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult> Report([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var query = _context.Employments
            .Include(e => e.User)
            .Include(e => e.Group)
            .AsQueryable();

        if (from.HasValue) query = query.Where(e => e.PlannedDate >= from);
        if (to.HasValue) query = query.Where(e => e.PlannedDate <= to);

        var items = await query.ToListAsync();
        var plan = items.Count;
        var fact = items.Count(e => e.Status == "employed");

        return Ok(new
        {
            plan,
            fact,
            percent = plan == 0 ? 0 : Math.Round(100.0 * fact / plan, 2),
            details = items.Select(e => new { e.User.FullName, e.Group.Name, e.Employer, e.Position, e.Status })
        });
    }
}