using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Model;
using DG.Tweening;
using GameEnvironment.Controller;
using Sound;
using UnityEngine;

namespace GameEnvironment.View
{
    public sealed class BuildingEffects : ScriptableObject
    {
        [SerializeField] private Transform m_crane;
        [SerializeField] private Transform m_roadblock;
        [SerializeField] private Transform m_cone;
        [SerializeField] private Transform m_wheelbarrow;
        [SerializeField] private Transform m_scaffold;
        [SerializeField] private ParticleSystem m_dust;
        [SerializeField] private ParticleSystem m_stone;
        [SerializeField] private ParticleSystem m_sparks;
        [SerializeField] private ParticleSystem m_levelUp;
        [SerializeField] private Material m_dustMaterial;
        [SerializeField] private Material m_sparkMaterial;
        [SerializeField] private Sprite m_plotPaint;
        private MaterialPropertyBlock m_layerProperties;

        public Sprite PlotPaint => m_plotPaint;

        // The popup takes 0.3 s to slide off the plot. Keep the action visible after it closes.
        private const float StartTime = .3f;
        public const float ShortWorkSeconds = 3f;

        internal Sequence Play(Transform building, bool upgrade, bool headquarters, float duration,
            out ParticleSystem completion)
        {
            completion = null;
            var art = building.Find("View");
            if (!art || !(upgrade ? m_scaffold : m_crane))
            {
                return null;
            }

            // Keep props outside the authored parts and the district's cached hit targets.
            var sequence = CreateSite(building, "Construction", out var site);
            site.localScale = Vector3.one * (headquarters ? 1.5f : 1f);

            if (upgrade)
            {
                Upgrade(sequence, art, site, duration);
            }
            else
            {
                Assemble(sequence, art, site, duration);
            }

            // Keep this stopped until the model completes, including when seeking a restored job.
            completion = Prepare(m_levelUp, m_sparkMaterial, site, Vector3.up * .8f, upgrade ? 7.5f : 6f, 2.6f);
            return sequence;
        }

        private static readonly int ShadowOpacity = Shader.PropertyToID("_BakedShadowOpacity");

        internal static void FadeBakedShadows(Sequence sequence, Transform building, float duration)
        {
            // The finished model casts shadows on the ground sprite and on its own sections.
            // Preserve per-plot projection overrides without modifying any shared materials.
            var targets = new List<(Renderer renderer, MaterialPropertyBlock original)>();
            var materials = new List<Material>();
            foreach (var renderer in building.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetSharedMaterials(materials);
                if (!materials.Exists(m => m && m.HasProperty(ShadowOpacity))) continue;
                var original = renderer.HasPropertyBlock() ? new MaterialPropertyBlock() : null;
                if (original != null) renderer.GetPropertyBlock(original);
                targets.Add((renderer, original));
            }
            if (targets.Count == 0) return;

            var properties = new MaterialPropertyBlock();
            void SetOpacity(float alpha)
            {
                foreach (var (renderer, original) in targets)
                {
                    if (!renderer) continue;
                    if (alpha >= 1f)
                    {
                        renderer.SetPropertyBlock(original);
                        continue;
                    }
                    renderer.GetPropertyBlock(properties);
                    properties.SetFloat(ShadowOpacity, alpha);
                    renderer.SetPropertyBlock(properties);
                }
            }

            // One second in game time, expressed in the assembly sequence's local time.
            float end = sequence.Duration();
            float fade = end / Mathf.Max(1f, duration);
            SetOpacity(0f);
            sequence.Insert(end - fade, DOVirtual.Float(0f, 1f, fade, SetOpacity).SetEase(Ease.InOutSine));
        }

        private static Sequence CreateSite(Transform parent, string name, out Transform site)
        {
            var root = new GameObject(name);
            site = root.transform;
            site.SetParent(parent, false);
            return DOTween.Sequence().SetUpdate(true).OnKill(() =>
            {
                if (root)
                {
                    root.SetActive(false);
                    Destroy(root);
                }
            });
        }

        public static bool IsFinishing(PlaceHolder plot) => plot &&
            (DOTween.IsTweening(plot) || plot.View is BuildingView view && view.IsFinishing);

        internal static void StopDismantle(PlaceHolder plot)
        {
            if (plot)
                DOTween.Kill(plot);
        }

