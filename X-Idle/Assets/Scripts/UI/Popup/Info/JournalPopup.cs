using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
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
        private IReadOnlyList<JournalEntry> m_entries;
        private RectTransform m_list, m_detail, m_speakers;
        private Button m_speaker, m_unread, m_archive, m_back, m_prev, m_next;
        private TMP_Text m_title, m_empty, m_pageNumber, m_name, m_role, m_context, m_text;
        private Image m_portrait;
        private string m_speakerId;
        private string m_opening;
        private JournalEntry m_detailEntry;
        private int m_openedFrame;
        private bool m_onlyUnread, m_inArchive;
        private int m_page;

        internal IDialogueJournal Data { get; set; }

        private void OnEnable() => Loc.LanguageChanged += RefreshLanguage;
        private void OnDisable() => Loc.LanguageChanged -= RefreshLanguage;

        private void RefreshLanguage()
        {
            if (!m_list || !IsActive)
                return;

            if (m_detail.gameObject.activeSelf)
                RefreshDetail(m_detailEntry);
            else if (m_speakers.gameObject.activeSelf)
                OpenSpeakers();
            else
                ShowList();
        }

        private static string Speaker(JournalEntry entry) =>
            entry.HasCurrentSource ? NarrativeText.Name(entry.SpeakerId, entry.Speaker) : entry.Speaker;

        private static string Message(JournalEntry entry) =>
            entry.HasCurrentSource ? NarrativeText.Line(entry.Id, entry.Text) : entry.Text;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (!m_list)
                Build();
            m_speakerId = null;
            m_onlyUnread = false;
            m_inArchive = false;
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
            m_title = Center(Panel, "Title", Artwork.Heading, 130, 1268, 640, 115, UiTypography.Title, Cream);
            PopupHeader.Attach(Panel);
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
            m_archive = Choice(m_list, "Archive", Loc.Get(K.Common.Archive), 620, 1112, 232, () =>
            {
                m_inArchive = !m_inArchive;
                m_page = 0;
                ShowList();
            });
            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                m_rows[i] = new Row(m_list, Artwork, i, () => OpenEntry(m_filtered[m_page * PageSize + index]));
            }
            m_empty = Center(m_list, "Empty", Artwork.Body, 60, 525, 780, 204, 47, Cream);
            m_empty.textWrappingMode = TextWrappingModes.Normal;
            m_prev = Choice(m_list, "Previous", Loc.Get(K.Journal.Previous), 48, 48, 228, () => { m_page--; ShowList(); });
            m_next = Choice(m_list, "Next", Loc.Get(K.Common.Next), 624, 48, 228, () => { m_page++; ShowList(); });
            m_pageNumber = Center(m_list, "Page", Artwork.Number, 288, 48, 324, 102, 44, Cream);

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
            m_back = Choice(m_detail, "Back", Loc.Get(K.Journal.Back), 48, 48, 804, ShowList);
        }

        private RectTransform Pane(string name) => DialogueWidgets.Node(Panel, name, 0, 0, 900, 1250);

        private void SelectPane(RectTransform pane, string title)
        {
            m_opening = null;
            m_detailEntry = null;
            m_title.text = title;
            m_list.gameObject.SetActive(pane == m_list);
            m_detail.gameObject.SetActive(pane == m_detail);
            m_speakers.gameObject.SetActive(pane == m_speakers);
        }

        private void ShowList()
        {
            m_prev.GetComponentInChildren<TMP_Text>(true).text = Loc.Get(K.Journal.Previous);
            m_next.GetComponentInChildren<TMP_Text>(true).text = Loc.Get(K.Common.Next);
            bool unlocked = Data?.RestorationArchiveUnlocked == true;
            m_inArchive &= unlocked;
            SelectPane(m_list, m_inArchive ? Loc.Get(K.Common.ArchiveTitle) : Loc.Get(K.Journal.Title));
            m_archive.gameObject.SetActive(unlocked);
            m_archive.GetComponentInChildren<TMP_Text>().text = m_inArchive ? Loc.Get(K.Journal.Open) : Loc.Get(K.Common.Archive);
            m_speaker.gameObject.SetActive(!m_inArchive);
            m_unread.gameObject.SetActive(!m_inArchive);
            ResizeChoice(m_speaker, 48, unlocked ? 302 : 425);
            ResizeChoice(m_unread, unlocked ? 364 : 491, unlocked ? 242 : 361);
            ResizeChoice(m_archive, m_inArchive ? 48 : 620, m_inArchive ? 804 : 232);
            m_entries = Data?.Entries;
            m_filtered.Clear();
            int unread = 0;
            string speaker = Loc.Get(K.Journal.All);
            if (m_entries != null)
                foreach (var entry in m_entries)
                {
                    // Leave the journal's filters intact when browsing the complete campaign.
                    if (m_inArchive)
                    {
                        if (entry.Milestone != null) m_filtered.Add(entry);
                        continue;
                    }
                    if (m_speakerId != null && entry.SpeakerId != m_speakerId)
                        continue;
                    if (m_speakerId != null)
                        speaker = Speaker(entry);
                    if (entry.Unread)
                        unread++;
                    if (!m_onlyUnread || entry.Unread)
                        m_filtered.Add(entry);
                }

            m_speaker.GetComponentInChildren<TMP_Text>().text = Loc.Get(K.Journal.Filter, speaker);
            m_unread.GetComponentInChildren<TMP_Text>().text = Loc.Get(K.Journal.Unread, unread);
            Highlight(m_unread, m_onlyUnread);
            Highlight(m_speaker, m_speakerId != null);

            int pages = Mathf.Max(1, (m_filtered.Count + PageSize - 1) / PageSize);
            m_page = Mathf.Clamp(m_page, 0, pages - 1);
            m_prev.interactable = m_page > 0;
            m_next.interactable = m_page < pages - 1;
            m_prev.gameObject.SetActive(pages > 1);
            m_next.gameObject.SetActive(pages > 1);
            m_pageNumber.text = pages > 1 ? Loc.Get(K.Journal.Page, m_page + 1, pages) :
                Loc.Get(K.Journal.MessageCount, m_filtered.Count);
            m_empty.gameObject.SetActive(m_filtered.Count == 0);
            m_empty.text = m_onlyUnread ? Loc.Get(K.Journal.NoUnread) : Loc.Get(K.Journal.Empty);
            for (int i = 0; i < m_rows.Length; i++)
            {
                int index = m_page * PageSize + i;
                m_rows[i].Bind(index < m_filtered.Count ? m_filtered[index] : null);
            }
        }

        private void OpenSpeakers()
        {
            SelectPane(m_speakers, Loc.Get(K.Journal.Speakers));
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

            Add(0, null, Loc.Get(K.Journal.All));
            int i = 1;
            if (m_entries != null)
                foreach (var group in m_entries.GroupBy(e => e.SpeakerId).OrderBy(g => Speaker(g.First())))
                    Add(i++, group.Key, Speaker(group.First()), group.First().Portrait);
            Choice(m_speakers, "Back", Loc.Get(K.Journal.Back), 48, 48, 804, ShowList);
        }

        private void OpenEntry(JournalEntry entry)
        {
            SelectPane(m_detail, DetailTitle());
            m_detailEntry = entry;
            RefreshDetail(entry);
            m_opening = entry.Id;
            m_openedFrame = Time.frameCount;
        }

        private string DetailTitle() => m_inArchive ? Loc.Get(K.Common.ArchiveTitle) : Loc.Get(K.Journal.Title);

        private void RefreshDetail(JournalEntry entry)
        {
            m_title.text = DetailTitle();
            m_back.GetComponentInChildren<TMP_Text>().text = m_inArchive ? Loc.Get(K.Journal.BackArchive) : Loc.Get(K.Journal.Back);
            m_portrait.enabled = entry.Portrait;
            m_portrait.sprite = entry.Portrait;
            m_name.text = Speaker(entry);
            m_role.text = entry.HasCurrentSource ? NarrativeText.Role(entry.SpeakerId, entry.Role) : entry.Role;
            m_context.text = Context(entry);
            m_text.text = Message(entry);
        }

        private static string Context(JournalEntry entry)
        {
            if (entry.Milestone is string objective)
                return objective switch
                {
                    "5" => Loc.Get(K.Journal.Milestone.Signal),
                    "10" => Loc.Get(K.Journal.Milestone.Restored),
                    _ => Loc.Get(K.Journal.Milestone.Step, objective.PadLeft(2, '0'))
                };

            string action = entry.Kind switch
            {
                NarrativeEventKind.HeadquartersIntroduced => Loc.Get(K.Journal.Intro),
                NarrativeEventKind.RubbleCleared => Loc.Get(K.Journal.Cleared),
                NarrativeEventKind.Built => Loc.Get(K.Common.Built),
                NarrativeEventKind.Upgraded => Loc.Get(K.Common.Upgraded),
                NarrativeEventKind.Dismantled => Loc.Get(K.Journal.Dismantled),
                _ => Loc.Get(K.Journal.Story)
            };
            if (entry.Kind != NarrativeEventKind.HeadquartersIntroduced)
            {
                if (entry.Level > 1)
                    action = Loc.Get(K.Journal.WithLevel, action, Loc.Get(K.Common.Level, entry.Level));
                if (entry.Building.HasValue)
                    action = Loc.Get(K.Journal.AtSite, UiNames.Building(entry.Building.Value), action);
            }
            return entry.District.HasValue
                ? Loc.Get(K.Journal.InDistrict, UiNames.District(entry.District.Value), action)
                : action;
        }

        private static void ResizeChoice(Button button, float x, float width)
        {
            button.image.rectTransform.anchoredPosition = new Vector2(x, 1112);
            button.image.rectTransform.sizeDelta = new Vector2(width, 102);
            button.GetComponentInChildren<TMP_Text>().rectTransform.sizeDelta = new Vector2(width - 30, 102);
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


        private sealed class Row
        {
            private readonly Image m_plate, m_face, m_marker;
            private readonly TMP_Text m_speaker, m_copy, m_event;

            internal Row(Transform parent, PopupArtwork art, int index, UnityAction open)
            {
                m_plate = Graphic(parent, "Message" + index, art.Rows, 48, 865 - 234 * index, 804, 222);
                m_plate.type = Image.Type.Sliced;
                Clickable(m_plate).onClick.AddWithSound(open);
                var root = m_plate.transform;
                m_face = Graphic(root, "Portrait", null, 8, 36, 150, 150);
                m_face.preserveAspect = true;
                m_marker = Graphic(root, "Unread", null, 756, 187, 22, 22);
                m_marker.rectTransform.pivot = Vector2.one * .5f;
                m_marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                m_marker.color = Gold;
                m_speaker = Label(root, "Name", art.Number, 172, 157, 548, 62, 48, Gold);
                m_event = Label(root, "Context", art.Body, 172, 114, 610, 46, 34, Muted);
                m_copy = Label(root, "Preview", art.Body, 172, 8, 610, 103, 39, Cream);
                m_copy.enableAutoSizing = false;
                m_copy.alignment = TextAlignmentOptions.TopLeft;
                m_copy.textWrappingMode = TextWrappingModes.Normal;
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
                m_speaker.text = Speaker(entry);
                m_speaker.color = entry.Unread ? Gold : Cream;
                m_event.text = Context(entry);
                m_copy.text = Message(entry).Replace('\n', ' ');
            }
        }
    }
}
