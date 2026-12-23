using System;
using System.Collections.Generic;
using Data.Enum;
using Data.Model;
using Data.Model.Popup;
using Data.Persistent;
using MadByteLabs.Analytics;
using UnityEngine;

namespace Data
{
    public static class AfterAnalytics
    {
        internal static readonly GameResourceType[] Resources =
        {
            GameResourceType.Scrap, GameResourceType.Energy, GameResourceType.Food,
            GameResourceType.Water, GameResourceType.Data, GameResourceType.Parts
        };

        internal static void Track(string eventId, float? value = null) => AnalyticsService.Track(eventId, value);

        internal static void Building(string action, BuildingModel building, int level)
        {
            Track($"building:{action}:{building.DistrictOwner}:{building.Template.BuildingContext.BuildingType}:L{level}",
                Time.realtimeSinceStartup);
        }

        internal static float[] CaptureResources(UserResources stocks)
        {
            if (!AnalyticsService.IsEnabled)
                return null;

            var amounts = new float[Resources.Length];
            for (int i = 0; i < Resources.Length; i++)
                amounts[i] = stocks.GetGameResourceValue(Resources[i]);
            return amounts;
        }

        internal static void TrackTransaction(UserResources stocks, float[] before, string action, string itemId)
        {
            if (before == null)
                return;

            for (int i = 0; i < Resources.Length; i++)
            {
                float delta = stocks.GetGameResourceValue(Resources[i]) - before[i];
                if (delta != 0)
                    AnalyticsService.TrackResource(delta > 0, Resources[i].ToString(), Math.Abs(delta),
                        action, itemId);
            }
        }

        internal static void TrackRejectedBuilding(string action, BuildingRejection rejection)
        {
            ReportRejection(action, rejection, true);
        }

        public static void TrackBuildUnavailable(CreateBuildingRequirementsContext context, bool attempted)
        {
            ReportRejection("build", context.Rejection, attempted, context.Resources);
        }

        public static void TrackBlockedUpgrade(UpgradeBuildingContext context)
        {
            ReportRejection("upgrade", context.Rejection, false, context.RequirementsModel.Resources);
        }

        private static void ReportRejection(string action, BuildingRejection rejection, bool attempted,
            IEnumerable<ResourceContextModel> previewCosts = null)
        {
            if (!AnalyticsService.IsEnabled || !rejection.IsRejected)
                return;

            string building = rejection.Building?.ToString() ?? "UnknownBuilding";
            string reasonEvent = attempted ? "rejection_reason" : "blocked_reason";
            string shortageEvent = attempted ? "shortage" : "blocked_shortage";
            string requirementEvent = attempted ? "requirement" : "blocked_requirement";

            // Preserve existing aggregate rejection counters. Details use a separate event prefix.
            if (attempted)
                Track($"transaction:rejected:{action}");
            Track($"transaction:{reasonEvent}:{action}:{rejection.Reason}:{building}");

            if (rejection.RequiredBuilding.HasValue && rejection.MissingLevels > 0)
                Track($"transaction:{requirementEvent}:{action}:{building}:{rejection.RequiredBuilding}",
                    rejection.MissingLevels);

            if (rejection.Reason != BuildingRejectionReason.InsufficientResources)
                return;
            if (rejection.MissingResources != null)
                foreach (var (type, amount) in rejection.MissingResources)
                    Track($"transaction:{shortageEvent}:{action}:{building}:{type}", amount);
            else if (previewCosts != null)
                foreach (var cost in previewCosts)
                {
                    float missing = cost.RequireAmount - cost.Count;
                    if (missing > 0 && float.IsFinite(missing))
                        Track($"transaction:{shortageEvent}:{action}:{building}:{cost.ResourceType}", missing);
                }
        }

        internal static void Tutorial(TutorialSave previous, TutorialSave current)
        {
            if (!AnalyticsService.IsEnabled || current == null)
                return;

            bool sameSequence = previous != null && previous.Key == current.Key;
            var completed = new HashSet<string>(sameSequence ? previous.Completed : Array.Empty<string>());
            foreach (string id in current.Completed)
                if (completed.Add(id))
                    Track($"tutorial:step:{id}", Time.realtimeSinceStartup);

            if (current.Skipped && (!sameSequence || !previous.Skipped))
                Track("tutorial:skipped");
        }
    }
}
