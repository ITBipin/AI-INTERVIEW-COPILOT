namespace AIInterviewCopilot.Infrastructure.Audio;

public class VoiceActivityDetector
{
    private readonly double _speechThresholdDbfs;
    private readonly int _consecutiveFramesForSpeech;
    private int _speechFrameCount;
    private int _silenceFrameCount;

    public VoiceActivityDetector(double speechThresholdDbfs = -38.0, int consecutiveFramesForSpeech = 3)
    {
        _speechThresholdDbfs = speechThresholdDbfs;
        _consecutiveFramesForSpeech = consecutiveFramesForSpeech;
    }

    public bool IsSpeech(byte[] pcmData, int offset, int count)
    {
        if (count < 2) return false;

        double sumSquares = 0.0;
        int sampleCount = count / 2;

        for (int i = 0; i < count; i += 2)
        {
            short sample = (short)(pcmData[offset + i] | (pcmData[offset + i + 1] << 8));
            double normalized = sample / 32768.0;
            sumSquares += normalized * normalized;
        }

        double rms = Math.Sqrt(sumSquares / sampleCount);
        double dbfs = rms > 0.0000001 ? 20.0 * Math.Log10(rms) : -100.0;

        if (dbfs >= _speechThresholdDbfs)
        {
            _speechFrameCount++;
            _silenceFrameCount = 0;
            return _speechFrameCount >= _consecutiveFramesForSpeech;
        }
        else
        {
            _silenceFrameCount++;
            if (_silenceFrameCount > 3)
            {
                _speechFrameCount = 0;
            }
            return false;
        }
    }
}

