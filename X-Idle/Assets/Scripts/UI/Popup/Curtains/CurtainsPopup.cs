using Sound;
using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Curtains
{
    internal class CurtainsPopup : BasePopup
    {
        protected override bool UseResponsiveSizing => false;

        private const float StatusFadeTime = 0.25f;
        private const float NavigationProgressTime = 0.35f;
        private const float CompletedProgressTime = 0.15f;

        [SerializeField] private Slider m_slider;
        [SerializeField] private float m_openCloseTime;
        [SerializeField] private RectTransform m_topPart;
        [SerializeField] private RectTransform m_bottomPart;
        [SerializeField] private TMP_Text m_message;

        private CanvasGroup m_messageGroup;
        private CanvasGroup m_sliderGroup;
        private Coroutine m_transitionRoutine;
        private Sequence m_animation;
        private bool m_navigationFinished;

        protected new void Awake()
        {
            base.Awake();
            if (!m_message.TryGetComponent(out m_messageGroup))
                m_messageGroup = m_message.gameObject.AddComponent<CanvasGroup>();
            if (!m_slider.TryGetComponent(out m_sliderGroup))
                m_sliderGroup = m_slider.gameObject.AddComponent<CanvasGroup>();
            m_messageGroup.alpha = 0;
            m_sliderGroup.alpha = 0;
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowCurtainsContext args)
                return;

            ClearPopup();
            m_slider.value = m_slider.minValue;
            m_message.text = args.Message;
            m_transitionRoutine = StartCoroutine(PlayTransition(args, complete));
        }

        private IEnumerator PlayTransition(ShowCurtainsContext args, Action complete)
        {
            SoundSystem.Instance.SetCurtainOpenness(args.Immediately ? 0f : 1f);
            SetCurtainPositions(args.Immediately);
            EnablePopup(true);

            if (!args.Immediately)
            {
                args.OnStateChanged?.Invoke(CurtainsState.StartShow);
                yield return MoveCurtains(true, m_openCloseTime).WaitForCompletion();
            }

            args.OnStateChanged?.Invoke(CurtainsState.Showing);
            yield return FadeStatus(1).WaitForCompletion();

            if (args.HoldForNavigation)
            {
                yield return new WaitUntil(() => m_navigationFinished);
                yield return FillProgress(NavigationProgressTime).WaitForCompletion();
            }
            else if (args.Time > 0)
            {
                yield return FillProgress(args.Time).WaitForCompletion();
            }
            else
            {
                // The app is paused. Keep the curtains closed until the resume transition.
                m_transitionRoutine = null;
                yield break;
            }

            m_slider.value = m_slider.maxValue;
            yield return new WaitForSecondsRealtime(CompletedProgressTime);
            yield return FadeStatus(0).WaitForCompletion();

            args.OnStateChanged?.Invoke(CurtainsState.StartClose);
            yield return MoveCurtains(false, args.RevealTime ?? m_openCloseTime).WaitForCompletion();

            m_transitionRoutine = null;
            EnablePopup(false);
            args.OnStateChanged?.Invoke(CurtainsState.Close);
            complete?.Invoke();
        }

        private void SetCurtainPositions(bool closed)
        {
            m_topPart.anchoredPosition = GetCurtainPosition(m_topPart, closed, true);
            m_bottomPart.anchoredPosition = GetCurtainPosition(m_bottomPart, closed, false);
        }

        private static Vector2 GetCurtainPosition(RectTransform part, bool closed, bool upper)
        {
            // Anchored positions use canvas units. Each half travels exactly its own height.
            float offset = closed ? 0 : (upper ? 1 : -1) * part.rect.height;
            return new Vector2(part.anchoredPosition.x, offset);
        }

        private Sequence MoveCurtains(bool closed, float duration)
        {
            var sound = SoundSystem.Instance;
            float travel = m_topPart.rect.height;
            sound.PlaySoundEffect(closed ? SoundType.CurtainClose : SoundType.CurtainOpen);
            m_animation = DOTween.Sequence().SetUpdate(true)
                .Join(m_topPart.DOAnchorPos(GetCurtainPosition(m_topPart, closed, true), duration))
                .Join(m_bottomPart.DOAnchorPos(GetCurtainPosition(m_bottomPart, closed, false), duration))
                .OnUpdate(() =>
                {
                    if (travel > 0)
                        sound.SetCurtainOpenness(m_topPart.anchoredPosition.y / travel);
                })
                .OnComplete(() => sound.SetCurtainOpenness(closed ? 0f : 1f));
            return m_animation;
        }

        private Sequence FadeStatus(float alpha)
        {
            m_animation = DOTween.Sequence().SetUpdate(true)
                .Join(m_messageGroup.DOFade(alpha, StatusFadeTime))
                .Join(m_sliderGroup.DOFade(alpha, StatusFadeTime));
            return m_animation;
        }

        private Sequence FillProgress(float time)
        {
            m_animation = DOTween.Sequence().SetUpdate(true)
                .Append(m_slider.DOValue(m_slider.maxValue, time).SetEase(Ease.Linear));
            return m_animation;
        }

        public void FinishNavigationTransition()
        {
            m_navigationFinished = true;
        }

        protected override void ClearPopup()
        {
            if (m_transitionRoutine != null)
            {
                StopCoroutine(m_transitionRoutine);
                m_transitionRoutine = null;
            }

            m_animation?.Kill();
            m_animation = null;
            m_navigationFinished = false;
            m_messageGroup.alpha = 0;
            m_sliderGroup.alpha = 0;

            base.ClearPopup();
        }
    }
}
