using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Data.Narrative;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace After.Narrative.Editor
{
    public static class CastPortraits
    {
        static Transform Bone(GameObject model, string name) => model.GetComponentsInChildren<Transform>(true).First(x => x.name == name);

        // Geometry and pose live on the editor prefabs. Dyes are applied only during the portrait pass.
        sealed class Look
        {
            public readonly string Name, Fabric;
            public readonly float Skin, Yaw, Roll, Height, Center;
            public readonly Part[] Parts;

            public Look(string name, string fabric, float skin, float yaw, float roll,
                float height, float center, params Part[] parts)
            {
                Name = name;
                Fabric = fabric;
                Skin = skin;
                Yaw = yaw;
                Roll = roll;
                Height = height;
                Center = center;
                Parts = parts;
            }
        }

        sealed class Part
        {
            public readonly string Model, Dye;
            public readonly float Silver;
            public Part(string model, string dye, float silver = 0)
            {
                Model = model;
                Dye = dye;
                Silver = silver;
            }
        }

        static Look[] Cast => new Look[]
        {
            new("Marcus", "905333", .98f, 18, 1, .54f, .039f,
                new Part("Hair_Male_06", "4F403B", .96f)),
            new("Nora", "667044", 1, -17, -4, .52f, .04f,
                new Part("Hair_Female_03", "2C2424")),
            new("Tessa", "354045", 1.63f, 19, 3, .575f, .069f,
                new Part("Mechanic_Female_Hair", "7D522C")),
            new("Ruth", "3F6644", .91f, -14, 3, .55f, .052f,
                new Part("Waitress_Female_Hair", "635955", .82f)),
            new("Iris", "304B67", .92f, 17, -3, .585f, .076f,
                new Part("Hair_Helmet", "211D28"), new Part("Beanie", "516344")),
            new("Mara", "805638", .96f, 27, -2, .60f, .068f,
                new Part("Hair_03", "84371C"), new Part("Bandana", "AF2018")),
            new("Elias", "714832", 1.71f, -23, -3, .545f, .034f,
                new Part("Hair_Male_07", "4C4038", .71f), new Part("Beard_03", "483E39", .63f)),
            new("Arthur", "3E4249", 1.8f, 17, 4, .53f, .04f,
                new Part("Biker_Male_Hair", "7A4228"), new Part("Beard_09", "8B4529")),
            new("Viktor", "566041", 1.0f, -25, 2, .60f, .042f,
                new Part("Hair_Male_10", "C5BFB4"), new Part("Hunter_Male_Beard", "9E998E"),
                new Part("Gas_Mask", "494644"))
        };

        const string Models = "Assets/Editor/Narrative/PortraitModels";
        const string Icons = "Assets/AssetDataBase/Narrative/Portraits";
        const int Size = 384;
        const int Samples = 3;

        [MenuItem("Tools/A.F.T.E.R./Narrative/Render cast portraits")]
        public static void Export()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(DialogueCatalog.AuthoringPath).Cast;
            if (!AssetDatabase.IsValidFolder(Icons))
                AssetDatabase.CreateFolder("Assets/AssetDataBase/Narrative", "Portraits");
            var sprites = new Dictionary<NarrativeCharacter, Sprite>();
            foreach (var look in Cast)
            {
                var person = catalog.Characters.Single(c => c.Id == "speaker." + look.Name.ToLowerInvariant());
                string path = $"{Icons}/{look.Name}.png";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{look.Name}.prefab");
                var model = Object.Instantiate(source);
                Texture2D icon = null;
                try
                {
                    if (model.GetComponentsInChildren<SkinnedMeshRenderer>().Length != 1)
                        throw new InvalidDataException($"Expected one Synty body for {look.Name}.");
                    icon = Render(model, look, Size * Samples);
                    File.WriteAllBytes(path, icon.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(icon);
                    Object.DestroyImmediate(model);
                }
                sprites.Add(person, Import(path));
            }
            foreach (var pair in sprites)
                pair.Key.Portrait = pair.Value;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        static Sprite Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 512;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.size != Vector2.one * Size) throw new InvalidDataException(path);
            return sprite;
        }

        // Resolve only covered samples so the transparent edges keep the true foreground colour.
        static Texture2D Resolve(Texture2D source)
        {
            var pixels = source.GetPixels32();
            var output = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < Samples; j++)
                for (int i = 0; i < Samples; i++)
                {
                    var pixel = pixels[(y * Samples + j) * source.width + x * Samples + i];
                    if (pixel.a != 0) sum += ((Color)pixel).linear;
                }
                if (sum.a == 0) continue;
                var result = (sum / sum.a).gamma;
                result.a = sum.a / (Samples * Samples);
                output[y * Size + x] = result;
            }
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            icon.SetPixels32(output);
            icon.Apply();
            return icon;
        }

        static Color Dye(string hex)
        {
            if (hex == null) return Color.clear;
            if (!ColorUtility.TryParseHtmlString("#"+hex, out var color)) throw new ArgumentException(hex);
            return color.linear;
        }

        static Texture2D Render(GameObject go, Look look, int size)
        {
            var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            var depth = RenderTexture.GetTemporary(1024, 1024, 24, RenderTextureFormat.RFloat);
            var mat = new Material(Shader.Find("Hidden/After/Portrait"));
            var baked = new Mesh();
            try
            {
                var head = Bone(go, "Head").position;
                var center = head + Vector3.up * look.Center;
                var camera = Matrix4x4.Scale(Vector3.one*(2f/look.Height)) *
                    Matrix4x4.Rotate(Quaternion.Euler(4, look.Yaw, look.Roll)) * Matrix4x4.Translate(-center);
                var light = Matrix4x4.Rotate(Quaternion.FromToRotation(new Vector3(-.54f, .74f, .83f), Vector3.forward)) * camera;
                mat.SetMatrix("_LightView", light);
                mat.SetFloat("_Head", head.y);
                mat.SetFloat("_Skin", look.Skin);
                mat.SetVector("_Fabric", Dye(look.Fabric));
                void Pass(bool shadow)
                {
                    RenderTexture.active = shadow ? depth : rt;
                    GL.Clear(true, true, shadow ? new Color(-3, 0, 0) : Color.clear);
                    mat.SetFloat("_Shadow", shadow ? 1 : 0);
                    mat.SetMatrix("_View", shadow ? light : camera);
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                    {
                        if (!r.enabled || !r.sharedMaterial) continue;
                        Mesh mesh;
                        if (r is SkinnedMeshRenderer skin)
                        {
                            skin.BakeMesh(baked);
                            mesh = baked;
                        }
                        else mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        var part = look.Parts.FirstOrDefault(p => p.Model == r.name);
                        mat.SetVector("_Tone", Dye(part?.Dye));
                        mat.SetFloat("_Freckles", look.Name == "Mara" && r is SkinnedMeshRenderer ? 1 : 0);
                        mat.SetFloat("_Detail", part?.Model == "Mechanic_Female_Hair" ? 1 : part?.Model == "Waitress_Female_Hair" ? 2 : 0);
                        mat.SetFloat("_Coat", r is SkinnedMeshRenderer ? 1 : 0);
                        mat.SetFloat("_Silver", part?.Silver ?? 0);
                        mat.mainTexture = r.sharedMaterial.GetTexture("_Albedo_Map");
                        if (!mat.mainTexture || !mat.SetPass(0)) throw new InvalidDataException(r.name);
                        Graphics.DrawMeshNow(mesh, r.localToWorldMatrix);
                    }
                }
                // Draw the same pose from the key light, then sample that depth from the camera.
                Pass(true);
                mat.SetTexture("_Depth", depth);
                Pass(false);
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    return Resolve(texture);
                }
                finally { Object.DestroyImmediate(texture); }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                RenderTexture.ReleaseTemporary(depth);
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(baked);
            }
        }
    }
}
