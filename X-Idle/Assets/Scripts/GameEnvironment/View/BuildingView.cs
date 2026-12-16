using Common.Pattern.BobbleEvent;
using Data.Events;
using Data.Interface;
using Data.Model;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GameEnvironment.View
{
    internal class BuildingView : MonoBehaviour, IBuildingView, IPointerDownHandler, IPointerUpHandler
    {
        private Vector2 m_touchPosition;
        private int m_pointerId;
        private string m_id;
        public GameObject GameObject => gameObject;


        public Node Node { get; } = new();

        public void Init(BuildingModel model)
        {
            m_id = model.Id;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            m_pointerId = eventData.pointerId;
            m_touchPosition = eventData.position;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            float threshold = EventSystem.current.pixelDragThreshold;
            if (eventData.pointerId != m_pointerId ||
                (m_touchPosition - eventData.position).sqrMagnitude > threshold * threshold)
                return;

            Node.TriggerEvent(new BuildingRequestEventArgs(m_id));
        }
    }
}
