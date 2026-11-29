namespace TrainingModule.Core.Models;

public class Applicant
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public int Age { get; set; }
    public string EducationLevel { get; set; } = "";
    public DateTime RegistrationDate { get; set; }
}