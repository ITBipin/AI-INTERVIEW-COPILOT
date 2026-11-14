using System.Threading.Channels;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AIInterviewCopilot.Infrastructure.Audio;

public class AudioCaptureService : IAudioCaptureService
{
    private readonly IInternalEventBus _eventBus;
    private readonly ILogger<AudioCaptureService> _logger;
    private readonly VoiceActivityDetector _systemVad = new(-38.0);
    private readonly VoiceActivityDetector _micVad = new(-36.0);

    private WasapiLoopbackCapture? _systemCapture;
    private WasapiCapture? _micCapture;

    private Channel<byte[]>? _systemAudioChannel;
    private Channel<byte[]>? _micAudioChannel;

    private CancellationTokenSource? _cts;
    private Task? _systemAudioProcessingTask;
    private Task? _micAudioProcessingTask;

    private bool _isMicMuted;
    private readonly object _lock = new();

    public AudioCaptureService(IInternalEventBus eventBus, ILogger<AudioCaptureService> logger)
    {
        _eventBus = eventBus;
        _logger = logger;
    }

    public bool IsSystemAudioCapturing => _systemCapture != null && _systemCapture.CaptureState == CaptureState.Capturing;
    public bool IsMicrophoneCapturing => _micCapture != null && _micCapture.CaptureState == CaptureState.Capturing;

    public IReadOnlyList<AudioDeviceInfo> GetAudioOutputDevices()
    {
        var devices = new List<AudioDeviceInfo>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var endpoints = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            foreach (var endpoint in endpoints)
            {
                bool isDefault = defaultDevice != null && endpoint.ID == defaultDevice.ID;
                devices.Add(new AudioDeviceInfo(endpoint.ID, endpoint.FriendlyName, isDefault, true));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not enumerate output devices directly, providing default fallback.");
            devices.Add(new AudioDeviceInfo("default_render", "Default Windows Playback Device", true, true));
        }

        return devices;
    }

    public IReadOnlyList<AudioDeviceInfo> GetMicrophoneDevices()
    {
        var devices = new List<AudioDeviceInfo>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var endpoints = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);

            foreach (var endpoint in endpoints)
            {
                bool isDefault = defaultDevice != null && endpoint.ID == defaultDevice.ID;
                devices.Add(new AudioDeviceInfo(endpoint.ID, endpoint.FriendlyName, isDefault, false));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not enumerate input devices directly, providing default fallback.");
            devices.Add(new AudioDeviceInfo("default_capture", "Default Microphone", true, false));
        }

