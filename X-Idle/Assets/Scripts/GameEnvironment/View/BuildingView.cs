using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Model;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GameEnvironment.View
{
    internal class BuildingView : MonoBehaviour, IBuildingView, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private const int DefaultDragThreshold = 10;
        private readonly PointerTap m_tap = new();
        private string m_id;
        private Sequence m_construction;
        private BuildingModel m_work;

        public GameObject GameObject => gameObject;
        public bool IsUnderConstruction => m_work?.IsBusy == true;
        public Node Node { get; } = new();

        public void Init(BuildingModel model)
        {
            m_tap.Cancel();
            m_id = model.Id;
        }

        internal void PlayConstruction(BuildingModel model, bool headquarters, long nowUtcMs)
        {
            m_construction?.Kill(complete: true);
            var effects = Resources.Load<BuildingEffects>(nameof(BuildingEffects));
            if (isActiveAndEnabled && effects)
            {
                m_work = model;
                m_construction = effects.Play(transform, model.Construction == ConstructionStatus.Upgrading, headquarters);
                if (m_construction == null)
                    return;

                float duration = model.Template.ConstructionSeconds;
                float remaining = Mathf.Clamp((model.CompletesAtUtcMs - nowUtcMs) / 1000f, 0, duration);
                m_construction.SetAutoKill(false);
                m_construction.timeScale = m_construction.Duration() / duration;
                m_construction.Goto((duration - remaining) * m_construction.timeScale, andPlay: true);
            }
        }

        private void LateUpdate()
        {
            if (m_work != null && !m_work.IsBusy)
            {
                m_construction?.Kill(complete: true);
                m_work = null;
                m_construction = null;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            var system = EventSystem.current;
            var threshold = system && system.pixelDragThreshold > 0 ? system.pixelDragThreshold : DefaultDragThreshold;
            m_tap.Begin(eventData.pointerId, eventData.position, threshold);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                m_tap.Sample(eventData.pointerId, eventData.position, false);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left &&
                m_tap.Sample(eventData.pointerId, eventData.position, true) && !eventData.dragging)
            {
                Node.TriggerEvent(new BuildingRequestEventArgs(m_id));
            }
        }

        private void OnDisable()
        {
            m_tap.Cancel();
            m_construction?.Kill(complete: true);
            m_construction = null;
            m_work = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                m_tap.Cancel();
            }
        }
    }
}
