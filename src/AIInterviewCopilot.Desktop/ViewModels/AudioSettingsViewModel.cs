using System.Collections.ObjectModel;
using System.Windows.Input;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class AudioSettingsViewModel : ViewModelBase
{
    private readonly AppDbContext _context;
    private bool _enableSystemAudio = true;
    private bool _enableMicrophone = false;
    private int _sampleRate = 16000;
    private AudioDeviceInfo? _selectedOutputDevice;
    private AudioDeviceInfo? _selectedMicrophone;
    private string _audioStatus = "Audio devices loaded.";

    public AudioSettingsViewModel(AppDbContext context)
    {
        _context = context;
        OutputDevices = new ObservableCollection<AudioDeviceInfo>();
        MicrophoneDevices = new ObservableCollection<AudioDeviceInfo>();

        SaveAudioSettingsCommand = new AsyncRelayCommand(SaveAudioSettingsAsync);
        RefreshDevicesCommand = new RelayCommand(RefreshDevices);

        RefreshDevices();
    }

    public ObservableCollection<AudioDeviceInfo> OutputDevices { get; }
    public ObservableCollection<AudioDeviceInfo> MicrophoneDevices { get; }

    public bool EnableSystemAudio
    {
        get => _enableSystemAudio;
        set => SetProperty(ref _enableSystemAudio, value);
    }

    public bool EnableMicrophone
    {
        get => _enableMicrophone;
        set => SetProperty(ref _enableMicrophone, value);
    }

    public int SampleRate
    {
        get => _sampleRate;
        set => SetProperty(ref _sampleRate, value);
    }

    public AudioDeviceInfo? SelectedOutputDevice
    {
        get => _selectedOutputDevice;
        set => SetProperty(ref _selectedOutputDevice, value);
    }

    public AudioDeviceInfo? SelectedMicrophone
    {
        get => _selectedMicrophone;
        set => SetProperty(ref _selectedMicrophone, value);
    }

    public string AudioStatus
    {
        get => _audioStatus;
        set => SetProperty(ref _audioStatus, value);
    }

    public ICommand SaveAudioSettingsCommand { get; }
    public ICommand RefreshDevicesCommand { get; }

    public void RefreshDevices()
    {
        OutputDevices.Clear();
        MicrophoneDevices.Clear();

        // Default devices
        OutputDevices.Add(new AudioDeviceInfo("default_out", "Default Windows Playback (WASAPI Loopback)", true, true));
        OutputDevices.Add(new AudioDeviceInfo("speakers", "Realtek High Definition Audio", false, true));
        SelectedOutputDevice = OutputDevices[0];

        MicrophoneDevices.Add(new AudioDeviceInfo("default_in", "Default Microphone (WASAPI Capture)", true, false));
        MicrophoneDevices.Add(new AudioDeviceInfo("mic_headset", "Headset Microphone", false, false));
        SelectedMicrophone = MicrophoneDevices[0];

        AudioStatus = "Audio devices refreshed.";
    }

    public async Task SaveAudioSettingsAsync()
    {
        await UpdateSetting("Audio:EnableSystemAudio", EnableSystemAudio.ToString().ToLower());
        await UpdateSetting("Audio:EnableMicrophone", EnableMicrophone.ToString().ToLower());
        await UpdateSetting("Audio:SampleRate", SampleRate.ToString());

        await _context.SaveChangesAsync();
        AudioStatus = "Audio preferences saved successfully.";
    }

    private async Task UpdateSetting(string key, string value)
    {
        var item = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (item != null) item.Value = value;
        else _context.AppSettings.Add(new Domain.Entities.AppSetting { Key = key, Value = value, Category = "Audio" });
    }
}

