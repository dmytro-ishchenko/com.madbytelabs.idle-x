using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Linq;
using Data.Enum;
using Data.Narrative;
using Data;
using Data.Restoration;
using TMPro;
using UI.Controller;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;
using static UI.Controller.DialogueWidgets;

namespace UI.Popup.Info
{
    internal sealed class RestorationPopup : BasePopup
    {
        private static readonly Color Gold = new Color32(255, 190, 79, 255);
        private static readonly Color Cream = WorkDisplay.Cream;
        private static readonly Color Green = new Color32(187, 209, 135, 255);
        private readonly Entry[] m_rows = new Entry[12];
        private readonly Image[] m_steps = new Image[10];
        private TMP_Text m_backLabel, m_heading, m_protocol, m_name, m_hint, m_rewardLabel, m_reward, m_button;
        private Image m_icon, m_primary;
        private Button m_back;
        private RestorationHud m_hud;
        private IApplicationData m_data;
        private RestorationView m_view;
        private RestorationQuote m_quote;
        private string m_feedback;
        private bool m_finished, m_submitting;
        private int m_used;

        internal Action<RestorationView> Navigate { get; set; }
        internal Transform RewardTarget => m_reward.transform.parent;
        internal Transform ActionTarget => m_primary.transform;
        internal bool CanReview => !m_finished && m_quote == null && m_view?.Review == true;
        internal bool CanDeliver => m_quote?.CompletesObjective == true;
        internal bool ShowingChecklist => !m_finished && m_quote == null && m_view != null;

        internal void Bind(RestorationHud hud, IApplicationData data)
        {
            m_hud = hud;
            m_data = data;
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (!m_heading) Build();
            m_quote = null;
            m_feedback = null;
            m_finished = false;
            Render(m_hud.View);
            base.Show(context, complete);
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            m_quote = null;
            m_view = null;
        }

        private void Update()
        {
            if (!IsActive || m_finished || m_submitting || m_view == null) return;
            if (m_hud.View == null)
            {
                Close();
                return;
            }
            if (m_view == m_hud.View) return;
            if (m_view.Preview.Status.ObjectiveId != m_hud.View.Preview.Status.ObjectiveId)
            {
                m_quote = null;
                m_feedback = null;
            }
            Render(m_hud.View);
        }

        private void Build()
        {
            m_heading = Label(Panel, "Title", Artwork.Heading, 150, 1368, 600, 110, UiTypography.Title, Cream);
            PopupHeader.Attach(Panel);
            m_heading.alignment = TextAlignmentOptions.Midline;
            Graphic(Panel, "Rule", null, 48, 1358, 804, 4).color = Gold;
            m_icon = Graphic(Panel, "Emblem", null, 50, 1168, 162, 162);
            m_icon.preserveAspect = true;
            m_protocol = Label(Panel, "Protocol", Artwork.Number, 232, 1266, 614, 64, 40, Gold);
            m_name = Label(Panel, "Name", Artwork.Number, 232, 1184, 614, 90, 58, Cream);
            m_name.fontSizeMin = 32;
            for (int i = 0; i < m_steps.Length; i++)
                m_steps[i] = Graphic(Panel, "Stage" + i, null, 234 + 61 * i, 1168, 54, 12);
            for (int i = 0; i < m_rows.Length; i++)
                m_rows[i] = new Entry(Panel, Artwork, i);
            var prize = Graphic(Panel, "Reward", Artwork.Rows, 48, 0, 804, 0);
            prize.type = Image.Type.Sliced;
            m_rewardLabel = Label(prize.transform, "Label", Artwork.Heading, 24, 0, 756, 64, UiTypography.Section, Gold);
            UiTypography.SingleLine(m_rewardLabel, UiTypography.Section);
            m_reward = Label(prize.transform, "Value", Artwork.Number, 24, 14, 756, 0, UiTypography.Body, Cream);
            UiTypography.Paragraph(m_reward);
            m_reward.alignment = TextAlignmentOptions.Left;
            m_hint = Label(Panel, "Hint", Artwork.Body, 52, 0, 796, 0, UiTypography.Body, Cream);
            UiTypography.Paragraph(m_hint);
            var back = Graphic(Panel, "Back", Artwork.Rows, 48, 48, 250, 117);
            back.type = Image.Type.Sliced;
            m_backLabel = Label(back.transform, "Label", Artwork.Number, 0, 0, 250, 117, UiTypography.Action, Cream);
            m_backLabel.alignment = TextAlignmentOptions.Midline;
            UiTypography.SingleLine(m_backLabel, UiTypography.Action);
            m_back = Clickable(back);
            m_back.onClick.AddWithSound(() => { m_quote = null; m_feedback = null; Render(m_hud.View); });
            m_primary = Graphic(Panel, "Action", Artwork.Amber, 48, 48, 804, 117);
            m_primary.type = Image.Type.Sliced;
            m_button = Label(m_primary.transform, "Label", Artwork.Number, 18, 0, 768, 117, 54, Cream);
            m_button.alignment = TextAlignmentOptions.Midline;
            Clickable(m_primary).onClick.AddWithSound(Act);
        }

