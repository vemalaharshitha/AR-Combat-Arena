using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Plays <see cref="CombatSounds"/> through a small pool, so many robots cannot flood the mixer.</summary>
    public sealed class CombatAudio : MonoBehaviour
    {
        private const int Voices = 14;

        [SerializeField] private CombatSounds sounds;

        private readonly List<AudioSource> pool = new List<AudioSource>();
        private int next;

        public float Volume { get; set; } = 1f;
        public CombatSounds Sounds => sounds;
        /// <summary>How often each sound was asked for; used by tests and balancing.</summary>
        public readonly Dictionary<CombatSound, int> Played = new Dictionary<CombatSound, int>();

        private void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                var source = new GameObject("Voice" + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 0.8f;
                source.maxDistance = 12f;
                pool.Add(source);
            }
        }

        public void Play(CombatSound sound) => Play(sound, transform.position);

        public void Play(CombatSound sound, Vector3 position)
        {
            if (!sounds.TryGet(sound, out var entry)) return;
            Played.TryGetValue(sound, out int count);
            Played[sound] = count + 1;
            var source = pool[next];
            for (int i = 0; i < pool.Count && source.isPlaying; i++) source = pool[(next + i) % pool.Count];
            next = (pool.IndexOf(source) + 1) % pool.Count;
            source.transform.position = position;
            source.spatialBlend = entry.spatial ? 1f : 0f;
            source.pitch = 1f + Random.Range(-entry.pitchSpread, entry.pitchSpread);
            source.clip = entry.clip;
            source.volume = entry.volume * Volume;
            source.Play();
        }
    }
}
