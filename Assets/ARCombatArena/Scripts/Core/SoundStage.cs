using System;
using UnityEngine;

namespace ARCombatArena.Core
{
    public enum UiCue { Hover, Click, Back, Equip, Buy, Deploy }

    /// <summary>Music, ambience and interface sounds. It lives on GameRoot, so music carries on while scenes load.</summary>
    public sealed class SoundStage : MonoBehaviour
    {
        [Tooltip("In the order of UiCue.")]
        [SerializeField] private AudioClip[] cues;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip fightMusic;
        [SerializeField] private AudioClip cityAmbience;
        [SerializeField] private AudioClip foundryAmbience;
        [SerializeField] private AudioClip victory;
        [SerializeField] private AudioClip defeat;

        private sealed class Loop
        {
            public AudioSource Source;
            public bool Music;
            public float Weight, Target;
        }

        private Loop menu, fight, city, foundry;
        private Loop[] loops;
        private AudioSource effects, stinger;

        public float MusicVolume => menu.Source.isPlaying ? menu.Source.volume : fight.Source.volume;
        public float AmbienceVolume => city.Source.isPlaying ? city.Source.volume : foundry.Source.volume;
        public AudioClip Playing(bool music) => music ? (fight.Target > 0f ? fightMusic : menu.Target > 0f ? menuMusic : null) : foundry.Target > 0f ? foundryAmbience : city.Target > 0f ? cityAmbience : null;
        public UiCue? LastCue { get; private set; }
        public AudioClip LastStinger => stinger.clip;

        private void Awake()
        {
            menu = Make(menuMusic, true);
            fight = Make(fightMusic, true);
            city = Make(cityAmbience, false);
            foundry = Make(foundryAmbience, false);
            loops = new[] { menu, fight, city, foundry };
            effects = gameObject.AddComponent<AudioSource>();
            stinger = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = stinger.playOnAwake = false;
            effects.ignoreListenerPause = stinger.ignoreListenerPause = true;
        }

        private Loop Make(AudioClip clip, bool music)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.priority = 32;
            return new Loop { Source = source, Music = music };
        }

        private void Start()
        {
            GameRoot.Instance.Scenes.SceneEntered += Entered;
            if (Enum.TryParse(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, out SceneId id)) Entered(id);
        }

        private void Entered(SceneId id)
        {
            bool inFight = id == SceneId.ARCombat || id == SceneId.Foundry;
            menu.Target = inFight ? 0f : id == SceneId.Results ? 0.55f : 1f;
            fight.Target = inFight ? 0.75f : 0f;
            city.Target = id == SceneId.MainMenu || id == SceneId.ModeSelect || id == SceneId.Boot ? 1f : 0f;
            foundry.Target = id == SceneId.Foundry ? 1f : 0f; // In AR the player's own room is the ambience.
            if (id != SceneId.Results) return;
            var session = GameRoot.Instance.Game.Session;
            if (session == null || session.Outcome == SessionOutcome.Abandoned) return;
            stinger.clip = session.Outcome == SessionOutcome.Completed ? victory : defeat;
            stinger.Play();
        }

        private void Update()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Save == null) return;
            var settings = GameRoot.Instance.Save.Data.settings;
            float quiet = Time.timeScale == 0f ? 0.35f : 1f; // Paused.
            foreach (var loop in loops)
            {
                loop.Weight = Mathf.MoveTowards(loop.Weight, loop.Target, Time.unscaledDeltaTime * 0.7f);
                loop.Source.volume = loop.Weight * quiet * settings.masterVolume * (loop.Music ? settings.musicVolume : settings.ambienceVolume);
                if (loop.Weight > 0f && !loop.Source.isPlaying) loop.Source.Play();
                else if (loop.Weight <= 0f && loop.Source.isPlaying) loop.Source.Stop();
            }
            stinger.volume = settings.masterVolume * settings.musicVolume;
            effects.volume = settings.masterVolume * settings.sfxVolume;
        }

        public static void Cue(UiCue cue)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Sound == null) return;
            GameRoot.Instance.Sound.Play(cue);
        }

        private void Play(UiCue cue)
        {
            LastCue = cue;
            effects.PlayOneShot(cues[(int)cue]);
        }
    }
}
