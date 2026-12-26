using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Interface;
using Data.Model;
using Data.Persistent;
using Data.Utility;
using MadByteLabs.Tutorial;
using UI.Config;
using UI.Controller;
using UI.Popup;
using UI.Popup.Create;
using UI.Popup.Info;
using UI.Popup.Select;
using UI.Popup.Upgrade;
using UnityEngine;

namespace UI.Tutorial
{
    /// <summary>Connects the persistent HUD and the current city save to the tutorial package.</summary>
    [DisallowMultipleComponent]
    internal sealed class CityTutorial : MonoBehaviour, ITutorialProgressStorage
    {
        private const float WaitHintSeconds = 10f;
        private const float PopupHintSeconds = 7f;
        private const string Focus = "focus";
        private readonly HashSet<string> m_facts = new();
        private IApplicationData m_data;
        private PopupManager m_popups;
        private MenuController m_menu;
        private TutorialController m_controller;
        private CityTutorialOverlay m_overlay;
        private TutorialSequence m_sequence;
        private Transform m_scrap;
        private Transform m_city;
        private DistrictName? m_district;
        private Camera m_camera;
        private BasePopup m_popup;
        private BuildingElement m_selection;
        private bool m_hidden;
        private bool m_dirty;
        private string m_temporaryHint;
        private float m_hideAtSeconds;
        private string m_cost = string.Empty;
        private string m_building = string.Empty;
        private Sprite m_buildingIcon;

        internal void Initialize(PopupManager popups, MenuController menu, Transform scrap)
        {
            m_sequence = Resources.Load<TutorialSequence>("CityCoreTutorial");
            if (!m_sequence)
            {
                Debug.LogWarning("City Core tutorial sequence is missing.", this);
                enabled = false;
                return;
            }

            m_popups = popups;
            m_menu = menu;
            m_scrap = scrap;
            m_controller = gameObject.AddComponent<TutorialController>();
            m_controller.PlayOnStart = false;
            m_controller.ResolveText = ResolveText;
            m_overlay = gameObject.AddComponent<CityTutorialOverlay>();
            m_controller.Presenter = m_overlay;
        }

        // The HUD refreshes after successful transactions, construction and production ticks.
        internal void Invalidate() => m_dirty = true;

        // The HUD is rebound after travel, resume and a full city reset. Read the new save in each case.
        internal void Bind(IApplicationData data, DistrictName? district, Transform cityTarget)
        {
            if (!m_controller)
            {
                return;
            }

            m_data = data;
            m_district = district;
            m_city = cityTarget;
            m_camera = district.HasValue ? Camera.main : null;
            m_temporaryHint = null;
            m_dirty = true;
            m_facts.Clear();
            m_controller.Pause(true);
            m_controller.Play(m_sequence, m_facts.Contains, this);
        }

        private void Update()
        {
            if (m_controller.Runner == null ||
                m_controller.Runner.Status is TutorialStatus.Completed or TutorialStatus.Skipped)
            {
                return;
            }

            var popup = m_popups.ActivePopup;
            var selection = popup is CreateBuildingPopup create ? create.Selection : null;
            bool hidden = m_menu.IsOpen || m_data.AppStatus != AppStatus.Running ||
                (popup && popup is not (DistrictInfoPopup or CreateBuildingPopup or
                    SelectBuildingPopup or UpgradeBuildingPopup));
            if (m_temporaryHint != null && m_controller.Runner.Current?.Id == m_temporaryHint &&
                Time.unscaledTime >= m_hideAtSeconds)
            {
                m_dirty = true;
            }

            if (!m_dirty && hidden == m_hidden && m_popup == popup && m_selection == selection)
            {
                return;
            }

            m_dirty = false;
            m_popup = popup;
            m_selection = selection;
            m_hidden = hidden;
            if (hidden)
            {
                m_controller.Pause(true);
                return;
            }

            // Evaluate once after the transaction, when both the model and the popup have settled.
            m_facts.Clear();
            var (hint, target) = Evaluate();
            if (target && target.gameObject.activeInHierarchy && ShouldShow(hint))
            {
                m_overlay.SetContext(m_popup?.Panel, GetIcon(hint, target));
                m_controller.Register(Focus, target);
                m_facts.Add(hint);
            }

            if (m_controller.Runner.Status == TutorialStatus.Paused)
            {
                m_controller.Pause(false);
            }
            else
            {
                m_controller.Refresh();
            }
        }