        return devices;
    }

    public void StartSystemAudioCapture(string? deviceId = null, int sampleRate = 16000)
    {
        lock (_lock)
        {
            if (IsSystemAudioCapturing) return;

            try
            {
                _logger.LogInformation("Starting WASAPI system audio loopback capture...");
                using var enumerator = new MMDeviceEnumerator();
                MMDevice? targetDevice = null;

                if (!string.IsNullOrEmpty(deviceId))
                {
                    try { targetDevice = enumerator.GetDevice(deviceId); } catch { }
                }
                targetDevice ??= enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

                _systemCapture = new WasapiLoopbackCapture(targetDevice);
                var sourceFormat = _systemCapture.WaveFormat;

                // Bounded channel to prevent memory buildup if downstream is slow
                _systemAudioChannel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(100)
                {
                    FullMode = BoundedChannelFullMode.DropOldest
                });

                _systemCapture.DataAvailable += (s, e) =>
                {
                    if (e.BytesRecorded == 0) return;

                    var convertedPcm = AudioResampler.ConvertTo16Khz16BitMono(e.Buffer, e.BytesRecorded, sourceFormat, sampleRate);
                    if (convertedPcm.Length > 0)
                    {
                        _systemAudioChannel.Writer.TryWrite(convertedPcm);
                    }
                };

                _systemCapture.RecordingStopped += (s, e) =>
                {
                    if (e.Exception != null)
                    {
                        _logger.LogError(e.Exception, "WASAPI system audio recording stopped unexpectedly.");
                    }
                };

                _cts ??= new CancellationTokenSource();
                _systemAudioProcessingTask = Task.Run(() => ProcessSystemAudioQueueAsync(_systemAudioChannel.Reader, _cts.Token));

                _systemCapture.StartRecording();
                _logger.LogInformation("System audio capture started on device: {DeviceName}", targetDevice.FriendlyName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start WASAPI system audio capture.");
                StopSystemAudioCapture();
            }
        }
    }

    public void StopSystemAudioCapture()
    {
        lock (_lock)
        {
            try
            {
                if (_systemCapture != null)
                {
                    _systemCapture.StopRecording();
                    _systemCapture.Dispose();
                    _systemCapture = null;
                }
                _systemAudioChannel?.Writer.TryComplete();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while stopping system audio capture.");
            }
        }
    }

    public void StartMicrophoneCapture(string? deviceId = null, int sampleRate = 16000)
    {
        lock (_lock)
        {
            if (IsMicrophoneCapturing) return;

            try
            {
                _logger.LogInformation("Starting microphone capture...");
                using var enumerator = new MMDeviceEnumerator();
                MMDevice? targetDevice = null;

                if (!string.IsNullOrEmpty(deviceId))
                {
                    try { targetDevice = enumerator.GetDevice(deviceId); } catch { }
                }
                targetDevice ??= enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);

                _micCapture = new WasapiCapture(targetDevice);
                var sourceFormat = _micCapture.WaveFormat;

                _micAudioChannel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(100)
                {
                    FullMode = BoundedChannelFullMode.DropOldest
                });

                _micCapture.DataAvailable += (s, e) =>
                {
                    if (e.BytesRecorded == 0 || _isMicMuted) return;

                    var convertedPcm = AudioResampler.ConvertTo16Khz16BitMono(e.Buffer, e.BytesRecorded, sourceFormat, sampleRate);
                    if (convertedPcm.Length > 0)
                    {
                        _micAudioChannel.Writer.TryWrite(convertedPcm);
                    }
                };

                _micCapture.RecordingStopped += (s, e) =>
                {
                    if (e.Exception != null)
                    {
                        _logger.LogError(e.Exception, "Microphone capture stopped unexpectedly.");
                    }
                };

                _cts ??= new CancellationTokenSource();
                _micAudioProcessingTask = Task.Run(() => ProcessMicrophoneAudioQueueAsync(_micAudioChannel.Reader, _cts.Token));

                _micCapture.StartRecording();
                _logger.LogInformation("Microphone capture started on device: {DeviceName}", targetDevice.FriendlyName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start microphone capture.");
                StopMicrophoneCapture();
            }
        }
    }

    public void StopMicrophoneCapture()
    {
        lock (_lock)
        {
            try
            {
                if (_micCapture != null)
                {
                    _micCapture.StopRecording();
                    _micCapture.Dispose();
                    _micCapture = null;
                }
                _micAudioChannel?.Writer.TryComplete();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while stopping microphone capture.");
            }
        }
    }

    public void SetMicrophoneMute(bool isMuted)
    {
        _isMicMuted = isMuted;
    }

    private async Task ProcessSystemAudioQueueAsync(ChannelReader<byte[]> reader, CancellationToken ct)
    {
        try
        {
            while (await reader.WaitToReadAsync(ct))
            {
                while (reader.TryRead(out var pcmChunk))
                {
                    if (pcmChunk != null && pcmChunk.Length > 0)
                    {
                        bool hasSpeech = _systemVad.IsSpeech(pcmChunk, 0, pcmChunk.Length);
                        _eventBus.Publish(new AudioChunkReceivedEvent(
                            AudioSourceType.SystemAudio,
                            pcmChunk,
                            pcmChunk.Length,
                            DateTime.UtcNow
                        ));
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in system audio processing channel consumer.");
        }
    }

    private async Task ProcessMicrophoneAudioQueueAsync(ChannelReader<byte[]> reader, CancellationToken ct)
    {
        try
        {
            while (await reader.WaitToReadAsync(ct))
            {
                while (reader.TryRead(out var pcmChunk))
                {
                    if (pcmChunk != null && pcmChunk.Length > 0)
                    {
                        bool hasSpeech = _micVad.IsSpeech(pcmChunk, 0, pcmChunk.Length);
                        _eventBus.Publish(new AudioChunkReceivedEvent(
                            AudioSourceType.Microphone,
                            pcmChunk,
                            pcmChunk.Length,
                            DateTime.UtcNow
                        ));
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in microphone audio processing channel consumer.");
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        StopSystemAudioCapture();
        StopMicrophoneCapture();
        _cts?.Dispose();
    }
}

