using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Run in a fresh Editor process so the review scene and the user's open scenes stay untouched.
public static class CityCoreBackgroundBaker
{
    const string Source = "Assets/Scenes/Approved/CityCore_ChurchLaneReview.unity";
    const string Output = "Assets/Scenes/District/CityCoreBackground.png";
    const int Width = 8192, Height = 7700;
    const float PixelsPerUnit = Height / 128f;
    const float Center = (-65.77f + 70.38f) / 2f;
    static Vector2[] sites;

    public static void Bake()
    {
        if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidOperationException("Run with -batchmode -executeMethod CityCoreBackgroundBaker.Bake and graphics enabled.");

        QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "PC"), true);
        var scene = EditorSceneManager.OpenScene(Source);
        var city = GameObject.Find("City Core  •  Crossroads");
        var camera = GameObject.Find("Portrait entry camera").GetComponent<Camera>();
        var plots = GameObject.Find("Plot anchors — exact footprints").transform;
        sites = plots.Cast<Transform>().Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
        var review = Object.FindAnyObjectByType<CityCoreCrossingReview>();
        if (sites.Length != 8 || sites[0] != Vector2.zero || !review.reduced ||
            !camera.orthographic || camera.orthographicSize != 64 ||
            Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(35, 40, 0)) > .01f ||
            !(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
            pipeline.renderScale != 1)
            throw new InvalidOperationException("Check the ChurchLane composition, camera and quality profile.");

        // Only the static city, sun and entry camera participate, even for shadow generation.
        var sun = GameObject.Find("Shared daylight");
        foreach (var root in scene.GetRootGameObjects())
            if (root != city && root != sun && root != camera.gameObject)
                root.SetActive(false);

        UseClearedPaving(city);
        var models = camera.GetComponent<CityCoreDaylightReview>().models;
        if (models.Length != 8 || models.Any(m => m.gameObject.activeInHierarchy))
            throw new InvalidOperationException("A gameplay model is still visible.");
        Debug.Log($"Static renderers: {city.GetComponentsInChildren<Renderer>().Length}. All eight models excluded.");
        foreach (var surface in review.shadeSurfaces) surface.enabled = false;
        var shade = new Material(review.crossingShade);
        shade.SetTexture("_BaseMap", StaticShade(city));
        foreach (var surface in review.shadeSurfaces)
        {
            surface.sharedMaterial = shade;
            surface.enabled = true;
        }

        var png = RenderPanorama(camera);
        File.WriteAllBytes(Output, png);
        AssetDatabase.ImportAsset(Output, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Output);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.maxTextureSize = Width;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.sRGBTexture = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsOutline = false;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Output);
        if (!sprite || sprite.rect.size != new Vector2(Width, Height) || sprite.vertices.Length != 4 ||
            Mathf.Abs(sprite.bounds.size.y - 128) > .001f)
            throw new InvalidOperationException("Unexpected sprite import.");
        Debug.Log($"Verified {sprite.rect.size}, {sprite.pixelsPerUnit} px/unit, center offset {Center}.");
    }

    // OldQuarter packs seven pavement quads into a single mesh. Tile 6 has a
    // scorch mark. Bake the unburnt parking surface (tile 1), turned 180 degrees.
    static void UseClearedPaving(GameObject city)
    {
        var filter = city.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Cleared foundations");
        var mesh = Object.Instantiate(filter.sharedMesh);
        var uv = mesh.uv;
        var vertices = mesh.vertices;
        int count = 0;
        for (int i = 0; i < uv.Length; i++)
        {
            var p = filter.transform.TransformPoint(vertices[i]);
            if (Vector2.Distance(new Vector2(p.x, p.z), sites[7]) > 16f) continue;
            if (Mathf.FloorToInt(4 * uv[i].x) != 2 || Mathf.FloorToInt(4 * uv[i].y) != 1)
                throw new InvalidOperationException("Unexpected lot 08 paving UVs.");
            uv[i] = new Vector2(1f, .5f) - uv[i];
            count++;
        }
        if (count != 4) throw new InvalidOperationException("Expected a single lot 08 quad.");
        mesh.uv = uv;
        filter.sharedMesh = mesh;
    }

    static byte[] RenderPanorama(Camera camera)
    {
        const int columns = 4, rows = 4, w = Width / columns, h = Height / rows;
        const int pad = 8, rw = (w + 2 * pad) * 2, rh = (h + 2 * pad) * 2;
        var origin = camera.transform.position + camera.transform.right * Center;
        var target = new RenderTexture(rw, rh, 24);
        var previous = RenderTexture.active;
        var single = new RenderTexture(Width / 4, Height / 4, 24);
        var control = new Texture2D(single.width, single.height, TextureFormat.RGB24, false);
        camera.transform.position = origin;
        try
        {
            camera.targetTexture = single;
            camera.aspect = (float)Width / Height;
            // Flush the silhouette pass and material changes before reading the reference frame.
            camera.Render();
            camera.Render();
            RenderTexture.active = single;
            control.ReadPixels(new Rect(0, 0, single.width, single.height), 0, 0);
            File.WriteAllBytes("Library/CityCore-Control.png", control.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(single);
            Object.DestroyImmediate(control);
        }
        var tile = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.aspect = (float)rw / rh;
            camera.orthographicSize = rh / (4 * PixelsPerUnit);
            var pixels = new Color32[w * h];
            var linear = Enumerable.Range(0, 256).Select(i => Mathf.RoundToInt(16383 * Mathf.GammaToLinearSpace(i / 255f))).ToArray();
            var srgb = Enumerable.Range(0, 65533).Select(i => (byte)Mathf.RoundToInt(255 * Mathf.LinearToGammaSpace(i / 65532f))).ToArray();
            byte Average(byte a, byte b, byte c, byte d) => srgb[linear[a] + linear[b] + linear[c] + linear[d]];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    camera.transform.position = origin
                        + camera.transform.right * (((x + .5f) * w - Width * .5f) / PixelsPerUnit)
                        + camera.transform.up * (((y + .5f) * h - Height * .5f) / PixelsPerUnit);
                    camera.Render();
                    RenderTexture.active = target;
                    tile.ReadPixels(new Rect(0, 0, rw, rh), 0, 0, false);
                    var data = tile.GetRawTextureData<Color32>();
                    for (int j = 0; j < h; j++)
                        for (int i = 0; i < w; i++)
                        {
                            int k = 2 * ((j + pad) * rw + i + pad);
                            var a = data[k];
                            var b = data[k + 1];
                            var c = data[k + rw];
                            var d = data[k + rw + 1];
                            pixels[j * w + i] = new Color32(Average(a.r, b.r, c.r, d.r), Average(a.g, b.g, c.g, d.g),
                                Average(a.b, b.b, c.b, d.b), 255);
                        }
                    image.SetPixels32(x * w, y * h, w, h, pixels);
                    Debug.Log($"City Core tile {y * columns + x + 1}/16");
                }
            return image.EncodeToPNG();
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(tile);
            Object.DestroyImmediate(image);
        }
    }

    // Reproduce ChurchLane's two projected silhouettes and soft contact falloff.
    const int Res = 2048;
    const string PaintName = "Removed fascia and old access";
    const float Extent = 116;
    static float[] Silhouette(Camera c, Quaternion rot, float radius)
    {
        c.transform.SetPositionAndRotation(new Vector3(0, .16f, 0) - rot * Vector3.forward * 240, rot);
        c.orthographicSize = radius; c.aspect = 1; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.white;
        var rt = new RenderTexture(Res, Res, 24); var target = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        try
        {
            c.targetTexture = rt; c.Render(); c.Render(); RenderTexture.active = rt;
            target.ReadPixels(new Rect(0, 0, Res, Res), 0, 0); target.Apply();
            var pixels = target.GetPixels32(); var result = new float[Res * Res]; float ratio = Extent / radius;
            var right = rot * Vector3.right; var up = rot * Vector3.up;
            for (int j = 0; j < Res; j++) for (int i = 0; i < Res; i++)
            {
                float x = (i + .5f - Res / 2) * ratio, z = (j + .5f - Res / 2) * ratio;
                int u = (int)(Res / 2 + right.x * x + right.z * z), v = (int)(Res / 2 + up.x * x + up.z * z);
                if (u >= 0 && v >= 0 && u < Res && v < Res) result[i + Res * j] = 1f - pixels[u + Res * v].r / 255f;
            }
            return result;
        }
        finally
        {
            c.targetTexture = null; RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(target);
        }
    }
    static float[] Blur(float[] data, int r)
    {
        var t = new float[data.Length]; var o = new float[data.Length];
        for (int y = 0; y < Res; y++)
        {
            float a = 0; int offset = y * Res;
            for (int x = -r; x < Res; x++)
            {
                if (x + r < Res) a += data[offset + x + r]; if (x > r) a -= data[offset + x - r - 1];
                if (x >= 0) t[offset + x] = a / (2 * r + 1);
            }
        }
        for (int x = 0; x < Res; x++)
        {
            float a = 0;
            for (int y = -r; y < Res; y++)
            {
                if (y + r < Res) a += t[x + Res * (y + r)]; if (y > r) a -= t[x + Res * (y - r - 1)];
                if (y >= 0) o[x + y * Res] = a / (2 * r + 1);
            }
        }
        return o;
    }
    static Texture2D StaticShade(GameObject city)
    {
        var light = GameObject.Find("Shared daylight").GetComponent<Light>();
        bool fog = RenderSettings.fog; RenderSettings.fog = false;
        var black = new Material(Shader.Find("Universal Render Pipeline/Unlit")); black.SetColor("_BaseColor", Color.black); black.SetFloat("_Cull", 0);
        var camera = new GameObject("Baking temporary contact mask").AddComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.nearClipPlane = .1f; camera.farClipPlane = 480; camera.allowHDR = false; camera.allowMSAA = false;
        var sources = city.GetComponentsInChildren<MeshRenderer>().Where(m => m.enabled).ToArray();
        var initial = sources.Select(r => r.sharedMaterials).ToArray();
        float[] cast, contact;
        try
        {
            for (int j = 0; j < sources.Length; j++)
            {
                var r = sources[j];
                if (r.name == PaintName || r.bounds.max.y < .55f || r.bounds.size.x > 65 || r.bounds.size.z > 65 ||
                   r.name.Contains("Window") || r.name.Contains("Glass") || r.name.Contains("Fence")) { r.enabled = false; continue; }
                r.sharedMaterials = Enumerable.Repeat(black, initial[j].Length).ToArray();
            }
            cast = Silhouette(camera, light.transform.rotation, 151f);
            contact = Silhouette(camera, Quaternion.Euler(90, 0, 0), Extent);
        }
        finally
        {
            for (int i = 0; i < sources.Length; i++) { sources[i].enabled = true; sources[i].sharedMaterials = initial[i]; }
            UnityEngine.Object.DestroyImmediate(black); UnityEngine.Object.DestroyImmediate(camera.gameObject); RenderSettings.fog = fog;
        }
        var soft = Blur(Blur(cast, 2), 1);
        var ambient = Blur(Blur(contact, 8), 4);
        var contactSoft = Blur(contact, 3);
        var pixels = new Color32[Res * Res];
        for (int i = 0; i < pixels.Length; i++)
        {
            int xx = i % Res, yy = i / Res; float x = (xx + .5f) * 2 * Extent / Res - Extent, z = (yy + .5f) * 2 * Extent / Res - Extent;
            float a = .38f * soft[i] + .26f * ambient[i] + .26f * contactSoft[i];
            a *= Mathf.Clamp01((Extent - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * .15f);
            // Fade the environment overlay before each buildable surface.
            for (int k = 0; k < sites.Length; k++)
            {
                var dist = Mathf.Max(Mathf.Abs(x - sites[k].x), Mathf.Abs(z - sites[k].y)) - (k == 0 ? 15 : 10);
                if (dist < 1.1f) a *= Mathf.Clamp01((dist - .22f) / .88f);
            }
            pixels[i] = new Color32(24, 32, 52, (byte)Mathf.Clamp(255 * a, 0, 194));
        }
        var texture = new Texture2D(Res, Res, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}