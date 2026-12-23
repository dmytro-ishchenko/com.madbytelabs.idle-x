using System;
using UnityEngine;

namespace MadByteLabs.Analytics
{
    public static class AnalyticsService
    {
        private static IAnalyticsProvider s_provider;

        public static bool IsEnabled => s_provider != null;

        public static void Configure(IAnalyticsProvider provider) => s_provider = provider;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => s_provider = null;

        public static void Track(string eventId, float? value = null)
        {
            if (s_provider == null || (value.HasValue && !float.IsFinite(value.Value)))
                return;

            try
            {
                s_provider.Track(eventId, value);
            }
            catch (Exception exception)
            {
                DisableAfterFailure(exception);
            }
        }

        public static void TrackResource(bool source, string currency, float amount, string itemType, string itemId)
        {
            if (s_provider == null || amount <= 0 || !float.IsFinite(amount))
                return;

            try
            {
                s_provider.TrackResource(source, currency, amount, itemType, itemId);
            }
            catch (Exception exception)
            {
                DisableAfterFailure(exception);
            }
        }

        private static void DisableAfterFailure(Exception exception)
        {
            s_provider = null;
            Debug.LogWarning($"Analytics disabled for this session: {exception.GetType().Name}");
        }
    }
}
