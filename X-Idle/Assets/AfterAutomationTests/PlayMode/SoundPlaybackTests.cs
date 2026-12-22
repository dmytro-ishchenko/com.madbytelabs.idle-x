using System.Collections;
using System.Linq;
using NUnit.Framework;
using Sound;
using UnityEngine;
using UnityEngine.TestTools;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class SoundPlaybackTests
    {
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
        public IEnumerator ClipsPlayWithIndependentVolumes()
        {
            var template = Resources.Load<SoundTemplate>("SoundTemplate");
            Assert.IsNotNull(template);
            foreach (SoundType type in System.Enum.GetValues(typeof(SoundType)))
            {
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
                sound.PlaySoundEffect(SoundType.CurtainOpen);
                var curtain = sources.Single(source => source.clip == template[SoundType.CurtainOpen]);
                Assert.AreEqual(0, curtain.volume);
                yield return new WaitForSecondsRealtime(0.35f);
                Assert.Greater(curtain.volume, 0);
                Assert.Less(curtain.volume, sound.EffectVolume * 0.3f);
                Assert.Greater(curtain.time, 0);
                sound.PlaySoundEffect(SoundType.CurtainClose);
                Assert.AreSame(template[SoundType.CurtainClose], curtain.clip);
                Assert.AreNotSame(template[SoundType.CurtainOpen], curtain.clip);
                Assert.Greater(curtain.pitch, 0);
                yield return new WaitForSecondsRealtime(0.25f);
                float closingTime = curtain.time;
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.IsTrue(curtain.isPlaying);
                Assert.Greater(curtain.volume, 0);
                Assert.Greater(curtain.time, closingTime);
                sound.PlaySoundEffect(SoundType.CurtainOpen);
                Assert.Greater(curtain.pitch, 0);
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
