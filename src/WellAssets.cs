using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Mafi;
using Mafi.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace Geothermal
{
    /// <summary>Hands the models and icons to the game when a save is started or loaded, so there are no asset bundles.</summary>
    internal static class WellAssets
    {
        private static readonly List<UnityEngine.Object> s_created = new List<UnityEngine.Object>();

        private const string COOLING_TOWER = "Assets/Base/Machines/PowerPlant/CoolingTowerT1.prefab";

        // Neither path exists in any bundle.
        public static string PrefabPath(string id) => $"Assets/Geothermal/{id}.prefab";
        public static string IconPath(string id) => $"Assets/Geothermal/{id}.png";

        /// <summary>The game finds steam effects by name.</summary>
        public static string PlumeName(int index) => "GeothermalSteam" + index;

        public static void Register(AssetsDb assetsDb)
        {
            // Every game start makes them anew, the previous game may have unloaded what they are made of.
            foreach (UnityEngine.Object obj in s_created)
            {
                if (obj) UnityEngine.Object.Destroy(obj);
            }
            s_created.Clear();

            foreach (string name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            {
                assetsDb.SetRuntimeOverride(IconPath(name), loadIcon(name));
            }

            var textures = new Dictionary<Tex, Texture2D>();
            var materials = new Dictionary<Paint, Material>();
            var models = new Dictionary<string, ModelKit>
            {
                { GeothermalMod.WellId.Value, WellModel.Create() },
                { GeothermalMod.RigId.Value, RigModel.Create() },
                { GeothermalMod.PlantId.Value, PlantModel.Create() },
            };
            foreach (KeyValuePair<string, ModelKit> m in models)
            {
                assetsDb.SetRuntimeOverride(PrefabPath(m.Key), createPrefab(assetsDb, m.Key, m.Value, textures, materials));
            }
        }

        private static GameObject createPrefab(AssetsDb assetsDb, string name, ModelKit model,
            Dictionary<Tex, Texture2D> textures, Dictionary<Paint, Material> materials)
        {
            var root = keep(new GameObject(name));
            // Only a template to clone from, must not be visible and must survive scene changes.
            root.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(root);

            addSurfaces(assetsDb, root, name, model, textures, materials);
            for (int i = 0; i < model.Spinners.Count; i++)
            {
                var spinner = new GameObject("Fan" + i);
                spinner.transform.SetParent(root.transform, worldPositionStays: false);
                spinner.transform.localPosition = toUnity(model.Spinners[i].Key);
                addSurfaces(assetsDb, spinner, name + spinner.name, model.Spinners[i].Value, textures, materials);
                spinner.AddComponent<FanSpinner>();
            }
            addPlumes(assetsDb, root, model);
            foreach (KeyValuePair<V3, V3> box in model.Colliders)
            {
                var collider = root.AddComponent<BoxCollider>();
                collider.center = toUnity(box.Key);
                collider.size = toUnity(box.Value);
            }
            return root;
        }

        private static void addSurfaces(AssetsDb assetsDb, GameObject parent, string name, ModelKit model,
            Dictionary<Tex, Texture2D> textures, Dictionary<Paint, Material> materials)
        {
            foreach (KeyValuePair<Paint, Surface> part in model.Surfaces)
            {
                if (!materials.TryGetValue(part.Key, out Material material))
                {
                    materials.Add(part.Key, material = createMaterial(assetsDb, part.Key, textures));
                }
                var go = new GameObject(part.Key.Name);
                go.transform.SetParent(parent.transform, worldPositionStays: false);
                go.AddComponent<MeshFilter>().sharedMesh = createMesh(name + part.Key.Name, part.Value);
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        /// <summary>Copies the steam cloud of the game's cooling tower.</summary>
        private static void addPlumes(AssetsDb assetsDb, GameObject root, ModelKit model)
        {
            if (model.Plumes.Count == 0) return;
            ParticleSystem steam = assetsDb.TryGetSharedPrefab(COOLING_TOWER, out GameObject tower)
                ? tower.GetComponentsInChildren<ParticleSystem>(includeInactive: true).FirstOrDefault(p => p.name == "Steam")
                : null;
            if (steam == null) Log.Warning("Geothermal: the cooling tower has no steam effect to copy.");

            for (int i = 0; i < model.Plumes.Count; i++)
            {
                // Without the effect an empty one takes its place, because the game complains about missing ones.
                GameObject go = steam != null ? UnityEngine.Object.Instantiate(steam.gameObject) : new GameObject();
                go.name = PlumeName(i);
                go.transform.SetParent(root.transform, worldPositionStays: false);
                go.transform.localPosition = toUnity(model.Plumes[i].Key);
                if (steam == null)
                {
                    ParticleSystem.EmissionModule none = go.AddComponent<ParticleSystem>().emission;
                    none.enabled = false;
                    continue;
                }
                go.SetActive(true);
                go.transform.localRotation = steam.transform.rotation;
                go.transform.localScale = steam.transform.lossyScale * model.Plumes[i].Value;
                foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>(includeInactive: true))
                {
                    ParticleSystem.MainModule main = p.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.playOnAwake = false;
                }
            }
        }

        private static Mesh createMesh(string name, Surface s)
        {
            int count = s.Pos.Count;
            var pos = new Vector3[count];
            var nor = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                pos[i] = toUnity(s.Pos[i]);
                nor[i] = toUnity(s.Nor[i]);
                uv[i] = new Vector2(s.U[i], s.V[i]);
            }
            var mesh = keep(new Mesh { name = name });
            if (count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = pos;
            mesh.normals = nor;
            mesh.uv = uv;
            mesh.triangles = s.Tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material createMaterial(AssetsDb assetsDb, Paint paint, Dictionary<Tex, Texture2D> textures)
        {
            if (!textures.TryGetValue(paint.Tex, out Texture2D texture))
            {
                textures.Add(paint.Tex, texture = createTexture(paint.Tex));
            }
            // The game's own fallback material, so its shader is certain to be there.
            var material = keep(new Material(assetsDb.DefaultMaterial) { name = "Geothermal" + paint.Name });
            var color = new Color32((byte)(paint.Color >> 16), (byte)(paint.Color >> 8), (byte)paint.Color, 255);
            material.mainTexture = texture;
            // Glowing parts are darker underneath, or they would look switched on all the time.
            material.SetColor("_Color", paint.Glows ? Color.Lerp(Color.black, color, 0.4f) : (Color)color);
            material.SetFloat("_Metallic", paint.Metal);
            material.SetFloat("_Glossiness", paint.Smooth);
            if (paint.Glows)
            {
                // The game switches every material with this keyword on and off along with the machine.
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", (Color)color);
            }
            return material;
        }

        private static Texture2D createTexture(Tex tex)
        {
            byte[] rgb = Textures.Make(tex);
            int size = rgb == null ? 4 : Textures.SIZE;
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = rgb == null
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255);
            }
            var texture = keep(new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = "Geothermal" + tex,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4,
            });
            texture.SetPixels32(px);
            texture.Apply();
            return texture;
        }

        /// <summary>Icons are raw RGBA pixels, packed, with the width in front.</summary>
        private static Texture2D loadIcon(string name)
        {
            using (Stream file = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                var header = new byte[4];
                file.Read(header, 0, 4);
                int size = BitConverter.ToInt32(header, 0);
                using (var unpacked = new MemoryStream())
                using (var packed = new DeflateStream(file, CompressionMode.Decompress))
                {
                    packed.CopyTo(unpacked);
                    byte[] raw = unpacked.ToArray();
                    var px = new Color32[size * size];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
                    var icon = keep(new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
                    {
                        name = name,
                        wrapMode = TextureWrapMode.Clamp,
                    });
                    icon.SetPixels32(px);
                    icon.Apply();
                    return icon;
                }
            }
        }

        private static T keep<T>(T obj) where T : UnityEngine.Object
        {
            s_created.Add(obj);
            return obj;
        }

        private static Vector3 toUnity(V3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
