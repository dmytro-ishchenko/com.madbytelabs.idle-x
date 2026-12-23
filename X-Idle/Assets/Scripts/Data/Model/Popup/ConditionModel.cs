namespace Data.Model.Popup
{
    public class ConditionModel
    {
        public ConditionModel(float efficiency, RateLimit limit)
        {
            Efficiency = efficiency;
            Limit = limit;
        }

        public float Efficiency { get; }
        public RateLimit Limit { get; }
    }
}