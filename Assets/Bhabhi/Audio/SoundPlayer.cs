using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bhabhi.Audio
{
    public enum Sound
    {
        Tap,
        Shuffle,
        Deal,
        Slide,
        Place,
        Gather,
        Turn,
        Thulla,
        Safe,
        Lose,
    }

    /// <summary>
    /// Card sounds are recordings (Resources/Sounds, see CREDITS.txt), several per action and never the same one twice
    /// in a row. The chimes are synthesised.
    /// </summary>
    public sealed class SoundPlayer
    {
        private const int SampleRate = 48000;
        private const int Voices = 8;
        private const float PitchSpread = 0.06f;
        private const float AttackSeconds = 0.006f;
        private const float ReleaseSeconds = 0.03f;

        // Each sound gets its own source, so a new card neither cuts off nor bends the one before it.
        private readonly AudioSource[] _voices;
        private readonly Dictionary<Sound, AudioClip[]> _clips;
        private readonly Dictionary<Sound, AudioClip> _last = new Dictionary<Sound, AudioClip>();
        private int _next;

        public SoundPlayer(GameObject host)
        {
            _voices = Enumerable.Range(0, Voices).Select(_ => host.AddComponent<AudioSource>()).ToArray();
            foreach (AudioSource voice in _voices) voice.playOnAwake = false;
            _clips = Resources.LoadAll<AudioClip>("Sounds")
                .GroupBy(c => (Sound)Enum.Parse(typeof(Sound), c.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9')))
                .ToDictionary(g => g.Key, g => g.ToArray());
            AddChime(Sound.Tap, 0.07f, 45, 0.25f, 520);
            AddChime(Sound.Turn, 0.45f, 9, 0.28f, 587, 880);
            AddChime(Sound.Thulla, 0.7f, 6, 0.4f, 294, 233, 175);
            AddChime(Sound.Safe, 0.9f, 6, 0.32f, 523, 659, 784);
            AddChime(Sound.Lose, 1.0f, 5, 0.34f, 392, 330, 262);
        }

        public bool Enabled { get; set; } = true;

        internal IReadOnlyDictionary<Sound, AudioClip[]> Clips => _clips;

        public void Play(Sound sound)
        {
            if (!Enabled) return;
            AudioClip[] choices = _clips[sound];
            bool recorded = choices.Length > 1;
            _last.TryGetValue(sound, out AudioClip last);
            AudioClip clip = recorded ? choices.Where(c => c != last).ElementAt(UnityEngine.Random.Range(0, choices.Length - 1)) : choices[0];
            _last[sound] = clip;
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % Voices;
            voice.clip = clip;
            voice.pitch = recorded ? 1 + UnityEngine.Random.Range(-PitchSpread, PitchSpread) : 1;
            voice.Play();
        }

        /// <summary>Soft bell notes that start one after another and ring over each other.</summary>
        private void AddChime(Sound sound, float seconds, float decay, float volume, params float[] notes)
        {
            const float spacing = 0.11f;
            var samples = new float[(int)(SampleRate * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                for (int n = 0; n < notes.Length; n++)
                {
                    float t = time - n * spacing;
                    if (t <= 0) break;
                    float angle = 2 * Mathf.PI * notes[n] * t;
                    float tone = Mathf.Sin(angle) + 0.3f * Mathf.Sin(2 * angle) * Mathf.Exp(-decay * t);
                    samples[i] += tone * Mathf.Exp(-decay * t) * Mathf.Min(1, t / AttackSeconds) * volume;
                }
                samples[i] *= Mathf.Min(1, (seconds - time) / ReleaseSeconds);
            }
            AudioClip clip = AudioClip.Create(sound.ToString(), samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            _clips[sound] = new[] { clip };
        }
    }
}
