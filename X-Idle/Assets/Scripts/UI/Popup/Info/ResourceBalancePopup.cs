using System;
using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Model;
using Data.Utility;
using TMPro;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal sealed class ResourceBalancePopup : BasePopup
    {
        private const float RowHeight = 96;
        private static readonly Color Ink = new Color32(235, 211, 177, 255);
        private static readonly Color Secondary = new Color32(185, 166, 139, 255);
        private static readonly Color Gold = new Color32(237, 179, 77, 255);
        private static readonly Color Gain = new Color32(193, 215, 132, 255);
        private static readonly Color Loss = new Color32(255, 156, 121, 255);
        private readonly List<Row> m_rows = new();
        private readonly RectTransform[] m_groups = new RectTransform[3];
        private RectTransform m_content;
        private GameObject m_confirm;
        private TMP_Text m_buildingName, m_district, m_level;
        private Image m_portrait;
        private IApplicationData m_data;
        private Action<BuildingModel> m_visit;
        private BuildingModel m_target;
        private (GameResourceType type, bool production)? m_expanded;
        private int m_count;

        internal static ResourceBalancePopup Create(BasePopup reference)
        {
            var root = Box(reference.transform.parent, "Resource Balance", 0, 0, 0, 0);
            root.gameObject.SetActive(false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<Image>().color = new Color32(0, 0, 0, 82);
            var popup = root.gameObject.AddComponent<ResourceBalancePopup>();
            popup.InheritArtwork(reference);
            popup.Build(root);
            root.gameObject.SetActive(true);
            popup.EnablePopup(false);
            return popup;
        }

        private void Build(RectTransform root)
        {
            var panel = Box(root, "Panel", 0, 0, 1000, 1520);
            ConfigurePanel(panel, Header(panel, "RESOURCE BALANCE"));
            var caption = Label(panel, "Current rates per minute", 0, 535, 896, 62, 40, Artwork.Body);
            caption.color = Secondary;
            caption.alignment = TextAlignmentOptions.Center;

            var viewport = Box(panel, "Viewport", 0, -108, 896, 1208);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            m_content = Box(viewport, "Resources", 0, 0, 896, 0);
            m_content.anchorMin = m_content.anchorMax = m_content.pivot = new Vector2(.5f, 1);
            scroll.content = m_content;

            for (int i = 0; i < m_groups.Length; i++)
            {
                var group = Box(m_content, "Rows", 0, 0, 896, 0);
                group.anchorMin = group.anchorMax = group.pivot = new Vector2(.5f, 1);
                Skin(group, Artwork.Rows).raycastTarget = false;
                m_groups[i] = group;
            }
            BuildConfirmation(panel);
        }

        private Button Header(RectTransform panel, string title)
        {
            Skin(panel, Artwork.Frame);
            float top = panel.sizeDelta.y * .5f;
            Label(panel, title, 0, top - 99, 764, 122, 85.65f, Artwork.Heading)
                .alignment = TextAlignmentOptions.Center;
            Box(panel, "Header Divider", 0, top - 177, 896, 4).gameObject.AddComponent<Image>().color = Gold;
            var close = Box(panel, "Close", 438, top - 61, 100, 100);
            var hit = close.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var glyph = Box(close, "Glyph", 0, 0, 50, 50).gameObject.AddComponent<Image>();
            glyph.sprite = Artwork.Close;
            var button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = glyph;
            return button;
        }

        private void BuildConfirmation(RectTransform panel)
        {
            var shade = Box(panel, "Confirmation", 0, 0, 1000, 1520);
            shade.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .72f);
            m_confirm = shade.gameObject;
            var dialog = Box(shade, "Visit building", 0, 0, 1000, 752);
            Header(dialog, "GO TO BUILDING?").onClick.AddListener(Cancel);
            var portrait = Box(dialog, "Portrait", -281, 4, 330, 330);
            m_portrait = Box(portrait, "Building", 0, 0, 304, 304).gameObject.AddComponent<Image>();
            m_portrait.preserveAspect = true;
            Skin(Box(portrait, "Focus", 0, 0, 330, 330), Artwork.Focus);
            m_buildingName = Label(dialog, "", 182, 105, 518, 106, 78);
            m_district = Label(dialog, "", 182, 9, 518, 72, 52, Artwork.Body);
            m_district.color = Secondary;
            var chip = Box(dialog, "Level", 54, -98, 262, 92);
            Skin(chip, Artwork.Level);
            m_level = Label(chip, "", 0, 0, 238, 86, 66);
            m_level.alignment = TextAlignmentOptions.Center;
            Box(dialog, "Divider", 0, -186, 896, 4).gameObject.AddComponent<Image>().color = Gold;
            ButtonAt(dialog, "Cancel", -231, Artwork.Olive).onClick.AddListener(Cancel);
            ButtonAt(dialog, "Go to building", 231, Artwork.Amber).onClick.AddListener(() =>
            {
                if (m_target != null) m_visit(m_target);
            });
            Cancel();
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            var args = (ShowBalanceContext)context;
            m_data = args.Data;
            m_visit = args.Visit;
            m_content.anchoredPosition = Vector2.zero;
            m_data.OnUserResourcesChanged += Refresh;
            Refresh(m_data.UserResources);
            base.Show(context, complete);
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            if (m_data != null) m_data.OnUserResourcesChanged -= Refresh;
            m_data = null;
            m_visit = null;
            m_expanded = null;
            Cancel();
        }

        private void OnDestroy() => ClearPopup();

        private void Cancel()
        {
            m_confirm.SetActive(false);
            m_target = null;
        }

        private void Refresh(UserResources resources)
        {
            var balances = m_data.GetResourceBalance();
            if (m_expanded is { } key)
            {
                bool visible = false;
                foreach (var row in balances)
                    if (row.Type == key.type)
                        visible = (key.production ? row.Producers : row.Consumers).Count > 0;
                if (!visible) m_expanded = null;
            }
            m_count = 0;
            Section(balances, true);
            Section(balances, false);
            Add("BALANCE", "Net / min", null, Ink, storage: "Stored / Capacity", header: true);
            int first = m_count;
            foreach (var item in balances)
            {
                var magnitude = DataUtility.ValueToString(Math.Abs(item.Net));
                var sign = magnitude == "0" ? "" : item.Net > 0 ? "+" : "-";
                var color = sign == "" ? Ink : item.Net > 0 ? Gain : Loss;
                Add(item.Name, sign + magnitude, item.Icon, color,
                    storage: $"{DataUtility.ValueToString(item.Stored)} / {DataUtility.ValueToString(item.Capacity)}");
            }
            LayoutGroup(2, first);
            for (int i = m_count; i < m_rows.Count; i++)
                m_rows[i].Root.gameObject.SetActive(false);
            m_content.sizeDelta = new Vector2(896, m_count * RowHeight);
        }

        private void Section(IReadOnlyList<ResourceBalance> balances, bool production)
        {
            Add(production ? "PRODUCTION" : "CONSUMPTION", "", null, Ink, header: true);
            int start = m_count;
            foreach (var item in balances)
            {
                var buildings = production ? item.Producers : item.Consumers;
                if (buildings.Count == 0) continue;
                var key = (item.Type, production);
                bool open = m_expanded == key;
                float amount = production ? item.Production : item.Consumption;
                Add(item.Name, $"{DataUtility.ValueToString(amount)}    {(open ? "−" : "+")}", item.Icon, Ink, () =>
                {
                    m_expanded = open ? null : key;
                    Refresh(m_data.UserResources);
                });
                if (!open) continue;
                foreach (var building in buildings)
                {
                    string district = building.DistrictOwner switch
                    {
                        DistrictName.CityCore => "City Core",
                        DistrictName.OldTown => "Old Town",
                        _ => building.DistrictOwner.ToString()
                    };
                    Add(building.Template.Name, $"Lv. {building.Level}    {district}   ›",
                        building.Template.IconSmall, Ink, () =>
                        {
                            m_target = building;
                            m_portrait.sprite = PopupSprite(building.Template.IconWide ?? building.Template.IconSmall);
                            m_buildingName.text = building.Template.Name;
                            m_district.text = district;
                            m_level.text = $"Lv. {building.Level}";
                            m_confirm.SetActive(true);
                        }, true);
                }
            }
            if (start == m_count) Add("No active buildings", "", null, Secondary);
            LayoutGroup(production ? 0 : 1, start);
        }

        private void LayoutGroup(int index, int first)
        {
            var group = m_groups[index];
            group.anchoredPosition = new Vector2(0, -first * RowHeight);
            group.sizeDelta = new Vector2(896, (m_count - first) * RowHeight);
            for (int i = first; i < m_count; i++)
                m_rows[i].Rule.enabled = i > first;
        }

        private sealed class Row
        {
            public RectTransform Root;
            public Image Icon, Rule;
            public TMP_Text Title, Value, Storage;
            public Button Button;
            public Action Click;
        }

        private void Add(string title, string value, Sprite icon, Color color, Action click = null,
            bool child = false, string storage = null, bool header = false)
        {
            if (m_count == m_rows.Count)
            {
                var root = Box(m_content, "Row", 0, -(m_count + .5f) * RowHeight, 876, RowHeight);
                root.anchorMin = root.anchorMax = new Vector2(.5f, 1);
                var surface = root.gameObject.AddComponent<Image>();
                var row = new Row
                {
                    Root = root,
                    Rule = Box(root, "Row Separator", 0, RowHeight / 2, 856, 3).gameObject.AddComponent<Image>(),
                    Button = root.gameObject.AddComponent<Button>(),
                    Icon = Box(root, "Icon", -398, 0, 84, 84).gameObject.AddComponent<Image>(),
                    Title = Label(root, "", 0, 0, 0, 88, 43),
                    Value = Label(root, "", 194, 0, 478, 88, 40),
                    Storage = Label(root, "", 278, 0, 310, 88, 38)
                };
                row.Storage.alignment = row.Value.alignment = TextAlignmentOptions.MidlineRight;
                row.Rule.color = new Color32(99, 83, 57, 255);
                row.Rule.raycastTarget = false;
                row.Icon.preserveAspect = true;
                row.Button.targetGraphic = surface;
                row.Button.onClick.AddListener(() => row.Click?.Invoke());
                m_rows.Add(row);
            }

            var current = m_rows[m_count++];
            current.Root.gameObject.SetActive(true);
            current.Click = click;
            current.Button.enabled = click != null;
            current.Button.targetGraphic.color = child ? new Color(0, 0, 0, .24f) : Color.clear;
            current.Rule.enabled = false;
            current.Icon.enabled = icon != null;
            current.Icon.sprite = PopupSprite(icon);
            current.Icon.rectTransform.anchoredPosition = new Vector2(child ? -327 : -380, 0);
            float left = icon == null ? -420 : child ? -272 : -324;
            float right = value.Length == 0 ? 420 : storage == null ? 10 : -68;
            current.Title.rectTransform.anchoredPosition = new Vector2((left + right) / 2, 0);
            current.Title.rectTransform.sizeDelta = new Vector2(right - left, 88);
            current.Title.font = header ? Artwork.Heading : child ? Artwork.Body : Artwork.Number;
            current.Title.fontSizeMax = header ? 50 : child ? 40 : 48;
            current.Title.text = title;
            current.Title.color = value.Length == 0 ? color : Ink;
            current.Storage.text = storage ?? string.Empty;
            current.Storage.font = current.Value.font = header ? Artwork.Body : Artwork.Number;
            current.Storage.fontSizeMax = current.Value.fontSizeMax = header ? 36 : child ? 40 : 48;
            current.Storage.rectTransform.anchoredPosition = new Vector2(276, 0);
            current.Storage.rectTransform.sizeDelta = new Vector2(284, 88);
            current.Value.rectTransform.anchoredPosition = new Vector2(storage == null ? 219 : 24, 0);
            current.Value.rectTransform.sizeDelta = new Vector2(storage == null ? 398 : 168, 88);
            current.Value.text = value;
            current.Value.color = color;
        }

        private static RectTransform Box(Transform parent, string title, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
            TMP_FontAsset font = null)
        {
            var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font ?? Artwork.Number;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = text;
            label.color = Ink;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static Image Skin(RectTransform rect, Sprite sprite)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        private Button ButtonAt(Transform parent, string title, float x, Sprite sprite)
        {
            var rect = Box(parent, title, x, -272, 434, 112);
            var surface = Skin(rect, sprite);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            Label(rect, title, 0, 0, 406, 92, 55.59f).alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}

namespace UI.Event.Context
{
    internal readonly struct ShowBalanceContext : IShowPopupContext
    {
        public ShowBalanceContext(IApplicationData data, Action<BuildingModel> visit)
        {
            Data = data;
            Visit = visit;
        }

        public PopupType PopupType => PopupType.ResourceBalance;
        public IApplicationData Data { get; }
        public Action<BuildingModel> Visit { get; }
    }
}
