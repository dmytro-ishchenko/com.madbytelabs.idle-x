using Data.Interface;
using UnityEngine;

namespace GameEnvironment.View
{
    [DisallowMultipleComponent]
    public sealed class EnergyFarmRotor : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float m_degreesPerSecond = 30f;
        private IBuildingView m_building;
        private float m_speed;

        private void Awake()
        {
            m_building = GetComponentInParent<IBuildingView>();
            var random = new System.Random(System.Guid.NewGuid().GetHashCode());
            m_speed = m_degreesPerSecond * Mathf.Lerp(.85f, 1.15f, (float)random.NextDouble());
            transform.Rotate(Vector3.forward, 120f * (float)random.NextDouble(), Space.Self);
        }

        private void Update()
        {
            if (m_building?.IsUnderConstruction == true) return;
            transform.Rotate(Vector3.forward, m_speed * Time.deltaTime, Space.Self);
        }
    }
}
