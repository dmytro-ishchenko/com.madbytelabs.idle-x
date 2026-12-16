using System;
using System.Collections.Generic;
using Data.ContentLibrary.Templates;
using UI.Enum;

namespace UI.Event.Context
{
    internal class ShowDistrictInfoContext : IShowPopupContext
    {
        public ShowDistrictInfoContext(SceneTemplate district, string entryLabel, Action enter, IReadOnlyList<int> plotCounts)
        {
            District = district;
            EntryLabel = entryLabel;
            Enter = enter;
            PlotCounts = plotCounts;
        }

        public PopupType PopupType => PopupType.DistrictInfo;
        public SceneTemplate District { get; }
        public string EntryLabel { get; }
        public Action Enter { get; }
        public IReadOnlyList<int> PlotCounts { get; }
    }
}
