using UnityEngine;

namespace GameEnvironment.View
{
    public sealed class PointerTap
    {
        private int m_pointerId;
        private Vector2 m_origin;
        private float m_limitSquared;

        public bool Tracking { get; private set; }

        public void Begin(int pointerId, Vector2 position, float threshold)
        {
            if (Tracking && pointerId != m_pointerId)
            {
                Cancel();
                return;
            }

            m_pointerId = pointerId;
            m_origin = position;
            m_limitSquared = threshold * threshold;
            Tracking = true;
        }

        public void Cancel() => Tracking = false;

        public bool Sample(int pointerId, Vector2 position, bool released)
        {
            if (!Tracking || pointerId != m_pointerId)
            {
                return false;
            }

            // Once a drag starts, returning to the origin cannot turn it back into a tap.
            if ((position - m_origin).sqrMagnitude > m_limitSquared)
            {
                Cancel();
                return false;
            }

            if (!released)
            {
                return false;
            }

            Cancel();
            return true;
        }
    }
}
