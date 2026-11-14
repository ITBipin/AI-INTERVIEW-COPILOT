using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class ResumeManagerViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private string _resumeTitle = "Senior .NET Lead Resume";
    private string _resumeContent = "";
    private string _extractedSkills = "C#, .NET 10, ASP.NET Core, EF Core, Microservices, CQRS, Azure, Angular, React, SQL Server";
    private string _extractedExperience = "10 Years in Enterprise Software Engineering & Architecture";
    private Resume? _selectedResume;
    private string _statusMessage = "";

    public ResumeManagerViewModel(AppDbContext context)
    {
        _context = context;
        Resumes = new ObservableCollection<Resume>();
        SaveResumeCommand = new AsyncRelayCommand(SaveResumeAsync);
        LoadResumesCommand = new AsyncRelayCommand(LoadResumesAsync);
    }

    public ObservableCollection<Resume> Resumes { get; }

    public string ResumeTitle
    {
        get => _resumeTitle;
        set => SetProperty(ref _resumeTitle, value);
    }

    public string ResumeContent
    {
        get => _resumeContent;
        set => SetProperty(ref _resumeContent, value);
    }

    public string ExtractedSkills
    {
        get => _extractedSkills;
        set => SetProperty(ref _extractedSkills, value);
    }

    public string ExtractedExperience
    {
        get => _extractedExperience;
        set => SetProperty(ref _extractedExperience, value);
    }

    public Resume? SelectedResume
    {
        get => _selectedResume;
        set
        {
            if (SetProperty(ref _selectedResume, value) && value != null)
            {
                ResumeTitle = value.Title;
                ResumeContent = value.RawContent;
                ExtractedSkills = value.ExtractedSkills;
                ExtractedExperience = value.ExtractedExperience;
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SaveResumeCommand { get; }
    public ICommand LoadResumesCommand { get; }

    public async Task LoadResumesAsync()
    {
        var list = await _context.Resumes.ToListAsync();
        Resumes.Clear();
        foreach (var r in list)
        {
            Resumes.Add(r);
        }
        if (Resumes.Count > 0 && SelectedResume == null)
        {
            SelectedResume = Resumes[0];
        }
    }

    public async Task SaveResumeAsync()
    {
        var userProfile = await _context.UserProfiles.FirstOrDefaultAsync();
        if (userProfile == null) return;

        var resume = new Resume
        {
            UserProfileId = userProfile.Id,
            Title = ResumeTitle,
            RawContent = ResumeContent,
            ExtractedSkills = ExtractedSkills,
            ExtractedExperience = ExtractedExperience,
            Format = DocumentFormatType.Txt,
            IsActive = true
        };

        _context.Resumes.Add(resume);
        await _context.SaveChangesAsync();
        StatusMessage = "Resume saved successfully.";
        await LoadResumesAsync();
    }
}

