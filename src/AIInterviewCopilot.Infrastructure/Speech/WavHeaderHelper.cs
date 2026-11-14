using System.IO;
using System.Text;

namespace AIInterviewCopilot.Infrastructure.Speech;

public static class WavHeaderHelper
{
    public static byte[] CreateWav(byte[] pcmData, int sampleRate = 16000, short channels = 1, short bitsPerSample = 16)
    {
        int subChunk2Size = pcmData.Length;
        int chunkSize = 36 + subChunk2Size;
        short blockAlign = (short)(channels * (bitsPerSample / 8));
        int byteRate = sampleRate * blockAlign;

        using var ms = new MemoryStream(44 + subChunk2Size);
        using var bw = new BinaryWriter(ms);

        // RIFF header
        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(chunkSize);
        bw.Write(Encoding.ASCII.GetBytes("WAVE"));

        // fmt chunk
        bw.Write(Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16); // subchunk1 size (16 for PCM)
        bw.Write((short)1); // AudioFormat 1 = PCM
        bw.Write(channels);
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write(blockAlign);
        bw.Write(bitsPerSample);

        // data chunk
        bw.Write(Encoding.ASCII.GetBytes("data"));
        bw.Write(subChunk2Size);
        bw.Write(pcmData);

        return ms.ToArray();
    }
}

