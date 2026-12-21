using Common.Pattern.BobbleEvent;
using Data.Enum;

namespace UI.Event
{
    internal sealed class OpenBuildingsEventArgs : IEventArgs { }
    internal sealed class OpenBalanceEventArgs : IEventArgs { }
    internal sealed class OpenMapEventArgs : IEventArgs { }
    internal sealed class OpenCityInfoEventArgs : IEventArgs { }

    internal class OpenDistrictInfoEventArgs: IEventArgs
    {
        public OpenDistrictInfoEventArgs(DistrictName districtName)
        {
            DistrictName = districtName;
        }

        public DistrictName DistrictName { get; }
    }
}
