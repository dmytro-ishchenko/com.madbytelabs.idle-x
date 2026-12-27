using Data.Interface;
using UnityEngine;

namespace GameEnvironment.View
{
    [DisallowMultipleComponent]
    public sealed class ScrapYardCrane : MonoBehaviour
    {
        [SerializeField] private Transform m_turntable;
        [SerializeField] private Transform m_boom;
        [SerializeField] private Transform m_cable;
        [SerializeField] private Transform m_hook;
        [SerializeField] private Transform m_load;

        [SerializeField] private Vector2 m_pauseSeconds = new Vector2(1.2f, 4.8f);
        [SerializeField] private Vector2 m_speed = new Vector2(.75f, 1.4f);

        private const int Lift = 0;
        private const int Pitch = 1;
        private const int Turn = 2;
        private readonly int[] m_order = { Lift, Pitch, Turn };
        private readonly float[] m_pose = new float[3];
        private int m_next;
        private int m_axis = -1;
        private float m_wait;
        private float m_elapsed;
        private float m_duration;
        private float m_from;
        private float m_to;
        private System.Random m_random;
        private IBuildingView m_building;

        private Quaternion m_restTurn;
        private Quaternion m_restPitch;
        private Quaternion m_restCableRotation;
        private Vector3 m_restCableScale;
        private Vector3 m_cablePin;
        private Vector3 m_restHookPosition;
        private Vector3 m_restHookScale;
        private Vector3 m_loadOffset;
        private Quaternion m_loadRotation;

        public bool IsMovingPart(Transform part) => part.IsChildOf(m_turntable) || part.IsChildOf(m_load);

        private void Awake()
        {
            m_building = GetComponent<IBuildingView>();
            m_random = new System.Random(System.Guid.NewGuid().GetHashCode());
            m_wait = RandomIn(m_pauseSeconds);
            m_next = m_order.Length;

            m_restTurn = m_turntable.localRotation;
            m_restPitch = m_boom.localRotation;
            m_restCableRotation = m_cable.localRotation;
            m_restCableScale = m_cable.localScale;
            m_restHookPosition = m_hook.localPosition;
            m_restHookScale = m_hook.localScale;

            // The cable pivot is at its lower end. Keep the upper pin fixed on the boom.
            float length = m_restHookPosition.y * m_restCableScale.y;
            m_cablePin = m_cable.localPosition + m_restCableRotation * Vector3.up * length;

            // The magnet and its cargo share a separate group in the building prefab.
            m_loadOffset = m_hook.InverseTransformPoint(m_load.position);
            m_loadRotation = Quaternion.Inverse(m_hook.rotation) * m_load.rotation;
        }

        private float RandomIn(Vector2 range) => Mathf.Lerp(range.x, range.y, (float)m_random.NextDouble());

        private void Update()
        {
            if (m_building.IsUnderConstruction) return;

            if (m_elapsed >= m_duration)
            {
                m_wait -= Time.deltaTime;
                if (m_wait > 0f) return;
                BeginMove();
            }

            m_elapsed += Time.deltaTime;
            m_pose[m_axis] = Mathf.SmoothStep(m_from, m_to, m_elapsed / m_duration);
            ApplyPose();
            if (m_elapsed >= m_duration) m_wait = RandomIn(m_pauseSeconds);
        }

        private void BeginMove()
        {
            if (m_next == m_order.Length)
            {
                // Visit every axis once per shuffle, without a repeat across shuffles.
                for (int i = m_order.Length - 1; i > 0; i--)
                {
                    int j = m_random.Next(i + 1);
                    (m_order[i], m_order[j]) = (m_order[j], m_order[i]);
                }
                if (m_order[0] == m_axis)
                    (m_order[0], m_order[1]) = (m_order[1], m_order[0]);
                m_next = 0;
            }

            m_axis = m_order[m_next++];
            // Only the first stroke starts at rest. Later strokes reverse the previous one.
            m_from = m_pose[m_axis];
            m_to = m_from == 0f ? (m_random.Next(2) == 0 ? -1f : 1f) : -m_from;
            m_duration = 1.8f * Mathf.Abs(m_to - m_from) / RandomIn(m_speed);
            m_elapsed = 0f;
        }

        private void ApplyPose()
        {
            float pitch = m_pose[Pitch] * 7f;
            m_turntable.localRotation = m_restTurn * Quaternion.AngleAxis(m_pose[Turn] * 11f, Vector3.up);
            m_boom.localRotation = m_restPitch * Quaternion.AngleAxis(-pitch, Vector3.right);
            m_cable.localRotation = m_restCableRotation * Quaternion.AngleAxis(pitch, Vector3.right);

            float stretch = 1f - m_pose[Lift] * .3f;
            var scale = m_restCableScale;
            scale.y *= stretch;
            m_cable.localScale = scale;
            m_cable.localPosition = m_cablePin - m_cable.localRotation * Vector3.up * (m_restHookPosition.y * scale.y);

            // Undo the cable stretch on the hook to keep its size and attachment point constant.
            var position = m_restHookPosition;
            position.y /= stretch;
            m_hook.localPosition = position;
            var hookScale = m_restHookScale;
            hookScale.y /= stretch;
            m_hook.localScale = hookScale;
            m_load.SetPositionAndRotation(m_hook.TransformPoint(m_loadOffset), m_hook.rotation * m_loadRotation);
        }
    }
}