        private void Act()
        {
            if (!IsActive || m_submitting || m_view == null) return;
            if (m_finished) { Close(); return; }
            if (m_quote != null)
            {
                Submit();
                return;
            }

            m_hud.Refresh();
            var live = m_hud.View;
            if (live == null) { Close(); return; }
            // Never reinterpret a tap on a shortcut as accepting a new objective or a payment.
            if (live.Preview.Status.ObjectiveId != m_view.Preview.Status.ObjectiveId ||
                live.Action != m_view.Action || live.Target != m_view.Target)
            {
                Render(live);
                return;
            }
            if (!live.Review)
            {
                if (live.Queue || live.Target != null || live.Buildings) Navigate?.Invoke(live);
                else Close();
                return;
            }
            var quote = m_data.GetRestorationQuote();
            if (quote?.Result == DeliveryResult.Ready && quote.ObjectiveId == live.Preview.Status.ObjectiveId)
            {
                m_quote = quote;
                m_feedback = null;
            }
            else m_feedback = Loc.Get(K.Restoration.Delivery.Changed);
            Render(live);
        }

        private void Submit()
        {
            m_submitting = true;
            try
            {
                var result = m_data.ConfirmRestorationDelivery(m_quote);
                m_quote = null;
                m_hud.Refresh();
                if (result == DeliveryResult.Completed)
                {
                    m_finished = true;
                    if (m_data.HeadquartersRestored && m_data is IDialogueJournal { RestorationArchiveUnlocked: true } journal)
                    {
                        ShowFinale(journal);
                        return;
                    }
                    m_heading.text = Loc.Get(K.Restoration.Complete);
                    m_hint.text = Loc.Get(K.Restoration.Delivery.Success);
                    SetButtons(Loc.Get(K.Common.Continue), false);
                    return;
                }
                m_feedback = result switch
                {
                    DeliveryResult.Contributed => Loc.Get(K.Restoration.Delivery.Saved),
                    DeliveryResult.SaveFailed => Loc.Get(K.Restoration.Delivery.Failed),
                    _ => Loc.Get(K.Restoration.Delivery.Retry)
                };
                Render(m_hud.View);
            }
            finally { m_submitting = false; }
        }

