using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;

namespace TrainingModule.Api.Controllers;

/// <summary>
/// Контроллер для управления курсами обучения
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly TrainingDbContext _context;

    public CoursesController(TrainingDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получить список всех курсов
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Course>>> GetAllCourses()
    {
        var courses = await _context.Courses
            .Include(c => c.Teacher)
            .Include(c => c.Groups)
            .ToListAsync();

        return Ok(courses);
    }

    /// <summary>
    /// Получить курс по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<Course>> GetCourse(int id)
    {
        var course = await _context.Courses
            .Include(c => c.Teacher)
            .Include(c => c.Groups)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null)
        {
            return NotFound(new { message = $"Курс с ID={id} не найден" });
        }

        return Ok(course);
    }

    /// <summary>
    /// Создать новый курс
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Course>> CreateCourse(Course course)
    {
        // Валидация данных
        if (string.IsNullOrWhiteSpace(course.Title))
        {
            return BadRequest(new { message = "Название курса обязательно" });
        }

        if (course.DurationHours <= 0)
        {
            return BadRequest(new { message = "Длительность должна быть больше 0" });
        }

        if (course.EndDate <= course.StartDate)
        {
            return BadRequest(new { message = "Дата окончания должна быть позже даты начала" });
        }

        course.CreatedAt = DateTime.UtcNow;
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCourse), new { id = course.Id }, course);
    }

    /// <summary>
    /// Обновить существующий курс
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourse(int id, Course course)
    {
        if (id != course.Id)
        {
            return BadRequest(new { message = "ID в URL не совпадает с ID в теле запроса" });
        }

        var existingCourse = await _context.Courses.FindAsync(id);
        if (existingCourse == null)
        {
            return NotFound(new { message = $"Курс с ID={id} не найден" });
        }

        // Обновляем поля
        existingCourse.Title = course.Title;
        existingCourse.Description = course.Description;
        existingCourse.DurationHours = course.DurationHours;
        existingCourse.StartDate = course.StartDate;
        existingCourse.EndDate = course.EndDate;
        existingCourse.MaxStudents = course.MaxStudents;
        existingCourse.TeacherId = course.TeacherId;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Удалить курс
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound(new { message = $"Курс с ID={id} не найден" });
        }

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Получить курсы с фильтрацией по статусу
    /// </summary>
    [HttpGet("filter")]
    public async Task<ActionResult<IEnumerable<Course>>> GetCoursesByStatus([FromQuery] string status)
    {
        var courses = await _context.Courses
            .Include(c => c.Teacher)
            .Where(c => c.Status == status)
            .ToListAsync();

        return Ok(courses);
    }
}