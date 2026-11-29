using Microsoft.EntityFrameworkCore;
using TrainingModule.Data;
using TrainingModule.Shared.Entities;

namespace TrainingModule.Core.Services;

public class GroupMatchingService : IGroupMatchingService
{
    private readonly TrainingDbContext _context;

    public GroupMatchingService(TrainingDbContext context)
    {
        _context = context;
    }

    public async Task<List<User>> FindMatchingCandidatesAsync(int groupId)
    {
        var group = await _context.TrainingGroups
            .Include(g => g.Course)
            .Include(g => g.GroupCriteria)
                .ThenInclude(gc => gc.Criterion)
            .FirstOrDefaultAsync(g => g.Id == groupId);

        if (group == null)
            throw new InvalidOperationException($"Группа с ID={groupId} не найдена");

        var currentMemberIds = await _context.Enrollments
            .Where(e => e.GroupId == groupId)
            .Select(e => e.UserId)
            .ToListAsync();

        var freeSlots = group.Course.MaxStudents - currentMemberIds.Count;
        if (freeSlots <= 0)
            return new List<User>();

        var allUsers = await _context.Users
            .Where(u => u.Role == "user" && !currentMemberIds.Contains(u.Id))
            .ToListAsync();

        var matchedUsers = new List<User>();

        foreach (var user in allUsers)
        {
            if (MatchesCriteria(user, group.GroupCriteria.ToList()))
            {
                matchedUsers.Add(user);
                if (matchedUsers.Count >= freeSlots)
                    break;
            }
        }

        return matchedUsers;
    }

    private bool MatchesCriteria(User user, List<GroupCriterion> criteria)
    {
        foreach (var criterion in criteria)
        {
            if (!MatchesSingleCriterion(user, criterion))
                return false;
        }
        return true;
    }

    private bool MatchesSingleCriterion(User user, GroupCriterion criterion)
    {
        var criterionName = criterion.Criterion.Name.ToLower();
        var value = criterion.Value?.ToLower();

        switch (criterionName)
        {
            case "возраст":
                if (value == null || !user.BirthDate.HasValue) return true;
                var age = DateTime.Now.Year - user.BirthDate.Value.Year;
                var range = ParseRange(value);
                return age >= range.Min && age <= range.Max;

            case "образование":
                if (value == null || string.IsNullOrEmpty(user.Education)) return true;
                return user.Education.ToLower().Contains(value);

            case "профессия":
                if (value == null || string.IsNullOrEmpty(user.Profession)) return true;
                return user.Profession.ToLower().Contains(value);

            case "статус":
                return true;

            default:
                return true;
        }
    }

    private (int Min, int Max) ParseRange(string range)
    {
        var parts = range.Split('-');
        if (parts.Length == 2 && int.TryParse(parts[0], out var min) && int.TryParse(parts[1], out var max))
            return (min, max);
        return (0, 999);
    }
}