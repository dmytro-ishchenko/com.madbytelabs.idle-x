namespace MadByteLabs.Analytics
{
    public interface IAnalyticsProvider
    {
        void Track(string eventId, float? value);
        void TrackResource(bool source, string currency, float amount, string itemType, string itemId);
    }
}
