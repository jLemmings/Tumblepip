using System;
using UnityEngine;

namespace Tumblepip.Device
{
    /// <summary>Sound effects, calculated when the app starts.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Sounds : MonoBehaviour
    {
        private const int Rate = 44100;

        private AudioSource _source;
        private AudioClip _roll;
        private AudioClip _match;
        private AudioClip _over;
        private AudioClip _success;

        public bool IsOn { get; set; } = true;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            var noise = new System.Random(1);
            _roll = Make("Roll", 0.09f, t =>
                (Mathf.Sin(2 * Mathf.PI * 170 * t) + (((float)noise.NextDouble() - 0.5f) * 0.7f)) * Mathf.Exp(-t * 55) * 0.4f);
            _match = Make("Match", 0.7f, t =>
                (Bell(t, 523) + Bell(t - 0.07f, 659) + Bell(t - 0.14f, 784)) * 0.2f);
            _success = Make("Success", 1.3f, t =>
                (Bell(t, 523) + Bell(t - 0.09f, 659) + Bell(t - 0.18f, 784) + Bell(t - 0.27f, 1047) + Bell(t - 0.36f, 1319)) * 0.2f);
            _over = Make("Over", 1.2f, t =>
                (Bell(t, 392) + Bell(t - 0.2f, 330) + Bell(t - 0.4f, 262)) * 0.25f);
        }

        public void Roll() => Play(_roll, UnityEngine.Random.Range(0.92f, 1.08f), 0.6f);

        /// <summary>Higher for longer chains.</summary>
        public void Match(int chain) => Play(_match, Mathf.Pow(2, Mathf.Min(chain - 1, 12) / 12f), 1);
        /// <param name="halfTones">Above the lowest note.</param>
        public void Note(int halfTones) => Play(_match, Mathf.Pow(2, halfTones / 12f), 0.8f);
        public void Success() => Play(_success, 1, 1);
        public void Over() => Play(_over, 1, 1);

        private static float Bell(float t, float pitch) => t < 0
            ? 0
            : (Mathf.Sin(2 * Mathf.PI * pitch * t) + (0.3f * Mathf.Sin(4 * Mathf.PI * pitch * t))) * Mathf.Exp(-t * 6);

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (var i = 0; i < samples.Length; i++) samples[i] = wave(i / (float)Rate);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip, float pitch, float volume)
        {
            if (!IsOn) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }
    }
}
