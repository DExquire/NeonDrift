using UnityEngine;

namespace NeonDrift.Audio
{
    public enum Sfx { Click, Crash, Smash, Token, Whoosh, Explosion, Win, Lose, Alarm, Countdown, Go, Star }

    /// <summary>Plays procedural SFX through a small voice pool and drives the engine/drift/siren/rain loops.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int Voices = 10;

        AudioClip[] _clips;
        AudioSource[] _voices;
        int _nextVoice;
        AudioSource _music, _engine, _drift, _siren, _rain;
        float _musicVolume = 0.5f, _sfxVolume = 0.8f;
        float _engineTarget, _driftTarget, _sirenTarget;

        void Awake()
        {
            Instance = this;
            _clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
            _clips[(int)Sfx.Click] = ProcAudio.Click();
            _clips[(int)Sfx.Crash] = ProcAudio.Crash();
            _clips[(int)Sfx.Smash] = ProcAudio.Smash();
            _clips[(int)Sfx.Token] = ProcAudio.Token();
            _clips[(int)Sfx.Whoosh] = ProcAudio.Whoosh();
            _clips[(int)Sfx.Explosion] = ProcAudio.Explosion();
            _clips[(int)Sfx.Win] = ProcAudio.Jingle(true);
            _clips[(int)Sfx.Lose] = ProcAudio.Jingle(false);
            _clips[(int)Sfx.Alarm] = ProcAudio.Alarm();
            _clips[(int)Sfx.Countdown] = ProcAudio.Blip(660f, 0.18f, "count");
            _clips[(int)Sfx.Go] = ProcAudio.Blip(1320f, 0.4f, "go");
            _clips[(int)Sfx.Star] = ProcAudio.Blip(1568f, 0.25f, "star");

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = NewSource(null, false);

            _music = NewSource(ProcAudio.MusicLoop(), true);
            _engine = NewSource(ProcAudio.EngineLoop(), true);
            _drift = NewSource(ProcAudio.DriftLoop(), true);
            _siren = NewSource(ProcAudio.SirenLoop(), true);
            _rain = NewSource(ProcAudio.RainLoop(), true);
            _music.Play();
            _rain.Play();
        }

        AudioSource NewSource(AudioClip clip, bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = loop;
            s.clip = clip;
            s.volume = 0f;
            return s;
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            AudioListener.volume = master;
            _musicVolume = music;
            _sfxVolume = sfx;
        }

        public void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            AudioSource s = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % Voices;
            s.pitch = pitch;
            s.volume = volume * _sfxVolume;
            s.PlayOneShot(_clips[(int)sfx]);
        }

        public static void PlaySfx(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.Play(sfx, volume, pitch);
        }

        /// <summary>Continuous driving sounds, called each frame by the session (zero values fade them out).</summary>
        public void SetDriving(float speed01, float throttle01, float drift01, float sirenProximity01)
        {
            _engineTarget = 0.18f + 0.22f * throttle01 + 0.15f * speed01;
            _engine.pitch = 0.55f + speed01 * 1.35f + throttle01 * 0.1f;
            _driftTarget = drift01 * 0.55f;
            _sirenTarget = sirenProximity01 * 0.35f;
            EnsurePlaying(_engine);
            EnsurePlaying(_drift);
            EnsurePlaying(_siren);
        }

        public void StopDriving()
        {
            _engineTarget = 0f;
            _driftTarget = 0f;
            _sirenTarget = 0f;
        }

        static void EnsurePlaying(AudioSource s)
        {
            if (!s.isPlaying) s.Play();
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f);
            _engine.volume = Mathf.Lerp(_engine.volume, _engineTarget * _sfxVolume, k);
            _drift.volume = Mathf.Lerp(_drift.volume, _driftTarget * _sfxVolume, k);
            _siren.volume = Mathf.Lerp(_siren.volume, _sirenTarget * _sfxVolume, k);
            _music.volume = Mathf.Lerp(_music.volume, _musicVolume * 0.7f, k);
            _rain.volume = Mathf.Lerp(_rain.volume, 0.25f * _sfxVolume, k);
            // Pause (timeScale 0) mutes the driving loops so a paused game is quiet.
            if (Time.timeScale == 0f) { _engine.volume = 0f; _drift.volume = 0f; _siren.volume = 0f; }
        }
    }
}
