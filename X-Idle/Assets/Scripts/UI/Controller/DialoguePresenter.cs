using Data;
using Data.Enum;
using Data.Narrative;
using GameEnvironment.Controller;
using GameEnvironment.View;
using Sound;
using UnityEngine;

namespace UI.Controller
{
    // The shared UI survives scene changes. Only a bound district may consume its own cards.
    internal sealed class DialoguePresenter
    {
        private const float Enter = .35f;
        private const float Read = 9f;
        private const float Exit = .25f;
        private const float Gap = 1.5f;
        private const int Burst = 3;

        private readonly RectTransform m_safeArea;
        private readonly Transform m_menu;
        private IApplicationData m_data;
        private IDialogueFeed m_feed;
        private object m_city;
        private DistrictName? m_district;
        private DialogueCardView m_view;
        private DialogueCard m_current;
        private float m_elapsed;
        private float m_wait;
        private bool m_confirmed;
        private bool m_suspended;
        private int m_count;

        internal DialoguePresenter(RectTransform safeArea, Transform menu)
        {
            m_safeArea = safeArea;
            m_menu = menu;
        }

        internal void Bind(IApplicationData data, DistrictName? district)
        {
            if (m_city != data.UserBuildingsData || m_district != district)
            {
                m_view?.Hide();
                m_current = null;
                m_count = 0;
                m_wait = .35f;
            }
            m_data = data;
            m_city = data.UserBuildingsData;
            m_feed = data as IDialogueFeed;
            m_district = district;
            m_suspended = false;
        }

        internal void RefreshLanguage()
        {
            if (m_current != null)
                m_view.RefreshText(m_current);
        }

        internal void Suspend()
        {
            m_suspended = true;
            m_view?.Hide();
        }

        internal void InterruptForTutorial()
        {
            if (m_current == null)
                return;

            m_feed.Interrupt(m_current.Id);
            CloseCard();
        }

        internal void Tick(bool blocked, float delta)
        {
            if (m_suspended || !m_district.HasValue || m_feed == null)
                return;
            if (blocked || m_data.AppStatus != AppStatus.Running)
            {
                m_view?.Hide();
                return;
            }

            if (m_current == null)
            {
                m_wait -= delta;
                if (m_wait <= 0)
                    TryShow();
                return;
            }

            // A menu action or a newer event on this plot may have retired the paused card.
            if (!m_feed.IsCurrent(m_current.Id))
            {
                m_view.Hide();
                m_current = null;
                m_wait = Gap;
                m_count = 0;
                return;
            }

            if (m_elapsed < Enter)
            {
                m_elapsed = Mathf.Min(Enter, m_elapsed + delta);
                m_view.Enter(m_elapsed);
                return;
            }

            // A fully opaque frame must reach the screen before it can grant story flags.
            if (!m_confirmed)
            {
                m_feed.Confirm(m_current.Id, ++m_count == Burst ? m_district : null);
                m_confirmed = true;
            }

            if (m_view.Dismissed)
                m_elapsed = Mathf.Max(m_elapsed, Enter + Read);
            if (!m_view.Held || m_view.Dismissed)
                m_elapsed += delta;

            if (m_elapsed < Enter + Read)
                m_view.Read(1f - (m_elapsed - Enter) / Read);
            else if (m_elapsed < Enter + Read + Exit)
                m_view.Exit((m_elapsed - Enter - Read) / Exit);
            else
            {
                m_feed.Finish(m_current.Id);
                CloseCard();
            }
        }

        private void CloseCard()
        {
            m_view.Hide();
            m_current = null;
            m_wait = Gap;
            if (m_count == Burst)
            {
                m_feed.ArchiveRemaining(m_district.Value);
                m_count = 0;
            }
        }

        private void TryShow()
        {
            m_wait = .1f;
            var next = m_feed.Peek(m_district.Value);
            if (next == null)
            {
                m_count = 0;
                return;
            }

            if (next.PlotId != null && m_data.UserPlaceHolderData.TryGetValue(next.PlotId, out var plot) &&
                plot.Transform && BuildingEffects.IsFinishing(plot.Transform.GetComponent<PlaceHolder>()))
                return;

            if (!m_feed.Begin(next.Id))
            {
                m_wait = 5f;
                return;
            }

            m_current = next;
            m_elapsed = 0;
            m_confirmed = false;
            m_view ??= new DialogueCardView(m_safeArea, m_menu);
            m_view.Show(next);
            SoundSystem.Instance.PlayDialogueCue();
        }
    }
}
