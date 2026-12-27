using System.Collections.Generic;
using System.Linq;
using Data;
using Data.Enum;
using Data.Interface;
using Data.Model;
using Data.Persistent;
using Data.Utility;
using MadByteLabs.Analytics;
using MadByteLabs.Tutorial;
using UI.Config;
using UI.Controller;
using UI.Enum;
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
        private static readonly TutorialStep BuildingsHint = new("menu.buildings",
            "Menu  ›  <color=#FFBF4A>Buildings</color>\nGo to any building in any district.", Focus);
        private static readonly TutorialStep BalanceHint = new("menu.balance",
            "Menu  ›  <color=#FFBF4A>Balance</color>\nCompare production and consumption.", Focus);

        private readonly HashSet<string> m_facts = new();
        private readonly HashSet<string> m_seenHints = new();
        private TutorialStep m_menuHint;
        private float m_hintDeadline;
        private bool m_menuOpen;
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
            m_menuHint = null;
            m_dirty = true;
            m_facts.Clear();
            m_controller.Pause(true);
            m_controller.Play(m_sequence, m_facts.Contains, this);
        }

        private void Update()
        {
            var runner = m_controller.Runner;
            if (runner == null || runner.Status == TutorialStatus.Skipped ||
                (runner.Status == TutorialStatus.Completed && m_menuHint == null && m_seenHints.Count == 2))
            {
                return;
            }

            var popup = m_popups.ActivePopup;
            var selection = popup is CreateBuildingPopup create ? create.Selection : null;
            bool hidden = m_data.AppStatus != AppStatus.Running ||
                (popup && popup is not (DistrictInfoPopup or CreateBuildingPopup or
                    SelectBuildingPopup or UpgradeBuildingPopup));
            if (m_temporaryHint != null && m_controller.Runner.Current?.Id == m_temporaryHint &&
                Time.unscaledTime >= m_hideAtSeconds)
            {
                m_dirty = true;
            }

            bool expired = m_menuHint != null && Time.unscaledTime >= m_hintDeadline;
            if (!m_dirty && !expired && m_menuOpen == m_menu.IsOpen && hidden == m_hidden &&
                m_popup == popup && m_selection == selection)
            {
                return;
            }

            m_dirty = false;
            m_popup = popup;
            m_selection = selection;
            m_hidden = hidden;
            m_menuOpen = m_menu.IsOpen;

            if (m_menuHint != null && (expired || hidden || popup))
                DismissMenuHint();

            // Menu hints can appear after the City Core introduction has finished.
            if (!hidden && !popup && ShowMenuHint())
                return;

            if (hidden || m_menuOpen)
            {
                m_controller.Pause(true);
                return;
            }

            if (runner.Status == TutorialStatus.Completed)
                return;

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

        private bool ShowMenuHint()
        {
            var hint = m_menuHint;
            if (hint == null)
            {
                if (!m_seenHints.Contains(BuildingsHint.Id) && m_district == DistrictName.Ironworks &&
                    m_data.UserBuildingsData.GetBuiltGroups(m_data.UserPlaceHolderData)
                        .Any(group => group.Any(building => building.DistrictOwner == DistrictName.Ironworks)))
                {
                    hint = BuildingsHint;
                }
                else if (!m_seenHints.Contains(BalanceHint.Id) && HasTwoEnergyConsumers())
                {
                    hint = BalanceHint;
                }
            }

            if (hint == null)
                return false;

            var item = m_menu.GetItem(hint == BuildingsHint ? MenuElement.Buildings : MenuElement.ResourceBalance);
            if (!item)
                return false;

            if (m_menuHint == null)
                m_controller.Pause(true);

            m_controller.Register(Focus, m_menuOpen ? item.Target : m_menu.ToggleTarget);
            m_overlay.SetContext(m_menuOpen ? m_menu.Panel : null, item.Icon);
            if (m_menuHint == null)
            {
                m_menuHint = hint;
                m_hintDeadline = Time.unscaledTime + WaitHintSeconds;
                m_overlay.ShowHint(hint, DismissMenuHint);
                m_seenHints.Add(hint.Id);
                var key = m_sequence.GetStorageKey(m_controller.Profile);
                var saved = m_data.Tutorial;
                SaveProgress(key, saved?.Key == key ? saved.Completed : System.Array.Empty<string>(), false);
            }
            return true;
        }

        private bool HasTwoEnergyConsumers()
        {
            if (!m_data.UserBuildingsData.TryGetBuildingsByUseResourceType(GameResourceType.Energy,
                    out var consumers) || consumers.Count < 2)
                return false;

            // Use the same city-wide production tick as Balance. Stalled buildings have zero actual use.
            var energy = m_data.GetResourceBalance().FirstOrDefault(row => row.Type == GameResourceType.Energy);
            return energy != null && energy.Input.Entries.Count(entry => entry.Actual > 0) >= 2;
        }

        private void DismissMenuHint()
        {
            m_menuHint = null;
            m_overlay.Hide();
            m_dirty = true;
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
            m_seenHints.Clear();
            if (saved?.Key != key)
                return null;

            var completed = saved.Completed;
            foreach (var id in completed)
                if (id == BuildingsHint.Id || id == BalanceHint.Id)
                    m_seenHints.Add(id);

            return new TutorialProgress { completed = completed, skipped = saved.Skipped };
        }

        void ITutorialProgressStorage.Save(string key, TutorialProgress progress)
        {
            var previous = m_data.Tutorial;
            SaveProgress(key, progress.completed, progress.skipped);

            // The runner counts only required steps. Saved progress can also contain menu hints.
            if (!progress.skipped && progress.completed.Length == m_controller.Runner.Count &&
                (previous?.Key != key || progress.completed.Except(previous.Completed).Any()))
            {
                AnalyticsService.Track("tutorial:completed", Time.realtimeSinceStartup);
            }
        }

        // The intro runner only retains its own step IDs. Keep optional hints in the same city checkpoint.
        private void SaveProgress(string key, string[] completed, bool skipped) =>
            m_data.SaveTutorial(new TutorialSave(key, completed.Union(m_seenHints).ToArray(), skipped));
    }
}
