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

/// <summary>Room 3 only. Presentation geometry, no new notices or chalk signs, no changes to gameplay.</summary>
public static class Z3GamblingHallArt
{
    public const string Art = "Assets/_Testing/Art/Level 2/Z3 Gambling Hall";
    public const string RootName = "Z3 - Green Well Gambling Hall";
    const float F = 6.327f, W = -40.952f, E = -7.246f, S = -24.668f, N = -4.784f;
    const float Valley = -16.20f, RidgeX = (W + Valley) * .5f, Eave = 11.36f, Ridge = 15.22f;
    static Transform root, shell, roof, roulette, poker, cashier, periphery, lighting, connector, wear;
    static Material oak, walnut, trim, walls, floor, roofOak, iron, brass, felt, burgundy, paper, ink, ivory, red, blue, leather, textMat, wax, stain;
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
        MeshObject("Z3 warm horizontal wall faces fitted to both roof slopes", SaveMesh(upper.Mesh(), "Z3 Roof Fitted Timber Wall Skin"), walls, shell);
        MeshObject("Z3 lower oak wall panels", SaveMesh(lower.Mesh(), "Z3 Oak Wainscot Skin"), oak, shell);
        MeshObject("Z3 existing deck surface finish - original collision", SaveMesh(deck.Mesh(), "Z3 Finished Original Deck"), floor, shell);
        var source = all.First(t => t.name == "Existing shell remainder - Z2 ceiling opened only").GetComponent<MeshFilter>(); var rem = new Poly(); var sm = source.sharedMesh; var sv = sm.vertices; var sn = sm.normals; var su = sm.uv; var st = sm.triangles;
        for (int i = 0; i < st.Length; i += 3)
        {
            var p = new List<Vertex>(); for (int j = 0; j < 3; j++) { int k = st[i + j]; p.Add(new Vertex(source.transform.TransformPoint(sv[k]), source.transform.TransformDirection(sn[k]), su[k])); }
            if (p.All(a => a.p.y > 10.5f) && p.Max(a => a.p.y) - p.Min(a => a.p.y) < .02f)
            { foreach (var plane in RegionPlanes) { rem.Add(Clip(p, plane, false), local: source.transform); p = Clip(p, plane); } }
            else rem.Add(p, local: source.transform);
        }
        var replacement = MeshObject("Existing shell remainder - Z3 ceiling opened only", SaveMesh(rem.Mesh(), "Z3 Ceiling Cutout Shell Remainder"), source.GetComponent<Renderer>().sharedMaterial, shell);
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
    static void Architecture()
    {
        WallRun(V(W + .11f, F, S + .16f), V(W + .11f, F, N - .16f));
        WallRun(V(E - .11f, F, S + .16f), V(E - .11f, F, -17.40f)); WallRun(V(E - .11f, F, -13.62f), V(E - .11f, F, N - .16f));
        WallRun(V(W + .16f, F, S + .11f), V(E - .16f, F, S + .11f));
        WallRun(V(W + .16f, F, N - .11f), V(-37.55f, F, N - .11f)); WallRun(V(-33.78f, F, N - .11f), V(-28.90f, F, N - .11f));
        WallRun(V(-28.90f, F, N - .11f), V(-22.92f, F, N - .11f), false); WallRun(V(-22.92f, F, N - .11f), V(E - .16f, F, N - .11f));
        foreach (float x in new[] { -28.72f, -23.10f }) Box("Original recipe board side pilaster", V(x, (F + Eave) * .5f, N - .14f), V(.24f, Eave - F, .28f), walnut, shell);
        Beam("Recipe alcove supported head", V(-28.84f, 10.15f, N - .15f), V(-22.98f, 10.15f, N - .15f), .28f, .24f, walnut, shell);
        var boards = Group("Seamed oak boards - west gable and east annex", roof);
        for (float xa = W - .04f; xa < E + .04f; xa += .38f)
        {
            float xb = Mathf.Min(E + .04f, xa + .368f), x = (xa + xb) * .5f;
            float slope = x < RidgeX ? (Ridge - Eave) / (RidgeX - W) : x < Valley ? -(Ridge - Eave) / (Valley - RidgeX) : 3.86f / 15.16f;
            for (float za = S - .04f; za < N + .05f; za += 3.30f)
            { float zb = Mathf.Min(N + .05f, za + 3.288f); Box("Long grain oak roof board", V(x, RoofY(x) + .065f, (za + zb) * .5f), V(xb - xa, .12f, zb - za), roofOak, boards, Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg)); }
        }
        var backing = new Geometry();
        foreach (var pair in new[] { new[] { W - .08f, RidgeX }, new[] { RidgeX, Valley }, new[] { Valley, E + .08f } })
            backing.Face(new[] { V(pair[0], RoofY(pair[0]) + .16f, S - .10f), V(pair[1], RoofY(pair[1]) + .16f, S - .10f), V(pair[1], RoofY(pair[1]) + .16f, N + .10f), V(pair[0], RoofY(pair[0]) + .16f, N + .10f) }, Vector3.down);
        MeshObject("Solid roof backing behind board seams", SaveMesh(backing.Mesh(), "Z3 Solid Three Plane Roof Backing"), roofOak, roof);
        foreach (float z in new[] { S + .23f, -18.0f, -11.2f, N - .27f })
        {
            BearingPost(W + .16f, z, Eave - .10f, true);
            Beam("West gable principal", V(W + .16f, Eave - .10f, z), V(RidgeX, Ridge - .12f, z), .31f, .32f, walnut, roof);
            Beam("Valley gable principal", V(RidgeX, Ridge - .12f, z), V(Valley, Eave - .10f, z), .31f, .32f, walnut, roof);
            Beam("West gable supported tie", V(W + .16f, Eave - .16f, z), V(Valley, Eave - .16f, z), .32f, .42f, walnut, roof);
            Beam("King post", V(RidgeX, Eave - .16f, z), V(RidgeX, Ridge - .12f, z), .28f, .30f, walnut, roof);
            foreach (int side in new[] { -1, 1 }) Beam("Housed king strut", V(RidgeX, Eave + .1f, z), V(RidgeX + side * 4.4f, RoofY(RidgeX + side * 4.4f) - .22f, z), .20f, .21f, walnut, roof);
            Beam("West fitted knee brace", V(W + .16f, Eave - 1.18f, z), V(W + 1.25f, Eave - .27f, z), .18f, .20f, walnut, roof);
            Beam("East annex principal", V(Valley, Eave - .10f, z), V(E - .14f, RoofY(E) - .12f, z), .29f, .31f, walnut, roof);
            BearingPost(E - .16f, z, RoofY(E) - .10f, true);
            Box("King saddle", V(RidgeX, Eave - .16f, z), V(.39f, .46f, .36f), iron, roof);
        }
        foreach (float z in new[] { S + .24f, -18.0f, N - .27f }) BearingPost(Valley, z, Eave - .10f, true);
        Beam("Continuous valley bearing beam", V(Valley, Eave - .19f, S + .1f), V(Valley, Eave - .19f, N - .1f), .44f, .48f, walnut, roof);
        foreach (float z in new[] { -18.0f, N - .27f }) foreach (int side in new[] { -1, 1 })
            if (z + side * .9f > S && z + side * .9f < N) Beam("Valley post fitted knee brace", V(Valley, Eave - 1.1f, z), V(Valley, Eave - .43f, z + side * .9f), .19f, .21f, walnut, roof);
        foreach (float x in new[] { W + .13f, -35.0f, RidgeX, -22.3f, Valley, -11.7f, E - .15f })
            Beam("Supported ridge or longitudinal purlin", V(x, RoofY(x) - .18f, S - .02f), V(x, RoofY(x) - .18f, N + .02f), x == RidgeX ? .34f : .21f, x == RidgeX ? .40f : .24f, walnut, roof);
        foreach (float z in new[] { S + .12f, N - .12f })
        {
            // End-wall posts avoid the bar, refill model, doorway and recipe-board pilasters.
            foreach (float x in z < -20 ? new[] { -34.0f, -32.0f, -19.9f, -11.5f } : new[] { -32.0f, -21.3f, -11.5f }) BearingPost(x, z, Eave - .12f, true);
            foreach (float x in new[] { -35.0f, RidgeX, -22.3f, -11.5f })
                if (RoofY(x) > Eave + .2f) Beam("Gable infill stud on bearing plate", V(x, Eave - .08f, z), V(x, RoofY(x) - .2f, z), .19f, .22f, walnut, roof);
            Beam("West gable horizontal plate", V(W + .1f, Eave - .16f, z), V(Valley, Eave - .16f, z), .30f, .36f, walnut, roof);
            Beam("Annex horizontal plate", V(Valley, Eave - .16f, z), V(E - .1f, Eave - .16f, z), .30f, .36f, walnut, roof);
        }
    }

    static void Text(string name, string content, Vector3 position, Vector2 size, float yaw, Color color, Transform parent)
    {
        var temp = Group("Temporary printed type", parent).gameObject; temp.transform.SetPositionAndRotation(position, Quaternion.Euler(90, yaw, 0));
        var text = temp.AddComponent<TextMeshPro>(); text.font = TMP_Settings.defaultFontAsset; text.fontSharedMaterial = textMat; text.text = content; text.color = color;
        text.alignment = TextAlignmentOptions.Center; text.enableAutoSizing = true; text.fontSizeMin = .03f; text.fontSizeMax = 100; text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = size; text.ForceMeshUpdate(true, true);
        var g = MeshObject(name, Object.Instantiate(text.mesh), textMat, parent); g.transform.SetPositionAndRotation(temp.transform.position, temp.transform.rotation);
        g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; Object.DestroyImmediate(temp);
    }
    static void ChipStack(Vector3 p, int count, Material color, Transform parent, string name = "Chip stack")
    {
        var group = Group(name, parent); group.position = p;
        for (int i = 0; i < count; i++)
        {
            var c = p + V(0, i * .014f, 0); Disc("Faceted clay chip", c, .046f, .013f, color, group);
            Disc("Inlaid ivory chip centre", c + V(0, .013f, 0), .027f, .001f, ivory, group);
            foreach (int k in new[] { 0, 1, 2, 3 }) Ring("Chip edge ivory mark", c, .043f, .0463f, .002f, .012f, ivory, group, 1, k * 90 + 7, k * 90 + 22);
        }
    }
    static void ChipTray(Vector3 p, float width, int columns, Transform parent)
    {
        var group = Group("Oak chip tray with seated reserve stacks", parent);
        Box("Solid tray bottom", p + V(0, .018f, 0), V(width, .036f, .38f), walnut, group);
        foreach (float z in new[] { -.18f, .18f }) Box("Raised oak tray lip", p + V(0, .066f, z), V(width, .06f, .025f), trim, group);
        foreach (float x in new[] { -width * .5f + .015f, width * .5f - .015f }) Box("Tray end", p + V(x, .066f, 0), V(.03f, .06f, .34f), trim, group);
        for (int i = 0; i < columns; i++) ChipStack(p + V(-width * .5f + .095f + i * (width - .19f) / Mathf.Max(1, columns - 1), .036f, 0), 5 + i % 5, i % 3 == 0 ? red : i % 3 == 1 ? blue : ivory, group);
    }
    static void PauseCard(string design, Vector3 p, float yaw, Transform parent, float length = .30f)
    {
        string basePath = "Assets/_Game/UI/Pause Menu/"; var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Prefabs/" + design + " Card.prefab");
        var source = prefab.GetComponentInChildren<MeshFilter>(); var original = source.GetComponent<Renderer>().sharedMaterials;
        string matPath = Art + "/Materials/Z3 World Pause Card " + design + ".mat"; var front = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!front)
        {
            front = new Material(paper) { name = "Z3 World Pause Card " + design }; var texture = original[0].GetTexture("_BaseMap");
            front.SetTexture("_BaseMap", texture); front.SetTexture("_MainTex", texture); front.SetColor("_BaseColor", Color.white); front.SetColor("_Color", Color.white);
            front.SetFloat("_AlphaClip", 1); front.SetFloat("_Cutoff", .05f); front.SetFloat("_Cull", 0); front.EnableKeyword("_ALPHATEST_ON"); front.renderQueue = 2450;
            AssetDatabase.CreateAsset(front, matPath);
        }
        assets.Add(matPath); var g = MeshObject("Decorative pause card - " + design, source.sharedMesh, front, parent); g.layer = 0;
        g.GetComponent<MeshRenderer>().sharedMaterials = new[] { front, paper }; g.transform.rotation = Quaternion.Euler(90, yaw, 0); g.transform.localScale = Vector3.one * (length / 1.65f);
        Centre(g.transform, p.x, p.z); Ground(g.transform, p.y); Register(g.transform, p.y, false, "pause-menu world card");
    }
    static void PlayingCard(Vector3 p, float yaw, string rank, bool redSuit, Transform parent, bool back = false)
    {
        var group = Group(back ? "Pattern-backed deck card" : "Printed playing card " + rank, parent); group.position = p; var q = Quaternion.Euler(0, yaw, 0);
        var g = Prism("Rounded paper card stock", p, new Vector2(.18f, .27f), .002f, .018f, paper, group);
        // Card geometry stays flat; the printed pips are paint-thin and share its measured support plane.
        if (back)
        {
            Box("Woven red card back", p + V(0, .0024f, 0), V(.147f, .0007f, .23f), red, group);
            for (int i = -2; i <= 2; i++) Box("Back diamond ink", p + V(0, .0029f, i * .043f), V(.03f, .0003f, .03f), ivory, group, Quaternion.Euler(0, 45, 0));
        }
        else
        {
            Text("Printed corner rank", rank, p + V(-.053f, .0029f, .082f), new Vector2(.05f, .054f), 0, redSuit ? C("#7D302D") : C("#322B24"), group);
            Text("Reversed corner rank", rank, p + V(.053f, .0029f, -.082f), new Vector2(.05f, .054f), 180, redSuit ? C("#7D302D") : C("#322B24"), group);
            Box("Central suit pip", p + V(0, .0027f, 0), V(.055f, .0006f, .055f), redSuit ? red : ink, group, Quaternion.Euler(0, 45, 0));
        }
        group.RotateAround(p, Vector3.up, yaw);
    }
    static void Rug(string name, Vector3 c, Vector2 size, int style)
    {
        int width = Mathf.RoundToInt(size.x * 128), height = Mathf.RoundToInt(size.y * 128); var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            float u = (x + .5f) * size.x / width, v = (y + .5f) * size.y / height, edge = Mathf.Min(u, size.x - u, v, size.y - v);
            Color color = C(style == 0 ? "#77503D" : style == 1 ? "#817052" : "#574D49"); var pale = C("#BA9D6E"); var dark = C("#413D34");
            if (edge < .03f) color = pale; else if (edge < .065f) color = dark;
            else if (edge < .19f) { float along = u < .2f || u > size.x - .2f ? v : u; color = Mathf.Abs(Mathf.Repeat(along, .23f) - .115f) + Mathf.Abs(edge - .125f) * 1.5f < .067f ? pale : C("#53625A"); }
            else if (edge < .22f) color = pale;
            else
            {
                float dx = Mathf.Abs(Mathf.Repeat(u - size.x * .5f + .34f, .68f) - .34f), dz = Mathf.Abs(Mathf.Repeat(v - size.y * .5f + .34f, .68f) - .34f);
                if (style == 1) { if (dx + dz < .12f) color = pale; else if (dx + dz < .18f) color = C("#765348"); }
                else if (style == 2) { if (dx < .045f && dz < .22f || dz < .045f && dx < .22f) color = pale; }
                else { float d = dx + dz; if (d < .09f) color = dark; else if (d < .14f) color = pale; else if (d < .24f) color = C("#52615B"); }
            }
            color = Color.Lerp(color, C("#9B886D"), .13f + Mathf.PerlinNoise(u * 1.6f, v * 2 + style * 17) * .12f); color *= .975f + (x % 3 == 0 ? -.025f : .02f) + (y % 3 == 0 ? -.02f : .01f); color.a = 1; pixels[y * width + x] = color;
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false); texture.SetPixels32(pixels); texture.Apply(); string tp = Art + "/Textures/" + name + ".png";
        File.WriteAllBytes(tp, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(tp); importer.npotScale = TextureImporterNPOTScale.None; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048; importer.anisoLevel = 8; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport(); assets.Add(tp);
        string mp = Art + "/Materials/" + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(felt) { name = name }; AssetDatabase.CreateAsset(mat, mp); }
        mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white); mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); EditorUtility.SetDirty(mat); assets.Add(mp);
        var mesh = new Mesh(); mesh.vertices = new[] { V(c.x - size.x * .5f, F + .004f, c.z - size.y * .5f), V(c.x - size.x * .5f, F + .004f, c.z + size.y * .5f), V(c.x + size.x * .5f, F + .004f, c.z + size.y * .5f), V(c.x + size.x * .5f, F + .004f, c.z - size.y * .5f) };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        var corners = mesh.vertices; MeshObject(name, SaveMesh(mesh, name), mat, wear);
        var edgeMesh = new Geometry();
        for (int i = 0; i < 4; i++) { var a = corners[i]; var b = corners[(i + 1) % 4]; var normal = ((a + b) * .5f - V(c.x, F + .004f, c.z)).normalized; edgeMesh.Face(new[] { a, b, b - Vector3.up * .004f, a - Vector3.up * .004f }, normal); }
        MeshObject("Woven selvage edge touching floor", edgeMesh.Mesh(), leather, wear); rugs.Add(new RugInfo { centre = c, size = size });
        contacts.Add(new { name, size = new[] { size.x, size.y }, texture = new[] { width, height }, aspectError = Mathf.Abs((float)width / height / (size.x / size.y) - 1), floorThickness = .004f });
    }
    static void FloorTextiles()
    {
        Rug("Z3 Rust Diamond Roulette Carpet", V(-30.7f, 0, -11.2f), new Vector2(7.6f, 5.8f), 0);
        Rug("Z3 Ochre Kilim Card Table Rug", V(-14.0f, 0, -10.8f), new Vector2(5.5f, 5.5f), 1);
        Rug("Z3 Charcoal Cross Poker Rug", V(-34.6f, 0, -18.4f), new Vector2(5.6f, 5.6f), 2);
        Rug("Z3 Faded Short Arrival Runner", V(-10.2f, 0, -15.5f), new Vector2(4.0f, 1.45f), 1);
    }
    static void Seat(string model, Vector3 p, Vector3 target, float width, Transform parent, float angle = 0)
    {
        if (model == "stool-wooden") { BarStool(p, width, parent); return; }
        model = model == "chair-folding-a-fantasy" ? "chair-dinner-farm-a" : model == "chair-folding-c-fantasy" ? "chair-dinner-farm-b" : model;
        float yaw = Quaternion.LookRotation(V(target.x - p.x, 0, target.z - p.z)).eulerAngles.y + 180 + angle;
        var g = Prop(model, V(p.x, FloorAt(p.x, p.z), p.z), width, yaw, parent, true);
        var points = g.GetComponentsInChildren<MeshFilter>().SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToArray(); float high = points.Max(a => a.y);
        var back = points.Where(a => a.y > high - .09f).Aggregate(Vector3.zero, (sum, a) => sum + a) / points.Count(a => a.y > high - .09f); var direction = back - BoundsOf(g.transform).center; direction.y = 0;
        var wanted = V(p.x - target.x, 0, p.z - target.z);
        if (direction.sqrMagnitude > .001f) g.transform.RotateAround(BoundsOf(g.transform).center, Vector3.up, Vector3.SignedAngle(direction, wanted, Vector3.up) + angle);
        Centre(g.transform, p.x, p.z); Ground(g.transform, FloorAt(p.x, p.z)); Solid(g.transform);
    }
    static void BarStool(Vector3 p, float width, Transform parent)
    {
        float y = FloorAt(p.x, p.z); var g = Group("Braced oak bar stool " + p.x + " " + p.z, parent); g.position = V(p.x, y, p.z);
        Disc("Thick oak stool seat", V(p.x, y + .75f, p.z), width * .43f, .09f, oak, g, 12);
        foreach (float x in new[] { -.18f, .18f }) foreach (float z in new[] { -.18f, .18f }) Box("Stool walnut leg", V(p.x + x, y + .375f, p.z + z), V(.075f, .75f, .075f), walnut, g);
        foreach (float z in new[] { -.18f, .18f }) Beam("Stool foot stretcher", V(p.x - .18f, y + .24f, p.z + z), V(p.x + .18f, y + .24f, p.z + z), .045f, .055f, walnut, g);
        foreach (float x in new[] { -.18f, .18f }) Beam("Stool cross stretcher", V(p.x + x, y + .24f, p.z - .18f), V(p.x + x, y + .24f, p.z + .18f), .045f, .055f, walnut, g);
        Solid(g); Register(g, y, true, "bar stool feet");
    }
    static void RouletteTable()
    {
        Vector3 c = V(-30.7f, FloorAt(-30.7f, -11.2f), -11.2f); roulette.position = c; float top = c.y + 1.09f;
        var body = Group("Roulette table oak case and walnut trestles", roulette);
        Prism("Thick octagonal oak playing top", c + V(0, .91f, 0), new Vector2(6.4f, 2.8f), .18f, .34f, oak, body);
        Prism("Walnut recessed table apron", c + V(0, .62f, 0), new Vector2(6.12f, 2.52f), .29f, .31f, walnut, body);
        foreach (float x in new[] { -2.38f, 2.38f }) foreach (float z in new[] { -.91f, .91f })
        { Box("Substantial walnut roulette leg", c + V(x, .31f, z), V(.24f, .62f, .24f), walnut, body); Box("Fitted oak leg collar", c + V(x, .52f, z), V(.29f, .10f, .29f), trim, body); }
        foreach (float z in new[] { -.91f, .91f }) Beam("Long trestle stretcher", c + V(-2.38f, .24f, z), c + V(2.38f, .24f, z), .13f, .16f, walnut, body);
        foreach (float x in new[] { -2.38f, 2.38f }) Beam("Cross trestle", c + V(x, .24f, -.91f), c + V(x, .24f, .91f), .14f, .16f, walnut, body);
        Box("Golden oak north rail", c + V(.45f, 1.125f, 1.30f), V(4.8f, .07f, .12f), trim, body); Box("Golden oak south rail", c + V(.45f, 1.125f, -1.30f), V(4.8f, .07f, .12f), trim, body);
        var surface = Group("Faded felt and printed roulette betting layout", roulette);
        Prism("Worn green betting felt", V(c.x + 1.13f, top, c.z), new Vector2(3.72f, 2.33f), .005f, .08f, felt, surface);
        float y = top + .006f, start = c.x - .24f, dx = .25f, z0 = c.z - .40f, dz = .35f;
        for (int i = 0; i <= 12; i++) Box("Printed betting column rule", V(start + i * dx, y + .0007f, z0 + dz * 1.5f), V(.008f, .001f, dz * 3), ivory, surface);
        for (int i = 0; i <= 3; i++) Box("Printed betting row rule", V(start + dx * 6, y + .0007f, z0 + i * dz), V(dx * 12, .001f, .008f), ivory, surface);
        for (int i = 0; i < 36; i++) Text("Printed roulette number " + (i + 1), (i + 1).ToString(), V(start + (i / 3 + .5f) * dx, y + .0014f, z0 + (i % 3 + .5f) * dz), new Vector2(.17f, .20f), 90, C("#D2BD88"), surface);
        Text("Printed green zero", "0", V(start - .22f, y + .0014f, z0 + dz * 1.5f), new Vector2(.28f, .45f), 90, C("#D2BD88"), surface);
        foreach (var a in new[] { new { x = .5f, text = "1st 12" }, new { x = 1.5f, text = "2nd 12" }, new { x = 2.5f, text = "3rd 12" } })
        { Box("Dozen betting field", V(start + a.x, y + .0007f, c.z - .65f), V(.96f, .001f, .007f), ivory, surface); Text("Printed dozen", a.text, V(start + a.x, y + .0014f, c.z - .83f), new Vector2(.78f, .20f), 0, C("#D2BD88"), surface); }
        Text("Outside red bet", "RED", V(start + .65f, y + .0014f, c.z + .94f), new Vector2(.65f, .18f), 0, C("#D2BD88"), surface);
        Text("Outside odd bet", "ODD", V(start + 1.55f, y + .0014f, c.z + .94f), new Vector2(.65f, .18f), 0, C("#D2BD88"), surface);
        Text("Outside black bet", "BLACK", V(start + 2.45f, y + .0014f, c.z + .94f), new Vector2(.65f, .18f), 0, C("#D2BD88"), surface);
        var wheel = Group("Hand-built thirty-seven-pocket roulette wheel", roulette); var w = V(c.x - 1.87f, top, c.z);
        Ring("Polished oak wheel outer rim", w, .98f, 1.10f, 0, .15f, walnut, wheel, 64); Ring("Aged brass rim bead", w, .965f, .986f, .12f, .15f, brass, wheel, 64);
        Ring("Wheel pocket bed", w, .63f, .965f, 0, .025f, oak, wheel, 64);
        int[] order = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
        for (int i = 0; i < 37; i++)
        {
            float a = i * 360f / 37, b = (i + 1) * 360f / 37, angle = (a + b) * .5f * Mathf.Deg2Rad; var mat = i == 0 ? felt : i % 2 == 0 ? red : ink;
            Ring("Numbered red black or zero pocket", w, .63f, .96f, .025f, .105f, mat, wheel, 2, a + .20f, b - .20f);
            Ring("Brass pocket divider", w, .63f, .83f, .105f, .125f, brass, wheel, 1, a - .25f, a + .25f);
            Text("Wheel number " + order[i], order[i].ToString(), Radial(w, .895f, angle, .106f), new Vector2(.095f, .105f), -((a + b) * .5f) - 90, C("#D5C08C"), wheel);
        }
        var bowl = new Geometry();
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24;
            bowl.Face(new[] { Radial(w, .63f, a, .025f), Radial(w, .63f, b, .025f), Radial(w, .18f, b, .23f), Radial(w, .18f, a, .23f) }, Vector3.up);
        }
        WorldMesh("Sloping walnut roulette bowl", bowl.Mesh(), walnut, wheel); Disc("Central brass spindle", w + V(0, .05f, 0), .075f, .37f, brass, wheel);
        Ring("Central oak rotor hub", w, 0, .18f, .19f, .28f, oak, wheel, 24);
        foreach (int k in new[] { 0, 1, 2, 3 })
        { float angle = k * Mathf.PI * .5f + .3f; Beam("Rotor brass spoke", Radial(w, .08f, angle, .30f), Radial(w, .53f, angle, .30f), .025f, .03f, brass, wheel); var a = Radial(w, .41f, angle, .30f); var b = Radial(w, .58f, angle, .30f); Beam("Oak roulette handle", a, b, .055f, .055f, oak, wheel); }
        Ball("Ivory roulette ball seated in pocket", Radial(w, .74f, .42f, .123f), .018f, ivory, wheel);
        Box("Braced oak dealer tray wing", V(c.x + 2.0f, top - .05f, c.z + 1.57f), V(1.05f, .10f, .56f), oak, body);
        foreach (float x in new[] { 1.7f, 2.3f }) Beam("Dealer wing fitted corbel", c + V(x, .76f, 1.08f), V(c.x + x, top - .1f, c.z + 1.73f), .12f, .14f, walnut, body);
        ChipTray(V(c.x + 2.0f, top, c.z + 1.60f), .72f, 5, roulette);
        ChipStack(V(c.x + 1.3f, top + .005f, c.z + .11f), 3, red, roulette, "Patron's placed red bet");
        ChipStack(V(c.x + .35f, top + .005f, c.z + .45f), 2, blue, roulette, "Patron's placed blue bet");
        ChipStack(V(c.x + 2.55f, top + .005f, c.z - .35f), 4, ivory, roulette, "Small ivory wager");
        var rake = Group("Dealer rake resting flat on felt edge", roulette); float rz = c.z - 1.08f, ry = top + .005f;
        Beam("Rake hardwood handle", V(c.x - .30f, ry + .022f, rz), V(c.x + .64f, ry + .022f, rz), .025f, .044f, oak, rake);
        Box("Rake cross head", V(c.x + .64f, ry + .02f, rz), V(.04f, .04f, .15f), brass, rake);
        Prop("beer-glass-wood-a-full-fantasy", V(c.x + 2.72f, top + .005f, c.z - .94f), .23f, 12, roulette);
        Solid(body); Register(body, c.y, true, "roulette table trestles");
        Seat("stool-wooden", V(-32.5f, 0, -13.7f), c, .70f, roulette, -4); Seat("stool-wooden", V(-30.6f, 0, -13.7f), c, .70f, roulette, 7);
        Seat("stool-wooden", V(-35.2f, 0, -11.4f), c, .68f, roulette, 10); Seat("stool-wooden", V(-29.8f, 0, -7.7f), c, .68f, roulette, -10);
    }
    static float PokerTable(string name, Vector3 c, float radius, Material fabric, Transform parent)
    {
        float f = FloorAt(c.x, c.z); var group = Group(name, parent); group.position = V(c.x, f, c.z);
        Disc("Thick octagonal oak card table top", V(c.x, f + .74f, c.z), radius, .14f, oak, group, 8);
        Disc("Recessed walnut apron", V(c.x, f + .55f, c.z), radius - .10f, .19f, walnut, group, 8);
        foreach (float x in new[] { -.83f, .83f }) foreach (float z in new[] { -.70f, .70f })
        { Box("Fitted card table leg", V(c.x + x, f + .275f, c.z + z), V(.15f, .55f, .15f), walnut, group); Box("Oak leg collar", V(c.x + x, f + .43f, c.z + z), V(.19f, .09f, .19f), trim, group); }
        Beam("Under-table stretcher", V(c.x - .83f, f + .25f, c.z), V(c.x + .83f, f + .25f, c.z), .12f, .14f, walnut, group);
        float top = f + .88f; Disc("Inset worn card felt", V(c.x, top, c.z), radius - .13f, .004f, fabric, group, 8); Ring("Oak beaded table lip", V(c.x, top, c.z), radius - .13f, radius, 0, .045f, trim, group, 8);
        Solid(group, true, radius); Register(group, f, true, "poker table feet"); return top + .004f;
    }
    static void Candle(Vector3 p, Transform parent, float width = .20f)
    {
        var g = Prop("candle-table-a-lit-fantasy", p, width, 0, parent); Practical("Local candle pool", BoundsOf(g.transform).center + V(0, .16f, 0), 1.6f, 3.8f, parent);
        Box("Local cooled candle wax", p + V(.015f, .0007f, .013f), V(.12f, .0014f, .10f), wax, wear);
    }
    static void PokerGroups()
    {
        var first = Group("Eastern card game with pause-card hand", poker); var c = V(-14, 0, -10.8f); float y = PokerTable("Green felt eight-sided card table", c, 1.45f, felt, first);
        for (int i = 0; i < 3; i++) PauseCard(new[] { "Controls", "Audio", "Resume" }[i], V(-14.55f + i * .30f, y, -10.00f), -8 + i * 8, first);
        for (int i = 0; i < 5; i++) PlayingCard(V(-14.50f + i * .245f, y, -10.8f), 0, new[] { "A", "K", "7", "Q", "10" }[i], i % 2 == 0, first);
        for (int i = 0; i < 5; i++) PlayingCard(V(-14.1f, y + i * .0032f, -11.78f), 12, "", false, first, true);
        ChipStack(V(-14.7f, y, -11.48f), 7, red, first); ChipStack(V(-14.45f, y, -11.52f), 4, blue, first); ChipStack(V(-13.25f, y, -11.25f), 3, ivory, first);
        Prop("beer-glass-wood-a-fantasy", V(-13.08f, y, -10.27f), .22f, 18, first); Prop("bottle-beer-empty-summer-camp", V(-13.30f, y, -11.60f), .16f, 7, first);
        Candle(V(-14.91f, y, -10.42f), first, .18f); Prop("bread-bowl", V(-14.98f, y, -11.08f), .28f, 18, first);
        Seat("chair-folding-a-fantasy", V(-14.3f, 0, -8.60f), c, .75f, first, 7); Seat("chair-folding-c-fantasy", V(-11.7f, 0, -11.0f), c, .73f, first, -6); Seat("chair-folding-a-fantasy", V(-13.8f, 0, -13.0f), c, .74f, first, -11);
        var second = Group("South-west poker game with a recently vacated seat", poker); c = V(-34.6f, 0, -18.4f); y = PokerTable("Oxblood felt eight-sided poker table", c, 1.35f, burgundy, second);
        for (int i = 0; i < 3; i++) PauseCard(new[] { "Restart", "Main Menu", "Quit" }[i], V(-35.12f + i * .31f, y, -19.0f), -8 + i * 8, second);
        for (int i = 0; i < 3; i++) PlayingCard(V(-34.85f + i * .26f, y, -18.25f), 3, new[] { "J", "9", "A" }[i], i % 2 == 0, second);
        for (int i = 0; i < 6; i++) PlayingCard(V(-34.15f, y + i * .0032f, -17.87f), -11, "", false, second, true);
        ChipStack(V(-35.2f, y, -17.95f), 9, blue, second); ChipStack(V(-34.98f, y, -17.72f), 6, ivory, second); ChipStack(V(-33.86f, y, -18.82f), 4, red, second);
        Prop("coins-pile-small-fantasy", V(-34.9f, y, -18.65f), .16f, 26, second);
        Prop("beer-glass-wood-a-full-fantasy", V(-35.38f, y, -18.62f), .22f, 25, second); Prop("bottle-beer-full-summer-camp", V(-33.64f, y, -18.35f), .16f, 7, second); Candle(V(-34.65f, y, -17.45f), second, .18f);
        Seat("chair-folding-a-fantasy", V(-36.9f, 0, -18.6f), c, .76f, second, 8); Seat("chair-folding-c-fantasy", V(-34.2f, 0, -20.6f), c, .75f, second, -12); Seat("chair-folding-a-fantasy", V(-32.3f, 0, -18.4f), c, .76f, second, -15);
        var ash = Group("A smoker's brass dish and unlit cigar", second); Ring("Small brass ash dish rim", V(-33.92f, y, -17.83f), .065f, .083f, 0, .022f, brass, ash, 16); Disc("Ash dish inset", V(-33.92f, y, -17.83f), .065f, .006f, ink, ash, 16);
        Beam("Cigar resting on dish rim", V(-34.03f, y + .030f, -17.83f), V(-33.85f, y + .030f, -17.83f), .016f, .016f, leather, ash);
    }

    static void Ledger(Vector3 p, Transform parent)
    {
        var g = Group("Cashier's open ledger and accounting lines", parent);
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
        var g = Group("Oak cashier money box with iron fittings", parent);
        Box("Oak money-box body", p + V(0, .12f, 0), V(.57f, .24f, .34f), walnut, g);
        Box("Bevelled lid", p + V(0, .27f, 0), V(.60f, .06f, .37f), oak, g);
        foreach (float x in new[] { -.20f, .20f }) Box("Iron box strap", p + V(x, .305f, 0), V(.035f, .010f, .37f), iron, g);
        Box("Iron money-box hasp", p + V(0, .235f, .18f), V(.065f, .12f, .018f), brass, g);
        Box("Dark key slot", p + V(0, .224f, .190f), V(.012f, .035f, .004f), ink, g);
    }
    static void Cashier()
    {
        float barTop = 7.571531f; var stock = Group("South wall stocked cashier backbar", cashier);
        // The existing counter and tap remain in their original positions. Shelves sit behind their back edge.
        Box("Fitted backbar timber backing", V(-25.35f, 8.82f, S + .055f), V(8.05f, 2.50f, .11f), walnut, stock);
        foreach (float y in new[] { 8.36f, 9.18f })
        {
            Box("Thick oak stock shelf", V(-25.35f, y - .055f, S + .32f), V(8.0f, .11f, .52f), oak, stock);
            Box("Raised oak shelf lip", V(-25.35f, y + .04f, S + .565f), V(8.0f, .08f, .035f), trim, stock);
            foreach (float x in new[] { -28.85f, -26.6f, -24.25f, -21.85f })
            {
                Beam("Housed backbar shelf corbel", V(x, y - .42f, S + .12f), V(x, y - .11f, S + .48f), .10f, .11f, walnut, stock);
                Box("Corbel fixing peg", V(x, y - .24f, S + .18f), V(.03f, .05f, .03f), trim, stock);
            }
        }
        for (int row = 0; row < 2; row++) for (int i = 0; i < 18; i++)
        {
            float x = -29.0f + i * .40f; float y = row == 0 ? 8.36f : 9.18f;
            if ((i + row) % 6 == 0) Prop("beer-glass-wood-a-fantasy", V(x, y, S + .32f), .19f, i * 17, stock);
            else Prop((i + row) % 3 == 0 ? "bottle-beer-empty-summer-camp" : "bottle-beer-full-summer-camp", V(x, y, S + .32f), .15f + (i % 3) * .012f, i * 23, stock);
        }
        Ledger(V(-26.46f, barTop, -23.47f), cashier);
        Prop("bottle-ink-quill-a", V(-26.0f, barTop, -23.58f), .14f, 25, cashier);
        ChipTray(V(-28.11f, barTop, -23.40f), .56f, 3, cashier); MoneyBox(V(-21.67f, barTop, -23.50f), cashier);
        Prop("pouch-money-small-standing-closed-fantasy", V(-22.10f, barTop, -23.58f), .19f, 13, cashier);
        Prop("coins-columns-fantasy", V(-23.80f, barTop, -23.35f), .17f, 0, cashier);
        Seat("stool-wooden", V(-28.0f, 0, -21.80f), V(-28, 0, -23.5f), .70f, cashier, -8);
        Seat("stool-wooden", V(-23.0f, 0, -21.80f), V(-23, 0, -23.5f), .70f, cashier, 10);
        var hat = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Cowboy Hat" && t.parent && t.parent.name == "South Bar");
        if (hat) Ground(hat, barTop);
        // Preserve the refill barrel's transform. A 21.5 cm fitted plinth closes its inherited floor gap.
        var source = Object.FindObjectsByType<BeerSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(b => b.name == "Barrel Left" && b.gameObject.scene == SceneManager.GetActiveScene());
        var br = source.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer) && !(r is SpriteRenderer)).ToArray(); var bb = br[0].bounds; foreach (var r in br.Skip(1)) bb.Encapsulate(r.bounds);
        float height = bb.min.y - F; var plinth = Box("Fitted low oak refill cradle support", V(bb.center.x, F + height * .5f, bb.center.z), V(bb.size.x + .16f, height, bb.size.z + .16f), oak, cashier);
        Solid(plinth.transform); Register(plinth.transform, F, true, "original refill barrel support");
        contacts.Add(new { name = "Original Barrel Left", transform = Vec(source.transform.position), inheritedGap = height, supportTop = bb.min.y });
        // Adjacent storage remains below the clear recipe-board viewing area.
        var cabinet = Prop("cabinet-ground-wood", V(-20.25f, F, -5.50f), 1.70f, 0, cashier, true); Wall(cabinet.transform, 2, N - .22f, true); Solid(cabinet.transform);
        var cb = BoundsOf(cabinet.transform); ChipTray(V(cb.center.x - .38f, cb.max.y, cb.center.z), .56f, 3, cashier);
        Prop("pouch-money-small-standing-opened-fantasy", V(cb.center.x + .37f, cb.max.y, cb.center.z), .24f, 13, cashier);
        var chest = Prop("chest-wooden-round-small-fantasy", V(-8.70f, F, -20.10f), 1.45f, 270, cashier, true); Wall(chest.transform, 0, E - .22f, true); Solid(chest.transform);
    }
    static void Window(Vector3 p, float yaw, int axis, float plane, bool high, float width = 1.90f)
    {
        var g = Ref("Southwest Six-Pane Window", p, yaw, periphery, width / 2.16f); g.transform.position += V(0, 9.25f - BoundsOf(g.transform).center.y, 0); Wall(g.transform, axis, plane, high);
        var b = BoundsOf(g.transform); Practical("Muted amber window pool", b.center + (axis == 0 ? Vector3.right : Vector3.forward) * .25f, 1.65f, 4.5f, lighting, false);
    }
    static void BenchAndSupper()
    {
        var group = Group("West window settle and unfinished small supper", periphery); var c = V(W + .63f, F, -9.0f);
        Box("Solid oak settle seat", c + V(0, .53f, 0), V(.78f, .14f, 2.50f), oak, group);
        Box("Walnut settle back against wainscot", V(W + .265f, F + .94f, c.z), V(.09f, 1.36f, 2.50f), walnut, group);
        foreach (float z in new[] { -1.12f, 1.12f })
        {
            Box("Oak settle arm", c + V(0, .91f, z), V(.84f, .12f, .12f), trim, group);
            foreach (float x in new[] { -.26f, .26f }) Box("Seated settle foot", c + V(x, .24f, z), V(.13f, .48f, .13f), walnut, group);
        }
        Solid(group); Register(group, F, true, "west settle feet");
        var table = Prop("table-round-b-fantasy", V(-38.48f, F, -10.20f), 1.47f, 10, periphery, true); Solid(table.transform);
        // Read the tabletop itself, without treating a raised centre decoration as the support plane.
        float top = BoundsOf(table.transform).max.y;
        Prop("bread-bowl", V(-38.66f, top, -10.10f), .30f, 7, periphery); Prop("beer-glass-wood-a-fantasy", V(-38.12f, top, -10.35f), .22f, 15, periphery);
        Prop("bottle-beer-empty-summer-camp", V(-38.57f, top, -10.60f), .16f, 32, periphery); Candle(V(-38.85f, top, -9.80f), periphery, .17f);
        Seat("chair-folding-a-fantasy", V(-37.05f, 0, -10.35f), V(-38.48f, 0, -10.20f), .72f, periphery, -10);
        Prop("haversack-closed", V(c.x + .03f, F + .60f, c.z + .62f), .37f, 9, periphery);
    }
    static void BroomAndStorage()
    {
        var crate = Prop("crate-wood-a-short-fantasy", V(-40.1f, F, -22.8f), 1.12f, 0, periphery, true); Wall(crate.transform, 0, W + .22f, false); Solid(crate.transform);
        var sack = Prop("bag-standing-farm", V(-39.1f, F, -24.0f), .68f, 12, periphery, true); Wall(sack.transform, 2, S + .22f, false); Solid(sack.transform);
        Prop("pouch-money-small-lying-fantasy", V(BoundsOf(crate.transform).center.x, BoundsOf(crate.transform).max.y, -22.83f), .32f, 37, periphery);
        var bucket = Prop("bucket-wooden-a-fantasy", V(-40.10f, F, -19.0f), .42f, 13, periphery, true); Solid(bucket.transform);
        var broom = Ref("broom-farm", V(-40.6f, F, -17.0f), 0, periphery, 1.0f);
        var points = broom.GetComponentsInChildren<MeshFilter>().SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToArray(); float low = points.Min(p => p.y), high = points.Max(p => p.y);
        var top = points.Where(p => p.y > high - .12f).Aggregate(Vector3.zero, (a, p) => a + p) / points.Count(p => p.y > high - .12f);
        var bottom = points.Where(p => p.y < low + .12f).Aggregate(Vector3.zero, (a, p) => a + p) / points.Count(p => p.y < low + .12f);
        broom.transform.rotation = Quaternion.FromToRotation((top - bottom).normalized, V(-.24f, .97077f, 0)) * broom.transform.rotation; Ground(broom.transform, F); Wall(broom.transform, 0, W, false); Register(broom.transform, F, true, "floor-seated broom leaning on wall");
        var nw = Prop("crate-wood-a-short-fantasy", V(-39.5f, F, -5.6f), 1.10f, 0, periphery, true); Wall(nw.transform, 2, N - .22f, true); Solid(nw.transform);
        Prop("basket-bun-wheat-fantasy", V(-39.50f, BoundsOf(nw.transform).max.y, BoundsOf(nw.transform).center.z), .52f, 18, periphery);
    }
    static void PersonalDetails()
    {
        Window(V(W + .1f, 9, -20.5f), 0, 0, W, false); Window(V(W + .1f, 9, -8.2f), 0, 0, W, false);
        Window(V(-36.0f, 9, S + .1f), 90, 2, S, false); Window(V(-13.5f, 9, S + .1f), 90, 2, S, false);
        BenchAndSupper(); BroomAndStorage();
        var coat = Ref("Freestanding Coat Tree", V(-9.0f, F, -22.8f), 18, periphery, .88f); Solid(coat.transform); Register(coat.transform, F, true, "coat tree on floor");
        Prop("boot-rain-dirty-a", V(-8.6f, F, -23.80f), .28f, 20, periphery, true); Prop("boot-rain-dirty-b", V(-8.2f, F, -23.72f), .28f, 8, periphery, true);
        var trophy = Ref("South Antlers and Shotgun", V(-31.0f, 8.70f, N - .10f), 180, periphery, .73f); trophy.transform.position += V(0, 9.18f - BoundsOf(trophy.transform).center.y, 0); Wall(trophy.transform, 2, N, true);
        var wheel = Ref("Wagon wheel - southeast wall", V(E - .10f, 8.4f, -7.4f), 270, periphery, .78f); wheel.transform.position += V(0, 9.0f - BoundsOf(wheel.transform).center.y, 0); Wall(wheel.transform, 0, E, true);
        foreach (var item in placements.Where(p => p.floor && p.t && p.role == "floor prop").ToArray())
        {
            if (!item.t.name.Contains("chair") && !item.t.name.Contains("stool")) continue;
            var b = BoundsOf(item.t); for (int i = 0; i < 3; i++) Box("Local worn chair-foot scuff", V(b.center.x - .15f + i * .14f, item.support + .0008f, b.center.z - .16f), V(.10f, .0014f, .012f), stain, wear, Quaternion.Euler(0, 20 + i * 14, 0));
        }
    }
    static void LightRoom()
    {
        foreach (var p in new[] { V(-30.7f, 9.72f, -11.2f), V(-34.6f, 9.72f, -18.0f), V(-24.5f, 9.72f, -18.0f), V(-13.8f, 9.72f, -11.2f) })
        {
            var group = Group("Candle chandelier fixed to tie beam " + p.x + " " + p.z, lighting);
            var prop = Prop("chandelier-candle-a-fantasy", p, 1.90f, 0, group); prop.transform.localScale = Vector3.Scale(prop.transform.localScale, V(1, .52f, 1)); Ground(prop.transform, p.y);
            var b = BoundsOf(prop.transform); float mount = Eave - .37f;
            Box("Oak chandelier bearing block", V(p.x, Eave - .37f, p.z), V(.60f, .14f, .52f), oak, group);
            Beam("Fixed iron suspension from timber", V(p.x, Eave - .44f, p.z), V(p.x, b.max.y, p.z), .037f, .037f, iron, group);
            Practical("Warm gambling table pool", p + V(0, -.28f, 0), 7.5f, 9.2f, group);
        }
        foreach (float z in new[] { -22.2f, -16.5f, -5.9f }) Sconce(V(W + .25f, 8.95f, z), 270, 0, W, false);
        foreach (float x in new[] { -38.1f, -32.6f, -19.0f, -9.9f }) Sconce(V(x, 8.95f, S + .25f), 180, 2, S, false);
        foreach (float x in new[] { -39.0f, -29.4f, -20.35f, -10.5f }) Sconce(V(x, 8.95f, N - .25f), 0, 2, N, true);
        foreach (float z in new[] { -22.5f, -10.2f }) Sconce(V(E - .25f, 8.95f, z), 90, 0, E, true);
        // The backbar light is hidden beneath the shelf lip and belongs only to this room.
        foreach (float x in new[] { -28.3f, -25.3f, -22.3f }) Practical("Cashier shelf candle warmth", V(x, 8.12f, S + .58f), 2.1f, 4.0f, cashier, false);
    }
    static void ExitDoors()
    {
        var rp = Object.FindFirstObjectByType<RoomProgression>(); var gate = rp.rooms[2].exitDoor; var bounds = gate.GetComponent<Collider>().bounds;
        var doors = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Saloon Doors/Louvred Oak Saloon Doors.prefab"), SceneManager.GetActiveScene()); Helper("Sanitize", doors);
        doors.name = "Z3 Louvred Oak Saloon Doors - authoritative gate presentation"; doors.transform.SetParent(connector, true); doors.transform.SetPositionAndRotation(V(bounds.center.x, F, -4.66f), Quaternion.identity); doors.transform.localScale = V(bounds.size.x / 3.76f, .96f, .96f);
        var adapter = doors.AddComponent<Z1SaloonDoorPresentation>(); adapter.authoritativeGate = gate; adapter.westLeaf = doors.GetComponentsInChildren<Transform>().First(t => t.name == "West leaf"); adapter.eastLeaf = doors.GetComponentsInChildren<Transform>().First(t => t.name == "East leaf");
        adapter.westLeaf.localPosition = V(-1.88f, 0, 0); adapter.eastLeaf.localPosition = V(1.88f, 0, 0); adapter.westLeaf.localScale = V(1.065f, 1, 1); adapter.eastLeaf.localScale = V(1.065f, 1, 1);
        foreach (var r in gate.GetComponents<Renderer>()) r.enabled = false; var frame = gate.transform.parent.GetComponent<Renderer>(); if (frame) frame.enabled = false;
        Box("Fitted flush oak doorway threshold", V(bounds.center.x, F + .006f, bounds.center.z), V(bounds.size.x + .20f, .012f, bounds.size.z + .08f), oak, connector);
        var spandrel = new Geometry(); float xa = bounds.min.x - .16f, xb = bounds.max.x + .16f;
        spandrel.Face(new[] { V(xa, 10.31f, N), V(xb, 10.31f, N), V(xb, RoofY(xb) + .006f, N), V(xa, RoofY(xa) + .006f, N) }, Vector3.back);
        var northMesh = spandrel.Mesh(); northMesh.uv = northMesh.vertices.Select(p => new Vector2(p.x / 4f, p.y / 3.8f)).ToArray(); northMesh.RecalculateTangents(); WorldMesh("Boarded office doorway spandrel fitted to roof", northMesh, walls, connector);
        Beam("Doorway wall-head bearing lintel", V(xa, 10.43f, N - .13f), V(xb, 10.43f, N - .13f), .28f, .24f, walnut, connector);
        var entry = rp.rooms[1].exitDoor.GetComponent<Collider>().bounds; var arrival = new Geometry();
        arrival.Face(new[] { V(E, 10.55f, entry.min.z - .12f), V(E, 10.55f, entry.max.z + .12f), V(E, RoofY(E) + .006f, entry.max.z + .12f), V(E, RoofY(E) + .006f, entry.min.z - .12f) }, Vector3.left);
        var eastMesh = arrival.Mesh(); eastMesh.uv = eastMesh.vertices.Select(p => new Vector2(p.z / 4f, p.y / 3.8f)).ToArray(); eastMesh.RecalculateTangents(); WorldMesh("Arrival doorway upper wall - Room 3 face only", eastMesh, walls, connector);
        var copy = Object.Instantiate(doors); copy.GetComponent<Z1SaloonDoorPresentation>().authoritativeGate = null;
        string path = Art + "/Assemblies/Z3 Gate Driven Louvred Doors.prefab"; PrefabUtility.SaveAsPrefabAsset(copy, path); Object.DestroyImmediate(copy); assets.Add(path);
    }
    static void SaveAssembly(Transform source, string name)
    { var copy = Object.Instantiate(source.gameObject); string path = Art + "/Assemblies/" + name + ".prefab"; PrefabUtility.SaveAsPrefabAsset(copy, path); Object.DestroyImmediate(copy); assets.Add(path); }
    static void ValidateContacts()
    {
        var results = placements.Where(p => p.t).Select(p => new { name = p.t.name, role = p.role, floor = p.floor, support = p.support, low = BoundsOf(p.t).min.y, error = BoundsOf(p.t).min.y - p.support }).ToArray();
        File.WriteAllText("Captures/Z3/placement-contacts.json", Newtonsoft.Json.JsonConvert.SerializeObject(results, Newtonsoft.Json.Formatting.Indented));
        File.WriteAllText("Captures/Z3/rug-and-refill-supports.json", Newtonsoft.Json.JsonConvert.SerializeObject(contacts, Newtonsoft.Json.Formatting.Indented));
    }
    [MenuItem("Tools/Hold My Beer/Level 2/Build Z3 Gambling Hall")]
    public static void Build()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().path != "Assets/_Testing/Scenes/Level 2.unity") throw new InvalidOperationException("Open Level 2 in Edit mode.");
        if (GameObject.Find(RootName)) throw new InvalidOperationException("Z3 already exists; refine its art instead of building twice.");
        foreach (var dir in new[] { "Meshes", "Materials", "Textures", "Assemblies" }) Directory.CreateDirectory(Art + "/" + dir); Directory.CreateDirectory("Captures/Z3"); AssetDatabase.Refresh();
        assets.Clear(); contacts.Clear(); placements.Clear(); rugs.Clear();
        oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat"); walnut = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat"); trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        walls = Shared("Z1 Warm Horizontal Timber"); floor = Shared("Z1 Worn Deck Oak"); roofOak = Shared("Z1 Roof Board Oak"); iron = Shared("Z1 Aged Iron"); brass = Shared("Z1 Aged Brass"); wax = Shared("Z1 Pooled Candle Wax"); stain = Shared("Z1 Drink Rings and Scuffs");
        felt = SolidMat("Z3 Worn Bottle Green Felt", "#465D49"); burgundy = SolidMat("Z3 Faded Oxblood Felt", "#714039"); paper = SolidMat("Z3 Aged Playing Card Stock", "#C8B489"); ink = SolidMat("Z3 Deep Printed Ink", "#302D27"); ivory = SolidMat("Z3 Ivory Chip Inlay", "#BEAD82"); red = SolidMat("Z3 Clay Red Chips and Pockets", "#85433A"); blue = SolidMat("Z3 Slate Blue Gaming Chips", "#4A6666"); leather = SolidMat("Z3 Worn Ledger Leather", "#71503C");
        string textPath = Art + "/Materials/Z3 Printed Felt and Card Type.mat"; textMat = AssetDatabase.LoadAssetAtPath<Material>(textPath); if (!textMat) { textMat = new Material(Shared("Z1 Depth Tested World Lettering")) { name = "Z3 Printed Felt and Card Type" }; AssetDatabase.CreateAsset(textMat, textPath); } assets.Add(textPath);
        prefabs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var id in AssetDatabase.FindAssets("t:Prefab")) { string path = AssetDatabase.GUIDToAssetPath(id), name = Path.GetFileNameWithoutExtension(path); if (!prefabs.ContainsKey(name)) prefabs.Add(name, path); }
        foreach (var n in new[] { "lantern-storm", "stool-wooden", "chair-folding-a-fantasy", "chair-folding-c-fantasy", "cabinet-ground-wood", "chest-wooden-round-small-fantasy", "coins-pile-small-fantasy", "coins-columns-fantasy", "pouch-money-small-standing-closed-fantasy", "bottle-ink-quill-a", "basket-bun-wheat-fantasy" }) if (!prefabs.ContainsKey(n)) throw new InvalidOperationException("Missing library prop " + n);
        var reference = EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity"); refs = new Dictionary<string, GameObject>(); foreach (var t in reference.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))) if (!refs.ContainsKey(t.name)) refs.Add(t.name, t.gameObject);
        try
        {
            foreach (var n in new[] { "Southwest Six-Pane Window", "broom-farm", "Freestanding Coat Tree", "South Antlers and Shotgun", "Wagon wheel - southeast wall" }) if (!refs.ContainsKey(n)) throw new InvalidOperationException("Missing Level 1 assembly " + n);
            root = Group(RootName, null); shell = Group("01 - Fitted oak shell and recipe setting", root); roof = Group("02 - Supported west gable and east annex roof", root); roulette = Group("03 - Handcrafted roulette table and dealer station", root); poker = Group("04 - Inhabited card games and pause-card keepsakes", root); cashier = Group("05 - Existing bar and stocked cashier service", root); periphery = Group("06 - Windows, personal belongings and service corners", root); lighting = Group("07 - Timber mounted amber practicals", root); connector = Group("08 - Existing gate driven doors to office", root); wear = Group("09 - Varied woven rugs and local wear", root);
            RoomShell(); FloorTextiles(); Architecture(); RouletteTable(); PokerGroups(); Cashier(); PersonalDetails(); LightRoom(); ExitDoors();
            ValidateContacts(); foreach (var g in new[] { shell, roof, roulette, poker, cashier, periphery, lighting, connector, wear }) Bake(g);
            SaveAssembly(roulette, "Z3 Handcrafted Roulette Station"); foreach (var t in poker.Cast<Transform>().ToArray()) SaveAssembly(t, "Z3 " + t.name);
            Camera.main.useOcclusionCulling = true; AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(root.gameObject.scene); EditorSceneManager.SaveScene(root.gameObject.scene);
            File.WriteAllLines("Captures/Z3/created-assets.txt", assets.Distinct().OrderBy(p => p)); Selection.activeGameObject = root.gameObject;
        }
        finally { EditorSceneManager.ClosePreviewScene(reference); }
    }
    public static void RebuildOwnArt()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit mode only.");
        var old = GameObject.Find(RootName); if (old) Object.DestroyImmediate(old);
        var source = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Existing shell remainder - Z2 ceiling opened only"); source.GetComponent<Renderer>().enabled = true;
        var gate = Object.FindFirstObjectByType<RoomProgression>().rooms[2].exitDoor;
        foreach (var r in gate.GetComponents<Renderer>()) r.enabled = true; var frame = gate.transform.parent.GetComponent<Renderer>(); if (frame) frame.enabled = true;
        Build();
    }
}
#endif
