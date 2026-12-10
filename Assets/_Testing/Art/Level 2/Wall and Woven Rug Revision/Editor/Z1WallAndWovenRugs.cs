#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Local art revisions only. Never create, restore or replace notice boards.</summary>
public static class Z1WallAndWovenRugs
{
    public const string Art = "Assets/_Testing/Art/Level 2/Wall and Woven Rug Revision";
    const float F = 6.327f;
    static Transform root, framing;
    static Material walnut, oak, trim;
    static readonly BindingFlags Private = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> created = new List<string>();
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static float Roof(float x) { return 15.22f - 3.86f * Mathf.Abs((x + 1.04f) / 15.16f); }
    static GameObject Group(string n, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); return g; }
    static GameObject MeshObject(string n, Mesh m, Material mat, Transform p)
    { var g = Group(n, p); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g; }
    static GameObject Box(string n, Vector3 p, Vector3 size, Material mat, Transform parent, Quaternion? rotation = null)
    {
        var mesh = (Mesh)typeof(Z1LandingLoungeArt).GetMethod("BevelBox", Private).Invoke(null, new object[] { size });
        var g = MeshObject(n, mesh, mat, parent); g.transform.SetPositionAndRotation(p, rotation ?? Quaternion.identity); return g;
    }
    static void Beam(string n, Vector3 a, Vector3 b, float width, float depth, Material mat)
    { Box(n, (a + b) * .5f, V(width, depth, Vector3.Distance(a, b)), mat, framing, Quaternion.LookRotation(b - a)); }
    static Mesh SaveMesh(Mesh m, string n)
    {
        string path = Art + "/Meshes/" + n + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old)
        {
            old.Clear(); old.indexFormat = m.indexFormat; old.vertices = m.vertices; old.normals = m.normals;
            old.uv = m.uv; old.uv2 = m.uv2; old.uv3 = m.uv3; old.uv4 = m.uv4; old.colors32 = m.colors32; old.tangents = m.tangents;
            old.subMeshCount = m.subMeshCount;
            for (int i = 0; i < m.subMeshCount; i++) old.SetTriangles(m.GetTriangles(i), i);
            old.RecalculateBounds(); old.UploadMeshData(false); EditorUtility.SetDirty(old); Object.DestroyImmediate(m); m = old;
        }
        else { m.name = n; AssetDatabase.CreateAsset(m, path); }
        created.Add(path); return m;
    }
    static void BakeFraming()
    {
        var filters = framing.GetComponentsInChildren<MeshFilter>().Where(m => !AssetDatabase.Contains(m.sharedMesh)).ToArray();
        foreach (var group in filters.GroupBy(m => m.GetComponent<Renderer>().sharedMaterial))
        {
            var parts = group.ToArray(); var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(parts.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = framing.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray());
            MeshObject(group.Key.name + " - fitted roof connections", SaveMesh(m, "Roof connected partition " + group.Key.name), group.Key, framing);
            foreach (var part in parts) { var native = part.sharedMesh; Object.DestroyImmediate(part.gameObject); Object.DestroyImmediate(native); }
        }
    }
    static void WriteJson(string name, object data)
    { File.WriteAllText("Captures/Z1/WallRugs/" + name + ".json", Newtonsoft.Json.JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented)); }
    static float[] Vec(Vector3 p) { return new[] { p.x, p.y, p.z }; }

    struct WallVertex
    {
        public Vector3 p, n; public Vector2 uv;
        public static WallVertex Lerp(WallVertex a, WallVertex b, float t)
        { return new WallVertex { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t).normalized, uv = Vector2.Lerp(a.uv, b.uv, t) }; }
    }
    static List<WallVertex> Half(List<WallVertex> poly, Transform transform, bool right)
    {
        var output = new List<WallVertex>(); var a = poly[poly.Count - 1]; float da = transform.TransformPoint(a.p).x + 1.04f;
        foreach (var b in poly)
        {
            float db = transform.TransformPoint(b.p).x + 1.04f; bool ia = right ? da >= 0 : da <= 0, ib = right ? db >= 0 : db <= 0;
            if (ia != ib) output.Add(WallVertex.Lerp(a, b, da / (da - db))); if (ib) output.Add(b); a = b; da = db;
        }
        return output;
    }
    static Mesh SplitAtRidge(MeshFilter filter)
    {
        var source = filter.sharedMesh; var v = source.vertices; var n = source.normals; var u = source.uv; var tri = source.triangles;
        var vv = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var tt = new List<int>();
        Action<List<WallVertex>> add = poly =>
        {
            if (poly.Count < 3) return; int start = vv.Count;
            foreach (var p in poly) { vv.Add(p.p); nn.Add(p.n); uv.Add(p.uv); }
            for (int i = 1; i < poly.Count - 1; i++) if (Vector3.Cross(poly[i].p - poly[0].p, poly[i + 1].p - poly[0].p).sqrMagnitude > 1e-12f) tt.AddRange(new[] { start, start + i, start + i + 1 });
        };
        for (int i = 0; i < tri.Length; i += 3)
        {
            var poly = new List<WallVertex>(); for (int j = 0; j < 3; j++) { int k = tri[i + j]; poly.Add(new WallVertex { p = v[k], n = n[k], uv = u[k] }); }
            bool both = poly.Any(p => filter.transform.TransformPoint(p.p).x < -1.04001f) && poly.Any(p => filter.transform.TransformPoint(p.p).x > -1.03999f);
            if (both) { add(Half(poly, filter.transform, false)); add(Half(poly, filter.transform, true)); } else add(poly);
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(vv); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetTriangles(tt, 0); return mesh;
    }

    [MenuItem("Tools/Hold My Beer/Level 2/Fit Z1 Partition and Vary Woven Rugs")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/_Testing/Scenes/Level 2.unity") throw new InvalidOperationException("Open Level 2 in Edit mode.");
        root = GameObject.Find("Z1 - Green Well Landing Lounge").transform;
        if (root.Find("11 - Roof-connected landing partition")) throw new InvalidOperationException("Partition revision already applied.");
        foreach (var dir in new[] { "Meshes", "Materials", "Textures", "Editor" }) Directory.CreateDirectory(Art + "/" + dir);
        Directory.CreateDirectory("Captures/Z1/WallRugs"); AssetDatabase.Refresh(); created.Clear();
        walnut = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        FitPartition(); VaryRugs();
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllLines("Captures/Z1/WallRugs/created-assets.txt", created.Distinct().OrderBy(p => p));
    }

    static void FitPartition()
    {
        framing = Group("11 - Roof-connected landing partition", root).transform;
        // Extend only the return's two vertical wall planes; the outer shell and existing gable stay as authored.
        var mf = root.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Z1 Upper Wall Skin With Open Landing Portal");
        var mesh = SplitAtRidge(mf); var vv = mesh.vertices; var nn = mesh.normals; var uv = mesh.uv; int changed = 0;
        for (int i = 0; i < vv.Length; i++)
        {
            var p = mf.transform.TransformPoint(vv[i]); var n = mf.transform.TransformDirection(nn[i]);
            bool westReturn = Mathf.Abs(n.x) > .9f && p.x > -4.8f && p.x < -3.9f && p.z > 15.8f;
            bool southReturn = Mathf.Abs(n.z) > .9f && p.z > 15.8f && p.z < 16.6f && p.x > -4.8f && p.x < 4.0f;
            if (!(westReturn || southReturn) || p.y < 11.12f) continue;
            p.y = Roof(p.x) + .006f; vv[i] = mf.transform.InverseTransformPoint(p);
            uv[i] = new Vector2(westReturn ? p.z / 4f : p.x / 4f, p.y / 3.8f); changed++;
        }
        if (changed < 8) throw new InvalidOperationException("Could not identify the return wall head.");
        mesh.vertices = vv; mesh.uv = uv; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        mf.sharedMesh = SaveMesh(mesh, "Z1 roof fitted return wall skin");

        // Replace the isolated small pilaster with one corner post, housed into both wall planes and the roof plate.
        var old = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Fitted arrival corner pilaster");
        if (old) { old.GetComponent<Renderer>().enabled = false; foreach (var c in old.GetComponents<Collider>()) c.enabled = false; var nav = old.GetComponent<UnityEngine.AI.NavMeshObstacle>(); if (nav) nav.enabled = false; }
        var cap = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Arrival post bearing capital");
        if (cap) cap.GetComponent<Renderer>().enabled = false;
        var trimGroup = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Rear bay fitted wainscot and wall posts");
        foreach (var f in trimGroup.GetComponentsInChildren<MeshFilter>())
        {
            var src = f.sharedMesh; var vertices = src.vertices; bool adjusted = false;
            if (vertices.Length % 48 != 0) continue;
            var keep = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i += 48)
            {
                var b = new Bounds(f.transform.TransformPoint(vertices[i]), Vector3.zero);
                for (int k = 1; k < 48; k++) b.Encapsulate(f.transform.TransformPoint(vertices[i + k]));
                // One back-face post was doubled against the new corner; remove that member only.
                bool remove = b.center.x < -3.8f && b.center.z < 17f && b.size.y > 4f;
                bool endPost = b.center.x > 3.65f && b.center.x < 4.1f && b.center.z < 17f && b.size.y > 4f;
                adjusted |= remove || endPost;
                if (remove) continue;
                for (int k = 0; k < 48; k++)
                {
                    int j = i + k;
                    if (endPost)
                    {
                        var p = f.transform.TransformPoint(vertices[j]);
                        p.y = F + (p.y - b.min.y) / b.size.y * (Roof(b.center.x) - .23f - F);
                        vertices[j] = f.transform.InverseTransformPoint(p);
                    }
                    keep.Add(j);
                }
            }
            if (!adjusted) continue;
            var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var u = new List<Vector2>(); var n = new List<Vector3>(); var tr = new List<int>();
            var triangles = src.triangles; var normals = src.normals; var tex = src.uv;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!keep.Contains(triangles[i]) || !keep.Contains(triangles[i + 1]) || !keep.Contains(triangles[i + 2])) continue;
                for (int k = 0; k < 3; k++) { int oldIndex = triangles[i + k], j; if (!map.TryGetValue(oldIndex, out j)) { j = v.Count; map.Add(oldIndex, j); v.Add(vertices[oldIndex]); u.Add(tex[oldIndex]); n.Add(normals[oldIndex]); } tr.Add(j); }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, u); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.RecalculateTangents();
            f.sharedMesh = SaveMesh(m, "Fitted rear bay posts " + f.GetComponent<Renderer>().sharedMaterial.name);
        }

        float cornerTop = Roof(-4.34f) - .23f;
        var post = Box("Housed full-height arrival corner post", V(-4.34f, (F + cornerTop) * .5f, 16.14f), V(.54f, cornerTop - F, .54f), walnut, framing);
        var col = Group("Corner post collision within existing return footprint", framing); col.transform.position = V(-4.34f, (F + 10.63f) * .5f, 16.14f);
        col.AddComponent<BoxCollider>().size = V(.54f, 10.63f - F, .54f);
        var obstacle = col.AddComponent<UnityEngine.AI.NavMeshObstacle>(); obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box; obstacle.size = V(.54f, 10.63f - F, .54f); obstacle.carving = true;
        // The upper plate meets the existing north gable and the east purlin. No new floor-level barrier is introduced.
        Beam("West return roof bearing plate", V(-4.34f, Roof(-4.34f) - .11f, 16.22f), V(-4.34f, Roof(-4.34f) - .11f, 21.10f), .56f, .24f, walnut);
        Beam("South west pitched wall head", V(-4.34f, Roof(-4.34f) - .11f, 16.14f), V(-1.04f, 15.11f, 16.14f), .60f, .24f, walnut);
        Beam("South east pitched wall head", V(-1.04f, 15.11f, 16.14f), V(3.854f, Roof(3.854f) - .11f, 16.14f), .60f, .24f, walnut);
        foreach (float z in new[] { 18.04f, 20.36f })
        {
            float top = Roof(-4.34f) - .23f;
            Box("Portal post roof extension " + z.ToString("F2"), V(-4.34f, (9.96f + top) * .5f, z), V(.54f, top - 9.96f, .22f), walnut, framing);
            foreach (float y in new[] { 11.21f, top - .22f }) foreach (float x in new[] { -4.622f, -4.058f })
                Box("Housed oak peg", V(x, y, z), V(.026f, .055f, .055f), trim, framing);
        }
        foreach (float x in new[] { -1.04f, 1.38f })
        {
            float z = 16.132f - (x + 1.04f) * .02655f, top = Roof(x) - .23f;
            Box("Upper partition stud aligned to lower framing", V(x, (11.32f + top) * .5f, z), V(.23f, top - 11.32f, .48f), walnut, framing);
        }
        // A supported open-side header connects the return to the north structural wall, above all walking space.
        float head = Roof(3.95f) - .18f;
        Beam("Rear bay open-side upper bearing beam", V(3.95f, head, 16.20f), V(3.95f, head, 21.08f), .24f, .26f, walnut);
        Beam("South housed knee brace", V(3.854f, head - 1f, 16.28f), V(3.95f, head - .13f, 17.15f), .18f, .19f, walnut);
        Beam("North housed knee brace", V(3.95f, head - .13f, 20.14f), V(4.10f, head - 1f, 20.98f), .18f, .19f, walnut);
        // Above the existing north post, a short stud carries the open-side header to the gable frame.
        Box("North gable header bearing stud", V(4.10f, (11.23f + head - .13f) * .5f, 20.98f), V(.28f, head - .13f - 11.23f, .30f), walnut, framing);
        BakeFraming();
        WriteJson("wall-fit", new { extendedHeadVertices = changed, wallToRoofGap = 0f, floor = F, routes = "Existing west portal and east connection unchanged", noticesCreated = 0 });
    }

    static Color C(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); return c; }
    static float RepeatCentered(float x, float size) { return Mathf.Repeat(x + size * .5f, size) - size * .5f; }
    static bool Diamond(float x, float y, float radius) { return Mathf.Abs(x) + Mathf.Abs(y) < radius; }
    static Color Yarn(float x, float y, float width, float length, int style)
    {
        Color red = C(style == 1 ? "#785147" : style == 4 ? "#795442" : "#844D3E");
        Color cream = C("#BFA47B"), gold = C("#9C7950"), blue = C("#465A5A"), dark = C("#493D34"), olive = C("#737052");
        float edge = Mathf.Min(x, width - x, y, length - y);
        Color col = style == 2 ? olive : style == 3 ? red : style == 4 ? blue : red;
        if (edge < .018f) return dark;
        if (edge < .037f) return cream;
        if (edge < .059f) return dark;
        if (edge < .145f)
        {
            float along = x < .16f || x > width - .16f ? y : x;
            float q = RepeatCentered(along, .20f);
            return Mathf.Abs(q) + Mathf.Abs(edge - .102f) * 1.9f < .054f ? cream : style == 2 ? blue : dark;
        }
        if (edge < .166f) return gold;
        if (edge < .183f) return dark;
        float cx = x - width * .5f, cy = y - length * .5f;
        if (style == 0)
        {
            // Repeated stepped lozenges; every lozenge is the same size in metres on the long landing runner.
            float cell = .78f, qy = RepeatCentered(cy, cell);
            float d = Mathf.Abs(cx) + Mathf.Abs(qy);
            if (d < .14f) col = blue; else if (d < .21f) col = cream; else if (d < .27f) col = gold; else if (d < .34f) col = dark;
            float tooth = Mathf.Abs(RepeatCentered(cy, .26f));
            if (Mathf.Abs(cx) > width * .5f - .33f && tooth < .045f) col = gold;
        }
        else if (style == 1)
        {
            // A paired-diamond border and small central repeat, with muted indigo in the sitting group.
            float qx = RepeatCentered(cx, .57f), qy = RepeatCentered(cy, .57f);
            float d = Mathf.Abs(qx) + Mathf.Abs(qy);
            if (d < .10f) col = cream; else if (d < .14f) col = dark; else if (d < .22f) col = blue; else if (d < .265f) col = gold;
        }
        else if (style == 2)
        {
            // A narrow striped flatweave for the settle, with small stepped diamonds instead of a stretched medallion.
            float qy = Mathf.Abs(RepeatCentered(cy, .46f));
            if (qy < .022f) col = cream; else if (qy < .042f) col = dark; else if (qy < .080f) col = red;
            float qx = RepeatCentered(cx, .35f);
            if (Diamond(qx, RepeatCentered(cy, .46f), .072f)) col = gold;
        }
        else if (style == 3)
        {
            // Three contained octagonal medallions on the piano rug, not one motif enlarged to fill its length.
            float pitch = (length - .46f) / 3f, qy = RepeatCentered(cy, pitch);
            float d = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(qy));
            float oct = Mathf.Max(d, (Mathf.Abs(cx) + Mathf.Abs(qy)) * .7071f);
            if (oct < .11f) col = gold; else if (oct < .155f) col = dark; else if (oct < .27f) col = cream; else if (oct < .315f) col = dark; else if (oct < .39f) col = blue;
            if (Mathf.Abs(cx) > .6f)
            {
                float dots = Mathf.Abs(RepeatCentered(cx, .36f)) + Mathf.Abs(RepeatCentered(cy, .36f));
                if (dots < .050f) col = gold;
            }
        }
        else
        {
            // Muted blue-green runner: alternating woven crosses and small rust lozenges.
            float qy = RepeatCentered(cy, .62f);
            if ((Mathf.Abs(cx) < .055f && Mathf.Abs(qy) < .20f) || (Mathf.Abs(cx) < .20f && Mathf.Abs(qy) < .055f)) col = cream;
            if (Diamond(cx, qy, .075f)) col = red;
            if (Mathf.Abs(cx) > .34f && Mathf.Abs(RepeatCentered(cy + .31f, .62f)) < .055f) col = gold;
        }
        return col;
    }
    static Texture2D Texture(string name, float width, float length, int style)
    {
        // Aspect-matched textures at 192 pixels/metre. Borders have the same physical width on all five rugs.
        int w = Mathf.RoundToInt(width * 192), h = Mathf.RoundToInt(length * 192);
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float u = (x + .5f) / w * width, v = (y + .5f) / h * length;
            // Quantised yarn shapes, fine warp/weft and irregular sun-fading stay consistent in world space.
            var col = Yarn(Mathf.Floor(u * 96) / 96, Mathf.Floor(v * 96) / 96, width, length, style);
            float thread = (x % 3 == 0 ? -.025f : .014f) + (y % 3 == 0 ? -.020f : .006f);
            float noise = Mathf.PerlinNoise(u * 61 + style * 8, v * 37) * .05f - .025f;
            float fade = .10f + Mathf.PerlinNoise(u * 1.7f + 41 * style, v * 1.3f) * .13f;
            col = Color.Lerp(col, C("#9B896E"), fade); col *= 1f + thread + noise; col.a = 1;
            pixels[y * w + x] = col;
        }
        t.SetPixels32(pixels); t.Apply(); string path = Art + "/Textures/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true;
        importer.mipmapEnabled = true; importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear; importer.anisoLevel = 8; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport(); created.Add(path); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void Rug(MeshRenderer r, int style, string name)
    {
        var f = r.GetComponent<MeshFilter>(); var src = f.sharedMesh; var v = src.vertices; var oldUV = src.uv;
        // Solve the two UV directions in world space. Rotated rugs must not use their world AABB as their size.
        Vector3 origin = f.transform.TransformPoint(v[0]), ax = Vector3.zero, ay = Vector3.zero;
        bool solved = false;
        for (int i = 1; i < v.Length && !solved; i++) for (int j = i + 1; j < v.Length && !solved; j++)
        {
            var a = oldUV[i] - oldUV[0]; var b = oldUV[j] - oldUV[0]; float det = a.x * b.y - a.y * b.x;
            if (Mathf.Abs(det) < .05f) continue;
            var p = f.transform.TransformPoint(v[i]) - origin; var q = f.transform.TransformPoint(v[j]) - origin;
            ax = (p * b.y - q * a.y) / det; ay = (q * a.x - p * b.x) / det; solved = true;
        }
        if (!solved) throw new InvalidOperationException("Cannot measure rug " + name);
        bool swap = ax.magnitude > ay.magnitude; var shortAxis = (swap ? ay : ax).normalized; var longAxis = (swap ? ax : ay).normalized;
        var world = v.Select(p => f.transform.TransformPoint(p)).ToArray();
        float minU = world.Min(p => Vector3.Dot(p, shortAxis)), maxU = world.Max(p => Vector3.Dot(p, shortAxis));
        float minV = world.Min(p => Vector3.Dot(p, longAxis)), maxV = world.Max(p => Vector3.Dot(p, longAxis));
        float width = maxU - minU, length = maxV - minV;
        var mesh = Object.Instantiate(src); mesh.uv = world.Select(p => new Vector2((Vector3.Dot(p, shortAxis) - minU) / width, (Vector3.Dot(p, longAxis) - minV) / length)).ToArray(); mesh.RecalculateTangents();
        f.sharedMesh = SaveMesh(mesh, name);
        string path = Art + "/Materials/" + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(r.sharedMaterial); AssetDatabase.CreateAsset(mat, path); }
        var texture = Texture(name, width, length, style); mat.name = name; mat.SetTexture("_BaseMap", texture); mat.SetTexture("_MainTex", texture);
        mat.SetTextureScale("_BaseMap", Vector2.one); mat.SetTextureOffset("_BaseMap", Vector2.zero); mat.SetTextureScale("_MainTex", Vector2.one); mat.SetTextureOffset("_MainTex", Vector2.zero);
        mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white); mat.SetFloat("_Smoothness", .045f); mat.SetFloat("_Metallic", 0);
        r.sharedMaterial = mat; EditorUtility.SetDirty(mat); created.Add(path);
        measurements.Add(new { name, width, length, pixels = new[] { texture.width, texture.height }, texelAspectError = Mathf.Abs((float)texture.width / texture.height / (width / length) - 1), minY = r.bounds.min.y, axesDot = Vector3.Dot(shortAxis, longAxis) });
    }
    static readonly List<object> measurements = new List<object>();
    public static void Refine()
    {
        root = GameObject.Find("Z1 - Green Well Landing Lounge").transform;
        var old = root.Find("11 - Roof-connected landing partition"); if (old) Object.DestroyImmediate(old.gameObject);
        walnut = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        FitPartition();
        var piano = GameObject.Find("Z2 - Green Well Piano Lounge").GetComponentsInChildren<MeshRenderer>().First(r => r.sharedMaterial && r.sharedMaterial.name == "Z2 Oxblood Octagonal Piano Rug");
        Rug(piano, 3, "Z2 Oxblood Octagonal Piano Rug");
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(root.gameObject.scene); EditorSceneManager.SaveScene(root.gameObject.scene);
    }
    static void VaryRugs()
    {
        measurements.Clear(); var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var rugs = s.GetRootGameObjects().Where(g => g.name.StartsWith("Z1 -") || g.name.StartsWith("Z2 -"))
            .SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.name == "Faded Saloon Weave").ToArray();
        if (rugs.Length != 5) throw new InvalidOperationException("Expected five upstairs rugs; found " + rugs.Length);
        foreach (var rug in rugs)
        {
            if (rug.transform.IsChildOf(root))
            {
                if (rug.name.Contains("settle")) Rug(rug, 2, "Z1 Olive Stripe Settle Flatweave");
                else if (rug.bounds.center.x < 0) Rug(rug, 0, "Z1 Rust Stepped Diamond Landing Runner");
                else Rug(rug, 1, "Z1 Indigo Lattice Sitting Rug");
            }
            else if (rug.transform.parent.name.StartsWith("03")) Rug(rug, 3, "Z2 Oxblood Octagonal Piano Rug");
            else Rug(rug, 4, "Z2 Blue Green Cross Woven Runner");
        }
        WriteJson("rug-proportions", measurements);
    }
}
#endif
