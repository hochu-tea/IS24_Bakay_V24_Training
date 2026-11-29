namespace TrainingModule.Core.Models;

public class TrainingGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int MinAge { get; set; }
    public int MaxAge { get; set; }
    public string RequiredEducation { get; set; } = "";
    public int CurrentCount { get; set; }
    public int MaxCapacity { get; set; }
}