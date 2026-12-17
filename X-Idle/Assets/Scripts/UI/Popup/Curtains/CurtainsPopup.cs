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
        [SerializeField] private Slider m_slider;
        [SerializeField] private float m_openCloseTime;
        [SerializeField] private RectTransform m_topPart;
        [SerializeField] private RectTransform m_bottomPart;
        [SerializeField] private TMP_Text m_message;
        private Coroutine m_sliderRoutine;
        private ShowCurtainsContext? m_districtTransition;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowCurtainsContext args)
            {
                m_slider.value = 0;
                m_message.text = args.Message;
                m_districtTransition = args.HoldForDistrict ? args : null;
                ShowCurtains(args, complete);
            }
        }

        private void ShowCurtains(ShowCurtainsContext args, Action complete)
        {
            var topTargetPosition = new Vector2(m_topPart.anchoredPosition.x, 0);
            var bottomTargetPosition = new Vector2(m_bottomPart.anchoredPosition.x, 0);

            if (args.Immediately)
            {
                m_topPart.anchoredPosition = topTargetPosition;
                m_bottomPart.anchoredPosition = bottomTargetPosition;
                EnablePopup(true);
                args.OnStateChanged?.Invoke(CurtainsState.Showing);

                if (args.Time > 0)
                    m_sliderRoutine = StartCoroutine(ShowSlider(args, complete));
            }
            else
            {
                args.OnStateChanged?.Invoke(CurtainsState.StartShow);
                m_topPart.anchoredPosition = new Vector2(m_topPart.anchoredPosition.x, (Screen.height / 2f) * 1.2f);
                m_bottomPart.anchoredPosition =
                    new Vector2(m_bottomPart.anchoredPosition.x, (-Screen.height / 2f) * 1.2f);
                EnablePopup(true);

                m_topPart.DOAnchorPos(topTargetPosition, m_openCloseTime);
                m_bottomPart.DOAnchorPos(bottomTargetPosition, m_openCloseTime).OnComplete(() =>
                {
                    args.OnStateChanged?.Invoke(CurtainsState.Showing);
                    m_sliderRoutine = StartCoroutine(ShowSlider(args, complete));
                });
            }
        }

        private IEnumerator ShowSlider(ShowCurtainsContext args, Action complete)
        {
            float cashedTime = args.Time;
            while (cashedTime > 0)
            {
                cashedTime -= Time.deltaTime;
                yield return null;
                m_slider.value = (args.Time - cashedTime) / args.Time;
            }

            CloseCurtains(args, complete);
        }

        private void CloseCurtains(ShowCurtainsContext args, Action complete)
        {
            args.OnStateChanged?.Invoke(CurtainsState.StartClose);
            var topTargetPosition = new Vector2(m_topPart.anchoredPosition.x, (Screen.height / 2f) * 1.2f);
            var bottomTargetPosition = new Vector2(m_bottomPart.anchoredPosition.x, (-Screen.height / 2f) * 1.2f);

            m_topPart.DOAnchorPos(topTargetPosition, m_openCloseTime);
            m_bottomPart.DOAnchorPos(bottomTargetPosition, m_openCloseTime).OnComplete(() =>
            {
                EnablePopup(false);
                args.OnStateChanged?.Invoke(CurtainsState.Close);
                complete?.Invoke();
            });
        }

        public void FinishDistrictTransition()
        {
            if (m_districtTransition is not { } transition)
                return;

            m_districtTransition = null;
            m_slider.value = m_slider.maxValue;
            CloseCurtains(transition, null);
        }

        protected override void ClearPopup()
        {
            m_districtTransition = null;
            m_topPart.DOKill();
            m_bottomPart.DOKill();
            if (m_sliderRoutine != null)
            {
                StopCoroutine(m_sliderRoutine);
                m_sliderRoutine = null;
            }

            base.ClearPopup();
        }
    }
}
