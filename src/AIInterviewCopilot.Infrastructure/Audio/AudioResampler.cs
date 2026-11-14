using NAudio.Wave;

namespace AIInterviewCopilot.Infrastructure.Audio;

public static class AudioResampler
{
    public static byte[] ConvertTo16Khz16BitMono(byte[] inputBuffer, int bytesRecorded, WaveFormat sourceFormat, int targetSampleRate = 16000)
    {
        if (bytesRecorded == 0) return Array.Empty<byte>();

        // If source is 32-bit float
        if (sourceFormat.Encoding == WaveFormatEncoding.IeeeFloat)
        {
            int floatCount = bytesRecorded / 4;
            float[] monoSamples;

            if (sourceFormat.Channels == 2)
            {
                int frameCount = floatCount / 2;
                monoSamples = new float[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    float left = BitConverter.ToSingle(inputBuffer, i * 8);
                    float right = BitConverter.ToSingle(inputBuffer, i * 8 + 4);
                    monoSamples[i] = (left + right) * 0.5f;
                }
            }
            else
            {
                monoSamples = new float[floatCount];
                for (int i = 0; i < floatCount; i++)
                {
                    monoSamples[i] = BitConverter.ToSingle(inputBuffer, i * 4);
                }
            }

            return ResampleFloatTo16BitPcm(monoSamples, sourceFormat.SampleRate, targetSampleRate);
        }
        else if (sourceFormat.Encoding == WaveFormatEncoding.Pcm)
        {
            // 16-bit integer PCM
            int sampleCount = bytesRecorded / (sourceFormat.BitsPerSample / 8);
            float[] monoSamples;

            if (sourceFormat.Channels == 2 && sourceFormat.BitsPerSample == 16)
            {
                int frameCount = sampleCount / 2;
                monoSamples = new float[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    short left = BitConverter.ToInt16(inputBuffer, i * 4);
                    short right = BitConverter.ToInt16(inputBuffer, i * 4 + 2);
                    monoSamples[i] = ((left + right) * 0.5f) / 32768f;
                }
            }
            else if (sourceFormat.BitsPerSample == 16)
            {
                monoSamples = new float[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    short s = BitConverter.ToInt16(inputBuffer, i * 2);
                    monoSamples[i] = s / 32768f;
                }
            }
            else
            {
                return Array.Empty<byte>();
            }

            return ResampleFloatTo16BitPcm(monoSamples, sourceFormat.SampleRate, targetSampleRate);
        }

        return Array.Empty<byte>();
    }

    private static byte[] ResampleFloatTo16BitPcm(float[] inputMono, int sourceRate, int targetRate)
    {
        if (inputMono.Length == 0) return Array.Empty<byte>();

        double ratio = (double)targetRate / sourceRate;
        int outputSampleCount = (int)(inputMono.Length * ratio);
        byte[] outputPcm = new byte[outputSampleCount * 2];

        for (int i = 0; i < outputSampleCount; i++)
        {
            double sourceIndex = i / ratio;
            int index0 = (int)Math.Floor(sourceIndex);
            int index1 = Math.Min(index0 + 1, inputMono.Length - 1);
            double frac = sourceIndex - index0;

            float sample = (float)((1.0 - frac) * inputMono[index0] + frac * inputMono[index1]);
            // Clamp
            sample = Math.Clamp(sample, -1.0f, 1.0f);
            short pcmSample = (short)(sample * 32767f);

            outputPcm[i * 2] = (byte)(pcmSample & 0xFF);
            outputPcm[i * 2 + 1] = (byte)((pcmSample >> 8) & 0xFF);
        }

        return outputPcm;
    }
}

