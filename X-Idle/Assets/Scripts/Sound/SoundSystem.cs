using System;
using System.Collections.Generic;
using Common.Pattern;
using UnityEngine;

namespace Sound
{
    public class SoundSystem : MonoSingleton<SoundSystem>
    {
        private const string EffectVolumeKey = "EffectVolume";
        private const string AmbientVolumeKey = "AmbientVolume";
        private const float AmbientFadeSeconds = 0.25f;
        private const int WorkFadeMilliseconds = 500;
        private const float MinWorkPulseGap = 4f;
        private const float MaxWorkPulseGap = 9f;
        private SoundTemplate m_soundTemplate;
        private AudioSource m_ambientSource;
        private AudioClip m_sceneAmbient;
        private AudioClip m_buildingAmbient;
        private int m_sceneSample;
        private float m_ambientGain = 1f;
        private AudioSource m_effectSource;
        private AudioSource m_curtainSource;
        private float m_curtainOpenness = 1f;
        private const float GateOpenPitch = 0.82f;
        // The latch hits at 1.55 s in Big Valve Close B. Match the 1.5 s curtain travel.
        private const float GateClosePitch = 1.55f / 1.5f;
        private const float CurtainGain = 0.28f;
        private AudioSource m_workStart;
        private AudioSource m_workFinish;
        private AudioSource m_workPulse;
        private float m_pulseGain = 1f;
        private double m_nextPulseTime;
        private AudioSource m_construction;
        private AudioSource m_upgrade;
        private readonly List<Func<long>> m_constructionTimers = new();
        private readonly List<Func<long>> m_upgradeTimers = new();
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
            m_workStart = CreateSource(EffectVolumeKey);
            m_workFinish = CreateSource(EffectVolumeKey);
            m_workPulse = CreateSource(EffectVolumeKey);
            m_construction = CreateSource(EffectVolumeKey);
            m_upgrade = CreateSource(EffectVolumeKey);
            m_construction.loop = m_upgrade.loop = true;
            ApplyWorkCueVolumes();
        }

