using System.Collections;
using System.Linq;
using Data.Enum;
using NUnit.Framework;
using Sound;
using UI;
using UI.Popup;
using UnityEngine;
using UnityEngine.TestTools;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class SoundPlaybackTests
    {
        [Test]
        public void EachBuildingHasItsOwnAmbientLoop()
        {
            var template = Resources.Load<SoundTemplate>("SoundTemplate");
            var clips = new System.Collections.Generic.HashSet<AudioClip>();
            Assert.IsNull(BuildingDetailPopup.AmbientFor(BuildingType.DestroyedBuilding));
            foreach (BuildingType type in System.Enum.GetValues(typeof(BuildingType)))
            {
                if (type == BuildingType.DestroyedBuilding)
                    continue;
                var key = BuildingDetailPopup.AmbientFor(type);
                Assert.AreEqual(type + "Ambient", key.ToString());
                var clip = template[key.Value];
                Assert.IsNotNull(clip, type.ToString());
                Assert.IsTrue(clips.Add(clip), type.ToString());
                Assert.Greater(clip.length, 0);
            }
        }

        [UnityTest]
        public IEnumerator BuildingAmbientFadesThroughSilenceInBothDirections()
        {
            const string key = "AmbientVolume";
            bool hadVolume = PlayerPrefs.HasKey(key);
            var sound = SoundSystem.Instance;
            float volume = sound.AmbientVolume;
            float timeScale = Time.timeScale;
            try
            {
                var template = Resources.Load<SoundTemplate>("SoundTemplate");
                var scene = template[SoundType.IronworksAmbient];
                var building = template[SoundType.WorkshopAmbient];
                sound.PlayAmbientSound(SoundType.IronworksAmbient);
                sound.SetAmbientVolume(0.6f);
                var source = sound.GetComponents<AudioSource>().Single(s => s.clip == scene);
                Time.timeScale = 0;
                yield return null;

                IEnumerator CheckFade(SoundType? requested, AudioClip from, AudioClip to)
                {
                    sound.SetBuildingAmbient(requested);
                    double start = Time.unscaledTimeAsDouble;
                    float elapsed;
                    do
                    {
                        yield return null;
                        elapsed = (float)(Time.unscaledTimeAsDouble - start);
                        float gain = Mathf.Clamp01(Mathf.Abs(elapsed - 0.25f) / 0.25f);
                        Assert.AreEqual(gain * 0.6f, source.volume, 0.002f);
                        if (gain > 0.001f)
                            Assert.AreSame(elapsed < 0.25f ? from : to, source.clip);
                    } while (elapsed < 0.5f);
                    Assert.IsTrue(source.loop && source.isPlaying);
                }

                yield return CheckFade(SoundType.WorkshopAmbient, scene, building);
                sound.SetCurtainOpenness(0.5f);
                Assert.AreEqual(0.3f, source.volume, 0.001f);
                sound.SetAmbientVolume(0);
                Assert.AreEqual(0, source.volume);
                sound.SetCurtainOpenness(1);
                sound.SetAmbientVolume(0.6f);
                yield return CheckFade(null, building, scene);

                sound.SetBuildingAmbient(SoundType.WarehouseAmbient);
                yield return null;
                sound.SetBuildingAmbient(null);
                yield return new WaitForSecondsRealtime(0.55f);
                Assert.AreSame(scene, source.clip);
                Assert.AreEqual(0.6f, source.volume, 0.001f);
            }
            finally
            {
                Time.timeScale = timeScale;
                sound.SetAmbientVolume(volume);
                if (!hadVolume) PlayerPrefs.DeleteKey(key);
                Object.Destroy(sound.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator MissingClipsStaySilent()
        {
            var sound = SoundSystem.Instance;
            var field = typeof(SoundSystem).GetField("m_soundTemplate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var empty = ScriptableObject.CreateInstance<SoundTemplate>();
            try
            {
                field.SetValue(sound, empty);
                foreach (SoundType type in System.Enum.GetValues(typeof(SoundType)))
                    sound.PlaySoundEffect(type);
                sound.PlayAmbientSound(SoundType.MapAmbient);
                sound.SetBuildingAmbient(SoundType.WarehouseAmbient);
                sound.SetWorkActive(false, true);
                sound.SetWorkActive(true, true);
                yield return null;
                Assert.IsFalse(sound.GetComponents<AudioSource>().Any(source => source.isPlaying));
                sound.SetWorkActive(false, false);
                sound.SetWorkActive(true, false);
            }
            finally
            {
                Object.Destroy(empty);
                Object.Destroy(sound.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator WorkLoopsFadeOverTheLastHalfSecondOfTheLastVisibleJob()
        {
            var template = Resources.Load<SoundTemplate>("SoundTemplate");
            var sound = SoundSystem.Instance;
            var previous = sound.EffectVolume;
            bool hadVolume = PlayerPrefs.HasKey("EffectVolume");
            try
            {
                long buildMs = 800, upgradeMs = 500;
                System.Func<long> buildTimer = () => buildMs;
                System.Func<long> secondBuild = () => 1000;
                System.Func<long> upgradeTimer = () => upgradeMs;
                sound.SetEffectVolume(0.8f);
                sound.SetWorkActive(false, true, buildTimer);
                sound.SetWorkActive(true, true, upgradeTimer);
                var sources = sound.GetComponents<AudioSource>();
                var build = sources.Single(s => s.clip == template[SoundType.ConstructionLoop]);
                var upgrade = sources.Single(s => s.clip == template[SoundType.UpgradeLoop]);
                Assert.AreEqual(0.8f, build.volume);
                Assert.AreEqual(0.8f, upgrade.volume);

                buildMs = 250;
                upgradeMs = 125;
                yield return null;
                Assert.AreEqual(0.4f, build.volume, 0.001f);
                Assert.AreEqual(0.2f, upgrade.volume, 0.001f);
                sound.SetCurtainOpenness(0.5f);
                Assert.AreEqual(0.2f, build.volume, 0.001f);
                sound.SetEffectVolume(0.4f);
                Assert.AreEqual(0.05f, upgrade.volume, 0.001f);
                sound.SetCurtainOpenness(1f);

                sound.SetWorkActive(false, true, secondBuild);
                Assert.AreEqual(0.4f, build.volume);
                sound.SetWorkActive(false, false, secondBuild);
                Assert.AreEqual(0.2f, build.volume, 0.001f);
                upgradeMs = 0;
                yield return null;
                Assert.AreEqual(0, upgrade.volume);
                sound.SetWorkActive(true, false, upgradeTimer);
                Assert.IsFalse(upgrade.isPlaying);
                Assert.IsTrue(build.isPlaying);
                buildMs = 0;
                yield return null;
                Assert.AreEqual(0, build.volume);
                sound.SetWorkActive(false, false, buildTimer);
                Assert.IsFalse(build.isPlaying);
                sound.PlaySoundEffect(SoundType.Complete);
                yield return null;
                Assert.IsTrue(sources.Any(s => !s.loop && s.isPlaying && s.volume == sound.EffectVolume));
            }
            finally
            {
                sound.SetEffectVolume(previous);
                if (!hadVolume) PlayerPrefs.DeleteKey("EffectVolume");
                Object.Destroy(sound.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator ClipsPlayWithIndependentVolumes()
        {
            var template = Resources.Load<SoundTemplate>("SoundTemplate");
            Assert.IsNotNull(template);
            foreach (SoundType type in System.Enum.GetValues(typeof(SoundType)))
            {
                // Button presses and both curtain directions are intentionally silent.
                if (type is SoundType.Click or SoundType.CurtainOpen or SoundType.CurtainClose)
                {
                    Assert.IsNull(template[type], type.ToString());
                    continue;
                }
                // These optional cues have no approved audio yet.
                if (type is SoundType.Unlock or SoundType.Reward or SoundType.Travel)
                    continue;
                Assert.IsNotNull(template[type], type.ToString());
                Assert.Greater(template[type].length, 0, type.ToString());
            }

            bool hadAmbient = PlayerPrefs.HasKey("AmbientVolume");
            bool hadEffect = PlayerPrefs.HasKey("EffectVolume");
            var sound = SoundSystem.Instance;
            float ambient = sound.AmbientVolume;
            float effect = sound.EffectVolume;
            try
            {
                sound.SetAmbientVolume(0);
                sound.SetEffectVolume(0);
                sound.PlayAmbientSound(SoundType.MapAmbient);
                sound.PlaySoundEffect(SoundType.Build);
                yield return null;
                var sources = sound.GetComponents<AudioSource>();
                var background = sources.Single(source => source.clip == template[SoundType.MapAmbient]);
                var effects = sources.Single(source => !source.loop && source.pitch == 1f);
                Assert.AreEqual(0, background.volume);
                Assert.IsFalse(effects.isPlaying);
                sound.SetEffectVolume(0.25f);
                ButtonAudio.PlayClick();
                sound.PlaySoundEffect(SoundType.CurtainOpen);
                sound.PlaySoundEffect(SoundType.CurtainClose);
                yield return null;
                Assert.IsFalse(sources.Any(source => !source.loop && source.isPlaying));
                Assert.IsTrue(background.isPlaying);
                sound.PlaySoundEffect(SoundType.Complete);
                yield return null;
                Assert.IsTrue(effects.isPlaying, "Completion cue");
                Assert.AreEqual(0.25f, effects.volume);
                Assert.AreEqual(0, background.volume);
                sound.SetAmbientVolume(0.5f);
                Assert.IsTrue(background.isPlaying, "Ambient loop");
                Assert.AreEqual(0.5f, background.volume);
                sound.SetCurtainOpenness(0);
                sound.PlayAmbientSound(SoundType.CityCoreAmbient);
                Assert.AreEqual(0, background.volume);
                Assert.AreEqual(0.5f, sound.AmbientVolume);
                sound.SetCurtainOpenness(0.5f);
                Assert.AreEqual(0.25f, background.volume);
                sound.SetAmbientVolume(0.8f);
                Assert.AreEqual(0.4f, background.volume);
                sound.SetCurtainOpenness(1);
                Assert.AreEqual(0.8f, background.volume);
                sound.SetAmbientVolume(0.5f);
                Assert.AreSame(template[SoundType.CityCoreAmbient], background.clip);
                sound.PlayAmbientSound(SoundType.IronworksAmbient);
                Assert.AreSame(template[SoundType.IronworksAmbient], background.clip);

                sound.SetWorkActive(false, true);
                sound.SetWorkActive(false, true);
                sound.SetWorkActive(true, true);
                yield return null;
                var build = sources.Single(source => source.clip == template[SoundType.ConstructionLoop]);
                var upgrade = sources.Single(source => source.clip == template[SoundType.UpgradeLoop]);
                Assert.IsTrue(build.isPlaying && upgrade.isPlaying);
                sound.SetCurtainOpenness(0);
                Assert.AreEqual(0, build.volume);
                Assert.AreEqual(0, upgrade.volume);
                sound.SetCurtainOpenness(0.5f);
                Assert.AreEqual(0.125f, build.volume);
                Assert.AreEqual(0.125f, upgrade.volume);
                Assert.AreEqual(0.25f, background.volume);
                sound.SetCurtainOpenness(0);
                Assert.AreEqual(0, background.volume);
                sound.SetCurtainOpenness(1);
                Assert.AreEqual(sound.EffectVolume, build.volume);
                sound.SetEffectVolume(0);
                Assert.AreEqual(0, build.volume);
                Assert.AreEqual(0, upgrade.volume);
                Assert.AreEqual(0.5f, background.volume);
                sound.SetWorkActive(false, false);
                Assert.IsTrue(build.isPlaying);
                sound.SetWorkActive(false, false);
                Assert.IsFalse(build.isPlaying);
                Assert.IsTrue(upgrade.isPlaying);
                sound.SetWorkActive(true, false);
                Assert.IsFalse(upgrade.isPlaying);
                Assert.AreEqual(5, sound.GetComponents<AudioSource>().Length);
            }
            finally
            {
                sound.SetAmbientVolume(ambient);
                sound.SetEffectVolume(effect);
                if (!hadAmbient) PlayerPrefs.DeleteKey("AmbientVolume");
                if (!hadEffect) PlayerPrefs.DeleteKey("EffectVolume");
                Object.Destroy(sound.gameObject);
            }
        }
    }
}