        private Sprite GetIcon(string hint, Transform target)
        {
            var config = UIConfig.Instance;
            if (!m_district.HasValue)
            {
                return config.TutorialMap;
            }

            if (target == m_scrap)
            {
                return config.TutorialScrap;
            }

            return hint.EndsWith(".plot", System.StringComparison.Ordinal) ? config.BuildAvailable : m_buildingIcon;
        }

        // Clear long waits and leave the whole dialog accessible after the initial instruction.
        private bool ShouldShow(string hint)
        {
            if (!m_popup && !hint.EndsWith(".wait", System.StringComparison.Ordinal))
            {
                m_temporaryHint = null;
                return true;
            }

            if (m_temporaryHint != hint)
            {
                m_temporaryHint = hint;
                m_hideAtSeconds = Time.unscaledTime + (m_popup ? PopupHintSeconds : WaitHintSeconds);
            }

            return Time.unscaledTime < m_hideAtSeconds;
        }

        private (string, Transform) Evaluate()
        {
            var hq = FindBuilding(BuildingType.MainBuilding);
            bool hqReady = hq?.Level >= 2;
            // Older saves can contain city milestones without the two entry steps.
            if (m_district == DistrictName.CityCore || hqReady || m_controller.Runner.CompletedCount > 0)
            {
                m_facts.Add("city.entered");
            }

            if (hqReady)
            {
                m_facts.Add("hq.ready");
                m_facts.Add("power.ready");
                m_facts.Add("yard.ready");
                m_facts.Add("storage.ready");
                m_facts.Add("production.ready");
                return default;
            }

            var farm = FindBuilding(BuildingType.EnergyFarm);
            var yard = FindBuilding(BuildingType.ScrapYard);
            var storage = FindBuilding(BuildingType.Warehouse);
            bool powerReady = Record(farm, "power.ready");
            bool yardReady = Record(yard, "yard.ready");
            bool storageReady = Record(storage, "storage.ready");
            bool productionReady = Record(yard, "production.ready", 2);

            if (!m_district.HasValue)
            {
                return m_popup switch
                {
                    null => ("city.map", m_city),
                    DistrictInfoPopup district => ("city.enter", district.CityEntry),
                    _ => default
                };
            }

            if (m_district != DistrictName.CityCore)
            {
                return default;
            }

            if (!powerReady)
            {
                return farm == null ? Build("power", BuildingType.EnergyFarm) : default;
            }

            if (!yardReady)
            {
                return yard == null ? Build("yard", BuildingType.ScrapYard) : default;
            }

            if (!storageReady)
            {
                return storage == null ? Build("storage", BuildingType.Warehouse) : default;
            }

            return productionReady ? Upgrade("hq", hq) : Upgrade("production", yard);
        }

        private bool Record(BuildingModel building, string fact, int level = 1)
        {
            if (building == null || building.IsConstructing || building.Level < level)
            {
                return false;
            }

            m_facts.Add(fact);
            return true;
        }

        private BuildingModel FindBuilding(BuildingType type)
        {
            BuildingModel best = null;
            if (m_data.UserBuildingsData.TryGetBuildingsByType(type, out var buildings))
            {
                foreach (var building in buildings)
                {
                    if (building.DistrictOwner == DistrictName.CityCore &&
                        (best == null || (best.IsConstructing && !building.IsConstructing) ||
                         building.Level > best.Level))
                    {
                        best = building;
                    }
                }
            }

            return best;
        }

