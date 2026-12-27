using UnityEngine;

// Keep the shared district materials and reproject each baked shadow at its review position.
[ExecuteAlways, RequireComponent(typeof(Camera))]
public sealed class BuildingComparison : MonoBehaviour
{
    [SerializeField] private Transform[] buildings;
    private Camera view;
    private Vector3[] centers;
    private MaterialPropertyBlock properties;
    [System.NonSerialized] private Vector3[] positions;
    private bool portrait;

    public Transform[] Buildings => buildings;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        positions = null;
        portrait = false;
        properties = new MaterialPropertyBlock();
        centers = new Vector3[buildings?.Length ?? 0];
        for (int i = 0; i < centers.Length; i++)
            centers[i] = Vector3.positiveInfinity;
        if (Application.IsPlaying(gameObject))
        {
            DistrictRenderSettings.Acquire();
            positions = new Vector3[centers.Length];
            for (int i = 0; i < positions.Length; i++)
                if (buildings[i]) positions[i] = buildings[i].parent.position;
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (positions == null) return;
        if (portrait && buildings != null && positions.Length == buildings.Length)
        {
            for (int i = 0; i < positions.Length; i++)
                if (buildings[i]) buildings[i].parent.position = positions[i];
        }
        DistrictRenderSettings.Release();
        positions = null;
        portrait = false;
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        if (buildings == null || centers.Length != buildings.Length) return;
        // Use two columns in a portrait Game view and keep the authoring layout in Scene view.
        bool canReflow = Application.IsPlaying(gameObject) && positions?.Length == buildings.Length;
        bool narrow = canReflow && view.aspect < 1f;
        if (canReflow && narrow != portrait)
        {
            portrait = narrow;
            var depth = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            for (int i = 0; i < buildings.Length; i++)
            {
                if (!buildings[i]) continue;
                buildings[i].parent.position = portrait
                    ? view.transform.right * (i % 2 == 0 ? -21f : 24f) +
                      depth * (1.5f - i / 2) * 53f + Vector3.up * positions[i].y
                    : positions[i];
            }
        }

        float size = portrait ? Mathf.Max(65f, 48f / view.aspect) : Mathf.Max(38f, 83f / view.aspect);
        if (!Mathf.Approximately(view.orthographicSize, size)) view.orthographicSize = size;

        for (int i = 0; i < buildings.Length; i++)
        {
            var building = buildings[i];
            if (!building || centers[i] == building.position) continue;
            centers[i] = building.position;
            foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (!material || !material.HasProperty("_Projection")) continue;
                var projection = material.GetVector("_Projection");
                projection.z = centers[i].x;
                projection.w = centers[i].z;
                renderer.GetPropertyBlock(properties);
                properties.SetVector("_Projection", projection);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}
