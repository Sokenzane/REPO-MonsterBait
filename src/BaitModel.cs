using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace MonsterBait
{
    /// <summary>The robot's moving parts, as built under the item's "BaitVisual" node.</summary>
    internal sealed class BaitRig
    {
        public Transform Root, Body, Head, Eyes, ArmL, ArmR, CymbalL, CymbalR, Trumpet, Key;
        public Renderer[] EyeRenderers = new Renderer[0];
    }

    /// <summary>
    /// Loads the baked robot (BMV1 meshes + BMA1 atlas, embedded, made by Astra in Blender) or builds a
    /// stand-in from primitives if the files are missing. Unity metres, origin between the feet, front +Z.
    /// </summary>
    internal static class BaitModel
    {
        // Pivots (Unity, see docs/MODEL.md). Head, ArmL, ArmR, Key are relative to Body; Eyes to Head;
        // CymbalL to ArmL; CymbalR and Trumpet to ArmR.
        internal static Vector3 HeadPivot = new Vector3(0f, .160f, 0f);
        internal static Vector3 EyesPivot = Vector3.zero;
        internal static Vector3 ArmLPivot = new Vector3(-.076f, .130f, .015f);
        internal static Vector3 ArmRPivot = new Vector3(.076f, .130f, .015f);
        internal static Vector3 CymbalLPivot = new Vector3(-.004f, -.069f, .042f);
        internal static Vector3 CymbalRPivot = new Vector3(.004f, -.069f, .042f);
        /// <summary>The trumpet's pivot is its mouthpiece; the hand grip it turns around is <see cref="TrumpetGrip"/>.</summary>
        internal static Vector3 TrumpetPivot = new Vector3(-.021f, -.034f, .0475f);
        internal static Vector3 TrumpetGrip = new Vector3(.004f, -.069f, .042f);
        internal static Vector3 KeyPivot = new Vector3(0f, .110f, -.038f);
        /// <summary>Front centres of the eye lenses, Head-local.</summary>
        internal static Vector3 EyeL = new Vector3(-.031f, .069f, .076f), EyeR = new Vector3(.031f, .069f, .076f);
        /// <summary>Uniform scale of the whole model.</summary>
        internal static float Scale = 1f;

        static readonly Dictionary<string, (Mesh mesh, Material mat)> Parts = new Dictionary<string, (Mesh, Material)>();
        static bool tried;
        static Shader shader;
        internal static bool Baked => Parts.Count > 0;

        internal static Shader Lit
        {
            get
            {
                if (shader) return shader;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
                UnityEngine.Object.DestroyImmediate(cube);
                return shader;
            }
        }

        static BinaryReader Open(string key)
        {
            var stream = typeof(Plugin).Assembly.GetManifestResourceStream("MonsterBait." + key + ".bin.gz");
            return stream == null ? null : new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
        }

        static void Load()
        {
            if (tried) return;
            tried = true;
            try
            {
                using var atlas = Open("bait_atlas");
                using var r = Open("bait_mesh");
                if (atlas == null || r == null) { Plugin.Log.LogWarning("Baked robot model not embedded, using the stand-in."); return; }
                if (Encoding.ASCII.GetString(atlas.ReadBytes(4)) != "BMA1") throw new InvalidDataException("atlas");
                int size = atlas.ReadInt32();
                var pixels = new Color32[size * size];
                byte[] bytes = atlas.ReadBytes(pixels.Length * 3);
                for (int i = 0, j = 0; i < pixels.Length; i++) pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "BaitAtlas", hideFlags = HideFlags.HideAndDontSave };
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 8;
                tex.mipMapBias = -.5f;
                tex.SetPixels32(pixels);
                tex.Apply(true, true);
                var mat = new Material(Lit) { mainTexture = tex, hideFlags = HideFlags.HideAndDontSave };
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .35f);
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException("mesh");
                int nodes = r.ReadInt32();
                for (int g = 0; g < nodes; g++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int n = r.ReadInt32(), count = r.ReadInt32();
                    var pos = new Vector3[n]; var norms = new Vector3[n]; var uv = new Vector2[n]; var tris = new int[count];
                    Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int j = 0; j < n; j++) { pos[j] = V(); norms[j] = V(); uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    for (int j = 0; j < count; j++) tris[j] = r.ReadInt32();
                    var mesh = new Mesh { name = "Bait" + name, hideFlags = HideFlags.HideAndDontSave };
                    if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = pos; mesh.normals = norms; mesh.uv = uv; mesh.triangles = tris;
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    var m = mat;
                    if (name.StartsWith("Cymbal") || name == "Trumpet" || name == "Key")
                    {
                        m = new Material(mat) { hideFlags = HideFlags.HideAndDontSave };
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .7f);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", .5f);
                    }
                    Parts[name] = (mesh, m);
                }
            }
            catch (Exception e)
            {
                Parts.Clear();
                Plugin.Log.LogError("Could not load the robot model, using the stand-in: " + e);
            }
        }

        /// <summary>Builds the visual nodes under <paramref name="root"/> (an inactive prefab, so no Awake runs).</summary>
        internal static void Build(Transform root)
        {
            Load();
            root.localScale = Vector3.one * Scale;
            var body = Node("Body", root, Vector3.zero);
            var head = Node("Head", body, HeadPivot);
            Node("Eyes", head, EyesPivot);
            var armL = Node("ArmL", body, ArmLPivot);
            var armR = Node("ArmR", body, ArmRPivot);
            Node("CymbalL", armL, CymbalLPivot);
            Node("CymbalR", armR, CymbalRPivot);
            Node("Trumpet", armR, TrumpetPivot);
            Node("Key", body, KeyPivot);
            if (!Baked) StandIn(root);
            // Eyes get their own material so they can glow and change colour.
            foreach (var r in root.Find("Body/Head/Eyes").GetComponentsInChildren<Renderer>(true))
            {
                var m = new Material(r.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                m.EnableKeyword("_EMISSION");
                r.sharedMaterial = m;
            }
        }

        /// <summary>Finds the parts of a built (and instantiated) model.</summary>
        internal static BaitRig Rig(Transform root)
        {
            var rig = new BaitRig
            {
                Root = root,
                Body = root.Find("Body"),
            };
            rig.Head = rig.Body.Find("Head");
            rig.Eyes = rig.Head.Find("Eyes");
            rig.ArmL = rig.Body.Find("ArmL");
            rig.ArmR = rig.Body.Find("ArmR");
            rig.CymbalL = rig.ArmL.Find("CymbalL");
            rig.CymbalR = rig.ArmR.Find("CymbalR");
            rig.Trumpet = rig.ArmR.Find("Trumpet");
            rig.Key = rig.Body.Find("Key");
            rig.EyeRenderers = rig.Eyes.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static Transform Node(string key, Transform parent, Vector3 pivot)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            if (Parts.TryGetValue(key, out var p))
            {
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mat;
            }
            return go.transform;
        }

        // ---- Stand-in made of primitives (used until/unless the baked model is embedded) ----

        static void StandIn(Transform root)
        {
            var orange = Mat(new Color(1f, .48f, .1f), .4f);
            var white = Mat(new Color(.88f, .86f, .8f), .3f);
            var dark = Mat(new Color(.12f, .12f, .14f), .5f);
            var brass = Mat(new Color(.85f, .66f, .25f), .75f);
            var grey = Mat(new Color(.8f, .8f, .8f), .8f);
            Transform F(string path) => root.Find(path);
            var body = F("Body"); var head = F("Body/Head"); var eyes = F("Body/Head/Eyes");
            var armL = F("Body/ArmL"); var armR = F("Body/ArmR");
            Prim(PrimitiveType.Cube, body, new Vector3(0, .11f, 0), new Vector3(.13f, .11f, .1f), orange);
            Prim(PrimitiveType.Cube, body, new Vector3(-.035f, .03f, 0), new Vector3(.04f, .06f, .05f), dark);
            Prim(PrimitiveType.Cube, body, new Vector3(.035f, .03f, 0), new Vector3(.04f, .06f, .05f), dark);
            Prim(PrimitiveType.Sphere, head, new Vector3(0, .06f, 0), new Vector3(.13f, .12f, .12f), white);
            Prim(PrimitiveType.Cube, head, new Vector3(0, .065f, .052f), new Vector3(.1f, .05f, .03f), dark);
            Prim(PrimitiveType.Sphere, eyes, new Vector3(-.022f, .066f, .068f), Vector3.one * .026f, grey);
            Prim(PrimitiveType.Sphere, eyes, new Vector3(.022f, .066f, .068f), Vector3.one * .026f, grey);
            Prim(PrimitiveType.Cube, armL, new Vector3(0, -.045f, 0), new Vector3(.03f, .09f, .03f), white);
            Prim(PrimitiveType.Cube, armR, new Vector3(0, -.045f, 0), new Vector3(.03f, .09f, .03f), white);
            var cl = Prim(PrimitiveType.Cylinder, F("Body/ArmL/CymbalL"), new Vector3(.012f, 0, 0), new Vector3(.07f, .004f, .07f), brass);
            cl.localRotation = Quaternion.Euler(0, 0, 90);
            var cr = Prim(PrimitiveType.Cylinder, F("Body/ArmR/CymbalR"), new Vector3(-.012f, 0, 0), new Vector3(.07f, .004f, .07f), brass);
            cr.localRotation = Quaternion.Euler(0, 0, 90);
            var tr = Prim(PrimitiveType.Cylinder, F("Body/ArmR/Trumpet"), new Vector3(0, 0, .05f), new Vector3(.018f, .05f, .018f), brass);
            tr.localRotation = Quaternion.Euler(90, 0, 0);
            Prim(PrimitiveType.Cube, F("Body/Key"), new Vector3(0, 0, -.025f), new Vector3(.06f, .03f, .008f), brass);
        }

        static Material Mat(Color c, float gloss)
        {
            var m = new Material(Lit) { color = c, hideFlags = HideFlags.HideAndDontSave };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            return m;
        }

        static Transform Prim(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }
    }
}
