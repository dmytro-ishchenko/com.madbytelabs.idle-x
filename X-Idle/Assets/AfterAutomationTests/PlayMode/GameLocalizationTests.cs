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
        [TestCase("en")]
        [TestCase("uk")]
        public async Task EachCollectionLoadsItsOwnTranslations(string code)
        {
            await Loc.InitializeAsync();
            var settings = LocalizationSettings.Instance;
            var locale = settings.GetLocale(code);
            var keys = new[]
            {
                LocKeys.Common.Cancel, LocKeys.Hud.Menu.CityMap, LocKeys.Settings.Title,
                LocKeys.Buildings.EnergyFarm.Name, LocKeys.Resources.Energy.Name, LocKeys.Districts.CityCore.Name,
                LocKeys.Construction.Build, LocKeys.Restoration.Protocol.Progress, LocKeys.Tutorial.City.Map,
                LocKeys.Notifications.RequirementsNotMet, LocKeys.Offline.Title, LocKeys.Characters.Speaker.Marcus.Name,
                LocKeys.Dialogue.Dlg.Hq.Introduce._001, LocKeys.Journal.Title
            };

            foreach (var key in keys)
            {
                Assert.That(LocalizationService.SplitKey(key, out var collection, out var name), Is.True, key);
                var table = await settings.Database.GetTableAsync(collection, locale);
                Assert.That(table, Is.Not.Null, key);
                Assert.That(table.LocaleIdentifier, Is.EqualTo(locale.Identifier), key);
                Assert.That(table.GetEntry<IStringEntry>(name)?.Value, Is.Not.Null.And.Not.Empty, key);
                foreach (var entry in table.SharedData.Entries)
                {
                    string text = table.GetEntry<IStringEntry>(entry.Id)?.Value;
                    Assert.That(string.IsNullOrWhiteSpace(text), Is.False, $"{collection}.{entry.Key} ({code})");
                }
            }
        }

        [TestCase("en")]
        [TestCase("uk")]
        public async Task SmartStringsFormatProgressTutorialAndJournal(string code)
        {
            await Loc.InitializeAsync();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                string progress = await Loc.GetAsync(LocKeys.Restoration.Protocol.Progress, 3, 10);
                Assert.That(progress, Does.Contain("03 / 10"));

                var args = new System.Collections.Generic.Dictionary<string, object> { ["cost"] = 42 };
                string hint = await Loc.GetAsync(LocKeys.Tutorial.Storage.Wait, args);
                Assert.That(hint, Does.EndWith(">42</color>"));
                Assert.That(await Loc.GetAsync(LocKeys.Tutorial.Storage.WaitBody), Is.Not.Empty);

                async Task<string> Form(int count)
                {
                    string text = await Loc.GetAsync(LocKeys.Journal.MessageCount, count);
                    Assert.That(text, Does.StartWith(count + " ").And.Not.Contain("{"));
                    return text.Substring(text.IndexOf(' ') + 1);
                }

                string one = await Form(1);
                Assert.That(await Form(5), Is.Not.EqualTo(one));
                if (code == "uk")
                {
                    Assert.That(await Form(2), Is.EqualTo(one));
                    Assert.That(await Form(21), Is.EqualTo(one));
                    Assert.That(await Form(11), Is.EqualTo(await Form(5)));
                }
                else
                {
                    Assert.That(await Form(2), Is.Not.EqualTo(one));
                }
            }
            finally
            {
                LocalizationSettings.SelectedLocale = original;
            }
        }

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
