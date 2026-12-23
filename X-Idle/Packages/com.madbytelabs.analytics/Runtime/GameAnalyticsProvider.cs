using GameAnalyticsSDK;
using UnityEngine;

namespace MadByteLabs.Analytics
{
    internal sealed class GameAnalyticsProvider : IAnalyticsProvider
    {
        internal static bool Initialize(string[] currencies, string[] itemTypes)
        {
            var settings = Resources.Load<GameAnalyticsSDK.Setup.Settings>("GameAnalytics/Settings");
            if (settings == null)
                return false;

            int platform = settings.Platforms.IndexOf(Application.platform);
            if (platform < 0 || string.IsNullOrWhiteSpace(settings.GetGameKey(platform)) ||
                string.IsNullOrWhiteSpace(settings.GetSecretKey(platform)))
                return false;

            settings.SubmitErrors = false;
            settings.NativeErrorReporting = false;
            settings.UseManualSessionHandling = false;
            foreach (string currency in currencies)
                if (!settings.ResourceCurrencies.Contains(currency))
                    settings.ResourceCurrencies.Add(currency);
            foreach (string itemType in itemTypes)
                if (!settings.ResourceItemTypes.Contains(itemType))
                    settings.ResourceItemTypes.Add(itemType);
            if (!GameAnalytics.Initialized)
            {
                new GameObject("GameAnalytics").AddComponent<GameAnalytics>();
                GameAnalytics.EnableAdvertisingIdTracking(false);
                GameAnalytics.Initialize();
            }
            return GameAnalytics.Initialized;
        }

        public void Track(string eventId, float? value)
        {
            if (value.HasValue)
                GameAnalytics.NewDesignEvent(eventId, value.Value);
            else
                GameAnalytics.NewDesignEvent(eventId);
        }

        public void TrackResource(bool source, string currency, float amount, string itemType, string itemId)
        {
            GameAnalytics.NewResourceEvent(source ? GAResourceFlowType.Source : GAResourceFlowType.Sink,
                currency, amount, itemType, itemId);
        }
    }
}
