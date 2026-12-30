using System.Linq;
using System.Threading.Tasks;
using MadByteLabs.Localization;
using NUnit.Framework;
using Unity.Localization;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class GameLocalizationTests
    {
        [Test]
        public async Task StartupUsesSystemLanguageWithEnglishFallback()
        {
            await Loc.InitializeAsync();
            var settings = LocalizationSettings.Instance;
            Assert.That(settings.StartupSelectors.First(), Is.TypeOf<SystemLocaleSelector>());
            Assert.That(Loc.AvailableLanguages, Does.Contain("en").And.Contain("uk"));
            Assert.That(Loc.DefaultLanguage, Is.EqualTo("en"));
            Assert.That(Loc.AvailableLanguages, Does.Contain(Loc.CurrentLanguage));

            var fallbacks = LocalizationService.Fallbacks(settings, settings.GetLocale("uk"));
            CollectionAssert.AreEqual(new[] { "uk", "en" }, fallbacks.Select(locale => locale.Code));
        }

        [Test]
        public async Task SwitchingLanguageRefreshesSettingsAndRestoresPreference()
        {
            await Loc.InitializeAsync();
            const string preference = "MadByteLabs.Localization.Language";
            bool hadPreference = PlayerPrefs.HasKey(preference);
            string previous = PlayerPrefs.GetString(preference);
            var original = LocalizationSettings.SelectedLocale;
            int changes = 0;
            void Changed() => changes++;

            try
            {
                await Loc.SetLanguageAsync("en");
                var english = await Loc.GetAsync(LocKeys.Settings.Title);
                Assert.That(english, Is.Not.Empty.And.Not.EqualTo(LocKeys.Settings.Title));

                Loc.LanguageChanged += Changed;
                await Loc.SetLanguageAsync("uk");
                var ukrainian = await Loc.GetAsync(LocKeys.Settings.Title);
                Assert.That(ukrainian, Is.Not.Empty.And.Not.EqualTo(LocKeys.Settings.Title).And.Not.EqualTo(english));
                Assert.That(Loc.Get(LocKeys.Settings.Title), Is.EqualTo(ukrainian));
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetString(preference), Is.EqualTo("uk"));

                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("en");
                using var restarted = new LocalizationService();
                await restarted.InitializeAsync();
                Assert.That(restarted.CurrentLanguage, Is.EqualTo("uk"));
                Assert.That(restarted.Get(LocKeys.Settings.Title), Is.EqualTo(ukrainian));
            }
            finally
            {
                Loc.LanguageChanged -= Changed;
                if (hadPreference)
                    PlayerPrefs.SetString(preference, previous);
                else
                    PlayerPrefs.DeleteKey(preference);
                LocalizationSettings.SelectedLocale = original;
            }
        }
    }
}
