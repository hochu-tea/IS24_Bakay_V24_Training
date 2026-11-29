using Microsoft.EntityFrameworkCore;
using TrainingModule.Core.Services;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;
using Xunit;

namespace TrainingModule.Tests;

public class GroupMatchingServiceTests
{
    private static TrainingDbContext GetContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<TrainingDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TrainingDbContext(options);
    }

    private static User MakeUser(int id, string name, int age, string edu, string prof)
        => new User
        {
            Id = id,
            FullName = name,
            Email = $"{name}@test.ru",
            PasswordHash = "h",
            Role = "user",
            BirthDate = DateTime.Now.AddYears(-age),
            Education = edu,
            Profession = prof
        };

    private static async Task<(TrainingDbContext ctx, int groupId)> Setup(int capacity, string ageRange = "18-45")
    {
        var ctx = GetContext(Guid.NewGuid().ToString());
        var course = new Course { Id = 1, Title = "Python", DurationHours = 100, StartDate = DateTime.Now, EndDate = DateTime.Now.AddMonths(2), MaxStudents = capacity, Status = "active" };
        var group = new TrainingGroup { Id = 1, CourseId = 1, Name = "G1", StartDate = DateTime.Now, EndDate = DateTime.Now.AddMonths(2), Status = "forming" };
        var critAge = new Criterion { Id = 1, Name = "возраст", Description = "" };
        var critEdu = new Criterion { Id = 2, Name = "образование", Description = "" };
        ctx.Courses.Add(course);
        ctx.TrainingGroups.Add(group);
        ctx.Criteria.AddRange(critAge, critEdu);
        ctx.GroupCriteria.Add(new GroupCriterion { GroupId = 1, CriterionId = 1, Value = ageRange });
        ctx.GroupCriteria.Add(new GroupCriterion { GroupId = 1, CriterionId = 2, Value = "среднее" });
        await ctx.SaveChangesAsync();
        return (ctx, 1);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsEmptyList()
    {
        var (ctx, gid) = await Setup(10);
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Empty(res);
    }

    [Fact]
    public async Task AllMatchCriteria_ReturnsAll()
    {
        var (ctx, gid) = await Setup(10);
        ctx.Users.AddRange(MakeUser(1, "A", 20, "среднее специальное", "IT"), MakeUser(2, "B", 30, "среднее", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Equal(2, res.Count);
    }

    [Fact]
    public async Task AgeOutOfRange_Excluded()
    {
        var (ctx, gid) = await Setup(10);
        ctx.Users.Add(MakeUser(1, "Old", 60, "среднее", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Empty(res);
    }

    [Fact]
    public async Task EducationMismatch_Excluded()
    {
        var (ctx, gid) = await Setup(10);
        ctx.Users.Add(MakeUser(1, "X", 25, "начальное", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Empty(res);
    }

    [Fact]
    public async Task CapacityLimit_Respected()
    {
        var (ctx, gid) = await Setup(2);
        for (int i = 1; i <= 5; i++)
            ctx.Users.Add(MakeUser(i, $"U{i}", 25, "среднее", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Equal(2, res.Count);
    }

    [Fact]
    public async Task FullGroup_ReturnsEmpty()
    {
        var (ctx, gid) = await Setup(1);
        ctx.Users.Add(MakeUser(1, "A", 25, "среднее", "IT"));
        ctx.Enrollments.Add(new Enrollment { UserId = 1, GroupId = 1, Status = "approved", EnrollmentDate = DateTime.Now });
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Empty(res);
    }

    [Fact]
    public async Task NonUserRoles_Excluded()
    {
        var (ctx, gid) = await Setup(10);
        var admin = MakeUser(1, "Adm", 25, "среднее", "IT");
        admin.Role = "admin";
        ctx.Users.Add(admin);
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Empty(res);
    }

    [Fact]
    public async Task NonexistentGroup_Throws()
    {
        var ctx = GetContext(Guid.NewGuid().ToString());
        var svc = new GroupMatchingService(ctx);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.FindMatchingCandidatesAsync(999));
    }

    [Fact]
    public async Task BoundaryAge_18_Included()
    {
        var (ctx, gid) = await Setup(10);
        ctx.Users.Add(MakeUser(1, "B", 18, "среднее", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Single(res);
    }

    [Fact]
    public async Task BoundaryAge_45_Included()
    {
        var (ctx, gid) = await Setup(10);
        ctx.Users.Add(MakeUser(1, "B", 45, "среднее", "IT"));
        await ctx.SaveChangesAsync();
        var svc = new GroupMatchingService(ctx);
        var res = await svc.FindMatchingCandidatesAsync(gid);
        Assert.Single(res);
    }
}