        private void ShowFinale(IDialogueJournal journal)
        {
            m_heading.text = Loc.Get(K.Restoration.Restored);
            if (m_data.UserBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters))
                m_icon.sprite = headquarters.FirstOrDefault()?.Template.Icon;
            m_name.text = Loc.Get(K.Restoration.Headquarters);
            foreach (var step in m_steps) step.color = Gold;
            m_used = 0;
            Heading(Loc.Get(K.Restoration.Delivery.Total));
            foreach (var (resource, amount) in m_data.GetRestorationDeliveries())
                Add(new RestorationView.Row(UiNames.Resource(resource), RestorationView.Amount(amount), true,
                    Artwork.GetResource(resource)));
            Heading(Loc.Get(K.Common.ArchiveTitle));
            int count = journal.Entries.Count(entry => entry.Milestone != null);
            Add(new RestorationView.Row(Loc.Get(K.Restoration.Entries), count.ToString(), true, Artwork.BuildingRequirement));
            m_hint.text = Loc.Get(K.Restoration.Finale);
            SetButtons(Loc.Get(K.Common.Continue), false);
        }

        private void SetButtons(string caption, bool back)
        {
            m_back.gameObject.SetActive(back);
            m_button.text = caption;
            FitContent();
        }

        internal void FitContent()
        {
            float extraHeight = 0;
            if (m_back.gameObject.activeSelf)
            {
                UiTypography.SingleLine(m_button, UiTypography.Action);
                if (AdaptiveActions.Arrange(m_backLabel, m_button, 804, 48, 48))
                    extraHeight = AdaptiveActions.ExtraHeight;
                m_backLabel.rectTransform.anchoredPosition = new Vector2(20, 0);
                m_backLabel.rectTransform.sizeDelta = ((RectTransform)m_back.transform).sizeDelta - Vector2.right * 40;
            }
            else
            {
                UiTypography.ActionLabel(m_button);
                m_primary.rectTransform.anchoredPosition = new Vector2(48, 48);
                m_primary.rectTransform.sizeDelta = new Vector2(804, 117);
            }
            m_button.rectTransform.sizeDelta = m_primary.rectTransform.sizeDelta - Vector2.right * 36;
            LayoutRows(185 + extraHeight);
        }

        internal void Render(RestorationView view)
        {
            if (view == null) { Close(); return; }
            m_view = view;
            m_rewardLabel.text = Loc.Get(K.Restoration.Reward.Title);
            m_backLabel.text = Loc.Get(K.Common.Back);
            var goal = view.Preview;
            m_heading.text = m_quote == null ? Loc.Get(K.Restoration.Protocol.Title) : Loc.Get(K.Restoration.Delivery.Confirmation);
            m_icon.sprite = view.Icon;
            m_protocol.text = view.Protocol;
            m_name.text = UiNames.Objective(goal.Status.ObjectiveId);
            m_reward.text = view.Reward;
            for (int i = 0; i < m_steps.Length; i++)
            {
                m_steps[i].gameObject.SetActive(i < goal.Total);
                m_steps[i].color = i == goal.Step - 1 ? Gold :
                    i < goal.Step ? new Color32(166, 127, 68, 255) : new Color32(88, 76, 56, 255);
            }
            m_used = 0;
            if (m_quote == null)
            {
                Group(Loc.Get(K.Construction.Requirements), view.Checks);
                Group(view.ClearanceTitle, view.Clearance);
                Group(Loc.Get(K.Restoration.Delivery.Title), view.Costs);
                m_hint.text = m_feedback ?? view.Hint;
                SetButtons(view.Action, false);
            }
            else
            {
                // The amount to send stays fixed. The remaining stock follows live production.
                Heading(Loc.Get(K.Restoration.Delivery.Send));
                foreach (var (type, amount) in m_quote.Payment)
                    Add(new RestorationView.Row(UiNames.Resource(type), RestorationView.Amount(amount), false, Artwork.GetResource(type)));
                Heading(Loc.Get(K.Restoration.Delivery.Remaining));
                foreach (var (type, amount) in m_quote.Payment)
                {
                    float have = m_data.UserResources.GetGameResourceValue(type);
                    var change = Loc.Get(K.Restoration.Delivery.StockChange,
                        UiFormat.Stock(have), UiFormat.Stock(have - amount));
                    Add(new RestorationView.Row(UiNames.Resource(type), change, false, Artwork.GetResource(type)));
                }
                m_hint.text = m_quote.CompletesObjective ? Loc.Get(K.Restoration.Delivery.Finish) :
                    Loc.Get(K.Restoration.Delivery.Part);
                SetButtons(m_quote.CompletesObjective ? Loc.Get(K.Restoration.Delivery.Deliver) : Loc.Get(K.Restoration.Delivery.Contribute), true);
            }
        }