        internal PlotWorkView ShowPlotWork(PlaceHolder plot, ConstructionJob job, IApplicationData data)
        {
            bool queued = job.State == ConstructionJobState.Queued;
            var site = new GameObject(queued ? "QueuedWork" : "Clearance").transform;
            site.SetParent(plot.transform, false);
            float edge = queued && job.Kind == ConstructionJobKind.Build
                ? 2.5f : plot.PlotBounds.extents.x - 1.5f;
            // The near corner is visible even on occupied lots. Keep props out of plot hit tests.
            if (queued)
                Spawn(m_roadblock, site, new Vector3(-edge + 1.5f, 0, -edge + 1.5f), 45f, 1.95f);
            else
                Spawn(m_wheelbarrow, site, new Vector3(-edge + 2f, .1f, -edge + 2f), 45f, 2.2f);

            Spawn(m_cone, site, new Vector3(-edge, 0, -edge + 4f), 0, 1.8f);
            Spawn(m_cone, site, new Vector3(-edge + 4f, 0, -edge), 0, 1.8f);
            var view = site.gameObject.AddComponent<PlotWorkView>();
            view.Init(job, data, plot, queued ? null :
                Prepare(m_dust, m_dustMaterial, site, Vector3.zero, 2.8f, 1.4f, 4f));
            return view;
        }

        internal void ClearRubble(PlaceHolder plot)
        {
            if (!plot.isActiveAndEnabled)
                return;

            // Keep the scene originals for resets and center each copy on the lot.
            var art = new GameObject("View").transform;
            art.SetParent(plot.transform, false);
            foreach (var group in plot.Rubble)
            {
                if (!group.activeInHierarchy || group.transform.childCount == 0)
                    continue;

                var section = new GameObject(group.name).transform;
                section.SetParent(art, false);
                var copy = Instantiate(group, section, true);
                // Leave paving and painted markings on the ground when the wreckage collapses.
                foreach (var mesh in copy.GetComponentsInChildren<MeshRenderer>())
                    if (mesh.bounds.max.y <= plot.transform.position.y + .1f)
                        mesh.enabled = false;
            }
            Dismantle(plot, art, playBell: false);
        }

        internal void Dismantle(PlaceHolder plot) =>
            Dismantle(plot, plot.View.GameObject.transform.Find("View"), playBell: true);

