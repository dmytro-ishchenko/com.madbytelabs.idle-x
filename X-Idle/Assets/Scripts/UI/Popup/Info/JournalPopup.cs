using System;
using System.Collections.Generic;
using System.Linq;
using Data.Narrative;
using TMPro;
using UI.Config;
using UI.Controller;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UI.Controller.DialogueWidgets;

namespace UI.Popup.Info
{
    internal sealed class JournalPopup : BasePopup
    {
        private const int PageSize = 4;
        private static readonly Color Gold = new Color32(255, 190, 79, 255);
        private static readonly Color Cream = new Color32(249, 227, 193, 255);
        private static readonly Color Muted = new Color32(202, 172, 123, 255);
        private readonly List<JournalEntry> m_filtered = new();
        private readonly Row[] m_rows = new Row[PageSize];
        private readonly Button[] m_modes = new Button[3];
        private IReadOnlyList<JournalEntry> m_entries;
        private RectTransform m_list, m_detail, m_speakers;
        private Button m_speaker, m_unread, m_prev, m_next;
        private TMP_Text m_title, m_empty, m_pageNumber, m_name, m_role, m_context, m_text;
        private Image m_portrait;
        private string m_speakerId;
        private string m_opening;
        private int m_openedFrame;
        private bool m_onlyUnread;
        private int m_page;

        internal IDialogueJournal Data { get; set; }

        internal static JournalPopup Create(Transform curtains)
        {
            var root = DialogueWidgets.Node(curtains.parent, "Journal", 0, 0, 0, 0);
            root.SetSiblingIndex(curtains.GetSiblingIndex());
            root.gameObject.SetActive(false);
            root.anchorMax = Vector2.one;
            root.pivot = Vector2.one * .5f;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            var popup = root.gameObject.AddComponent<JournalPopup>();
            var art = UIConfig.Instance.TutorialArtwork;
            var dimmer = Graphic(root, "Background", null, 0, 0, 0, 0);
            dimmer.rectTransform.anchorMax = Vector2.one;
            dimmer.rectTransform.pivot = Vector2.one * .5f;
            dimmer.color = new Color32(11, 8, 5, 140);
            var frame = Graphic(root, "Panel", art.Frame, 0, 0, 900, 1410);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = true;
            var panel = frame.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            var close = Graphic(panel, "Close", null, 764, 1274, 120, 120);
            close.color = Color.clear;
            Graphic(close.transform, "Cross", art.Close, 36, 36, 48, 48).preserveAspect = true;
            popup.Configure(panel, art, Clickable(dimmer), Clickable(close));
            root.gameObject.SetActive(true);
            return popup;
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (!m_list)
                Build();
            m_speakerId = null;
            m_onlyUnread = false;
            m_page = 0;
            ShowList();
            base.Show(context, complete);
        }

        private void Update()
        {
            if (!IsActive || !m_list)
                return;
            // Wait until the full message has had a frame on screen.
            if (m_opening != null && Time.frameCount > m_openedFrame)
            {
                Data?.Read(m_opening);
                m_opening = null;
            }
            if (m_list.gameObject.activeSelf && m_entries != Data?.Entries)
                ShowList();
        }

        private void Build()
        {
            m_title = Center(Panel, "Title", Artwork.Heading, 130, 1268, 640, 115, 94, Cream);
            Graphic(Panel, "Rule", null, 48, 1250, 804, 4).color = Gold;
            m_list = Pane("Entries");
            m_detail = Pane("Detail");
            m_speakers = Pane("Speakers");

            m_speaker = Choice(m_list, "Filter", "", 48, 1112, 425, OpenSpeakers);
            m_unread = Choice(m_list, "Unread", "", 491, 1112, 361, () =>
            {
                m_onlyUnread = !m_onlyUnread;
                m_page = 0;
                ShowList();
            });
            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                m_rows[i] = new Row(m_list, Artwork, i, () => OpenEntry(m_filtered[m_page * PageSize + index]));
            }
            m_empty = Center(m_list, "Empty", Artwork.Body, 60, 620, 780, 204, 47, Cream);
            m_empty.textWrappingMode = TextWrappingModes.Normal;
            m_prev = Choice(m_list, "Previous", "Prev", 48, 278, 228, () => { m_page--; ShowList(); });
            m_next = Choice(m_list, "Next", "Next", 624, 278, 228, () => { m_page++; ShowList(); });
            m_pageNumber = Center(m_list, "Page", Artwork.Number, 288, 278, 324, 102, 44, Cream);

