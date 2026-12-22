using Common.Pattern;
using UnityEngine;

namespace Sound
{
    public class SoundSystem : MonoSingleton<SoundSystem>
    {
        private const string EffectVolumeKey = "EffectVolume";
        private const string AmbientVolumeKey = "AmbientVolume";
        private SoundTemplate m_soundTemplate;
        private AudioSource m_ambientSource;
        private AudioSource m_effectSource;
        private AudioSource m_curtainSource;
        private float m_curtainOpenness = 1f;
        private const float GateOpenPitch = 0.82f;
        // The latch hits at 1.55 s in Big Valve Close B. Match the 1.5 s curtain travel.
        private const float GateClosePitch = 1.55f / 1.5f;
        private const float CurtainGain = 0.28f;
        private AudioSource m_construction;
        private AudioSource m_upgrade;
        private int m_constructionCount;
        private int m_upgradeCount;
        private SoundType m_lastEffect;
        private double m_lastPlayTime = -1;

        public float EffectVolume => m_effectSource.volume;
        public float AmbientVolume { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            m_soundTemplate = Resources.Load<SoundTemplate>("SoundTemplate");
            if (!FindAnyObjectByType<AudioListener>())
                gameObject.AddComponent<AudioListener>();

            m_ambientSource = CreateSource(AmbientVolumeKey);
            m_ambientSource.loop = true;
            AmbientVolume = m_ambientSource.volume;
            m_curtainSource = CreateSource(EffectVolumeKey);
            m_curtainSource.pitch = GateOpenPitch;
            m_effectSource = CreateSource(EffectVolumeKey);
            m_construction = CreateSource(EffectVolumeKey);
            m_upgrade = CreateSource(EffectVolumeKey);
            m_construction.loop = m_upgrade.loop = true;
        }

        private AudioSource CreateSource(string volumeKey)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(volumeKey, 1f));
            return source;
        }

        public void PlaySoundEffect(SoundType type)
        {
            if (EffectVolume <= 0 || !m_soundTemplate || !m_soundTemplate[type])
                return;

            // Several buildings may finish on the same update.
            double now = Time.unscaledTimeAsDouble;
            if (type == m_lastEffect && now - m_lastPlayTime < 0.08)
                return;

            m_lastEffect = type;
            m_lastPlayTime = now;
            if (type is SoundType.CurtainOpen or SoundType.CurtainClose)
            {
                m_curtainSource.Stop();
                m_curtainSource.volume = 0;
                m_curtainSource.clip = m_soundTemplate[type];
                m_curtainSource.pitch = type == SoundType.CurtainClose ? GateClosePitch : GateOpenPitch;
                m_curtainSource.Play();
                return;
            }

            m_effectSource.PlayOneShot(m_soundTemplate[type]);
        }

        private void Update()
        {
            if (!m_curtainSource.isPlaying)
                return;

            // Follow the clip clock even when gameplay is paused or pitch changes.
            float time = m_curtainSource.time;
            float remaining = m_curtainSource.clip.length - time;
            float envelope = Mathf.SmoothStep(0, 1, Mathf.Min(time / 0.09f, remaining / 0.18f));
            m_curtainSource.volume = EffectVolume * CurtainGain * envelope;
        }

        public void SetCurtainOpenness(float fraction)
        {
            m_curtainOpenness = Mathf.Clamp01(fraction);
            m_ambientSource.volume = AmbientVolume * m_curtainOpenness;
            m_construction.volume = m_upgrade.volume = EffectVolume * m_curtainOpenness;
        }

        public void PlayAmbientSound(SoundType type)
        {
            var clip = m_soundTemplate ? m_soundTemplate[type] : null;
            if (!clip)
            {
                m_ambientSource.Stop();
                m_ambientSource.clip = null;
                return;
            }

            if (m_ambientSource.clip == clip && m_ambientSource.isPlaying)
                return;

            m_ambientSource.clip = clip;
            m_ambientSource.Play();
        }

        // One voice per kind of work, shared by all visible sites.
        public void SetWorkActive(bool upgrading, bool active)
        {
            var source = upgrading ? m_upgrade : m_construction;
            ref int count = ref (upgrading ? ref m_upgradeCount : ref m_constructionCount);
            if (!active)
            {
                if (count > 0 && --count == 0)
                    source.Stop();
                return;
            }

            if (count++ != 0 || !m_soundTemplate)
                return;

            source.clip = m_soundTemplate[upgrading ? SoundType.UpgradeLoop : SoundType.ConstructionLoop];
            if (source.clip)
                source.Play();
        }

        public void SetEffectVolume(float volume)
        {
            m_effectSource.volume = Mathf.Clamp01(volume);
            m_construction.volume = m_upgrade.volume = EffectVolume * m_curtainOpenness;
            PlayerPrefs.SetFloat(EffectVolumeKey, EffectVolume);
        }

        public void SetAmbientVolume(float volume)
        {
            AmbientVolume = Mathf.Clamp01(volume);
            m_ambientSource.volume = AmbientVolume * m_curtainOpenness;
            PlayerPrefs.SetFloat(AmbientVolumeKey, AmbientVolume);
        }
    }
}
