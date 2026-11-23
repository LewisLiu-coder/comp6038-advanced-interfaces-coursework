// AI-generated starting point (OpenAI Codex, 23 November 2026) for the COMP6038 AI-use disclosure.

using System.IO;
using System.Text;
using UnityEngine;

internal static class SpeechWav
{
    public const int SampleRate = 16000;

    public static byte[] Encode(AudioClip clip, int frames, int offsetFrames = 0)
    {
        if (clip.frequency != SampleRate || frames < SampleRate / 5 ||
            offsetFrames < 0 || frames > clip.samples - offsetFrames)
            return null;

        int channels = clip.channels;
        var samples = new float[frames * channels];
        if (!clip.GetData(samples, offsetFrames)) return null;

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

internal sealed class SpeechPauseDetector
{
    private const int WindowFrames = SpeechWav.SampleRate / 50;
    private const float SpeechRmsSquared = 0.012f * 0.012f;
    private readonly float[] window;
    private int nextFrame;
    private int candidateStart;
    private int candidateWindows;
    private int lastVoiceFrame;

    public int StartFrame { get; private set; } = -1;
    public int EndFrame => lastVoiceFrame;
    public bool HasSpeech => StartFrame >= 0;
    public float SilenceSeconds => (nextFrame - lastVoiceFrame) / (float)SpeechWav.SampleRate;

    public SpeechPauseDetector(int channels)
    {
        window = new float[WindowFrames * channels];
    }

    public void Inspect(AudioClip clip, int availableFrames)
    {
        while (nextFrame + WindowFrames <= availableFrames && clip.GetData(window, nextFrame))
        {
            float energy = 0f;
            foreach (float sample in window) energy += sample * sample;

            if (energy / window.Length >= SpeechRmsSquared)
            {
                if (candidateWindows == 0 || nextFrame - lastVoiceFrame > 8 * WindowFrames)
                {
                    candidateStart = nextFrame;
                    candidateWindows = 0;
                }
                candidateWindows++;
                if (!HasSpeech && candidateWindows >= 3) StartFrame = candidateStart;
                lastVoiceFrame = nextFrame + WindowFrames;
            }
            nextFrame += WindowFrames;
        }
    }
}
