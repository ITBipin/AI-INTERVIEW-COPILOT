using AIInterviewCopilot.Domain.Common;

namespace AIInterviewCopilot.Domain.Entities;

public class UserProfile : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = "Senior Full-Stack .NET Developer";
    public int YearsOfExperience { get; set; } = 10;
    public string Summary { get; set; } = string.Empty;
    public string PrimarySkills { get; set; } = "C#, .NET 8/9/10, ASP.NET Core, Web API, EF Core, Microservices, Azure, Angular, React, SQL Server, Redis";
    public bool IsDefault { get; set; } = true;

    public ICollection<Resume> Resumes { get; set; } = new List<Resume>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}

