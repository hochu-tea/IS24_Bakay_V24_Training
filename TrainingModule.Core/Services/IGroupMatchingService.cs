using TrainingModule.Shared.Entities;

namespace TrainingModule.Core.Services;

public interface IGroupMatchingService
{
    Task<List<User>> FindMatchingCandidatesAsync(int groupId);
}