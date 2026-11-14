using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class ProjectKnowledgeViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private string _projectName = "JETT Visa Platform";
    private string _clientName = "Musafir.com";
    private string _role = "Technical Lead";
    private string _teamSize = "4 developers";
    private string _technologies = ".NET 8, C#, Microservices, CQRS, MongoDB, Azure, Docker, GitHub Actions, SonarQube";
    private string _businessContext = "B2B visa-management platform. Country rules. Vendor management. Visa document processing. Appointment booking. Payment processing. Visa approval/rejection.";
    private string _scaleContext = "2M+ leads. 30M+ interactions.";
    private Project? _selectedProject;
    private string _statusMessage = "";

    public ProjectKnowledgeViewModel(AppDbContext context)
    {
        _context = context;
        Projects = new ObservableCollection<Project>();
        SaveProjectCommand = new AsyncRelayCommand(SaveProjectAsync);
        LoadProjectsCommand = new AsyncRelayCommand(LoadProjectsAsync);
    }

    public ObservableCollection<Project> Projects { get; }

    public string ProjectName
    {
        get => _projectName;
        set => SetProperty(ref _projectName, value);
    }

    public string ClientName
    {
        get => _clientName;
        set => SetProperty(ref _clientName, value);
    }

    public string Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }

    public string TeamSize
    {
        get => _teamSize;
        set => SetProperty(ref _teamSize, value);
    }

    public string Technologies
    {
        get => _technologies;
        set => SetProperty(ref _technologies, value);
    }

    public string BusinessContext
    {
        get => _businessContext;
        set => SetProperty(ref _businessContext, value);
    }

    public string ScaleContext
    {
        get => _scaleContext;
        set => SetProperty(ref _scaleContext, value);
    }

    public Project? SelectedProject
    {
        get => _selectedProject;
        set
        {
            if (SetProperty(ref _selectedProject, value) && value != null)
            {
                ProjectName = value.ProjectName;
                ClientName = value.ClientName;
                Role = value.Role;
                TeamSize = value.TeamSize;
                Technologies = value.Technologies;
                BusinessContext = value.BusinessContext;
                ScaleContext = value.ScaleContext;
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SaveProjectCommand { get; }
    public ICommand LoadProjectsCommand { get; }

    public async Task LoadProjectsAsync()
    {
        var list = await _context.Projects.Include(p => p.Documents).ToListAsync();
        Projects.Clear();
        foreach (var p in list)
        {
            Projects.Add(p);
        }
        if (Projects.Count > 0 && SelectedProject == null)
        {
            SelectedProject = Projects[0];
        }
    }

    public async Task SaveProjectAsync()
    {
        var project = new Project
        {
            ProjectName = ProjectName,
            ClientName = ClientName,
            Role = Role,
            TeamSize = TeamSize,
            Technologies = Technologies,
            BusinessContext = BusinessContext,
            ScaleContext = ScaleContext,
            IsActive = true
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
        StatusMessage = "Project profile saved.";
        await LoadProjectsAsync();
    }
}