        private AudioSource CreateSource(string volumeKey)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(volumeKey, 1f));
            return source;
        }

        public void PlayDialogueCue()
        {
            if (EffectVolume > 0 && m_soundTemplate && m_soundTemplate[SoundType.Open])
                m_effectSource.PlayOneShot(m_soundTemplate[SoundType.Open], .22f * m_curtainOpenness);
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
            UpdateAmbient(Time.unscaledDeltaTime);
            ApplyWorkVolumes();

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
            ApplyWorkCueVolumes();
            ApplyAmbientVolume();
            ApplyWorkVolumes();
        }

        public void PlayAmbientSound(SoundType type)
        {
            var clip = m_soundTemplate ? m_soundTemplate[type] : null;
            if (m_sceneAmbient != clip)
            {
                m_sceneAmbient = clip;
                m_sceneSample = 0;
            }

            // Scene navigation already fades the audio with the curtains.
            if (m_buildingAmbient || (m_ambientSource.clip == clip && m_ambientSource.isPlaying))
                return;

            m_ambientGain = 1f;
            SwitchAmbientClip(clip);
            ApplyAmbientVolume();
        }

        public void SetBuildingAmbient(SoundType? type)
        {
            m_buildingAmbient = type.HasValue && m_soundTemplate ? m_soundTemplate[type.Value] : null;
        }

        private void UpdateAmbient(float deltaTime)
        {
            // Follow the latest request, including a close or replacement mid-fade.
            var target = m_buildingAmbient ? m_buildingAmbient : m_sceneAmbient;
            float step = deltaTime / AmbientFadeSeconds;
            if (m_ambientSource.clip != target)
            {
                if (step < m_ambientGain)
                {
                    m_ambientGain -= step;
                    ApplyAmbientVolume();
                    return;
                }

                // Switch only at silence. Carry any fractional frame into the fade-in.
                step -= m_ambientGain;
                m_ambientGain = 0f;
                ApplyAmbientVolume();
                if (m_sceneAmbient && m_ambientSource.clip == m_sceneAmbient)
                    m_sceneSample = m_ambientSource.timeSamples;
                SwitchAmbientClip(target);
            }

            if (m_ambientGain < 1f)
            {
                m_ambientGain = Mathf.Min(1f, m_ambientGain + step);
                ApplyAmbientVolume();
            }
        }

        private void SwitchAmbientClip(AudioClip clip)
        {
            m_ambientSource.Stop();
            m_ambientSource.clip = clip;
            if (!clip)
                return;

            if (clip == m_sceneAmbient && m_sceneSample > 0)
                m_ambientSource.timeSamples = m_sceneSample;
            m_ambientSource.Play();
        }

        private void ApplyAmbientVolume() =>
            m_ambientSource.volume = AmbientVolume * m_curtainOpenness * m_ambientGain;

        // A crew can finish one order and start the next on the same tick.
        // Keep the bell independent. A new start always takes priority over the previous start.
        public void PlayWorkCue(SoundType type, bool sustained = false)
        {
            bool done = type is SoundType.Complete or SoundType.UpgradeComplete or SoundType.ClearRubbleComplete;
            var source = done ? m_workFinish : m_workStart;
            if ((done && source.isPlaying) || source.volume <= 0 || !m_soundTemplate || !m_soundTemplate[type])
                return;

            m_workPulse.Stop();
            source.Stop();
            source.clip = m_soundTemplate[type];
            source.Play();
            if (done)
                return;

            // Short jobs already start a hammer loop. Clearance uses the debris cue itself.
            if (sustained && type is SoundType.Build or SoundType.Upgrade)
                PlayPulseClip(type == SoundType.Build ? SoundType.ConstructionLoop : SoundType.UpgradeLoop);
            ScheduleNextPulse();
        }

        public void PlayWorkPulse(SoundType type, float remainingSeconds)
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < m_nextPulseTime || m_workPulse.volume <= 0 ||
                m_workStart.isPlaying || m_workFinish.isPlaying || m_workPulse.isPlaying)
                return;

            if (PlayPulseClip(type, remainingSeconds))
                ScheduleNextPulse();
        }

        // The next live animation beat after this deadline may play, shared across visible crews.
        private void ScheduleNextPulse() =>
            m_nextPulseTime = Time.unscaledTimeAsDouble + UnityEngine.Random.Range(MinWorkPulseGap, MaxWorkPulseGap);

        private bool PlayPulseClip(SoundType type, float remainingSeconds = float.PositiveInfinity)
        {
            var clip = m_soundTemplate ? m_soundTemplate[type] : null;
            if (!clip || remainingSeconds < clip.length)
                return false;

            // The debris recording is much quieter than either hammer.
            m_pulseGain = type switch
            {
                SoundType.ClearRubble => .85f,
                SoundType.UpgradeLoop => .18f,
                _ => .25f
            };
            ApplyWorkCueVolumes();
            m_workPulse.clip = clip;
            m_workPulse.Play();
            return true;
        }

        // One voice per kind of short work, shared by all visible sites.
        public void SetWorkActive(bool upgrading, bool active, Func<long> remainingMs = null)
        {
            var source = upgrading ? m_upgrade : m_construction;
            var timers = upgrading ? m_upgradeTimers : m_constructionTimers;
            if (!active)
            {
                if (!timers.Remove(remainingMs))
                    return;
                if (timers.Count == 0)
                {
                    source.volume = 0;
                    source.Stop();
                    return;
                }
            }
            else
                timers.Add(remainingMs);

            ApplyWorkVolume(source, timers);
            if (!active || timers.Count != 1 || !m_soundTemplate)
                return;

            source.clip = m_soundTemplate[upgrading ? SoundType.UpgradeLoop : SoundType.ConstructionLoop];
            if (source.clip)
                source.Play();
        }

        private void ApplyWorkVolumes()
        {
            if (m_constructionTimers.Count > 0)
                ApplyWorkVolume(m_construction, m_constructionTimers);
            if (m_upgradeTimers.Count > 0)
                ApplyWorkVolume(m_upgrade, m_upgradeTimers);
        }

        private void ApplyWorkVolume(AudioSource source, List<Func<long>> timers)
        {
            // Fade only when the last visible job of this kind is about to finish.
            long remaining = 0;
            foreach (var timer in timers)
            {
                remaining = Math.Max(remaining, timer?.Invoke() ?? WorkFadeMilliseconds);
                if (remaining >= WorkFadeMilliseconds)
                    break;
            }

            float gain = Mathf.Clamp01(remaining / (float)WorkFadeMilliseconds);
            source.volume = EffectVolume * m_curtainOpenness * gain;
        }

        private void ApplyWorkCueVolumes()
        {
            float gain = EffectVolume * m_curtainOpenness;
            m_workStart.volume = m_workFinish.volume = gain;
            m_workPulse.volume = gain * m_pulseGain;
            // A hidden district or a paused app must not resume an old one-shot.
            if (gain <= 0)
            {
                m_workStart.Stop();
                m_workFinish.Stop();
                m_workPulse.Stop();
            }
        }

        public void SetEffectVolume(float volume)
        {
            m_effectSource.volume = Mathf.Clamp01(volume);
            ApplyWorkCueVolumes();
            ApplyWorkVolumes();
            PlayerPrefs.SetFloat(EffectVolumeKey, EffectVolume);
        }

        public void SetAmbientVolume(float volume)
        {
            AmbientVolume = Mathf.Clamp01(volume);
            ApplyAmbientVolume();
            PlayerPrefs.SetFloat(AmbientVolumeKey, AmbientVolume);
        }
    }
}
