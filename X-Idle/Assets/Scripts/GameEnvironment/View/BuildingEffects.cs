using DG.Tweening;
using UnityEngine;

namespace GameEnvironment.View
{
    internal sealed class BuildingEffects : ScriptableObject
    {
        [SerializeField] private Transform m_crane;
        [SerializeField] private Transform m_scaffold;
        [SerializeField] private ParticleSystem m_sparks;
        [SerializeField] private Material m_sparkMaterial;

        // The popup takes 0.3 s to slide off the plot. Keep the action visible after it closes.
        private const float StartTime = .3f;

        internal Sequence Play(Transform building, bool upgrade, bool headquarters)
        {
            var art = building.Find("View");
            if (!art || !m_crane || !m_scaffold || !m_sparks || !m_sparkMaterial)
            {
                return null;
            }

            // Keep props outside the authored parts and the district's cached hit targets.
            var site = new GameObject("Construction").transform;
            site.SetParent(building, false);
            site.localScale = Vector3.one * (headquarters ? 1.5f : 1f);
            var sequence = DOTween.Sequence().SetUpdate(true).OnKill(() =>
            {
                if (site)
                {
                    site.gameObject.SetActive(false);
                    Destroy(site.gameObject);
                }
            });
            // Use Synty's URP material on the instance. The original prefab uses a legacy shader.
            var sparks = Instantiate(m_sparks, site);
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = m_sparkMaterial;
            sparks.transform.localScale = Vector3.one * (4f * site.localScale.x);
            var main = sparks.main;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.simulationSpeed = 1.6f;
            main.startSizeMultiplier *= 2f;
            var emission = sparks.emission;
            emission.enabled = false;

            if (upgrade)
            {
                Upgrade(sequence, art, site, sparks);
            }
            else
            {
                Assemble(sequence, art, site, sparks);
            }

            return sequence;
        }

        private void Assemble(Sequence sequence, Transform art, Transform site, ParticleSystem sparks)
        {
            var crane = Spawn(m_crane, site, new Vector3(7, 0, -7), -45f, .54f);
            sequence.Insert(.12f, crane.DOScale(crane.localScale, .32f).From(Vector3.zero).SetEase(Ease.OutCubic));
            var boom = crane.Find("SM_Bld_Crane_Top_01");
            if (boom)
            {
                sequence.Insert(StartTime, boom.DOLocalRotate(Vector3.up * 18f, 1.05f)
                    .From(Vector3.down * 24f).SetEase(Ease.InOutSine));
            }

            // Each buildable variant orders its groups from the foundation to the perimeter.
            for (int i = 0; i < art.childCount; i++)
            {
                var section = art.GetChild(i);
                if (!section.gameObject.activeSelf)
                {
                    continue;
                }

                float start = StartTime + .9f * i / Mathf.Max(1, art.childCount - 1);
                sequence.Insert(start, section.DOScale(section.localScale, .28f)
                    .From(Vector3.zero).SetEase(Ease.OutBack, 1.1f));
            }

            Weld(sequence, sparks, .62f, new Vector3(-6, 2, 2));
            Weld(sequence, sparks, .96f, new Vector3(2, 2, -6));
            sequence.Insert(1.33f, crane.DOScale(Vector3.zero, .25f).SetEase(Ease.InCubic));
        }

        private void Upgrade(Sequence sequence, Transform art, Transform site, ParticleSystem sparks)
        {
            // Two tiers along the two camera-facing sides of the foundation.
            for (int tier = 0; tier < 2; tier++)
            {
                float height = 4.5f * tier;
                float start = .15f + tier * .15f;
                Scaffold(sequence, site, new Vector3(-6.4f, height, 1.3f), 0, start);
                Scaffold(sequence, site, new Vector3(-5.7f, height, -6.4f), -90, start);
            }

            Weld(sequence, sparks, .48f, new Vector3(-8, 4.5f, -2));
            Weld(sequence, sparks, .68f, new Vector3(-2, 9, -8));
            var scale = art.localScale;
            sequence.Insert(.82f, art.DOScale(scale * 1.07f, .18f).SetEase(Ease.OutQuad));
            sequence.Insert(1f, art.DOScale(scale, .24f).SetEase(Ease.InOutSine));
        }

        private void Scaffold(Sequence sequence, Transform site, Vector3 position, float yaw, float start)
        {
            var frame = Spawn(m_scaffold, site, position, yaw, 1.5f);
            sequence.Insert(start, frame.DOScale(frame.localScale, .22f).From(Vector3.zero).SetEase(Ease.OutQuad));
            sequence.Insert(1.16f - start, frame.DOScale(Vector3.zero, .2f).SetEase(Ease.InQuad));
        }

        private static Transform Spawn(Transform prefab, Transform site, Vector3 position, float yaw, float scale)
        {
            var prop = Instantiate(prefab, site);
            prop.localPosition = position;
            prop.localRotation = Quaternion.Euler(0, yaw, 0);
            prop.localScale = Vector3.one * scale;
            foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }
            return prop;
        }

        private static void Weld(Sequence sequence, ParticleSystem sparks, float time, Vector3 position)
        {
            sequence.InsertCallback(time, () =>
            {
                sparks.transform.localPosition = position;
                sparks.Emit(48);
            });
        }
    }
}
