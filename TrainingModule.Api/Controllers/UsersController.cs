using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;

namespace TrainingModule.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly TrainingDbContext _context;

    public UsersController(TrainingDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<User>>> GetAllUsers()
    {
        var users = await _context.Users.ToListAsync();
        return Ok(users);
    }

    [HttpPost]
    public async Task<ActionResult<User>> CreateUser(User user)
    {
        if (string.IsNullOrWhiteSpace(user.FullName))
            return BadRequest(new { message = "ФИО обязательно" });

        if (string.IsNullOrWhiteSpace(user.Email))
            return BadRequest(new { message = "Email обязателен" });

        if (string.IsNullOrWhiteSpace(user.PasswordHash))
            return BadRequest(new { message = "Пароль обязателен" });

        user.RegistrationDate = DateTime.UtcNow;
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound(new { message = $"Пользователь с ID={id} не найден" });
        return Ok(user);
    }
}