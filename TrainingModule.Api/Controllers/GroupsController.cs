using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingModule.Core.Services;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;

namespace TrainingModule.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GroupsController : ControllerBase
{
    private readonly TrainingDbContext _context;
    private readonly IGroupMatchingService _matchingService;

    public GroupsController(TrainingDbContext context, IGroupMatchingService matchingService)
    {
        _context = context;
        _matchingService = matchingService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TrainingGroup>>> GetAll()
        => Ok(await _context.TrainingGroups.Include(g => g.Course).ToListAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<TrainingGroup>> Get(int id)
    {
        var g = await _context.TrainingGroups
            .Include(x => x.Course)
            .Include(x => x.Enrollments).ThenInclude(e => e.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        return g == null ? NotFound() : Ok(g);
    }

    [HttpPost]
    public async Task<ActionResult<TrainingGroup>> Create(TrainingGroup group)
    {
        if (string.IsNullOrWhiteSpace(group.Name))
            return BadRequest(new { message = "Название обязательно" });
        group.CreatedAt = DateTime.UtcNow;
        _context.TrainingGroups.Add(group);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = group.Id }, group);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var g = await _context.TrainingGroups.FindAsync(id);
        if (g == null) return NotFound();
        _context.TrainingGroups.Remove(g);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id}/candidates")]
    public async Task<ActionResult> Candidates(int id)
    {
        try
        {
            var users = await _matchingService.FindMatchingCandidatesAsync(id);
            return Ok(users.Select(u => new { u.Id, u.FullName, u.Education, u.Profession }));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/auto-match")]
    public async Task<ActionResult> AutoMatch(int id)
    {
        try
        {
            var candidates = await _matchingService.FindMatchingCandidatesAsync(id);
            foreach (var u in candidates)
                _context.Enrollments.Add(new Enrollment
                {
                    UserId = u.Id,
                    GroupId = id,
                    Status = "approved",
                    EnrollmentDate = DateTime.UtcNow
                });
            await _context.SaveChangesAsync();
            return Ok(new { message = $"Зачислено {candidates.Count}", count = candidates.Count });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}