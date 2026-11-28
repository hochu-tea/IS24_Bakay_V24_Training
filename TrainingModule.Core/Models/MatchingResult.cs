namespace TrainingModule.Core.Models;

public class MatchingResult
{
    public List<MatchRecord> SuccessfulMatches { get; set; } = new();
    public List<MatchRecord> FailedMatches { get; set; } = new();
}