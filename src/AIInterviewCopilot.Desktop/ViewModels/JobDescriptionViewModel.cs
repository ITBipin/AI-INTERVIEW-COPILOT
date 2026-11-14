using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class JobDescriptionViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private string _companyName = "Microsoft";
    private string _roleTitle = "Principal Cloud Solutions Architect (.NET)";
    private string _rawText = "Looking for a Principal .NET Cloud Architect with 10+ years of deep hands-on expertise in C#, ASP.NET Core, Distributed Systems, Event-Driven Architecture, Azure Kubernetes Service (AKS), Cosmos DB, and high-scale resilient cloud services.";
    private string _extractedSkills = "C#, .NET 10, ASP.NET Core, AKS, Azure Cosmos DB, Event-Driven Architecture, Microservices";
    private string _extractedCloudTechnologies = "Azure Kubernetes Service, Azure Cosmos DB, Event Grid, Azure Service Bus";
    private JobDescription? _selectedJd;
    private string _statusMessage = "";

    public JobDescriptionViewModel(AppDbContext context)
    {
        _context = context;
        JobDescriptions = new ObservableCollection<JobDescription>();
        SaveJdCommand = new AsyncRelayCommand(SaveJdAsync);
        LoadJdsCommand = new AsyncRelayCommand(LoadJdsAsync);
    }

    public ObservableCollection<JobDescription> JobDescriptions { get; }

    public string CompanyName
    {
        get => _companyName;
        set => SetProperty(ref _companyName, value);
    }

    public string RoleTitle
    {
        get => _roleTitle;
        set => SetProperty(ref _roleTitle, value);
    }

    public string RawText
    {
        get => _rawText;
        set => SetProperty(ref _rawText, value);
    }

    public string ExtractedSkills
    {
        get => _extractedSkills;
        set => SetProperty(ref _extractedSkills, value);
    }

    public string ExtractedCloudTechnologies
    {
        get => _extractedCloudTechnologies;
        set => SetProperty(ref _extractedCloudTechnologies, value);
    }

    public JobDescription? SelectedJd
    {
        get => _selectedJd;
        set
        {
            if (SetProperty(ref _selectedJd, value) && value != null)
            {
                CompanyName = value.CompanyName;
                RoleTitle = value.RoleTitle;
                RawText = value.RawText;
                ExtractedSkills = value.ExtractedRequiredSkills;
                ExtractedCloudTechnologies = value.ExtractedCloudTechnologies;
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SaveJdCommand { get; }
    public ICommand LoadJdsCommand { get; }

    public async Task LoadJdsAsync()
    {
        var list = await _context.JobDescriptions.ToListAsync();
        JobDescriptions.Clear();
        foreach (var j in list)
        {
            JobDescriptions.Add(j);
        }
        if (JobDescriptions.Count > 0 && SelectedJd == null)
        {
            SelectedJd = JobDescriptions[0];
        }
    }

    public async Task SaveJdAsync()
    {
        var jd = new JobDescription
        {
            CompanyName = CompanyName,
            RoleTitle = RoleTitle,
            RawText = RawText,
            ExtractedRequiredSkills = ExtractedSkills,
            ExtractedCloudTechnologies = ExtractedCloudTechnologies,
            IsActive = true
        };

        _context.JobDescriptions.Add(jd);
        await _context.SaveChangesAsync();
        StatusMessage = "Job Description saved.";
        await LoadJdsAsync();
    }
}