        private (string, Transform) Build(string stage, BuildingType type)
        {
            if (m_popup && m_popup is not CreateBuildingPopup)
            {
                return default;
            }

            foreach (IBuildingTemplate template in m_data.GetAvailableBuilding())
            {
                if (template.BuildingContext.BuildingType != type)
                {
                    continue;
                }

                var requirements = m_data.GetCreateBuildingContext(template);
                if (!requirements.HasValidCost || !requirements.MeetsRequirements)
                {
                    return default;
                }

                m_building = template.Name;
                m_buildingIcon = template.IconSmall;
                if (!CanAfford(requirements.Resources))
                {
                    return !m_popup ? (stage + ".wait", m_scrap) : default;
                }

                bool rebuilding = m_controller.Runner.IsComplete(stage + ".plot");
                if (m_popup is CreateBuildingPopup create)
                {
                    var row = create.GetAvailableRow(type);
                    if (!row)
                    {
                        return default;
                    }

                    bool selected = row == create.Selection;
                    var target = selected ? create.BuildTarget : row.transform;
                    return (rebuilding ? "rebuild" : stage + (selected ? ".build" : ".choose"), target);
                }

                return (rebuilding ? "rebuild" : stage + ".plot", NearestPlot());
            }

            return default;
        }

        private (string, Transform) Upgrade(string stage, BuildingModel building)
        {
            if (building == null || building.IsBusy)
            {
                return default;
            }

            m_buildingIcon = building.Template.IconSmall;
            var upgrade = m_data.GetUpgradeBuildingContext(building);
            if (!CanAfford(upgrade.RequirementsModel.Resources))
            {
                return !m_popup ? (stage + ".wait", m_scrap) : default;
            }

            if (!upgrade.CanUpgrade)
            {
                return default;
            }

            return m_popup switch
            {
                null => (stage + ".open", m_data.UserPlaceHolderData[building.Id].Transform),
                SelectBuildingPopup select when select.BuildingId == building.Id =>
                    (stage + ".review", select.UpgradeTarget),
                UpgradeBuildingPopup confirm when confirm.BuildingId == building.Id =>
                    (stage + ".confirm", confirm.UpgradeTarget),
                _ => default
            };
        }

        private bool CanAfford(IList<ResourceContextModel> costs)
        {
            if (costs == null || costs.Count == 0)
            {
                return true;
            }

            foreach (var cost in costs)
            {
                m_cost = $"{DataUtility.ValueToString(cost.RequireAmount)} {cost.Name}";
                if (cost.Count < cost.RequireAmount)
                {
                    return false;
                }
            }

            return true;
        }

        private Transform NearestPlot()
        {
            Transform best = null;
            float nearestDistanceSquared = float.MaxValue;
            foreach (var plot in m_data.UserPlaceHolderData.Values)
            {
                if (plot.DistrictOwner != DistrictName.CityCore || plot.Status != PlaceHolderStatus.Unlocked ||
                    !plot.Transform || !m_camera)
                {
                    continue;
                }

                var point = m_camera.WorldToScreenPoint(plot.Transform.position);
                float score = ((Vector2)point - Screen.safeArea.center).sqrMagnitude;
                if (point.z > 0 && score < nearestDistanceSquared)
                {
                    best = plot.Transform;
                    nearestDistanceSquared = score;
                }
            }

            return best;
        }

        private string ResolveText(string text) =>
            text.Replace("{cost}", m_cost).Replace("{building}", m_building);

        TutorialProgress ITutorialProgressStorage.Load(string key)
        {
            var saved = m_data.Tutorial;
            return saved?.Key == key
                ? new TutorialProgress { completed = saved.Completed, skipped = saved.Skipped }
                : null;
        }

        void ITutorialProgressStorage.Save(string key, TutorialProgress progress) =>
            m_data.SaveTutorial(new TutorialSave(key, progress.completed, progress.skipped));
    }
}
