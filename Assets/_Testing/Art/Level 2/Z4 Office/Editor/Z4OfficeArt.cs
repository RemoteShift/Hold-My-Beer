#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;
using Object = UnityEngine.Object;

/// <summary>Room 4 only. Presentation geometry, no new notices or chalk signs, no changes to gameplay.</summary>
public static class Z4OfficeArt
{
    public const string Art = "Assets/_Testing/Art/Level 2/Z4 Office";
    public const string RootName = "Z4 - Green Well Private Office";
    const float F = 6.327f, W = -40.952f, E = -16.467f, S = -4.534f, N = 21.2199f;
    const float Valley = -16.20f, RidgeX = (W + Valley) * .5f, Eave = 11.36f, Ridge = 15.22f;
    static Transform root, shell, roof, desk, archive, periphery, lighting, wear;
    static Material oak, walnut, trim, walls, floor, roofOak, iron, brass, felt, burgundy, paper, ink, ivory, red, blue, leather, textMat, wax, stain, safePaint, seal, mapWater;
    static Dictionary<string, string> prefabs;
    static Dictionary<string, GameObject> refs;
    static readonly List<string> assets = new List<string>();
    static readonly List<object> contacts = new List<object>();
    static readonly List<Placement> placements = new List<Placement>();
    static readonly List<RugInfo> rugs = new List<RugInfo>();
    static readonly BindingFlags Private = BindingFlags.Static | BindingFlags.NonPublic;
    struct Placement { public Transform t; public float support; public bool floor; public string role; }
    struct RugInfo { public Vector3 centre; public Vector2 size; }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static float[] Vec(Vector3 p) { return new[] { p.x, p.y, p.z }; }
    static object Helper(string n, params object[] a) { return typeof(Z1LandingLoungeArt).GetMethod(n, Private).Invoke(null, a); }
    static Transform Group(string name, Transform parent)
    { var g = new GameObject(name); SceneManager.MoveGameObjectToScene(g, SceneManager.GetActiveScene()); if (parent) g.transform.SetParent(parent, false); return g.transform; }
    static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent)
    { var g = Group(name, parent).gameObject; g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g; }
    static GameObject WorldMesh(string name, Mesh mesh, Material mat, Transform parent)
    { var g = MeshObject(name, mesh, mat, parent); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); return g; }
    static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent, Quaternion? q = null)
    { var g = MeshObject(name, (Mesh)Helper("BevelBox", size), mat, parent); g.transform.SetPositionAndRotation(p, q ?? Quaternion.identity); return g; }
    static void Beam(string name, Vector3 a, Vector3 b, float width, float depth, Material mat, Transform parent)
    { Box(name, (a + b) * .5f, V(width, depth, Vector3.Distance(a, b)), mat, parent, Quaternion.LookRotation(b - a)); }
    static Bounds BoundsOf(Transform t)
    {
        var rr = t.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !(r is ParticleSystemRenderer) && !(r is SpriteRenderer)).ToArray();
        if (rr.Length == 0) return new Bounds(t.position, Vector3.zero); var b = rr[0].bounds; foreach (var r in rr.Skip(1)) b.Encapsulate(r.bounds); return b;
    }
    static float FloorAt(float x, float z)
    { return rugs.Any(r => Mathf.Abs(x - r.centre.x) < r.size.x * .5f && Mathf.Abs(z - r.centre.z) < r.size.y * .5f) ? F + .004f : F; }
    static void Centre(Transform t, float x, float z) { var b = BoundsOf(t); t.position += V(x - b.center.x, 0, z - b.center.z); }
    static void Ground(Transform t, float y) { t.position += V(0, y - BoundsOf(t).min.y, 0); }
    static void Wall(Transform t, int axis, float plane, bool high)
    { var b = BoundsOf(t); var p = t.position; p[axis] += plane - (high ? b.max[axis] : b.min[axis]); t.position = p; }
    static void Register(Transform t, float support, bool floorObject, string role)
    { placements.Add(new Placement { t = t, support = support, floor = floorObject, role = role }); }
    static void Solid(Transform t, bool round = false, float radius = 0)
    {
        bool first = true; var b = new Bounds();
        foreach (var r in t.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !(r is ParticleSystemRenderer) && !(r is SpriteRenderer))) for (int k = 0; k < 8; k++)
        {
            var rb = r.localBounds; var corner = rb.center + Vector3.Scale(rb.extents, V((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
            var p = t.InverseTransformPoint(r.transform.TransformPoint(corner)); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
        }
        var local = b.center; var o = t.gameObject.AddComponent<NavMeshObstacle>();
        if (round)
        {
            // A short convex octagonal hull keeps the table's real height; a large capsule would become a tall sphere.
            var hull = Disc("Hidden octagonal table collision", Vector3.zero, radius, b.size.y, ink, t, 8);
            hull.transform.localPosition = Vector3.zero; hull.transform.localRotation = Quaternion.identity;
            hull.GetComponent<Renderer>().enabled = false; var c = hull.AddComponent<MeshCollider>(); c.sharedMesh = hull.GetComponent<MeshFilter>().sharedMesh; c.convex = true;
            o.shape = NavMeshObstacleShape.Box; o.center = local; o.size = V(radius * 2, b.size.y, radius * 2);
        }
        else { var c = t.gameObject.AddComponent<BoxCollider>(); c.center = local; c.size = b.size; o.shape = NavMeshObstacleShape.Box; o.center = local; o.size = b.size; }
        o.carving = true;
    }
    static Material Shared(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art + "/Materials/" + name + ".mat"); }
    static Color C(string html) { Color c; ColorUtility.TryParseHtmlString(html, out c); return c; }
    static Material SolidMat(string name, string color)
    {
        string path = Art + "/Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(oak) { name = name };
            foreach (var k in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_OcclusionMap", "_ParallaxMap", "_DetailAlbedoMap", "_DetailNormalMap", "_MetallicGlossMap" }) if (m.HasProperty(k)) m.SetTexture(k, null);
            foreach (var k in new[] { "_NORMALMAP", "_DETAIL_SCALED", "_DETAIL_MULX2", "_METALLICSPECGLOSSMAP", "_PARALLAXMAP", "_OCCLUSIONMAP" }) m.DisableKeyword(k);
            m.SetColor("_BaseColor", C(color)); m.SetColor("_Color", C(color)); m.SetFloat("_Smoothness", .06f); m.SetFloat("_Metallic", 0);
            AssetDatabase.CreateAsset(m, path);
        }
        assets.Add(path); return m;
    }
    static Mesh SaveMesh(Mesh m, string name)
    {
        string path = Art + "/Meshes/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old)
        {
            old.Clear(); old.indexFormat = m.indexFormat; old.vertices = m.vertices; old.normals = m.normals; old.uv = m.uv; old.uv2 = m.uv2; old.uv3 = m.uv3; old.uv4 = m.uv4;
            old.colors32 = m.colors32; old.tangents = m.tangents; old.subMeshCount = m.subMeshCount;
            for (int i = 0; i < m.subMeshCount; i++) old.SetTriangles(m.GetTriangles(i), i); old.RecalculateBounds(); old.UploadMeshData(false); EditorUtility.SetDirty(old); Object.DestroyImmediate(m); m = old;
        }
        else { m.name = name; AssetDatabase.CreateAsset(m, path); }
        assets.Add(path); return m;
    }
    static string MeshName(Transform owner, string suffix)
    {
        string path = owner.name; var t = owner;
        while (t.parent && t.parent != root) { path = t.GetSiblingIndex() + ":" + path; t = t.parent; path = t.name + "/" + path; }
        uint hash = 2166136261; unchecked { foreach (char c in path) hash = (hash ^ c) * 16777619; }
        string label = owner.name.Length > 55 ? owner.name.Substring(0, 55) : owner.name;
        string tail = suffix.Length > 35 ? suffix.Substring(0, 35) : suffix;
        string name = label + " " + hash.ToString("x8") + " " + tail;
        return new string(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
    }
    static void Bake(Transform parent)
    {
        foreach (var t in parent.Cast<Transform>().ToArray()) if (t.childCount > 0) Bake(t);
        foreach (var t in parent.Cast<Transform>().Where(t => t.GetComponent<MeshFilter>() && !AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh) && (t.GetComponent<Collider>() || t.GetComponent<NavMeshObstacle>())).ToArray())
        {
            var saved = SaveMesh(t.GetComponent<MeshFilter>().sharedMesh, MeshName(t, "Solid Geometry")); t.GetComponent<MeshFilter>().sharedMesh = saved;
            foreach (var collider in t.GetComponents<MeshCollider>()) collider.sharedMesh = saved;
        }
        var filters = parent.Cast<Transform>().Where(t => t.GetComponent<MeshFilter>() && t.GetComponent<Renderer>() && !t.GetComponent<TMP_Text>() && !AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)).ToArray();
        foreach (var group in filters.GroupBy(t => t.GetComponent<Renderer>().sharedMaterial))
        {
            var parts = group.ToArray(); var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(parts.Select(t => new CombineInstance { mesh = t.GetComponent<MeshFilter>().sharedMesh, transform = parent.worldToLocalMatrix * t.localToWorldMatrix }).ToArray()); m.RecalculateBounds();
            string name = MeshName(parent, group.Key.name);
            var g = MeshObject(group.Key.name + " - crafted geometry", SaveMesh(m, name), group.Key, parent);
            if (group.Key == textMat) g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (var t in parts) { var mesh = t.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(t.gameObject); Object.DestroyImmediate(mesh); }
        }
    }
    static GameObject Prop(string name, Vector3 p, float width, float yaw, Transform parent, bool floorObject = false)
    {
        if (!prefabs.ContainsKey(name)) throw new InvalidOperationException("Missing prop " + name);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[name]), SceneManager.GetActiveScene()); Helper("Sanitize", g);
        g.name = "Decor - " + name; g.transform.SetParent(parent, true); g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = BoundsOf(g.transform); g.transform.localScale *= width / Mathf.Max(b.size.x, b.size.z); Centre(g.transform, p.x, p.z); Ground(g.transform, p.y);
        Register(g.transform, p.y, floorObject, floorObject ? "floor prop" : "tabletop or shelf prop"); return g;
    }
    static GameObject Ref(string name, Vector3 p, float yaw, Transform parent, float scale = 1)
    {
        var source = refs[name]; var g = Object.Instantiate(source); SceneManager.MoveGameObjectToScene(g, SceneManager.GetActiveScene()); Helper("Sanitize", g);
        g.name = "Decor - " + name; g.transform.SetParent(parent, true); g.transform.rotation = Quaternion.Euler(0, yaw, 0) * source.transform.rotation; g.transform.localScale = source.transform.lossyScale * scale;
        g.SetActive(true); Centre(g.transform, p.x, p.z); Ground(g.transform, p.y); return g;
    }
    static Light Practical(string name, Vector3 p, float intensity, float range, Transform parent, bool flicker = true)
    {
        var g = Group(name, parent).gameObject; g.transform.position = p; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .74f, .43f); l.intensity = intensity; l.range = range;
        l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
        if (flicker) { var f = g.AddComponent<Z1PracticalFlicker>(); f.practical = l; f.phase = p.x * .73f + p.z * .51f; } return l;
    }
    static void Sconce(Vector3 p, float yaw, int axis, float plane, bool high)
    {
        var fixture = Group("Fitted iron lantern " + p.x + " " + p.z, lighting); var q = Quaternion.Euler(0, yaw, 0);
        Prop("lantern-storm", p, .32f, yaw, fixture);
        var plate = Box("Wall backplate", p + q * V(0, .12f, .18f), V(.14f, .38f, .035f), iron, fixture, q);
        Beam("Forged lantern bracket", p + q * V(0, .40f, .18f), p + q * V(0, .40f, -.03f), .04f, .04f, iron, fixture);
        Practical("Amber wall pool", p + q * V(0, .25f, -.12f), 3.4f, 6.6f, fixture);
        var b = plate.GetComponent<Renderer>().bounds; var offset = Vector3.zero; offset[axis] = plane - (high ? b.max[axis] : b.min[axis]); fixture.position += offset;
    }

    sealed class Geometry
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tr = new List<int>();
        public void Face(Vector3[] points, Vector3 normal)
        {
            if (points.Length < 3) return; int start = v.Count; bool flip = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) < 0;
            foreach (var p in points) { v.Add(p); n.Add(normal.normalized); uv.Add(Mathf.Abs(normal.y) > .6f ? new Vector2(p.x / 3, p.z / 3) : new Vector2((Mathf.Abs(normal.x) > .6f ? p.z : p.x) / 3, p.y / 3)); }
            for (int i = 1; i < points.Length - 1; i++) if (Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]).sqrMagnitude > 1e-13f) tr.AddRange(flip ? new[] { start, start + i + 1, start + i } : new[] { start, start + i, start + i + 1 });
        }
        public Mesh Mesh() { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m; }
    }
    static Vector3 Radial(Vector3 c, float r, float a, float y) { return c + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
    static GameObject Ring(string name, Vector3 c, float inner, float outer, float low, float high, Material mat, Transform parent, int segments = 48, float from = 0, float to = 360)
    {
        var g = new Geometry(); float first = from * Mathf.Deg2Rad, span = (to - from) * Mathf.Deg2Rad;
        for (int i = 0; i < segments; i++)
        {
            float a = first + span * i / segments, b = first + span * (i + 1) / segments, mid = (a + b) * .5f; var outward = V(Mathf.Cos(mid), 0, Mathf.Sin(mid));
            g.Face(new[] { Radial(c, inner, a, high), Radial(c, outer, a, high), Radial(c, outer, b, high), Radial(c, inner, b, high) }, Vector3.up);
            g.Face(new[] { Radial(c, inner, a, low), Radial(c, inner, b, low), Radial(c, outer, b, low), Radial(c, outer, a, low) }, Vector3.down);
            g.Face(new[] { Radial(c, outer, a, low), Radial(c, outer, b, low), Radial(c, outer, b, high), Radial(c, outer, a, high) }, outward);
            if (inner > .0001f) g.Face(new[] { Radial(c, inner, a, low), Radial(c, inner, a, high), Radial(c, inner, b, high), Radial(c, inner, b, low) }, -outward);
        }
        if (to - from < 359.9f)
        {
            foreach (float a in new[] { first, first + span }) g.Face(new[] { Radial(c, inner, a, low), Radial(c, outer, a, low), Radial(c, outer, a, high), Radial(c, inner, a, high) }, V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * (a == first ? -1 : 1));
        }
        return WorldMesh(name, g.Mesh(), mat, parent);
    }
    static GameObject Disc(string name, Vector3 p, float radius, float height, Material mat, Transform parent, int segments = 12)
    { return Ring(name, p, 0, radius, 0, height, mat, parent, segments); }
    static GameObject Prism(string name, Vector3 c, Vector2 size, float height, float cut, Material mat, Transform parent)
    {
        float x = size.x * .5f, z = size.y * .5f; var points = new[] { V(-x, 0, -z + cut), V(-x + cut, 0, -z), V(x - cut, 0, -z), V(x, 0, -z + cut), V(x, 0, z - cut), V(x - cut, 0, z), V(-x + cut, 0, z), V(-x, 0, z - cut) };
        var g = new Geometry(); g.Face(points.Select(p => c + p + Vector3.up * height).ToArray(), Vector3.up); g.Face(points.Select(p => c + p).ToArray(), Vector3.down);
        for (int i = 0; i < points.Length; i++) { var a = points[i]; var b = points[(i + 1) % points.Length]; var normal = (a + b).normalized; g.Face(new[] { c + a, c + b, c + b + Vector3.up * height, c + a + Vector3.up * height }, normal); }
        return WorldMesh(name, g.Mesh(), mat, parent);
    }
    static GameObject Ball(string name, Vector3 p, float radius, Material mat, Transform parent)
    {
        var g = new Geometry(); const int bands = 6, sides = 10;
        for (int y = 0; y < bands; y++) for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * y / bands, b = Mathf.PI * (y + 1) / bands, s = 2 * Mathf.PI * i / sides, t = 2 * Mathf.PI * (i + 1) / sides;
            var q = new[] { V(Mathf.Sin(a) * Mathf.Cos(s), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(s)), V(Mathf.Sin(a) * Mathf.Cos(t), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(t)), V(Mathf.Sin(b) * Mathf.Cos(t), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(t)), V(Mathf.Sin(b) * Mathf.Cos(s), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(s)) };
            g.Face(q.Select(v => p + v * radius).ToArray(), q.Aggregate(Vector3.zero, (m, v) => m + v).normalized);
        }
        return WorldMesh(name, g.Mesh(), mat, parent);
    }
    struct Vertex
    {
        public Vector3 p, n; public Vector2 uv;
        public Vertex(Vector3 p, Vector3 n, Vector2 uv) { this.p = p; this.n = n; this.uv = uv; }
        public static Vertex Lerp(Vertex a, Vertex b, float t) { return new Vertex(Vector3.Lerp(a.p, b.p, t), Vector3.Lerp(a.n, b.n, t).normalized, Vector2.Lerp(a.uv, b.uv, t)); }
    }
    static List<Vertex> Clip(List<Vertex> p, Vector4 plane, bool inside = true)
    {
        var output = new List<Vertex>(); if (p.Count == 0) return output; var normal = new Vector3(plane.x, plane.y, plane.z); var a = p[p.Count - 1]; float da = Vector3.Dot(normal, a.p) + plane.w;
        foreach (var b in p) { float db = Vector3.Dot(normal, b.p) + plane.w; bool ia = inside ? da >= -.000001f : da <= .000001f, ib = inside ? db >= -.000001f : db <= .000001f; if (ia != ib) output.Add(Vertex.Lerp(a, b, da / (da - db))); if (ib) output.Add(b); a = b; da = db; } return output;
    }
    static readonly Vector4[] RegionPlanes = { new Vector4(1, 0, 0, -W + .08f), new Vector4(-1, 0, 0, E + .03f), new Vector4(0, 0, 1, -S + .04f), new Vector4(0, 0, -1, N + .03f) };
    static List<Vertex> Region(List<Vertex> p) { foreach (var plane in RegionPlanes) p = Clip(p, plane); return p; }
    static float RoofY(float x) { return x <= Valley ? Ridge - (Ridge - Eave) * Mathf.Abs((x - RidgeX) / (Valley - RidgeX)) : Ridge - 3.86f * Mathf.Abs((x + 1.04f) / 15.16f); }
    sealed class Poly
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tr = new List<int>();
        public void Add(List<Vertex> p, float offset = 0, bool worldUV = false, float sourceTop = 0, Transform local = null)
        {
            if (p.Count < 3) return; int start = v.Count;
            foreach (var a in p)
            {
                var q = a.p + a.n * offset; if (sourceTop > 0) q.y = 7.72f + Mathf.Clamp01((q.y - 7.72f) / (sourceTop - 7.72f)) * (RoofY(q.x) + .006f - 7.72f);
                v.Add(local ? local.InverseTransformPoint(q) : q); n.Add(local ? local.InverseTransformDirection(a.n) : a.n);
                uv.Add(worldUV ? (Mathf.Abs(a.n.y) > .6f ? new Vector2(q.x / 3.8f, q.z / 3.8f) : new Vector2((Mathf.Abs(a.n.x) > .6f ? q.z : q.x) / 4f, q.y / 3.8f)) : a.uv);
            }
            for (int i = 1; i < p.Count - 1; i++) if (Vector3.Cross(p[i].p - p[0].p, p[i + 1].p - p[0].p).sqrMagnitude > 1e-12f) tr.AddRange(new[] { start, start + i, start + i + 1 });
        }
        public Mesh Mesh() { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m; }
    }
    static void SplitRoof(List<Vertex> p, Action<List<Vertex>> add)
    {
        var pieces = new List<List<Vertex>> { p };
        foreach (float x in new[] { RidgeX, Valley }) { var next = new List<List<Vertex>>(); foreach (var poly in pieces) { next.Add(Clip(poly, new Vector4(1, 0, 0, -x))); next.Add(Clip(poly, new Vector4(-1, 0, 0, x))); } pieces = next.Where(q => q.Count >= 3).ToList(); }
        foreach (var poly in pieces) add(poly);
    }
    static void RoomShell()
    {
        var all = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var exterior = all.First(t => t.name == "Exterior Walls").GetComponent<MeshFilter>(); var interior = all.First(t => t.name == "Interior Walls"); var upper = new Poly(); var lower = new Poly(); var deck = new Poly();
        foreach (var f in new[] { exterior }.Concat(interior.GetComponentsInChildren<MeshFilter>()))
        {
            var m = f.sharedMesh; var v = m.vertices; var n = m.normals; var u = m.uv; var tr = m.triangles; float high = v.Max(p => f.transform.TransformPoint(p).y);
            for (int i = 0; i < tr.Length; i += 3)
            {
                var poly = new List<Vertex>(); for (int j = 0; j < 3; j++) { int k = tr[i + j]; poly.Add(new Vertex(f.transform.TransformPoint(v[k]), f.transform.TransformDirection(n[k]), u.Length > k ? u[k] : Vector2.zero)); }
                var normal = poly[0].n; float y = poly.Average(p => p.p.y); var region = Region(poly);
                if (normal.y > .7f && y > 6.1f && y < 6.5f) deck.Add(region, .009f, true);
                if (Mathf.Abs(normal.y) < .3f)
                {
                    lower.Add(Clip(region, new Vector4(0, -1, 0, 7.72f)), .018f, true);
                    SplitRoof(Clip(region, new Vector4(0, 1, 0, -7.72f)), q => upper.Add(q, .018f, true, high));
                }
            }
        }
        MeshObject("Z4 fitted horizontal timber wall faces", SaveMesh(upper.Mesh(), "Z4 Roof Fitted Timber Wall Skin"), walls, shell);
        MeshObject("Z4 lower oak wall panels", SaveMesh(lower.Mesh(), "Z4 Oak Wainscot Skin"), oak, shell);
        MeshObject("Z4 existing deck surface finish - original collision", SaveMesh(deck.Mesh(), "Z4 Finished Original Deck"), floor, shell);
        var source = all.First(t => t.name == "Existing shell remainder - Z3 ceiling opened only").GetComponent<MeshFilter>(); var rem = new Poly(); var sm = source.sharedMesh; var sv = sm.vertices; var sn = sm.normals; var su = sm.uv; var st = sm.triangles;
        for (int i = 0; i < st.Length; i += 3)
        {
            var p = new List<Vertex>(); for (int j = 0; j < 3; j++) { int k = st[i + j]; p.Add(new Vertex(source.transform.TransformPoint(sv[k]), source.transform.TransformDirection(sn[k]), su[k])); }
            if (p.All(a => a.p.y > 10.5f) && p.Max(a => a.p.y) - p.Min(a => a.p.y) < .02f)
            { foreach (var plane in RegionPlanes) { rem.Add(Clip(p, plane, false), local: source.transform); p = Clip(p, plane); } }
            else rem.Add(p, local: source.transform);
        }
        var replacement = MeshObject("Existing shell remainder - Z4 ceiling opened only", SaveMesh(rem.Mesh(), "Z4 Ceiling Cutout Shell Remainder"), source.GetComponent<Renderer>().sharedMaterial, shell);
        replacement.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation); replacement.transform.localScale = source.transform.lossyScale; source.GetComponent<Renderer>().enabled = false;
    }
    static void WallRun(Vector3 a, Vector3 b, bool rail = true)
    {
        Beam("Fitted walnut skirting", a + Vector3.up * .11f, b + Vector3.up * .11f, .18f, .20f, walnut, shell); Beam("Oak skirting cap", a + Vector3.up * .25f, b + Vector3.up * .25f, .20f, .06f, trim, shell);
        if (rail) { Beam("Walnut chair rail", a + Vector3.up * 1.43f, b + Vector3.up * 1.43f, .20f, .12f, walnut, shell); Beam("Oak chair rail cap", a + Vector3.up * 1.51f, b + Vector3.up * 1.51f, .22f, .045f, trim, shell); }
        int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.20f);
        for (int i = 0; i <= count; i++) { var p = Vector3.Lerp(a, b, i / (float)count); Beam("Oak panel stile", p + Vector3.up * .28f, p + Vector3.up * (rail ? 1.36f : .90f), .07f, .08f, trim, shell); }
    }
    static void BearingPost(float x, float z, float top, bool collision)
    {
        var post = Box("Floor seated bearing post " + x + " " + z, V(x, (F + top) * .5f, z), V(.32f, top - F, .32f), walnut, roof);
        if (collision) { Solid(post.transform); Register(post.transform, F, true, "roof bearing post"); }
        Box("Oak bearing capital", V(x, top - .18f, z), V(.45f, .24f, .45f), oak, roof);
        Box("Mortised iron strap", V(x, top - .43f, z - .175f), V(.31f, .10f, .027f), iron, roof);
    }
    static void Seat(string model, Vector3 p, Vector3 target, float width, Transform parent, float angle = 0)
    {
        model = model == "chair-folding-a-fantasy" ? "chair-dinner-farm-a" : model == "chair-folding-c-fantasy" ? "chair-dinner-farm-b" : model;
        float yaw = Quaternion.LookRotation(V(target.x - p.x, 0, target.z - p.z)).eulerAngles.y + 180 + angle;
        var g = Prop(model, V(p.x, FloorAt(p.x, p.z), p.z), width, yaw, parent, true);
        var points = g.GetComponentsInChildren<MeshFilter>().SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToArray(); float high = points.Max(a => a.y);
        var back = points.Where(a => a.y > high - .09f).Aggregate(Vector3.zero, (sum, a) => sum + a) / points.Count(a => a.y > high - .09f); var direction = back - BoundsOf(g.transform).center; direction.y = 0;
        var wanted = V(p.x - target.x, 0, p.z - target.z);
        if (direction.sqrMagnitude > .001f) g.transform.RotateAround(BoundsOf(g.transform).center, Vector3.up, Vector3.SignedAngle(direction, wanted, Vector3.up) + angle);
        Centre(g.transform, p.x, p.z); Ground(g.transform, FloorAt(p.x, p.z)); Solid(g.transform);
    }
    static void Candle(Vector3 p, Transform parent, float width = .20f)
    {
        var g = Prop("candle-table-a-lit-fantasy", p, width, 0, parent); Practical("Local candle pool", BoundsOf(g.transform).center + V(0, .16f, 0), 1.6f, 3.8f, parent);
        Box("Local cooled candle wax", p + V(.015f, .0007f, .013f), V(.12f, .0014f, .10f), wax, wear);
    }
    static void Ledger(Vector3 p, Transform parent)
    {
        var g = Group("Owner's open ledger and accounting lines", parent);
        Box("Worn leather ledger cover", p + V(0, .014f, 0), V(.64f, .028f, .40f), leather, g);
        foreach (float x in new[] { -.156f, .156f }) Box("Aged ledger pages", p + V(x, .042f, 0), V(.30f, .028f, .37f), paper, g);
        for (int page = 0; page < 2; page++) for (int i = 0; i < 8; i++)
        {
            float x = page == 0 ? -.156f : .156f, z = -.135f + i * .036f;
            Box("Fine ink account rule", p + V(x, .0565f, z), V(.245f, .001f, .0013f), ink, g);
            Box("Handwritten account entry", p + V(x - .035f, .057f, z + .008f), V(.09f + i % 3 * .018f, .001f, .003f), ink, g);
        }
        Box("Cloth ledger spine", p + V(0, .042f, 0), V(.012f, .030f, .40f), burgundy, g);
    }
    static void MoneyBox(Vector3 p, Transform parent)
    {
        var g = Group("Oak office money box with iron fittings", parent);
        Box("Oak money-box body", p + V(0, .12f, 0), V(.57f, .24f, .34f), walnut, g);
        Box("Bevelled lid", p + V(0, .27f, 0), V(.60f, .06f, .37f), oak, g);
        foreach (float x in new[] { -.20f, .20f }) Box("Iron box strap", p + V(x, .305f, 0), V(.035f, .010f, .37f), iron, g);
        Box("Iron money-box hasp", p + V(0, .235f, .18f), V(.065f, .12f, .018f), brass, g);
        Box("Dark key slot", p + V(0, .224f, .190f), V(.012f, .035f, .004f), ink, g);
    }
    static float TopAt(Transform item, float x, float z)
    {
        float high = float.NegativeInfinity;
        foreach (var f in item.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!f.sharedMesh || !f.GetComponent<Renderer>() || !f.GetComponent<Renderer>().enabled) continue;
            var points = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray(); var triangles = f.sharedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = points[triangles[i]]; var b = points[triangles[i + 1]]; var c = points[triangles[i + 2]];
                float denominator = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(denominator) < .0000001f) continue;
                float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / denominator;
                float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / denominator;
                if (u >= -.0001f && v >= -.0001f && u + v <= 1.0001f) high = Mathf.Max(high, u * a.y + v * b.y + (1 - u - v) * c.y);
            }
        }
        return float.IsNegativeInfinity(high) ? BoundsOf(item).max.y : high;
    }
    static GameObject Furniture(string model, Vector3 p, Vector3 size, float yaw, Transform parent, int wallAxis = -1, float wallPlane = 0, bool high = false)
    {
        var g = Prop(model, p, Mathf.Max(size.x, size.z), yaw, parent, true); var current = BoundsOf(g.transform).size;
        // Scale against the unrotated asset axes so depth stays believable at wall-facing orientations.
        bool turn = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > .7f;
        g.transform.localScale = Vector3.Scale(g.transform.localScale, turn ? V(size.z / current.z, size.y / current.y, size.x / current.x) : V(size.x / current.x, size.y / current.y, size.z / current.z));
        Centre(g.transform, p.x, p.z); Ground(g.transform, p.y); if (wallAxis >= 0) Wall(g.transform, wallAxis, wallPlane, high);
        Solid(g.transform); return g;
    }
    static void Architecture()
    {
        WallRun(V(W + .11f, F, S + .16f), V(W + .11f, F, N - .16f));
        WallRun(V(W + .16f, F, N - .11f), V(E - .16f, F, N - .11f));
        WallRun(V(W + .16f, F, S + .11f), V(-37.55f, F, S + .11f));
        WallRun(V(-33.78f, F, S + .11f), V(E - .16f, F, S + .11f));
        WallRun(V(E - .11f, F, S + .16f), V(E - .11f, F, 9.95f));
        WallRun(V(E - .11f, F, 9.95f), V(E - .11f, F, 15.55f), false);
        WallRun(V(E - .11f, F, 15.55f), V(E - .11f, F, N - .16f));
        var boards = Group("Oak boards continuing the west gable", roof);
        for (float xa = W - .04f; xa < E + .04f; xa += .38f)
        {
            float xb = Mathf.Min(E + .04f, xa + .368f), x = (xa + xb) * .5f;
            float slope = x < RidgeX ? (Ridge - Eave) / (RidgeX - W) : -(Ridge - Eave) / (Valley - RidgeX);
            for (float za = S - .20f; za < N + .05f; za += 3.30f)
            { float zb = Mathf.Min(N + .05f, za + 3.288f); Box("Long grain fitted roof board", V(x, RoofY(x) + .065f, (za + zb) * .5f), V(xb - xa, .12f, zb - za), roofOak, boards, Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg)); }
        }
        var backing = new Geometry();
        foreach (var pair in new[] { new[] { W - .08f, RidgeX }, new[] { RidgeX, E + .08f } })
            backing.Face(new[] { V(pair[0], RoofY(pair[0]) + .16f, S - .20f), V(pair[1], RoofY(pair[1]) + .16f, S - .20f), V(pair[1], RoofY(pair[1]) + .16f, N + .10f), V(pair[0], RoofY(pair[0]) + .16f, N + .10f) }, Vector3.down);
        MeshObject("Roof seam backing", SaveMesh(backing.Mesh(), "Z4 Two Plane Gable Backing"), roofOak, roof);
        foreach (float z in new[] { S + .27f, 2.0f, 9.9f, 15.55f, N - .27f })
        {
            BearingPost(W + .16f, z, Eave - .1f, true); BearingPost(E - .16f, z, RoofY(E) - .1f, true);
            Beam("Oak supported gable tie", V(W + .16f, Eave - .17f, z), V(E - .16f, Eave - .17f, z), .38f, .46f, walnut, roof);
            Beam("West principal rafter", V(W + .16f, Eave - .1f, z), V(RidgeX, Ridge - .12f, z), .32f, .34f, walnut, roof);
            Beam("East principal rafter", V(RidgeX, Ridge - .12f, z), V(E - .16f, RoofY(E) - .1f, z), .32f, .34f, walnut, roof);
            Beam("King post seated on tie", V(RidgeX, Eave - .17f, z), V(RidgeX, Ridge - .12f, z), .28f, .30f, walnut, roof);
            foreach (int side in new[] { -1, 1 })
            {
                float x = RidgeX + side * 4.5f;
                Beam("Fitted king strut", V(RidgeX, Eave + .05f, z), V(x, RoofY(x) - .22f, z), .20f, .22f, walnut, roof);
                float wall = side < 0 ? W + .16f : E - .16f;
                Beam("Mortised perimeter knee brace", V(wall, Eave - 1.16f, z), V(wall - side * 1.1f, Eave - .27f, z), .19f, .21f, walnut, roof);
            }
            Box("King post iron saddle", V(RidgeX, Eave - .17f, z), V(.39f, .48f, .36f), iron, roof);
            foreach (float x in new[] { W + .16f, RidgeX, E - .16f })
            {
                Disc("Exposed timber peg", V(x, Eave - .1f, z - .208f), .032f, .018f, trim, roof, 8).transform.RotateAround(V(x, Eave - .1f, z - .208f), Vector3.right, 90);
            }
        }
        foreach (float x in new[] { W + .13f, -35.0f, RidgeX, -22.3f, E - .13f })
            Beam(x == RidgeX ? "Continuous walnut ridge" : "Housed longitudinal purlin", V(x, RoofY(x) - .18f, S - .18f), V(x, RoofY(x) - .18f, N + .02f), x == RidgeX ? .34f : .21f, x == RidgeX ? .4f : .24f, walnut, roof);
        foreach (float z in new[] { S + .12f, N - .12f })
        {
            foreach (float x in (z > 10 ? new[] { -36.8f, -32.0f, -26.1f, -19.65f } : new[] { -38.0f, -32.0f, -26.1f, -20.1f }))
            {
                BearingPost(x, z, Eave - .12f, true);
                if (RoofY(x) > Eave + .2f) Beam("Framed gable end stud", V(x, Eave - .1f, z), V(x, RoofY(x) - .2f, z), .19f, .22f, walnut, roof);
            }
            Beam("Gable wall bearing plate", V(W + .1f, Eave - .17f, z), V(E - .1f, Eave - .17f, z), .32f, .4f, walnut, roof);
        }
        Beam("Recipe setting supported head", V(E - .14f, 10.1f, 9.95f), V(E - .14f, 10.1f, 15.55f), .25f, .25f, walnut, shell);
    }
    static void Rug(string name, Vector3 c, Vector2 size, int style)
    {
        int width = Mathf.RoundToInt(size.x * 128), height = Mathf.RoundToInt(size.y * 128); var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            float u = (x + .5f) * size.x / width, v = (y + .5f) * size.y / height, edge = Mathf.Min(u, size.x - u, v, size.y - v);
            Color color = C(style == 0 ? "#745045" : style == 1 ? "#5C6054" : "#736047"); var pale = C("#B39A74"); var dark = C("#3F4037");
            if (edge < .035f) color = pale;
            else if (edge < .07f) color = dark;
            else if (edge < .23f)
            {
                float along = u < .24f || u > size.x - .24f ? v : u;
                color = Mathf.Abs(Mathf.Repeat(along, .30f) - .15f) + Mathf.Abs(edge - .15f) < .085f ? pale : C(style == 1 ? "#71574B" : "#4C5B54");
            }
            else if (edge < .265f) color = pale;
            else if (style == 0)
            {
                float dx = u - size.x * .5f, dz = v - size.y * .5f;
                float r = Mathf.Sqrt(dx * dx + dz * dz), angle = Mathf.Atan2(dz, dx);
                float medallion = 1.08f + Mathf.Cos(angle * 8) * .12f;
                if (r < medallion) color = r < .28f ? pale : r < .37f ? dark : r < .73f + .08f * Mathf.Cos(angle * 8) ? C("#52615A") : pale;
                else if (r < medallion + .075f) color = dark;
                else { float a = Mathf.Abs(Mathf.Repeat(dx + .31f, .62f) - .31f), b = Mathf.Abs(Mathf.Repeat(dz + .31f, .62f) - .31f); if (a + b < .065f) color = pale; }
            }
            else if (style == 1)
            {
                float stripe = Mathf.Repeat(u + Mathf.Abs(Mathf.Repeat(v, .44f) - .22f), .44f);
                if (stripe < .04f) color = pale; else if (stripe < .075f) color = dark;
            }
            else
            {
                float dx = Mathf.Abs(u - size.x * .5f), dz = Mathf.Abs(Mathf.Repeat(v, .72f) - .36f);
                if (dx + dz < .22f) color = C("#655246"); if (Mathf.Abs(dx + dz - .22f) < .035f) color = pale;
            }
            color = Color.Lerp(color, C("#9A866B"), .16f + Mathf.PerlinNoise(u * 2.2f, v * 1.7f + style * 11) * .1f); color *= .98f + (x % 3 == 0 ? -.035f : .015f) + (y % 3 == 0 ? -.02f : .008f); color.a = 1; pixels[y * width + x] = color;
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false); texture.SetPixels32(pixels); texture.Apply(); string tp = Art + "/Textures/" + name + ".png";
        File.WriteAllBytes(tp, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(tp); importer.npotScale = TextureImporterNPOTScale.None; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048; importer.anisoLevel = 8; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport(); assets.Add(tp);
        string mp = Art + "/Materials/" + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(felt) { name = name }; AssetDatabase.CreateAsset(mat, mp); }
        mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white); mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); EditorUtility.SetDirty(mat); assets.Add(mp);
        var mesh = new Mesh(); mesh.vertices = new[] { V(c.x - size.x * .5f, F + .004f, c.z - size.y * .5f), V(c.x - size.x * .5f, F + .004f, c.z + size.y * .5f), V(c.x + size.x * .5f, F + .004f, c.z + size.y * .5f), V(c.x + size.x * .5f, F + .004f, c.z - size.y * .5f) };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        var corners = mesh.vertices; MeshObject(name, SaveMesh(mesh, name), mat, wear); var border = new Geometry();
        for (int i = 0; i < 4; i++) { var a = corners[i]; var b = corners[(i + 1) % 4]; border.Face(new[] { a, b, b - Vector3.up * .004f, a - Vector3.up * .004f }, ((a + b) * .5f - V(c.x, F, c.z)).normalized); }
        MeshObject("Floor seated woven selvage", border.Mesh(), leather, wear); rugs.Add(new RugInfo { centre = c, size = size });
        contacts.Add(new { name, size = new[] { size.x, size.y }, texture = new[] { width, height }, aspectError = Mathf.Abs((float)width / height / (size.x / size.y) - 1) });
    }
    static void FloorTextiles()
    {
        Rug("Z4 Faded Rust Star Medallion", V(-28.8f, 0, 11.2f), new Vector2(6.7f, 5.8f), 0);
        Rug("Z4 Sage Herringbone Visitor Carpet", V(-38.35f, 0, 4.4f), new Vector2(4.8f, 5.8f), 1);
        Rug("Z4 Narrow Ochre Diamond Runner", V(-35.66f, 0, -1.8f), new Vector2(1.65f, 3.4f), 2);
    }
    static void PaperLetter(Vector3 p, float yaw, Transform parent)
    {
        var g = Group("Folded sealed correspondence", parent);
        Box("Cream letter envelope", p + V(0, .004f, 0), V(.25f, .008f, .16f), paper, g);
        Beam("Envelope folded seam", p + V(-.12f, .0087f, -.075f), p + V(0, .0087f, .035f), .0014f, .0014f, ink, g);
        Beam("Envelope folded seam", p + V(0, .0087f, .035f), p + V(.12f, .0087f, -.075f), .0014f, .0014f, ink, g);
        Disc("Old red sealing wax", p + V(0, .009f, .027f), .022f, .005f, seal, g, 10);
        g.RotateAround(p, Vector3.up, yaw); Register(g, p.y, false, "sealed letter on writing surface");
    }
    static void Keys(Vector3 p, Transform parent)
    {
        var g = Group("Iron office keys on small split ring", parent); Ring("Key ring", p, .035f, .044f, 0, .009f, iron, g, 18);
        foreach (int side in new[] { -1, 1 })
        {
            var k = Group("Ward key", g); Ring("Oval key bow", p + V(side * .025f, .003f, .064f), .014f, .024f, 0, .01f, brass, k, 12);
            Box("Key stem", p + V(side * .025f, .008f, .125f), V(.012f, .01f, .09f), brass, k);
            Box("Key bit", p + V(side * .035f, .008f, .163f), V(.038f, .01f, .025f), brass, k); k.RotateAround(p, Vector3.up, side * 16);
        }
        Register(g, p.y, false, "keys touching desk");
    }
    static void CoinTray(Vector3 p, Transform parent)
    {
        var g = Group("Sorting tray with wages and reserve coins", parent);
        Box("Tray bottom", p + V(0, .016f, 0), V(.60f, .032f, .38f), walnut, g);
        foreach (float x in new[] { -.29f, .29f }) Box("Tray side lip", p + V(x, .052f, 0), V(.025f, .072f, .38f), oak, g);
        foreach (float z in new[] { -.18f, .18f }) Box("Tray end lip", p + V(0, .052f, z), V(.58f, .072f, .025f), oak, g);
        Box("Coin sorting partition", p + V(0, .045f, 0), V(.025f, .050f, .34f), oak, g);
        Prop("coins-columns-fantasy", p + V(-.14f, .032f, 0), .21f, 0, g); Prop("coins-pile-small-fantasy", p + V(.15f, .032f, 0), .22f, 12, g);
        Register(g, p.y, false, "coin tray resting on desktop");
    }
    static void RouteMap(Vector3 p, Vector2 size, Transform parent, bool wall = false)
    {
        var g = Group(wall ? "County route map on a fitted timber hanger" : "Unrolled delivery route map", parent);
        // Author around world zero, then place the whole paper-and-hanger assembly.
        Box("Parchment route sheet", V(0, .002f, 0), V(size.x, .004f, size.y), paper, g);
        var points = new[] { new Vector2(-.40f, -.30f), new Vector2(-.25f, -.14f), new Vector2(-.29f, .02f), new Vector2(-.10f, .11f), new Vector2(.04f, .13f), new Vector2(.22f, .28f), new Vector2(.40f, .32f) };
        for (int i = 0; i < points.Length - 1; i++) Beam("Faded river on parchment", V(points[i].x * size.x, .0047f, points[i].y * size.y), V(points[i + 1].x * size.x, .0047f, points[i + 1].y * size.y), .010f, .001f, mapWater, g);
        foreach (float line in new[] { -.29f, -.05f, .23f })
        {
            var a = V(-size.x * .38f, .005f, line * size.y); var b = V(size.x * .33f, .005f, (line + .15f) * size.y);
            for (int i = 0; i < 16; i++) Beam("Dotted stagecoach route", Vector3.Lerp(a, b, i / 16f), Vector3.Lerp(a, b, (i + .55f) / 16f), .003f, .001f, ink, g);
        }
        foreach (var q in new[] { V(-.27f, 0, -.27f), V(.12f, 0, -.01f), V(.31f, 0, .29f) }) Ring("Town mark", V(q.x * size.x, .005f, q.z * size.y), .014f, .018f, 0, .001f, ink, g, 12);
        if (wall)
        {
            Box("Wood map backing", V(0, -.028f, 0), V(size.x + .12f, .06f, size.y + .12f), oak, g);
            foreach (float x in new[] { -size.x * .5f, size.x * .5f }) Box("Map hanger batten", V(x, .018f, 0), V(.07f, .035f, size.y + .17f), walnut, g);
            g.SetPositionAndRotation(p, Quaternion.Euler(0, 0, 90));
        }
        else
        {
            foreach (float x in new[] { -size.x * .5f + .02f, size.x * .5f - .02f }) Box("Curled map edge", V(x, .009f, 0), V(.035f, .018f, size.y), paper, g);
            g.position = p; Register(g, p.y, false, "map paper supported by cabinet");
        }
    }
    static void OwnerDesk()
    {
        var group = Group("Owner desk and interrupted accounts", desk);
        var table = Furniture("desk-kneehole", V(-28.8f, FloorAt(-28.8f, 11.2f), 11.2f), V(3.45f, 1.04f, 1.50f), 0, group);
        float top = TopAt(table.transform, -28.8f, 11.2f);
        var blotter = Box("Faded leather writing blotter", V(-28.8f, top + .004f, 11.11f), V(1.18f, .008f, .72f), felt, group);
        Ledger(V(-28.85f, top + .008f, 11.15f), group);
        Prop("bottle-ink-quill-a", V(-28.1f, TopAt(table.transform, -28.1f, 11.5f), 11.50f), .14f, 0, group);
        Prop("wax-stamp", V(-27.75f, TopAt(table.transform, -27.75f, 11.46f), 11.46f), .085f, 18, group);
        PaperLetter(V(-27.61f, TopAt(table.transform, -27.61f, 11.13f), 11.13f), -12, group);
        Keys(V(-27.64f, TopAt(table.transform, -27.64f, 10.73f), 10.73f), group);
        CoinTray(V(-29.92f, TopAt(table.transform, -29.92f, 11.18f), 11.18f), group);
        Prop("letter-holder", V(-30.04f, TopAt(table.transform, -30.04f, 11.69f), 11.69f), .23f, 180, group);
        Prop("beer-glass-wood-a-fantasy", V(-27.50f, TopAt(table.transform, -27.5f, 11.70f), 11.70f), .18f, 15, group);
        Candle(V(-29.48f, TopAt(table.transform, -29.48f, 11.65f), 11.65f), group, .18f);
        Seat("chair-office", V(-28.8f, 0, 12.95f), V(-28.8f, 0, 11.2f), .76f, group, -7);
        Seat("chair-dinner-farm-b", V(-30.0f, 0, 9.47f), V(-29.7f, 0, 11.2f), .73f, group, -8);
        Seat("chair-dinner-farm-a", V(-27.6f, 0, 9.28f), V(-27.9f, 0, 11.2f), .73f, group, 9);
        var bag = Prop("haversack-closed", V(-31.0f, FloorAt(-31, 11.8f), 11.80f), .37f, 12, group, true);
        // A second writing station handles daily deliveries, leaving the main desk private.
        var side = Group("Roll-top correspondence station", archive);
        var roll = Furniture("desk-roll-top", V(W + .8f, F, 12.0f), V(.96f, 1.62f, 2.03f), 90, side, 0, W + .22f, false);
        float sx = BoundsOf(roll.transform).max.x - .19f;
        Prop("book-open", V(sx, TopAt(roll.transform, sx, 12.0f), 12.0f), .32f, 90, side);
        Seat("chair-office", V(-38.65f, 0, 12.0f), V(-40.2f, 0, 12.0f), .71f, side, 5);
    }
    static void MoneyBundle(Vector3 p, Transform parent)
    {
        var g = Group("Banded payroll notes", parent);
        Box("Thick bundle of old paper notes", p + V(0, .035f, 0), V(.29f, .07f, .14f), paper, g);
        Box("Faded top banknote", p + V(0, .071f, 0), V(.284f, .002f, .135f), felt, g);
        Box("Paper currency band", p + V(0, .073f, 0), V(.045f, .003f, .141f), paper, g);
        foreach (float x in new[] { -.13f, .13f }) Box("Printed note border", p + V(x, .0725f, 0), V(.003f, .001f, .11f), ink, g);
        Register(g, p.y, false, "paper money bundle on safe top");
    }
    static void SafeAndArchives()
    {
        var group = Group("Iron cash safe and north archive", archive); var p = V(-18.60f, F, N - .76f);
        var safe = Group("Floor seated riveted iron cash safe", group);
        Box("Continuous safe plinth", p + V(0, .08f, 0), V(1.50f, .16f, 1.18f), iron, safe);
        Box("Heavy painted iron body", p + V(0, 1.04f, 0), V(1.40f, 1.76f, 1.10f), safePaint, safe);
        Box("Fitted safe top cap", p + V(0, 1.96f, 0), V(1.48f, .08f, 1.16f), iron, safe);
        Box("Recessed safe door", p + V(0, 1.03f, -.566f), V(1.18f, 1.50f, .035f), iron, safe);
        Box("Safe door painted panel", p + V(0, 1.03f, -.589f), V(.94f, 1.27f, .012f), safePaint, safe);
        var dial = Disc("Aged brass combination dial", p + V(-.12f, 1.25f, -.63f), .12f, .04f, brass, safe, 24); dial.transform.RotateAround(p + V(-.12f, 1.25f, -.63f), Vector3.right, 90);
        var hub = Disc("Safe handle hub", p + V(.20f, .87f, -.67f), .065f, .06f, iron, safe, 12); hub.transform.RotateAround(p + V(.20f, .87f, -.67f), Vector3.right, 90);
        Beam("Safe lever handle", p + V(.20f, .87f, -.70f), p + V(.20f, 1.12f, -.70f), .04f, .045f, brass, safe);
        foreach (float y in new[] { .48f, 1.48f }) Box("Exposed iron hinge", p + V(.635f, y, -.58f), V(.09f, .23f, .10f), iron, safe);
        foreach (float x in new[] { -.62f, .62f }) foreach (float y in new[] { .31f, 1.75f }) Ball("Forged rivet head", p + V(x, y, -.593f), .025f, brass, safe);
        Solid(safe); Wall(safe, 2, N - .22f, true); Register(safe, F, true, "safe plinth on deck");
        var sb = BoundsOf(safe);
        MoneyBundle(V(sb.center.x - .27f, sb.max.y, sb.center.z - .10f), group);
        MoneyBundle(V(sb.center.x + .20f, sb.max.y, sb.center.z + .08f), group);
        foreach (float x in new[] { -34.50f, -23.7f }) Furniture("bookcase-tall-modular-cabinet-filled-2m-a", V(x, F, N - .5f), V(2.0f, 4.0f, .48f), 180, group, 2, N - .22f, true);
        var filing = Furniture("cabinet-ground-wood", V(-28.3f, F, S + .85f), V(2.80f, 1.03f, .90f), 180, archive, 2, S + .22f, false);
        float yTop = BoundsOf(filing.transform).max.y;
        RouteMap(V(-28.45f, yTop, BoundsOf(filing.transform).center.z), new Vector2(.95f, .56f), archive);
        Prop("book-stack-b", V(-27.25f, yTop, BoundsOf(filing.transform).center.z), .38f, -6, archive);
        Prop("pouch-money-small-standing-closed-fantasy", V(-29.35f, yTop, BoundsOf(filing.transform).center.z), .26f, 9, archive);
        // Native low cabinet plus a restrained timber-supported wall shelf for reserve stock.
        var cupboard = Furniture("cabinet-ground-wood", V(E - .7f, F, 5.2f), V(.93f, 1.05f, 2.8f), 270, archive, 0, E - .22f, true);
        var cb = BoundsOf(cupboard.transform);
        Prop("book-stack-a", V(cb.center.x, cb.max.y, 4.25f), .46f, 90, archive);
        MoneyBox(V(cb.center.x, cb.max.y, 5.15f), archive);
        Prop("bottle-beer-full-summer-camp", V(cb.center.x, cb.max.y, 6.03f), .17f, 0, archive);
        Prop("beer-glass-metal-a-fantasy", V(cb.center.x, cb.max.y, 6.35f), .20f, 0, archive);
        RouteMap(V(E - .058f, 9.0f, 5.2f), new Vector2(1.75f, 2.40f), archive, true);
    }
    static void WindowsAndLounge()
    {
        foreach (float z in new[] { 4.4f, 12.0f }) Window(V(W + .1f, 9, z), 0, 0, W, false);
        foreach (float x in new[] { -38.10f, -21.35f }) Window(V(x, 9, N - .1f), 270, 2, N, true, 1.75f);
        var lounge = Group("Visitor sofa and coffee table", periphery);
        var sofa = Furniture("sofa-steampunk", V(-40.0f, FloorAt(-40, 4.4f), 4.4f), V(.94f, 1.53f, 2.95f), 90, lounge, 0, W + .22f, false);
        var table = Furniture("table-simple-long-steampunk", V(-38.2f, FloorAt(-38.2f, 4.4f), 4.4f), V(.90f, .62f, 1.55f), 90, lounge);
        var tb = BoundsOf(table.transform); float top = TopAt(table.transform, tb.center.x, tb.center.z);
        Prop("book-open", V(-38.20f, top, 4.25f), .40f, 90, lounge);
        Prop("beer-glass-wood-a-fantasy", V(-38.13f, top, 4.87f), .18f, 4, lounge);
        Prop("bread-bowl", V(-38.22f, top, 3.87f), .25f, -12, lounge);
        Candle(V(-38.40f, top, 4.88f), lounge, .15f);
        Seat("chair-dinner-farm-b", V(-36.70f, 0, 4.3f), V(-38.2f, 0, 4.4f), .73f, lounge, -12);
        var hat = Ref("Freestanding Coat Tree", V(-18.2f, F, -2.9f), -8, periphery, .88f); Solid(hat.transform); Register(hat.transform, F, true, "coat tree feet");
        Prop("boot-rain-dirty-a", V(-18.65f, F, -3.9f), .27f, 22, periphery, true);
        Prop("boot-rain-dirty-b", V(-18.23f, F, -3.82f), .27f, 13, periphery, true);
    }
    static void Window(Vector3 p, float yaw, int axis, float plane, bool high, float width = 1.9f)
    {
        var g = Ref("Southwest Six-Pane Window", p, yaw, periphery, width / 2.16f); g.transform.position += V(0, 9.3f - BoundsOf(g.transform).center.y, 0); Wall(g.transform, axis, plane, high);
        var b = BoundsOf(g.transform); Practical("Amber window radiance", b.center + (axis == 0 ? Vector3.right : Vector3.back) * .25f, 1.65f, 4.5f, lighting, false);
    }
    static void DarleneSetting()
    {
        var source = GameObject.Find("Environment/Saloon Dressing/Wall Displays/Darlene"); source.GetComponent<Renderer>().enabled = false;
        var g = Group("Darlene fitted oak presentation mount", periphery); float x = source.transform.position.x, y = source.transform.position.y;
        Box("Worn oak firearm backing seated against wall", V(x, y, (21.03596f + N) * .5f), V(2.19f, 1.045f, N - 21.03596f), oak, g);
        foreach (float dx in new[] { -1.1f, 1.1f }) Box("Walnut display side moulding", V(x + dx, y, 21.028f), V(.075f, 1.12f, .06f), walnut, g);
        foreach (float dy in new[] { -.56f, .56f }) Box("Oak display end moulding", V(x, y + dy, 21.028f), V(2.27f, .075f, .06f), trim, g);
        foreach (float dx in new[] { -.28f, .25f }) Box("Small fitted iron firearm clip", V(x + dx, y - .06f, 21.02f), V(.025f, .075f, .06f), iron, g);
        var under = Furniture("cabinet-ground-wood", V(x, F, N - .7f), V(2.7f, 1.02f, .84f), 180, periphery, 2, N - .22f, true);
        // Keep the display and prompt clear; the low cabinet stays below the existing interaction box.
        Prop("book-stack-c", V(x - .85f, BoundsOf(under.transform).max.y, BoundsOf(under.transform).center.z), .34f, 0, periphery);
        PaperLetter(V(x, BoundsOf(under.transform).max.y, BoundsOf(under.transform).center.z), 5, periphery);
        Prop("bottle-ink-quill-a", V(x + .83f, BoundsOf(under.transform).max.y, BoundsOf(under.transform).center.z), .15f, 5, periphery);
        Practical("Darlene warm display light", V(x, 9.7f, N - .42f), 2.2f, 3.4f, lighting, false);
    }
    static void ServiceAndWear()
    {
        var source = GameObject.Find("Gameplay/Beer Sources/Barrel Top"); var b = source.GetComponent<Renderer>().bounds;
        var baseGroup = Group("Fitted stand below unchanged refill barrel", periphery);
        Box("Walnut refill plinth", V(b.center.x, (F + b.min.y) * .5f, b.center.z), V(b.size.x + .10f, b.min.y - F, b.size.z + .10f), walnut, baseGroup);
        Solid(baseGroup); Register(baseGroup, F, true, "refill stand fitted under original barrel");
        contacts.Add(new { name = source.name, transform = Vec(source.transform.position), originalLow = b.min.y, supportTop = b.min.y });
        Practical("Refill barrel warm practical", V(b.center.x + .1f, b.max.y + .32f, b.center.z), 1.4f, 3.2f, lighting, false);
        var crate = Prop("crate-wood-a-short-fantasy", V(-39.9f, F, -3.6f), 1.05f, 0, periphery, true); Wall(crate.transform, 0, W + .22f, false); Solid(crate.transform);
        Prop("chest-basket-fantasy", V(-38.9f, F, -3.8f), .55f, 0, periphery, true);
        Prop("pouch-money-small-standing-closed-fantasy", V(BoundsOf(crate.transform).center.x, BoundsOf(crate.transform).max.y, BoundsOf(crate.transform).center.z), .25f, 0, periphery);
        var broom = Ref("broom-farm", V(W + .2f, F, .05f), 0, periphery, 1);
        var points = broom.GetComponentsInChildren<MeshFilter>().SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToArray(); float low = points.Min(p => p.y), high = points.Max(p => p.y);
        var top = points.Where(p => p.y > high - .12f).Aggregate(Vector3.zero, (a, p) => a + p) / points.Count(p => p.y > high - .12f);
        var bottom = points.Where(p => p.y < low + .12f).Aggregate(Vector3.zero, (a, p) => a + p) / points.Count(p => p.y < low + .12f);
        broom.transform.rotation = Quaternion.FromToRotation((top - bottom).normalized, V(-.24f, .97077f, 0)) * broom.transform.rotation; Ground(broom.transform, F); Wall(broom.transform, 0, W, false); Register(broom.transform, F, true, "floor seated broom leaning on wall");
        Prop("bucket-wooden-a-fantasy", V(-40.2f, F, 1.0f), .43f, 12, periphery, true);
        foreach (var item in placements.Where(p => p.floor && p.t && p.t.name.Contains("chair")).ToArray())
        { var bound = BoundsOf(item.t); for (int i = 0; i < 3; i++) Box("Small worn chair-foot scuff", V(bound.center.x - .15f + i * .13f, item.support + .0008f, bound.center.z - .16f), V(.09f, .0014f, .011f), stain, wear, Quaternion.Euler(0, 15 + i * 18, 0)); }
    }
    static void LightRoom()
    {
        foreach (var p in new[] { V(-28.8f, 9.8f, 9.9f), V(-28.8f, 9.8f, 2.0f), V(-38.3f, 9.8f, 2.0f), V(-22.1f, 9.8f, 15.55f) })
        {
            var group = Group("Candle chandelier fixed to roof tie " + p.x + " " + p.z, lighting);
            var prop = Prop("chandelier-candle-a-fantasy", p, 1.65f, 0, group); prop.transform.localScale = Vector3.Scale(prop.transform.localScale, V(1, .52f, 1)); Ground(prop.transform, p.y);
            var b = BoundsOf(prop.transform); Box("Oak suspension bearing block", V(p.x, Eave - .43f, p.z), V(.55f, .14f, .5f), oak, group);
            Beam("Iron suspension to tie beam", V(p.x, Eave - .5f, p.z), V(p.x, b.max.y, p.z), .035f, .035f, iron, group);
            Practical("Warm office light pool", p + V(0, -.28f, 0), 6.8f, 8.4f, group);
        }
        foreach (float z in new[] { -2.3f, 7.5f, 18.9f }) Sconce(V(W + .25f, 8.95f, z), 270, 0, W, false);
        foreach (float x in new[] { -38.8f, -33.15f, -24.0f, -18.9f }) Sconce(V(x, 8.95f, S + .25f), 180, 2, S, false);
        foreach (float x in new[] { -36.15f, -31.0f, -26.6f, -18.1f }) Sconce(V(x, 8.95f, N - .25f), 0, 2, N, true);
        foreach (float z in new[] { .0f, 8.5f, 18.6f }) Sconce(V(E - .25f, 8.95f, z), 90, 0, E, true);
    }
    static void SaveAssembly(Transform source, string name)
    { var copy = Object.Instantiate(source.gameObject); string path = Art + "/Assemblies/" + name + ".prefab"; PrefabUtility.SaveAsPrefabAsset(copy, path); Object.DestroyImmediate(copy); assets.Add(path); }
    static void ValidateContacts()
    {
        var results = placements.Where(p => p.t).Select(p => new { name = p.t.name, role = p.role, floor = p.floor, support = p.support, low = BoundsOf(p.t).min.y, error = BoundsOf(p.t).min.y - p.support }).ToArray();
        File.WriteAllText("Captures/Z4/placement-contacts.json", Newtonsoft.Json.JsonConvert.SerializeObject(results, Newtonsoft.Json.Formatting.Indented));
        File.WriteAllText("Captures/Z4/rug-and-refill-supports.json", Newtonsoft.Json.JsonConvert.SerializeObject(contacts, Newtonsoft.Json.Formatting.Indented));
    }
    [MenuItem("Tools/Hold My Beer/Level 2/Build Z4 Office")]
    public static void Build()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().path != "Assets/_Testing/Scenes/Level 2.unity") throw new InvalidOperationException("Open Level 2 in Edit mode.");
        if (GameObject.Find(RootName)) throw new InvalidOperationException("Z4 exists; refine its art instead of building twice.");
        foreach (var dir in new[] { "Meshes", "Materials", "Textures", "Assemblies" }) Directory.CreateDirectory(Art + "/" + dir); Directory.CreateDirectory("Captures/Z4"); AssetDatabase.Refresh();
        assets.Clear(); contacts.Clear(); placements.Clear(); rugs.Clear();
        oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat"); walnut = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat"); trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        walls = Shared("Z1 Warm Horizontal Timber"); floor = Shared("Z1 Worn Deck Oak"); roofOak = Shared("Z1 Roof Board Oak"); iron = Shared("Z1 Aged Iron"); brass = Shared("Z1 Aged Brass"); wax = Shared("Z1 Pooled Candle Wax"); stain = Shared("Z1 Drink Rings and Scuffs");
        felt = SolidMat("Z4 Faded Green Writing Leather", "#4D5949"); burgundy = SolidMat("Z4 Ledger Cloth Spine", "#6B463E"); paper = SolidMat("Z4 Cream Route Map and Correspondence", "#C7B18A"); ink = SolidMat("Z4 Faded Account Ink", "#39352D"); leather = SolidMat("Z4 Worn Ledger Leather", "#71503C"); safePaint = SolidMat("Z4 Worn Charcoal Safe Paint", "#40443D"); seal = SolidMat("Z4 Dark Red Sealing Wax", "#773A30"); mapWater = SolidMat("Z4 Faded Blue Cartographic Ink", "#647772");
        prefabs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var id in AssetDatabase.FindAssets("t:Prefab")) { string path = AssetDatabase.GUIDToAssetPath(id), name = Path.GetFileNameWithoutExtension(path); if (!prefabs.ContainsKey(name)) prefabs.Add(name, path); }
        // Resolve the complete library before touching the scene.
        var needed = new[] { "desk-kneehole", "desk-roll-top", "chair-office", "sofa-steampunk", "table-simple-long-steampunk", "bookcase-tall-modular-cabinet-filled-2m-a", "cabinet-ground-wood", "book-open", "quill", "bottle-ink-open", "wax-stamp", "letter-holder", "book-stack-a", "book-stack-b", "book-stack-c", "bottle-ink-quill-a", "coins-columns-fantasy", "coins-pile-small-fantasy", "pouch-money-small-standing-closed-fantasy", "beer-glass-wood-a-fantasy", "beer-glass-metal-a-fantasy", "bread-bowl", "haversack-closed", "crate-wood-a-short-fantasy", "chest-basket-fantasy", "bucket-wooden-a-fantasy", "bottle-beer-full-summer-camp", "boot-rain-dirty-a", "boot-rain-dirty-b", "lantern-storm", "candle-table-a-lit-fantasy", "chandelier-candle-a-fantasy", "chair-dinner-farm-a", "chair-dinner-farm-b" };
        foreach (var name in needed) if (!prefabs.ContainsKey(name)) throw new InvalidOperationException("Missing library prop " + name);
        var reference = EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity"); refs = new Dictionary<string, GameObject>(); foreach (var t in reference.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))) if (!refs.ContainsKey(t.name)) refs.Add(t.name, t.gameObject);
        try
        {
            foreach (var n in new[] { "Southwest Six-Pane Window", "broom-farm", "Freestanding Coat Tree" }) if (!refs.ContainsKey(n)) throw new InvalidOperationException("Missing Level 1 assembly " + n);
            root = Group(RootName, null); shell = Group("01 - Fitted timber office shell", root); roof = Group("02 - Continuous supported west gable", root); desk = Group("03 - Owner desk and visitor accounts", root); archive = Group("04 - Safe correspondence and archive", root); periphery = Group("05 - Visitor lounge and personal belongings", root); lighting = Group("06 - Timber mounted amber practicals", root); wear = Group("07 - Three distinct worn rugs and local wear", root);
            RoomShell(); FloorTextiles(); Architecture(); OwnerDesk(); SafeAndArchives(); WindowsAndLounge(); DarleneSetting(); ServiceAndWear(); LightRoom();
            ValidateContacts(); foreach (var t in new[] { shell, roof, desk, archive, periphery, lighting, wear }) Bake(t);
            SaveAssembly(desk, "Z4 Owner Desk and Accounts"); SaveAssembly(archive.Find("Iron cash safe and north archive"), "Z4 Cash Safe and North Archive"); SaveAssembly(periphery.Find("Visitor sofa and coffee table"), "Z4 Visitor Lounge");
            Camera.main.useOcclusionCulling = true; AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(root.gameObject.scene); EditorSceneManager.SaveScene(root.gameObject.scene);
            File.WriteAllLines("Captures/Z4/created-assets.txt", assets.Distinct().OrderBy(p => p)); Selection.activeGameObject = root.gameObject;
        }
        finally { EditorSceneManager.ClosePreviewScene(reference); }
    }
    public static void RebuildOwnArt()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit mode only.");
        var old = GameObject.Find(RootName); if (old) Object.DestroyImmediate(old);
        var source = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Existing shell remainder - Z3 ceiling opened only"); source.GetComponent<Renderer>().enabled = true;
        GameObject.Find("Environment/Saloon Dressing/Wall Displays/Darlene").GetComponent<Renderer>().enabled = true;
        Build();
    }
}
#endif
