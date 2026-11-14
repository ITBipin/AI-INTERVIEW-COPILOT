using AIInterviewCopilot.Infrastructure.Audio;
using NAudio.Wave;
using Xunit;

namespace AIInterviewCopilot.Infrastructure.Tests;

public class AudioPipelineTests
{
    [Fact]
    public void Vad_WhenSilence_ReturnsFalse()
    {
        var vad = new VoiceActivityDetector(speechThresholdDbfs: -35.0);
        byte[] silence = new byte[3200]; // 100ms of zeros

        bool isSpeech = vad.IsSpeech(silence, 0, silence.Length);

        Assert.False(isSpeech);
    }

    [Fact]
    public void Vad_WhenAudibleSignalPresent_DetectsSpeech()
    {
        var vad = new VoiceActivityDetector(speechThresholdDbfs: -35.0, consecutiveFramesForSpeech: 1);
        byte[] speechSample = new byte[3200];

        // Generate synthetic sine wave amplitude
        for (int i = 0; i < speechSample.Length; i += 2)
        {
            short sample = (short)(Math.Sin(i * 0.1) * 16000);
            speechSample[i] = (byte)(sample & 0xFF);
            speechSample[i + 1] = (byte)((sample >> 8) & 0xFF);
        }

        bool isSpeech = vad.IsSpeech(speechSample, 0, speechSample.Length);

        Assert.True(isSpeech);
    }

    [Fact]
    public void AudioResampler_StereoToMono16Khz_ConvertsProperly()
    {
        // 44.1kHz 16-bit stereo source
        var sourceFormat = new WaveFormat(44100, 16, 2);
        byte[] inputBuffer = new byte[4410 * 4]; // 0.1s

        var converted = AudioResampler.ConvertTo16Khz16BitMono(inputBuffer, inputBuffer.Length, sourceFormat, targetSampleRate: 16000);

        Assert.NotNull(converted);
        Assert.NotEmpty(converted);
        // 0.1s of 16kHz mono = 1600 samples = 3200 bytes
        Assert.True(Math.Abs(converted.Length - 3200) < 50);
    }
}

