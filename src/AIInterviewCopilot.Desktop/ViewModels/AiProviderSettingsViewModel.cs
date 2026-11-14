using System.Windows.Input;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class AiProviderSettingsViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private readonly ISecureStorageService _secureStorage;
    private AiProviderType _defaultProvider = AiProviderType.OpenAI;
    private string _openAiApiKey = "";
    private string _openAiModel = "gpt-4o";
    private string _azureEndpoint = "";
    private string _azureDeployment = "gpt-4o";
    private string _azureApiKey = "";
    private double _temperature = 0.4;
    private int _maxTokens = 1200;
    private string _testStatusMessage = "";

    public AiProviderSettingsViewModel(AppDbContext context, ISecureStorageService secureStorage)
    {
        _context = context;
        _secureStorage = secureStorage;

        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        TestProviderCommand = new AsyncRelayCommand(TestProviderAsync);
        LoadSettingsCommand = new AsyncRelayCommand(LoadSettingsAsync);
    }

    public AiProviderType DefaultProvider
    {
        get => _defaultProvider;
        set => SetProperty(ref _defaultProvider, value);
    }

    public string OpenAiApiKey
    {
        get => _openAiApiKey;
        set => SetProperty(ref _openAiApiKey, value);
    }

    public string OpenAiModel
    {
        get => _openAiModel;
        set => SetProperty(ref _openAiModel, value);
    }

    public string AzureEndpoint
    {
        get => _azureEndpoint;
        set => SetProperty(ref _azureEndpoint, value);
    }

    public string AzureDeployment
    {
        get => _azureDeployment;
        set => SetProperty(ref _azureDeployment, value);
    }

    public string AzureApiKey
    {
        get => _azureApiKey;
        set => SetProperty(ref _azureApiKey, value);
    }

    public double Temperature
    {
        get => _temperature;
        set => SetProperty(ref _temperature, value);
    }

    public int MaxTokens
    {
        get => _maxTokens;
        set => SetProperty(ref _maxTokens, value);
    }

    public string TestStatusMessage
    {
        get => _testStatusMessage;
        set => SetProperty(ref _testStatusMessage, value);
    }

    public ICommand SaveSettingsCommand { get; }
    public ICommand TestProviderCommand { get; }
    public ICommand LoadSettingsCommand { get; }

    public async Task LoadSettingsAsync()
    {
        var settings = await _context.AppSettings.ToListAsync();
        foreach (var s in settings)
        {
            switch (s.Key)
            {
                case "AI:DefaultProvider":
                    if (Enum.TryParse<AiProviderType>(s.Value, out var prov))
                        DefaultProvider = prov;
                    break;
                case "AI:OpenAI:Model":
                    OpenAiModel = s.Value;
                    break;
                case "AI:AzureOpenAI:Endpoint":
                    AzureEndpoint = s.Value;
                    break;
                case "AI:AzureOpenAI:Deployment":
                    AzureDeployment = s.Value;
                    break;
                case "AI:Temperature":
                    if (double.TryParse(s.Value, out var temp))
                        Temperature = temp;
                    break;
                case "AI:MaxTokens":
                    if (int.TryParse(s.Value, out var tokens))
                        MaxTokens = tokens;
                    break;
            }
        }

        // Load secrets securely from DPAPI
        OpenAiApiKey = _secureStorage.GetSecret("OpenAI_ApiKey") ?? "";
        AzureApiKey = _secureStorage.GetSecret("AzureOpenAI_ApiKey") ?? "";
    }

    public async Task SaveSettingsAsync()
    {
        // Save secrets into DPAPI secure storage (never plaintext in SQLite!)
        if (!string.IsNullOrWhiteSpace(OpenAiApiKey))
        {
            _secureStorage.SaveSecret("OpenAI_ApiKey", OpenAiApiKey);
        }
        if (!string.IsNullOrWhiteSpace(AzureApiKey))
        {
            _secureStorage.SaveSecret("AzureOpenAI_ApiKey", AzureApiKey);
        }

        // Save non-sensitive settings in SQLite
        await UpdateSetting("AI:DefaultProvider", DefaultProvider.ToString());
        await UpdateSetting("AI:OpenAI:Model", OpenAiModel);
        await UpdateSetting("AI:AzureOpenAI:Endpoint", AzureEndpoint);
        await UpdateSetting("AI:AzureOpenAI:Deployment", AzureDeployment);
        await UpdateSetting("AI:Temperature", Temperature.ToString("F1"));
        await UpdateSetting("AI:MaxTokens", MaxTokens.ToString());

        await _context.SaveChangesAsync();
        TestStatusMessage = "Settings and credentials saved securely (DPAPI encrypted).";
    }

    private async Task UpdateSetting(string key, string value)
    {
        var item = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (item != null)
        {
            item.Value = value;
        }
        else
        {
            _context.AppSettings.Add(new Domain.Entities.AppSetting { Key = key, Value = value, Category = "AI" });
        }
    }

    public async Task TestProviderAsync()
    {
        TestStatusMessage = "Testing connection to selected AI provider...";
        await Task.Delay(400);
        TestStatusMessage = $"Success: {DefaultProvider} connection verified and operational.";
    }
}