            Graphic(m_list, "Rule", null, 48, 249, 804, 3).color = Muted;
            Label(m_list, "Notifications", Artwork.Heading, 48, 157, 800, 84, 55, Cream).text = "SHOW DIALOGUE CARDS";
            string[] titles = { "All", "Story only", "Off" };
            for (int i = 0; i < titles.Length; i++)
            {
                var mode = (DialogueNotifications)i;
                m_modes[i] = Choice(m_list, mode.ToString(), titles[i], 48 + 273 * i, 48, 258, () =>
                {
                    Data?.SetNotifications(mode);
                    ShowList();
                });
            }

            m_portrait = Graphic(m_detail, "Portrait", null, 225, 792, 450, 450);
            m_portrait.preserveAspect = true;
            Graphic(m_detail, "Nameplate", Artwork.Level, 175, 736, 550, 100).type = Image.Type.Sliced;
            m_name = Center(m_detail, "Name", Artwork.Number, 196, 736, 508, 100, 66, Gold);
            m_role = Center(m_detail, "Role", Artwork.Number, 48, 648, 804, 84, 46, Cream);
            m_context = Center(m_detail, "Context", Artwork.Body, 48, 572, 804, 74, 40, Muted);
            Graphic(m_detail, "Rule", null, 48, 554, 804, 3).color = Muted;
            m_text = Label(m_detail, "Text", Artwork.Body, 64, 193, 772, 322, 52, Cream);
            m_text.alignment = TextAlignmentOptions.TopLeft;
            m_text.textWrappingMode = TextWrappingModes.Normal;
            m_text.fontSizeMin = 28;
            Choice(m_detail, "Back", "Back to journal", 48, 48, 804, ShowList);
        }

        private RectTransform Pane(string name) => DialogueWidgets.Node(Panel, name, 0, 0, 900, 1250);

        private void SelectPane(RectTransform pane, string title)
        {
            m_opening = null;
            m_title.text = title;
            m_list.gameObject.SetActive(pane == m_list);
            m_detail.gameObject.SetActive(pane == m_detail);
            m_speakers.gameObject.SetActive(pane == m_speakers);
        }

        private void ShowList()
        {
            SelectPane(m_list, "JOURNAL");
            m_entries = Data?.Entries;
            m_filtered.Clear();
            int unread = 0;
            string speaker = "All speakers";
            if (m_entries != null)
                foreach (var entry in m_entries)
                {
                    if (m_speakerId != null && entry.SpeakerId != m_speakerId)
                        continue;
                    if (m_speakerId != null)
                        speaker = entry.Speaker;
                    if (entry.Unread)
                        unread++;
                    if (!m_onlyUnread || entry.Unread)
                        m_filtered.Add(entry);
                }

            m_speaker.GetComponentInChildren<TMP_Text>().text = speaker + "  >";
            m_unread.GetComponentInChildren<TMP_Text>().text = $"Unread ({unread})";
            Highlight(m_unread, m_onlyUnread);
            Highlight(m_speaker, m_speakerId != null);
            for (int i = 0; i < m_modes.Length; i++)
                Highlight(m_modes[i], (DialogueNotifications)i == Data?.Notifications);

            int pages = Mathf.Max(1, (m_filtered.Count + PageSize - 1) / PageSize);
            m_page = Mathf.Clamp(m_page, 0, pages - 1);
            m_prev.interactable = m_page > 0;
            m_next.interactable = m_page < pages - 1;
            m_prev.gameObject.SetActive(pages > 1);
            m_next.gameObject.SetActive(pages > 1);
            m_pageNumber.text = pages > 1 ? $"{m_page + 1} / {pages}" :
                m_filtered.Count == 1 ? "1 message" : $"{m_filtered.Count} messages";
            m_empty.gameObject.SetActive(m_filtered.Count == 0);
            m_empty.text = m_onlyUnread ? "No unread messages." : "Messages from your city will appear here.";
            for (int i = 0; i < m_rows.Length; i++)
            {
                int index = m_page * PageSize + i;
                m_rows[i].Bind(index < m_filtered.Count ? m_filtered[index] : null);
            }
        }

        private void OpenSpeakers()
        {
            SelectPane(m_speakers, "SPEAKERS");
            foreach (Transform child in m_speakers)
                Destroy(child.gameObject);
            void Add(int index, string id, string title, Sprite portrait = null)
            {
                var option = Choice(m_speakers, "Speaker" + index, title, 48 + index % 2 * 411,
                    1058 - index / 2 * 178, 393, () =>
                    {
                        m_speakerId = id;
                        m_page = 0;
                        ShowList();
                    });
                if (portrait)
                {
                    Graphic(option.transform, "Portrait", portrait, 8, 5, 92, 92).preserveAspect = true;
                    var label = option.GetComponentInChildren<TMP_Text>().rectTransform;
                    label.offsetMin = new Vector2(106, 0);
                }
                Highlight(option, id == m_speakerId);
            }

            Add(0, null, "All speakers");
            int i = 1;
            if (m_entries != null)
                foreach (var group in m_entries.GroupBy(e => e.SpeakerId).OrderBy(g => g.First().Speaker))
                    Add(i++, group.Key, group.First().Speaker, group.First().Portrait);
            Choice(m_speakers, "Back", "Back to journal", 48, 48, 804, ShowList);
        }

