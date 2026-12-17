using UnityEngine;

namespace AdaptiveDuelArena.Audio
{
    /// <summary>
    /// Synthesizes clean procedural Cyber/Sci-Fi AudioClips at startup (zero external audio files,
    /// zero mutable static fields — Unity 6 UAL0010/0013 compliant) and provides Mute persistence.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        private const string MutePrefKey = "ADA_SfxMuted_v1";
        private const int SampleRate = 44100;

        [Header("Audio Settings")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.65f;

        private AudioSource _sfxSource;
        private AudioClip _playerShootClip;
        private AudioClip _aiShootClip;
        private AudioClip _dashClip;
        private AudioClip _hitClip;
        private AudioClip _powerUpPositiveClip;
        private AudioClip _trapNegativeClip;
        private AudioClip _levelClearClip;
        private AudioClip _gameOverClip;
        private AudioClip _uiClickClip;

        private bool _isMuted;
        private bool _initialized;

        public bool IsMuted => _isMuted;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            _sfxSource = GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;

            _isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            BuildSynthesizedClips();
        }

        public bool ToggleMute()
        {
            InitializeIfNeeded();
            _isMuted = !_isMuted;
            PlayerPrefs.SetInt(MutePrefKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
            if (!_isMuted) PlayUiClick();
            return _isMuted;
        }

        public void PlayPlayerShoot(bool doubleDamage = false)
        {
            PlayClip(_playerShootClip, doubleDamage ? 0.52f : 0.36f, doubleDamage ? 0.86f : UnityEngine.Random.Range(0.96f, 1.06f));
        }

        public void PlayAIShoot()
        {
            PlayClip(_aiShootClip, 0.28f, UnityEngine.Random.Range(0.92f, 1.04f));
        }

        public void PlayDash()
        {
            PlayClip(_dashClip, 0.45f, UnityEngine.Random.Range(0.95f, 1.08f));
        }

        public void PlayHit(bool isPlayerHit)
        {
            PlayClip(_hitClip, isPlayerHit ? 0.60f : 0.40f, isPlayerHit ? 0.82f : UnityEngine.Random.Range(1.02f, 1.16f));
        }

        public void PlayPowerUp(bool isPositive)
        {
            if (isPositive) PlayClip(_powerUpPositiveClip, 0.62f, 1.0f);
            else PlayClip(_trapNegativeClip, 0.65f, 1.0f);
        }

        public void PlayLevelClear()
        {
            PlayClip(_levelClearClip, 0.65f, 1.0f);
        }

        public void PlayGameOver()
        {
            PlayClip(_gameOverClip, 0.65f, 1.0f);
        }

        public void PlayUiClick()
        {
            PlayClip(_uiClickClip, 0.38f, 1.0f);
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            InitializeIfNeeded();
            if (_isMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * masterVolume));
        }

        private void BuildSynthesizedClips()
        {
            // Snappy high cyan laser pew.
            _playerShootClip = CreateSweepClip("SFX_PlayerShoot", 0.085f, 1080f, 360f, 0.38f, useNoise: false);

            // Deeper plasma pulse for AI boss.
            _aiShootClip = CreateSweepClip("SFX_AIShoot", 0.11f, 520f, 190f, 0.35f, useNoise: false);

            // Crisp air/energy dash whoosh.
            _dashClip = CreateSweepClip("SFX_Dash", 0.15f, 340f, 920f, 0.34f, useNoise: true);

            // Punchy short impact thud.
            _hitClip = CreateSweepClip("SFX_Hit", 0.10f, 240f, 75f, 0.46f, useNoise: true);

            // Bright ascending two-tone chime for positive power-ups.
            _powerUpPositiveClip = CreateArpeggioClip("SFX_PowerUpGood", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f, 0.40f);

            // Warning descending buzz for RED negative traps.
            _trapNegativeClip = CreateTrapBuzzClip("SFX_TrapBad", 0.30f, 240f, 125f, 0.45f);

            // Clean victory fanfare on stage clear.
            _levelClearClip = CreateArpeggioClip("SFX_LevelClear", new[] { 440f, 554.37f, 659.25f, 880f }, 0.09f, 0.42f);

            // Descending synth power-down on Game Over.
            _gameOverClip = CreateArpeggioClip("SFX_GameOver", new[] { 392f, 329.63f, 261.63f, 196f }, 0.12f, 0.42f);

            // Subtle UI click tick.
            _uiClickClip = CreateSweepClip("SFX_UiClick", 0.045f, 820f, 600f, 0.28f, useNoise: false);
        }

        private static AudioClip CreateSweepClip(string clipName, float duration, float startFreq, float endFreq, float amp, bool useNoise)
        {
            int length = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[length];
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float env = (1f - t) * (1f - t);
                float tone = Mathf.Sin(phase);
                float sample = useNoise
                    ? (tone * 0.55f + (UnityEngine.Random.Range(-1f, 1f) * 0.45f))
                    : (tone * 0.8f + Mathf.Sign(tone) * 0.2f);

                data[i] = sample * env * amp;
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string clipName, float[] notes, float noteDuration, float amp)
        {
            int samplesPerNote = Mathf.Max(64, Mathf.RoundToInt(SampleRate * noteDuration));
            int totalSamples = samplesPerNote * notes.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float phase = 0f;
                int offset = n * samplesPerNote;

                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)samplesPerNote;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float attack = Mathf.Clamp01(t * 14f);
                    float decay = 1f - (t * 0.72f);
                    float sample = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f);
                    data[offset + i] = sample * attack * decay * amp;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTrapBuzzClip(string clipName, float duration, float startFreq, float endFreq, float amp)
        {
            int length = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[length];
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                // Square-ish warning buzzer with two quick pulses.
                float pulse = Mathf.Sin(t * Mathf.PI * 4f) >= 0f ? 1f : 0.35f;
                float env = (1f - t * 0.85f) * pulse;
                float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.65f + Mathf.Sin(phase * 1.5f) * 0.35f;
                data[i] = wave * env * amp;
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
