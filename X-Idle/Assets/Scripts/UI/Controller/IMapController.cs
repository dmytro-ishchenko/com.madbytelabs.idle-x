using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using UnityEngine;

namespace UI.Controller
{
    internal interface IMapController : IMonoNode
    {
        RectTransform TopDivider { get; }
        Transform GetDistrictTarget(DistrictName district);
        void Show(IBobbleDispatcher dispatcher, Func<DistrictName, bool> canEnter);
    }
}
