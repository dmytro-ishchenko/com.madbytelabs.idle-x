using UnityEngine;

namespace MadByteLabs.Analytics
{
    public sealed class DebugAnalyticsProvider : IAnalyticsProvider
    {
        public void Track(string eventId, float? value)
        {
            Debug.Log(value.HasValue ? $"Analytics {eventId} = {value.Value}" : $"Analytics {eventId}");
        }

        public void TrackResource(bool source, string currency, float amount, string itemType, string itemId)
        {
            Debug.Log($"Analytics {(source ? "source" : "sink")} {currency} {amount} ({itemType}/{itemId})");
        }
    }
}