        private void Dismantle(PlaceHolder plot, Transform art, bool playBell)
        {
            if (!art || !plot.isActiveAndEnabled)
                return;

            var sequence = CreateSite(plot.transform, "Dismantle", out var site);
            sequence.SetId(plot).SetLink(site.gameObject, LinkBehaviour.KillOnDisable);
            art.SetParent(site, true);
            foreach (var collider in art.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            // Reverse the assembly order so the foundation disappears last.
            for (int i = art.childCount - 1; i >= 0; i--)
            {
                var section = art.GetChild(i);
                if (!section.gameObject.activeSelf)
                    continue;

                float start = StartTime + .4f * (1f - (float)i / Mathf.Max(1, art.childCount - 1));
                var collapsed = Vector3.Scale(section.localScale, new Vector3(.8f, 0, .8f));
                sequence.Insert(start, section.DOScale(collapsed, .32f).SetEase(Ease.InQuad)
                    .OnComplete(() => section.gameObject.SetActive(false)));
            }

            Dust(sequence, site, .32f, new Vector3(-5, .5f, 3), rubble: true);
            Dust(sequence, site, .45f, new Vector3(4, .5f, -4), rubble: true);
            Dust(sequence, site, .57f, new Vector3(-4, .5f, -5));
            Dust(sequence, site, .67f, new Vector3(2, .5f, 3));
            Dust(sequence, site, .82f, new Vector3(-1, .5f, 0), rubble: true);
            sequence.AppendInterval(.65f);
            // A paid clearance already rang at the deadline, even if this tween is interrupted.
            if (playBell)
                sequence.OnComplete(() => SoundSystem.Instance.PlaySoundEffect(SoundType.DismantleComplete));
        }

        private void Assemble(Sequence sequence, Transform art, Transform site, float duration)
        {
            var crane = Spawn(m_crane, site, new Vector3(7, 0, -7), -45f, .54f);
            sequence.Insert(0, crane.DOScale(crane.localScale, .32f).From(Vector3.zero).SetEase(Ease.OutCubic));
            var boom = crane.Find("SM_Bld_Crane_Top_01");
            bool sustained = duration > ShortWorkSeconds;
            if (boom && !sustained)
            {
                sequence.Insert(StartTime, boom.DOLocalRotate(Vector3.up * 18f, 1.05f)
                    .From(Vector3.down * 24f).SetEase(Ease.InOutSine));
            }

            // Each buildable variant orders its groups from the foundation to the perimeter.
            int count = 0;
            foreach (Transform part in art)
                if (part.gameObject.activeSelf)
                    count++;
            int index = 0;
            for (int i = 0; i < art.childCount; i++)
            {
                var section = art.GetChild(i);
                if (!section.gameObject.activeSelf)
                {
                    continue;
                }

                // Sections rise at normal speed, spread across the paid interval.
                float start = StartTime + (sustained ? duration - 1.6f : .9f) * index++ / Mathf.Max(1, count - 1);
                sequence.Insert(start, section.DOScale(section.localScale, .28f)
                    .From(Vector3.zero).SetEase(Ease.OutBack, 1.1f));
            }

            if (sustained)
            {
                Sustain(sequence, site, duration, SoundType.ConstructionLoop, boom);
                sequence.Insert(duration - .5f, crane.DOScale(Vector3.zero, .5f).SetEase(Ease.InCubic));
                return;
            }

            Dust(sequence, site, .37f, new Vector3(-6, .3f, -3));
            Dust(sequence, site, .43f, new Vector3(3, .3f, -6));
            Weld(sequence, site, .58f, new Vector3(-6, 2, 2));
            Dust(sequence, site, .6f, new Vector3(0, .55f, 1.5f));
            Dust(sequence, site, .84f, new Vector3(-2, .55f, -1.5f));
            Weld(sequence, site, .94f, new Vector3(2, 2, -6));
            Dust(sequence, site, 1.17f, new Vector3(-2, .3f, -7));
            sequence.Insert(1.33f, crane.DOScale(Vector3.zero, .25f).SetEase(Ease.InCubic));
        }

        private void Sustain(Sequence sequence, Transform site, float duration, SoundType sound, Transform boom = null)
        {
            // A single reusable pair of effects even for a multi-hour job. Seeking must not
            // replay bursts from elapsed intervals or fire one during teardown.
            var dust = Prepare(m_dust, m_dustMaterial, site, Vector3.zero, 2.8f, 1.4f, 4f);
            var sparks = Prepare(m_sparks, m_sparkMaterial, site, Vector3.zero, 1.8f, 1.85f, 4.5f);
            float previous = -1f;
            sequence.Insert(0, DOVirtual.Float(0, duration, duration, elapsed =>
            {
                if (boom)
                    boom.localRotation = Quaternion.Euler(0, -3f - 21f * Mathf.Cos(elapsed * .8f), 0);

                int pulse = Mathf.FloorToInt((elapsed + 2f) / 2.6f);
                bool emit = previous >= 0 && elapsed - previous < .5f &&
                            pulse > Mathf.FloorToInt((previous + 2f) / 2.6f) && elapsed < duration - .6f;
                previous = elapsed;
                if (!emit)
                    return;

                bool side = pulse % 4 < 2;
                bool weld = pulse % 2 == 0;
                var effect = weld ? sparks : dust;
                if (!effect)
                    return;

                float workHeight = boom ? 2f : elapsed < duration * .5f ? 4.5f : 9f;
                float height = weld ? workHeight : .5f;
                effect.transform.localPosition = side ? new Vector3(-7, height, -2) : new Vector3(-2, height, -7);
                if (weld)
                    effect.transform.localRotation = Quaternion.Euler(-60, side ? 30 : -90, 0);
                effect.Play();
                SoundSystem.Instance.PlayWorkPulse(sound, duration - elapsed);
            }).SetEase(Ease.Linear));
        }

        private void Upgrade(Sequence sequence, Transform art, Transform site, float duration)
        {
            bool sustained = duration > ShortWorkSeconds;
            float end = sustained ? duration : 1.36f;
            // Two tiers along the two camera-facing sides of the foundation.
            for (int tier = 0; tier < 2; tier++)
            {
                float height = 4.5f * tier;
                // The upper tier marks the second phase of a long upgrade.
                float start = tier * (sustained ? duration * .45f : .15f);
                float finish = end - tier * .15f;
                Scaffold(sequence, site, new Vector3(-6.4f, height, 1.3f), 0, start, finish);
                Scaffold(sequence, site, new Vector3(-5.7f, height, -6.4f), -90, start, finish);
            }

            if (sustained)
                Sustain(sequence, site, duration, SoundType.UpgradeLoop);
            else
            {
                Weld(sequence, site, .21f, new Vector3(-8, 4.5f, -2));
                Dust(sequence, site, .28f, new Vector3(-7, .55f, -1));
                Weld(sequence, site, .46f, new Vector3(-2, 4.5f, -8));
                Dust(sequence, site, .53f, new Vector3(-2, .55f, -7.5f));
                Weld(sequence, site, .7f, new Vector3(-8, 9, -2));
                Dust(sequence, site, .81f, new Vector3(-5.5f, .55f, -4));
            }
            var scale = art.localScale;
            sequence.Insert(end - .54f, art.DOScale(scale * 1.07f, .18f).SetEase(Ease.OutQuad));
            sequence.Insert(end - .36f, art.DOScale(scale, .24f).SetEase(Ease.InOutSine));
        }

        private void Scaffold(Sequence sequence, Transform site, Vector3 position, float yaw, float start, float end)
        {
            var frame = Spawn(m_scaffold, site, position, yaw, 1.5f);
            sequence.Insert(start, frame.DOScale(frame.localScale, .22f).From(Vector3.zero).SetEase(Ease.OutQuad));
            sequence.Insert(end - .2f, frame.DOScale(Vector3.zero, .2f).SetEase(Ease.InQuad));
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

        private void Dust(Sequence sequence, Transform site, float time, Vector3 position, bool rubble = false)
        {
            var dust = Prepare(rubble ? m_stone : m_dust, m_dustMaterial, site, position,
                rubble ? 3.5f : 2.8f, 1.4f, 4f);
            if (dust)
            {
                sequence.InsertCallback(time, () => dust.Play());
            }
        }

        private void Weld(Sequence sequence, Transform site, float time, Vector3 position)
        {
            var sparks = Prepare(m_sparks, m_sparkMaterial, site, position, 1.8f, 1.85f, 4.5f);
            if (sparks)
            {
                sparks.transform.localRotation = Quaternion.Euler(-60, position.x < position.z ? 30 : -90, 0);
                sequence.InsertCallback(time, () => sparks.Play());
            }
        }

        private ParticleSystem Prepare(ParticleSystem prefab, Material material, Transform site,
            Vector3 position, float scale, float speed, float size = 1f)
        {
            if (!prefab || !material)
            {
                return null;
            }

            var effect = Instantiate(prefab, site);
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.localPosition = position;
            effect.transform.localScale *= scale;

            m_layerProperties ??= new MaterialPropertyBlock();
            foreach (var layer in effect.GetComponentsInChildren<ParticleSystem>())
            {
                var main = layer.main;
                main.loop = false;
                main.playOnAwake = false;
                main.useUnscaledTime = true;
                // A brief burst must expire even if the camera has moved away from its plot.
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpeed = speed;
                main.startSizeMultiplier *= size;
                if (prefab == m_levelUp && main.startSpeedMultiplier > 0f)
                {
                    // Keep the motes over the plot when scaling the beams up to building size.
                    main.startSpeedMultiplier *= .22f;
                    main.startLifetimeMultiplier = Mathf.Min(main.startLifetimeMultiplier, 3f);
                }

                // The rock meshes already use Synty's lit URP material. Only their dust needs remapping.
                if (prefab == m_stone && layer == effect)
                    continue;

                // Retain the original texture, falling back to the URP material if a legacy shader was stripped.
                if (!layer.TryGetComponent<ParticleSystemRenderer>(out var renderer))
                {
                    continue;
                }
                var texture = renderer.sharedMaterial ? renderer.sharedMaterial.mainTexture : null;
                renderer.sharedMaterial = material;
                if (texture)
                {
                    m_layerProperties.SetTexture("_BaseMap", texture);
                    renderer.SetPropertyBlock(m_layerProperties);
                }
            }
            return effect;
        }
    }
}
