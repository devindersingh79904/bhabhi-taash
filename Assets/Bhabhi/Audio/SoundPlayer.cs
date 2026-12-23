using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bhabhi.Audio
{
    public enum Sound
    {
        Tap,
        Card,
        Turn,
        Thulla,
        Safe,
        Lose,
    }

    /// <summary>Short synthesised effects, so the app ships no third-party audio.</summary>
    public sealed class SoundPlayer
    {
        private const int SampleRate = 22050;

        private readonly AudioSource _source;
        private readonly Dictionary<Sound, AudioClip> _clips = new Dictionary<Sound, AudioClip>();

        public SoundPlayer(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            Add(Sound.Tap, 0.05f, 660);
            Add(Sound.Turn, 0.22f, 660, 880);
            Add(Sound.Thulla, 0.4f, 330, 247, 165);
            Add(Sound.Safe, 0.45f, 523, 659, 784);
            Add(Sound.Lose, 0.6f, 392, 330, 262);
            _clips[Sound.Card] = Build("Card", 0.07f, NoiseWave());
        }

        public bool Enabled { get; set; } = true;

        public void Play(Sound sound)
        {
            if (Enabled) _source.PlayOneShot(_clips[sound], 0.6f);
        }

        private void Add(Sound sound, float seconds, params float[] notes)
        {
            _clips[sound] = Build(sound.ToString(), seconds, t =>
            {
                float note = notes[Mathf.Min(notes.Length - 1, (int)(t * notes.Length / seconds))];
                return Mathf.Sin(2 * Mathf.PI * note * t) * 0.5f;
            });
        }

        private static Func<float, float> NoiseWave()
        {
            var random = new System.Random(1);
            return _ => (float)(random.NextDouble() * 2 - 1) * 0.4f;
        }

        private static AudioClip Build(string name, float seconds, Func<float, float> wave)
        {
            var samples = new float[(int)(SampleRate * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)SampleRate;
                samples[i] = wave(t) * (1 - t / seconds);
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