        private static float FitHeight(TMP_Text label)
        {
            var rect = label.rectTransform;
            float height = Mathf.Ceil(label.GetPreferredValues(rect.rect.width, Mathf.Infinity).y) + 4;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            return height;
        }

        private void LayoutRows(float hintBottom)
        {
            // Work upwards from the buttons. Only the remaining space belongs to the checklist.
            m_hint.rectTransform.anchoredPosition = new Vector2(52, hintBottom);
            var prize = (RectTransform)RewardTarget;
            prize.anchoredPosition = new Vector2(48, hintBottom + FitHeight(m_hint) + 20);
            float headingBottom = 14 + FitHeight(m_reward);
            m_rewardLabel.rectTransform.anchoredPosition = new Vector2(24, headingBottom);
            prize.sizeDelta = new Vector2(804, headingBottom + FitHeight(m_rewardLabel) + 12);
            float available = 1150 - prize.anchoredPosition.y - prize.rect.height - 16;
            float pitch = Mathf.Min(92, available / Mathf.Max(1, m_used));
            for (int i = 0; i < m_used; i++)
            {
                var rect = m_rows[i].Plate.rectTransform;
                rect.anchoredPosition = new Vector2(48, 1150 - (i + 1) * pitch);
                rect.localScale = new Vector3(1, Mathf.Min(1, pitch / 75), 1);
            }
            for (int i = m_used; i < m_rows.Length; i++) m_rows[i].Root.SetActive(false);
        }

        private void Group(string title, System.Collections.Generic.List<RestorationView.Row> rows)
        {
            if (rows.Count == 0) return;
            Heading(title);
            foreach (var row in rows) Add(row);
        }

        private void Heading(string text) => Add(new RestorationView.Row(text, null, false, null));

        private void Add(RestorationView.Row row)
        {
            var entry = m_rows[m_used++];
            entry.Root.SetActive(true);
            bool heading = row.Value == null;
            entry.Plate.enabled = !heading;
            entry.Icon.enabled = row.Icon;
            entry.Icon.sprite = row.Icon;
            entry.Name.text = row.Name;
            entry.Name.font = heading ? Artwork.Heading : Artwork.Body;
            entry.Name.rectTransform.sizeDelta = new Vector2(heading ? 780 : 384, 72);
            entry.Name.color = heading ? Gold : Cream;
            entry.Name.rectTransform.anchoredPosition = new Vector2(heading ? 0 : 89, 0);
            entry.Value.text = row.Value ?? "";
            entry.Value.color = row.Met ? Green : Gold;
        }

        private sealed class Entry
        {
            internal readonly GameObject Root;
            internal readonly Image Plate, Icon;
            internal readonly TMP_Text Name, Value;

            internal Entry(Transform parent, PopupArtwork art, int index)
            {
                Plate = Graphic(parent, "Row" + index, art.Rows, 48, 1080 - 75 * index, 804, 72);
                Root = Plate.gameObject;
                Plate.type = Image.Type.Sliced;
                Icon = Graphic(Plate.transform, "Icon", null, 17, 6, 60, 60);
                Icon.preserveAspect = true;
                Name = Label(Plate.transform, "Name", art.Body, 89, 0, 384, 72, 39, Cream);
                Value = Label(Plate.transform, "Value", art.Number, 480, 0, 304, 72, 40, Gold);
                Value.alignment = TextAlignmentOptions.MidlineRight;
            }
        }
    }
}
