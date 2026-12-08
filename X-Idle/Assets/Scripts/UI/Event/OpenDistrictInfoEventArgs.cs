using Common.Pattern.BobbleEvent;
using Data.Enum;

namespace UI.Event
{
    internal class OpenDistrictInfoEventArgs: IEventArgs
    {
        public OpenDistrictInfoEventArgs(DistrictName districtName)
        {
            DistrictName = districtName;
        }

        public DistrictName DistrictName { get; }
    }
}
