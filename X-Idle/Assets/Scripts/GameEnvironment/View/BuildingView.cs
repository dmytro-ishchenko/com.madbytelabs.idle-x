using Common.Pattern.BobbleEvent;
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

        public GameObject GameObject => gameObject;
        public bool IsUnderConstruction => m_construction != null && m_construction.IsActive();
        public Node Node { get; } = new();

        public void Init(BuildingModel model)
        {
            m_tap.Cancel();
            m_id = model.Id;
        }

        internal void PlayConstruction(bool upgrade, bool headquarters)
        {
            m_construction?.Kill(complete: true);
            var effects = Resources.Load<BuildingEffects>(nameof(BuildingEffects));
            if (isActiveAndEnabled && effects)
            {
                m_construction = effects.Play(transform, upgrade, headquarters);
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
