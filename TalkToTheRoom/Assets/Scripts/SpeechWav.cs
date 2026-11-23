// AI-generated starting point (OpenAI Codex, 23 November 2026) for the COMP6038 AI-use disclosure.

using System.IO;
using System.Text;
using UnityEngine;

internal static class SpeechWav
{
    public const int SampleRate = 16000;

    public static byte[] Encode(AudioClip clip, int frames)
    {
        if (clip.frequency != SampleRate || frames < SampleRate / 5 || frames > clip.samples)
            return null;

        int channels = clip.channels;
        var samples = new float[frames * channels];
        if (!clip.GetData(samples, 0)) return null;

        int dataLength = frames * sizeof(short);
        using var stream = new MemoryStream(44 + dataLength);
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataLength);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1); // Linear PCM
        writer.Write((short)1); // Mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataLength);

        float peak = 0f;
        for (int frame = 0; frame < frames; frame++)
        {
            float mono = 0f;
            for (int channel = 0; channel < channels; channel++)
                mono += samples[frame * channels + channel];
            mono /= channels;
            peak = Mathf.Max(peak, Mathf.Abs(mono));
            writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(mono, -1f, 1f) * short.MaxValue));
        }
        return peak >= 0.001f ? stream.ToArray() : null;
    }
}