        private void OpenEntry(JournalEntry entry)
        {
            SelectPane(m_detail, "JOURNAL");
            m_portrait.enabled = entry.Portrait;
            m_portrait.sprite = entry.Portrait;
            m_name.text = entry.Speaker;
            m_role.text = entry.Role;
            m_context.text = Context(entry);
            m_text.text = entry.Text;
            m_opening = entry.Id;
            m_openedFrame = Time.frameCount;
        }

        private static string Context(JournalEntry entry)
        {
            string Words(object value) => System.Text.RegularExpressions.Regex.Replace(value.ToString(), "(?<!^)[A-Z]", " $0");
            string district = entry.District.HasValue ? Words(entry.District) + "  /  " : "";
            if (entry.Kind == NarrativeEventKind.HeadquartersIntroduced)
                return district + "HQ introduction";
            string site = entry.Building.HasValue ? Words(entry.Building) + "  /  " : "";
            string level = entry.Level > 1 ? " Lv. " + entry.Level : "";
            string action = entry.Kind switch
            {
                NarrativeEventKind.RubbleCleared => "Rubble cleared",
                null => "Story",
                _ => entry.Kind.ToString()
            };
            return district + site + action + level;
        }

        private void Highlight(Button button, bool selected)
        {
            button.image.sprite = selected ? Artwork.Amber : Artwork.Rows;
            button.GetComponentInChildren<TMP_Text>().color = selected ? Color.white : Cream;
        }

        private Button Choice(Transform parent, string name, string title, float x, float y, float width, UnityAction action)
        {
            var plate = Graphic(parent, name, Artwork.Rows, x, y, width, 102);
            plate.type = Image.Type.Sliced;
            Center(plate.transform, "Label", Artwork.Number, 15, 0, width - 30, 102, 45, Cream).text = title;
            var button = Clickable(plate);
            button.onClick.AddWithSound(action);
            return button;
        }

        private static TMP_Text Center(Transform parent, string name, TMP_FontAsset font, float x, float y,
            float width, float height, float size, Color color)
        {
            var text = Label(parent, name, font, x, y, width, height, size, color);
            text.alignment = TextAlignmentOptions.Midline;
            return text;
        }

        private static Button Clickable(Image plate)
        {
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            return button;
        }

        private sealed class Row
        {
            private readonly Image m_plate, m_face, m_marker;
            private readonly TMP_Text m_speaker, m_copy, m_event;

            internal Row(Transform parent, PopupArtwork art, int index, UnityAction open)
            {
                m_plate = Graphic(parent, "Message" + index, art.Rows, 48, 921 - 178 * index, 804, 166);
                m_plate.type = Image.Type.Sliced;
                Clickable(m_plate).onClick.AddWithSound(open);
                var root = m_plate.transform;
                m_face = Graphic(root, "Portrait", null, 8, 8, 150, 150);
                m_face.preserveAspect = true;
                m_marker = Graphic(root, "Unread", null, 756, 131, 22, 22);
                m_marker.rectTransform.pivot = Vector2.one * .5f;
                m_marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                m_marker.color = Gold;
                m_speaker = Label(root, "Name", art.Number, 172, 101, 548, 62, 48, Gold);
                m_event = Label(root, "Context", art.Body, 172, 58, 610, 46, 34, Muted);
                m_copy = Label(root, "Preview", art.Body, 172, 8, 610, 51, 39, Cream);
                m_copy.enableAutoSizing = false;
                m_copy.overflowMode = TextOverflowModes.Ellipsis;
            }

            internal void Bind(JournalEntry entry)
            {
                m_plate.gameObject.SetActive(entry != null);
                if (entry == null)
                    return;
                m_face.enabled = entry.Portrait;
                m_face.sprite = entry.Portrait;
                m_marker.enabled = entry.Unread;
                m_speaker.text = entry.Speaker;
                m_speaker.color = entry.Unread ? Gold : Cream;
                m_event.text = Context(entry);
                m_copy.text = entry.Text.Replace('\n', ' ');
            }
        }
    }
}
