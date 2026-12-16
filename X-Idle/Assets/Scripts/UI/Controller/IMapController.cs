using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;

namespace UI.Controller
{
    internal interface IMapController : IMonoNode
    {
        void Show(IBobbleDispatcher dispatcher, Func<DistrictName, bool> canEnter);
    }
}
