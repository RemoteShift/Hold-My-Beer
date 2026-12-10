#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Builds only Z1. Existing gameplay objects, collision and shared assets are not authored here.</summary>
public static class Z1LandingLoungeArt
{
    public const string Art = "Assets/_Testing/Art/Level 2/Z1 Landing Lounge";
    public const string RootName = "Z1 - Green Well Landing Lounge";
    const float F = 6.32f;
    const float X0 = -16.20f, X1 = 14.12f, Z0 = -4.54f, Z1 = 21.12f;
    const float RidgeX = -1.04f, Eave = 10.86f, Ridge = 14.72f;
    static Transform root, architecture, roof, furniture, service, displays, wear, connector;
    static Material oak, walnut, trim, walls, floor, roofOak, iron, brass, copper, parchment, ink, stain, wax, chalk;
    static Scene reference;
    static Dictionary<string, GameObject> refs;
    static Dictionary<string, string> prefabs;
    static readonly List<string> created = new List<string>();

    [MenuItem("Tools/Hold My Beer/Level 2/Build Z1 Landing Lounge")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Testing/Scenes/Level 2.unity" || Application.isPlaying)
            throw new InvalidOperationException("Open Level 2 in Edit mode first.");
        if (GameObject.Find(RootName)) throw new InvalidOperationException("Z1 art already exists. Refine it rather than duplicating it.");
        Directory.CreateDirectory(Art + "/Meshes");
        Directory.CreateDirectory(Art + "/Materials");
        Directory.CreateDirectory(Art + "/Assemblies");
        AssetDatabase.Refresh();
        reference = EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        refs = new Dictionary<string, GameObject>();
        foreach (var g in reference.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                if (!refs.ContainsKey(t.name)) refs.Add(t.name, t.gameObject);
        prefabs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid), n = Path.GetFileNameWithoutExtension(p);
            if (!prefabs.ContainsKey(n)) prefabs.Add(n, p);
        }
        try
        {
            Materials();
            root = Group(RootName, null);
            architecture = Group("01 - Fitted wall finishes and stair joinery", root);
            roof = Group("02 - East wing gable, Z1 bay only", root);
            furniture = Group("03 - Inhabited lounge groups", root);
            service = Group("04 - Stocked bar and copper still", root);
            displays = Group("05 - Notices, windows and personal belongings", root);
            wear = Group("06 - Local wear, wax and unfinished meals", root);
            connector = Group("07 - Z1 to Z2 saloon door presentation", root);
            FitExistingShell(scene);
            Architecture();
            Roof();
            Lounge();
            BarAndStill();
            Displays();
            Door();
            foreach (var group in new[] { architecture, roof }) BakeRecursive(group);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Captures/Z1");
            File.WriteAllText("Captures/Z1/created-assets.txt", string.Join("\n", created.Distinct().OrderBy(p => p)));
            Selection.activeGameObject = root.gameObject;
        }
        finally { EditorSceneManager.ClosePreviewScene(reference); }
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Transform Group(string name, Transform parent)
    {
        var g = new GameObject(name);
        SceneManager.MoveGameObjectToScene(g, SceneManager.GetActiveScene());
        if (parent) g.transform.SetParent(parent, false);
        return g.transform;
    }
    static Material LoadMat(string path) { return AssetDatabase.LoadAssetAtPath<Material>(path); }
    static Material Variant(Material source, string name, Color? tint = null, bool solid = false)
    {
        if (!source) throw new InvalidOperationException("Missing material for " + name);
        string p = Art + "/Materials/" + name + ".mat";
        var m = LoadMat(p);
        if (!m)
        {
            m = new Material(source) { name = name };
            AssetDatabase.CreateAsset(m, p);
        }
        if (solid)
            foreach (string key in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_OcclusionMap", "_ParallaxMap", "_DetailTex" })
                if (m.HasProperty(key)) m.SetTexture(key, null);
        if (tint.HasValue)
            foreach (string key in new[] { "_BaseColor", "_Color" })
                if (m.HasProperty(key)) m.SetColor(key, tint.Value);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.18f);
        created.Add(p);
        return m;
    }
    static void Materials()
    {
        const string m = "Assets/_Testing/Art/Main Menu/";
        oak = LoadMat(m + "Counter Polished Oak.mat");
        walnut = LoadMat(m + "Counter Recessed Walnut.mat");
        trim = LoadMat(m + "Counter Golden Oak Trim.mat");
        walls = Variant(LoadMat(m + "Saloon Warm Timber Walls.mat"), "Z1 Warm Horizontal Timber");
        roofOak = Variant(oak, "Z1 Roof Board Oak");
        var floorSource = refs["Tavern Floor"].GetComponent<Renderer>().sharedMaterial;
        floor = Variant(floorSource, "Z1 Worn Deck Oak");
        foreach (var mat in new[] { walls, roofOak, floor })
            foreach (string key in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_OcclusionMap", "_ParallaxMap" })
                if (mat.HasProperty(key)) mat.SetTextureScale(key, Vector2.one);
        var door = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Saloon Doors/Louvred Oak Saloon Doors.prefab");
        iron = door.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial)
            .FirstOrDefault(a => a && (a.name.ToLower().Contains("iron") || a.name.ToLower().Contains("hinge")));
        if (!iron) iron = Variant(walnut, "Z1 Aged Iron", new Color(.11f, .105f, .09f), true);
        copper = Variant(oak, "Z1 Hammered Still Copper", new Color(.56f, .255f, .105f), true);
        if (copper.HasProperty("_Metallic")) copper.SetFloat("_Metallic", .55f);
        brass = Variant(copper, "Z1 Aged Brass", new Color(.47f, .33f, .13f), true);
        stain = Variant(oak, "Z1 Drink Rings and Scuffs", new Color(.20f, .105f, .045f), true);
        wax = Variant(oak, "Z1 Pooled Candle Wax", new Color(.66f, .48f, .25f), true);
        parchment = LoadMat("Assets/_Testing/Materials/SaloonDetails/Wanted parchment.mat");
        ink = LoadMat("Assets/_Testing/Materials/SaloonDetails/Wanted dark ink.mat");
        chalk = Variant(walnut, "Z1 Specials Chalkboard", new Color(.035f, .055f, .046f), true);
    }

    // Octagonal edge profiles give the new joinery modest bevels, with longitudinal UVs.
    static Mesh BevelBox(Vector3 size)
    {
        float x = size.x * .5f, y = size.y * .5f, z = size.z * .5f;
        float b = Mathf.Min(.022f, Mathf.Min(x, y) * .24f);
        var q = new[] { new Vector2(-x+b,-y),new Vector2(x-b,-y),new Vector2(x,-y+b),new Vector2(x,y-b),
            new Vector2(x-b,y),new Vector2(-x+b,y),new Vector2(-x,y-b),new Vector2(-x,-y+b) };
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        for (int i=0;i<8;i++)
        {
            int j=(i+1)%8, n=vs.Count;
            vs.Add(V(q[i].x,q[i].y,-z));vs.Add(V(q[j].x,q[j].y,-z));vs.Add(V(q[j].x,q[j].y,z));vs.Add(V(q[i].x,q[i].y,z));
            float w=Vector2.Distance(q[i],q[j]);
            uv.Add(new Vector2(0,0));uv.Add(new Vector2(0,w));uv.Add(new Vector2(size.z/3f,w));uv.Add(new Vector2(size.z/3f,0));
            tr.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        for(int k=0;k<2;k++)
        {
            int n=vs.Count; for(int i=0;i<8;i++){vs.Add(V(q[i].x,q[i].y,k==0?-z:z));uv.Add(q[i]);}
            for(int i=1;i<7;i++) if(k==0)tr.AddRange(new[]{n,n+i+1,n+i});else tr.AddRange(new[]{n,n+i,n+i+1});
        }
        var m=new Mesh{name="Fitted bevelled timber"};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateTangents();return m;
    }
    static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent)
    {
        var g=Group(name,parent).gameObject;g.AddComponent<MeshFilter>().sharedMesh=mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;
    }
    static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent, Quaternion? rot=null)
    {
        var g=MeshObject(name,BevelBox(size),mat,parent);g.transform.position=p;
        g.transform.rotation=rot??Quaternion.identity;return g;
    }
    static void Beam(string name, Vector3 a, Vector3 b, float width, float depth, Material mat, Transform parent)
    {
        Box(name,(a+b)*.5f,V(width,depth,Vector3.Distance(a,b)),mat,parent,Quaternion.LookRotation((b-a).normalized,Vector3.up));
    }
    static void SaveMesh(Mesh mesh,string name)
    {
        string p=Art+"/Meshes/"+name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if(existing)
        {
            // CopySerialized does not reliably invalidate a live Mesh's graphics buffers.
            existing.Clear();existing.indexFormat=mesh.indexFormat;
            existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;existing.tangents=mesh.tangents;
            existing.subMeshCount=mesh.subMeshCount;
            for(int i=0;i<mesh.subMeshCount;i++)existing.SetTriangles(mesh.GetTriangles(i),i);
            existing.RecalculateBounds();existing.UploadMeshData(false);EditorUtility.SetDirty(existing);Object.DestroyImmediate(mesh);
        }
        else AssetDatabase.CreateAsset(mesh,p);
        created.Add(p);
    }
    static void BakeRecursive(Transform parent)
    {
        foreach(Transform t in parent.Cast<Transform>().ToArray()) if(t.childCount>0)BakeRecursive(t);
        var children=parent.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>() && t.GetComponent<Renderer>()
            && !AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)).ToArray();
        foreach(var matGroup in children.GroupBy(t=>t.GetComponent<Renderer>().sharedMaterial))
        {
            var ts=matGroup.ToArray();if(ts.Length==0)continue;
            var combine=ts.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,
                transform=parent.worldToLocalMatrix*t.localToWorldMatrix}).ToArray();
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,name=parent.name+" "+matGroup.Key.name};
            mesh.CombineMeshes(combine,true,true);mesh.RecalculateBounds();
            string safe=new string(mesh.name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray());
            SaveMesh(mesh,safe);
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+safe+".asset");
            MeshObject(matGroup.Key.name+" - fitted joinery",saved,matGroup.Key,parent);
            foreach(var t in ts){var old=t.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(t.gameObject);Object.DestroyImmediate(old);}
        }
    }
    struct Vertex
    {
        public Vector3 p,n;public Vector2 uv;
        public Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
        public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.uv,b.uv,t));}
    }
    static List<Vertex> Clip(List<Vertex> input,Vector3 normal,float distance,bool inside)
    {
        var output=new List<Vertex>();if(input.Count==0)return output;
        var a=input[input.Count-1];float da=Vector3.Dot(normal,a.p)+distance;
        foreach(var b in input)
        {
            float db=Vector3.Dot(normal,b.p)+distance;
            bool ia=inside?da>=-.00001f:da<=.00001f,ib=inside?db>=-.00001f:db<=.00001f;
            if(ia!=ib)output.Add(Vertex.Lerp(a,b,da/(da-db)));
            if(ib)output.Add(b);a=b;da=db;
        }
        return output;
    }
    static List<Vertex> InsideZ1(List<Vertex> polygon)
    {
        polygon=Clip(polygon,Vector3.right,-X0,true);polygon=Clip(polygon,Vector3.left,X1,true);
        polygon=Clip(polygon,Vector3.forward,-Z0,true);return Clip(polygon,Vector3.back,Z1,true);
    }
    static List<Vertex> InsideZ1Walls(List<Vertex> polygon)
    {
        polygon=Clip(polygon,Vector3.right,16.30f,true);polygon=Clip(polygon,Vector3.left,14.40f,true);
        polygon=Clip(polygon,Vector3.forward,4.63f,true);return Clip(polygon,Vector3.back,21.40f,true);
    }
    sealed class PolyMesh
    {
        public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> tr=new List<int>();
        public void Add(List<Vertex> p,Transform local=null,float offset=0,bool worldUV=false)
        {
            if(p.Count<3)return;int start=v.Count;
            foreach(var a in p)
            {
                Vector3 pos=a.p+a.n*offset;v.Add(local?local.InverseTransformPoint(pos):pos);n.Add(local?local.InverseTransformDirection(a.n):a.n);
                if(worldUV){if(Mathf.Abs(a.n.y)>.6f)uv.Add(new Vector2(pos.x/3.8f,pos.z/3.8f));else uv.Add(new Vector2((Mathf.Abs(a.n.x)>.6f?pos.z:pos.x)/4f,pos.y/3.8f));}
                else uv.Add(a.uv);
            }
            for(int i=1;i<p.Count-1;i++)tr.AddRange(new[]{start,start+i,start+i+1});
        }
        public Mesh Create(string name){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateBounds();m.RecalculateTangents();return m;}
    }
    static GameObject FindScene(string name)
    {
        return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name==name).gameObject;
    }
    static void FitExistingShell(Scene scene)
    {
        var shell=FindScene("Exterior Walls");var mf=shell.GetComponent<MeshFilter>();var mesh=mf.sharedMesh;
        var remainder=new PolyMesh();var skin=new PolyMesh();var lower=new PolyMesh();var deck=new PolyMesh();
        var targetWalls=FindScene("Interior Walls");
        var all=new List<MeshFilter>{mf};all.AddRange(targetWalls.GetComponentsInChildren<MeshFilter>());
        foreach(var filter in all)
        {
            var m=filter.sharedMesh;var positions=m.vertices;var normals=m.normals;var tex=m.uv;var triangles=m.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                var poly=new List<Vertex>();for(int k=0;k<3;k++){int j=triangles[i+k];poly.Add(new Vertex(filter.transform.TransformPoint(positions[j]),filter.transform.TransformDirection(normals[j]),tex.Length>j?tex[j]:Vector2.zero));}
                Vector3 normal=poly[0].n;float y=poly.Average(a=>a.p.y);
                if(filter==mf)
                {
                    if(normal.y<-.7f && y>10f)
                    {
                        var part=poly;
                        foreach(var plane in new[]{new Vector4(1,0,0,-X0),new Vector4(-1,0,0,X1),new Vector4(0,0,1,-Z0),new Vector4(0,0,-1,Z1)})
                        {
                            Vector3 nn=new Vector3(plane.x,plane.y,plane.z);remainder.Add(Clip(part,nn,plane.w,false),shell.transform);
                            part=Clip(part,nn,plane.w,true);
                        }
                    }
                    else remainder.Add(poly,shell.transform);
                }
                var region=Mathf.Abs(normal.y)<.3f?InsideZ1Walls(poly):InsideZ1(poly);
                if(normal.y>.7f && y<6.5f && y>6.1f)deck.Add(region,null,.009f,true);
                if(Mathf.Abs(normal.y)<.3f)
                {
                    // No skin is added on the office or piano side of a partition.
                    if(poly.All(a=>a.p.x<-16.25f)||poly.All(a=>a.p.z<-4.63f))continue;
                    lower.Add(Clip(region,Vector3.down,F+1.40f,true),null,.018f,true);
                    skin.Add(Clip(region,Vector3.up,-(F+1.40f),true),null,.018f,true);
                }
            }
        }
        string replacementName="Z1 Ceiling Cutout Visual Shell";var replacement=remainder.Create(replacementName);SaveMesh(replacement,replacementName);
        var visual=MeshObject("Existing shell visual - Z1 ceiling opened only",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+replacementName+".asset"),shell.GetComponent<Renderer>().sharedMaterial,architecture);
        visual.transform.SetPositionAndRotation(shell.transform.position,shell.transform.rotation);visual.transform.localScale=shell.transform.lossyScale;
        shell.GetComponent<Renderer>().enabled=false; // MeshCollider and ProBuilder geometry stay intact.
        foreach(var pair in new[]{new{b=skin,n="Z1 Horizontal Timber Wall Skin",m=walls},new{b=lower,n="Z1 Oak Wainscot Skin",m=oak},new{b=deck,n="Z1 Existing Deck Surface Finish",m=floor}})
        {
            var built=pair.b.Create(pair.n);SaveMesh(built,pair.n);MeshObject(pair.n,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+pair.n+".asset"),pair.m,architecture);
        }
    }
    static void WallRun(Transform parent,Vector3 a,Vector3 b,bool panels=true)
    {
        Beam("Continuous walnut skirting",a+Vector3.up*.12f,b+Vector3.up*.12f,.17f,.22f,walnut,parent);
        Beam("Oak skirting cap",a+Vector3.up*.26f,b+Vector3.up*.26f,.20f,.055f,trim,parent);
        Beam("Fitted chair rail",a+Vector3.up*1.43f,b+Vector3.up*1.43f,.20f,.12f,walnut,parent);
        Beam("Oak chair rail lip",a+Vector3.up*1.51f,b+Vector3.up*1.51f,.22f,.045f,trim,parent);
        Beam("Walnut bearing plate",a+Vector3.up*4.40f,b+Vector3.up*4.40f,.30f,.30f,walnut,parent);
        float length=Vector3.Distance(a,b);int count=Mathf.CeilToInt(length/1.22f);
        if(panels)for(int i=0;i<=count;i++)
        {
            var p=Vector3.Lerp(a,b,(float)i/count);Beam("Wainscot fitted stile",p+Vector3.up*.28f,p+Vector3.up*1.36f,.075f,.085f,trim,parent);
        }
    }
    static void Post(Transform parent,float x,float z)
    {
        Beam("Walnut wall post",V(x,F,z),V(x,Eave+.04f,z),.28f,.30f,walnut,parent);
        Box("Square post foot",V(x,F+.16f,z),V(.37f,.32f,.38f),walnut,parent);
        Box("Mortised post head",V(x,Eave-.24f,z),V(.41f,.24f,.43f),oak,parent);
        foreach(float y in new[]{F+.35f,Eave-.42f})for(int side=-1;side<=1;side+=2)
            Box("Small iron post fastening",V(x+side*.148f,y,z),V(.016f,.048f,.048f),iron,parent);
    }
    static void Architecture()
    {
        var panels=Group("Oak panels, chair rails and bearing plates",architecture);
        WallRun(panels,V(14.04f,F,-4.40f),V(14.04f,F,21.05f));
        WallRun(panels,V(-16.13f,F,-4.40f),V(-16.13f,F,15.8f));
        WallRun(panels,V(-16.1f,F,-4.48f),V(7.80f,F,-4.48f));
        WallRun(panels,V(11.22f,F,-4.48f),V(14f,F,-4.48f));
        WallRun(panels,V(4.02f,F,21.05f),V(14.0f,F,21.05f));
        WallRun(panels,V(-4.40f,F,15.88f),V(3.87f,F,15.88f));
        WallRun(panels,V(3.98f,F,16.1f),V(3.98f,F,21.05f));
        var posts=Group("Load bearing wall posts",architecture);
        foreach(float z in new[]{-4.30f,1.90f,8.10f,14.40f,20.90f}){Post(posts,-16.07f,z);Post(posts,13.99f,z);}
        foreach(float x in new[]{-10f,-4f,2.1f,7.7f,11.3f})Post(posts,x,-4.38f);
        foreach(float x in new[]{4.1f,8.9f})Post(posts,x,20.98f);
        var alcove=Group("Recipe board architectural alcove - clear approach",architecture);
        foreach(float x in new[]{-4.05f,1.38f})
        {
            Beam("Recipe alcove walnut upright",V(x,F,15.63f),V(x,10.47f,15.63f),.22f,.22f,walnut,alcove);
            Box("Carved oak capital",V(x,9.86f,15.63f),V(.36f,.18f,.29f),trim,alcove);
        }
        Box("Recipe alcove header",V(-1.34f,10.20f,15.63f),V(5.65f,.36f,.32f),walnut,alcove);
        Box("Recipe alcove oak shelf lip",V(-1.34f,7.15f,15.55f),V(5.65f,.10f,.36f),oak,alcove);
        Sign("Green Well upper lounge",V(-1.34f,10.20f,15.42f),V(5.12f,.43f,.045f),"THE GREEN WELL  /  UPPER LOUNGE",0,alcove,.26f);
        Lantern(V(-3.95f,9.19f,15.12f),0,alcove,3.2f,5.0f);
        Lantern(V(1.24f,9.19f,15.12f),0,alcove,3.2f,5.0f);
        var landing=Group("Stair opening finish - existing rails retained",architecture);
        Beam("Finished oak deck edge",V(-16.05f,F+.025f,15.85f),V(-8.32f,F+.025f,15.85f),.23f,.11f,oak,landing);
        Beam("Landing threshold beside opening",V(-6.35f,F+.015f,14.47f),V(-4.55f,F+.015f,14.47f),.24f,.065f,oak,landing);
        foreach(var p in new[]{V(-8.28f,7.16f,15.94f),V(-6.48f,7.16f,14.55f),V(-4.68f,7.16f,15.95f)})
        {
            Box("Railing to post iron collar",p,V(.21f,.10f,.21f),iron,landing);
            Box("Timber rail connection peg",p+V(0,-.22f,-.11f),V(.065f,.065f,.032f),trim,landing);
        }
    }
    static float RoofY(float x){return Ridge-(Ridge-Eave)*Mathf.Abs((x-RidgeX)/15.16f);}
    static void Roof()
    {
        var boards=Group("Two sloping oak board planes with staggered seams",roof);
        const float pitch=.39f,segment=3.67f;
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<39;i++)
            {
                float x=RidgeX+side*(i+.5f)*pitch;float angle=-side*14.29f;
                for(int j=0;j<7;j++)
                {
                    float za=Z0+j*segment,zb=Mathf.Min(Z1+.10f,za+segment-.012f);
                    if(zb<=za)continue;
                    Box("Oak roof plank - longitudinal grain",V(x,RoofY(x)+.06f,(za+zb)*.5f),V(pitch-.012f,.115f,zb-za),roofOak,boards,Quaternion.Euler(0,0,angle));
                }
            }
        RoofBacking();
        var trusses=Group("Walnut principal rafters, tie beams, king posts and fitted braces",roof);
        foreach(float z in new[]{-4.30f,1.90f,8.10f,14.40f,20.90f})
        {
            Beam("West principal rafter",V(-16.04f,Eave-.10f,z),V(RidgeX,Ridge-.12f,z),.31f,.32f,walnut,trusses);
            Beam("East principal rafter",V(RidgeX,Ridge-.12f,z),V(13.97f,Eave-.10f,z),.31f,.32f,walnut,trusses);
            Beam("Substantial tie beam",V(-16.04f,Eave-.16f,z),V(13.97f,Eave-.16f,z),.31f,.40f,walnut,trusses);
            Beam("Central king post",V(RidgeX,Eave-.16f,z),V(RidgeX,Ridge-.12f,z),.27f,.29f,walnut,trusses);
            for(int side=-1;side<=1;side+=2)
            {
                Beam("Fitted king strut",V(RidgeX,Eave+.11f,z),V(RidgeX+side*5.7f,RoofY(RidgeX+side*5.7f)-.23f,z),.20f,.22f,walnut,trusses);
                float x=side<0?-16.04f:13.97f;
                Beam("Housed wall knee brace",V(x,Eave-1.22f,z),V(x-side*1.1f,Eave-.25f,z),.18f,.20f,walnut,trusses);
                foreach(float y in new[]{Eave-.18f,Eave-.48f})Box("Iron truss strap",V(x,y,z-.18f),V(.31f,.11f,.028f),iron,trusses);
                for(int k=0;k<2;k++)Box("Timber joint peg",V(x+(side<0?.18f:-.18f),Eave-.30f-k*.20f,z-.185f),V(.052f,.052f,.035f),trim,trusses);
            }
            Box("King post iron saddle",V(RidgeX,Eave-.15f,z),V(.38f,.46f,.37f),iron,trusses);
        }
        var longitudinal=Group("Ridge, paired purlins and wall plates",roof);
        Beam("Continuous supported walnut ridge",V(RidgeX,Ridge-.13f,Z0),V(RidgeX,Ridge-.13f,Z1),.32f,.38f,walnut,longitudinal);
        foreach(float x in new[]{-15.99f,-11.0f,-6.0f,3.95f,8.95f,13.94f})
            Beam("Longitudinal walnut purlin",V(x,RoofY(x)-.18f,Z0),V(x,RoofY(x)-.18f,Z1),.19f,.22f,walnut,longitudinal);
        var ends=Group("Framed gable ends above existing walls",roof);
        foreach(float z in new[]{Z0+.01f,Z1-.01f})
        {
            for(int i=0;i<60;i++)
            {
                float x=-15.92f+i*.50f,y=RoofY(x)-.15f,h=y-10.55f;
                if(h>0)
                {
                    var board=Box("Upper gable oak boarding",V(x,10.55f+h*.5f,z),V(.49f,h,.11f),roofOak,ends);
                    var bm=board.GetComponent<MeshFilter>().sharedMesh;var uv=bm.uv;var vs=bm.vertices;var ns=bm.normals;
                    for(int k=0;k<uv.Length;k++)if(Mathf.Abs(ns[k].z)>.7f)uv[k]=new Vector2(vs[k].y/3f,vs[k].x);
                    bm.uv=uv;bm.RecalculateTangents();
                }
            }
            foreach(float x in new[]{-13f,-9f,-5f,RidgeX,3f,7f,11f})
                Beam("Gable end walnut stud",V(x,10.60f,z-.07f),V(x,RoofY(x)-.23f,z-.07f),.16f,.20f,walnut,ends);
        }
        // These suspension points belong to Z1; the later piano-room chandelier is untouched.
        var hangers=Group("Purpose made chandelier suspension points",roof);
        foreach(var p in new[]{V(-8.1f,9.80f,8.10f),V(6.5f,9.8f,14.40f)})
        {
            Box("Oak chandelier mounting block",V(p.x,Eave-.42f,p.z),V(.62f,.15f,.55f),oak,hangers);
            Beam("Iron suspension rod",V(p.x,Eave-.49f,p.z),p,.045f,.045f,iron,hangers);
            var ch=Prop("chandelier-candle-a-fantasy",p,2.05f,0,hangers);
            ch.transform.localScale=Vector3.Scale(ch.transform.localScale,V(1,.52f,1));
            Bounds cb=BoundsOf(ch);ch.transform.position+=V(0,10.46f-cb.max.y,0);
            Practical("Warm suspended candle pool",V(p.x,9.15f,p.z),8.2f,10f,hangers,true);
        }
    }

    static void Sanitize(GameObject g)
    {
        if(PrefabUtility.IsPartOfPrefabInstance(g))PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        foreach(var t in g.GetComponentsInChildren<Transform>(true))
        {
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            t.gameObject.layer=0;t.gameObject.tag="Untagged";
        }
        foreach(var b in g.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if(!b)continue;string n=b.GetType().FullName;
            if(n.StartsWith("TMPro.")||n=="UnityEngine.Rendering.Universal.UniversalAdditionalLightData")continue;
            Object.DestroyImmediate(b);
        }
        foreach(var c in g.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        foreach(var c in g.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(c);
        foreach(var c in g.GetComponentsInChildren<NavMeshAgent>(true))Object.DestroyImmediate(c);
        foreach(var c in g.GetComponentsInChildren<NavMeshObstacle>(true))Object.DestroyImmediate(c);
    }
    static Bounds BoundsOf(GameObject g)
    {
        var rs=g.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return new Bounds(g.transform.position,Vector3.zero);
        var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static GameObject Prop(string asset,Vector3 surface,float width,float yaw,Transform parent)
    {
        string path;if(!prefabs.TryGetValue(asset,out path))throw new InvalidOperationException("Prefab not found: "+asset);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),SceneManager.GetActiveScene());
        Sanitize(g);g.name="Decor - "+asset;g.transform.SetParent(parent,true);g.transform.rotation=Quaternion.Euler(0,yaw,0);
        var b=BoundsOf(g);float w=Mathf.Max(b.size.x,b.size.z);if(w>0)g.transform.localScale*=width/w;
        b=BoundsOf(g);g.transform.position+=surface-V(b.center.x,b.min.y,b.center.z);return g;
    }
    static GameObject Ref(string name,Vector3 position,float yaw,Transform parent,float scale=1)
    {
        var source=refs[name];var g=Object.Instantiate(source);SceneManager.MoveGameObjectToScene(g,SceneManager.GetActiveScene());
        Sanitize(g);g.name="Decor - "+name;g.transform.SetParent(parent,true);g.transform.position=position;
        g.transform.rotation=Quaternion.Euler(0,yaw,0)*source.transform.rotation;g.transform.localScale=source.transform.lossyScale*scale;g.SetActive(true);return g;
    }
    static Light Practical(string name,Vector3 p,float intensity,float range,Transform parent,bool flicker=false)
    {
        var g=Group(name,parent).gameObject;g.transform.position=p;var l=g.AddComponent<Light>();l.type=LightType.Point;
        l.color=new Color(1f,.74f,.43f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;
        if(flicker){var f=g.AddComponent<Z1PracticalFlicker>();f.practical=l;f.phase=p.x*.73f+p.z*.51f;}
        return l;
    }
    static void Lantern(Vector3 p,float yaw,Transform parent,float intensity=3.1f,float range=5.2f)
    {
        Prop("lantern-storm",p,.34f,yaw,parent);
        Quaternion q=Quaternion.Euler(0,yaw,0);
        Box("Aged iron lantern wall plate",p+q*V(0,.10f,.18f),V(.13f,.36f,.035f),iron,parent,q);
        Beam("Forged lantern bracket",p+q*V(0,.38f,.19f),p+q*V(0,.38f,-.03f),.045f,.045f,iron,parent);
        Practical("Amber lantern pool",p+V(0,.20f,-.10f),intensity,range,parent,true);
    }
    static void FurnitureObstacle(GameObject g)
    {
        bool first=true;var b=new Bounds();
        foreach(var r in g.GetComponentsInChildren<Renderer>())for(int k=0;k<8;k++)
        {
            var rb=r.localBounds;
            var p=rb.center+Vector3.Scale(rb.extents,V((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1));
            var local=g.transform.InverseTransformPoint(r.transform.TransformPoint(p));
            if(first){b=new Bounds(local,Vector3.zero);first=false;}else b.Encapsulate(local);
        }
        var c=g.AddComponent<BoxCollider>();c.center=b.center;c.size=Vector3.Scale(b.size,V(.83f,.96f,.83f));
        var o=g.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=c.center;o.size=c.size;o.carving=true;
    }
    static void TableDetails(Vector3 c,float top,Transform parent,int seed)
    {
        Prop("bottle-beer-full-summer-camp",V(c.x-.64f,top,c.z+.14f),.18f,seed*34,parent);
        Prop("bottle-beer-empty-summer-camp",V(c.x+.76f,top,c.z-.24f),.17f,seed*71,parent);
        Prop("beer-glass-wood-a-full-fantasy",V(c.x-.42f,top,c.z-.37f),.31f,seed*22,parent);
        Prop("beer-glass-wood-a-fantasy",V(c.x+.58f,top,c.z+.32f),.30f,seed*57,parent);
        Prop("bread-bowl",V(c.x+.06f,top,c.z-.12f),.43f,seed*13,parent);
        Prop("bread-braided",V(c.x-.02f,top+.055f,c.z-.10f),.29f,seed*17,parent);
        var candle=Prop("candle-table-a-lit-fantasy",V(c.x-.87f,top,c.z+.28f),.23f,0,parent);
        Practical("Low table candle glow",BoundsOf(candle).center+V(0,.14f,0),1.5f,3.7f,parent,true);
        Ring(V(c.x+.19f,top+.005f,c.z+.37f),.104f,.014f,stain,wear,270,seed*27);
        Ring(V(c.x+.67f,top+.005f,c.z-.07f),.094f,.011f,stain,wear,315,seed*33);
        Ring(V(c.x-.87f,top+.003f,c.z+.28f),.105f,.027f,wax,wear,320,seed*13);
        for(int i=0;i<5;i++)Prop(i%2==0?"cashew":"chestnut-a",V(c.x+.30f+i*.045f,top+.004f,c.z-.24f+(i%2)*.065f),.035f+(i%2)*.012f,i*48,parent);
    }
    static void Lounge()
    {
        var g1=Group("First pair - the pulled-out chair is an existing gameplay prop",furniture);
        var t1=Ref("T4",V(-5.90f,F,7.30f),0,g1);
        foreach(var t in t1.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="T4 Chair 2").ToArray())Object.DestroyImmediate(t.gameObject);
        var table1=t1.GetComponentsInChildren<Transform>().First(t=>t.name=="T4 Table").gameObject;FurnitureObstacle(table1);
        foreach(var t in t1.GetComponentsInChildren<Transform>().Where(t=>t.name=="T4 Chair 1"))t.localRotation*=Quaternion.Euler(0,-9f,0);
        TableDetails(V(-5.90f,0,7.30f),F+1.13f,g1,1);
        var g2=Group("Second pair - existing pushable chair retained",furniture);
        var t2=Ref("T4",V(2.38f,F,4.70f),0,g2,.88f);
        foreach(var t in t2.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="T4 Chair 2"||t.name=="Tabletop Props"||t.name=="Cowboy Hat").ToArray())if(t)Object.DestroyImmediate(t.gameObject);
        FurnitureObstacle(t2.GetComponentsInChildren<Transform>().First(t=>t.name=="T4 Table").gameObject);
        TableDetails(V(2.38f,0,4.70f),F+.995f,g2,3);
        var nook=Group("West wall settle and quiet drinks table",furniture);
        var bench=Group("Handcrafted oak settle",nook);
        Box("Walnut settle back",V(-15.50f,F+.83f,10.05f),V(.12f,1.36f,3.6f),walnut,bench);
        Box("Thick oak seat",V(-15.05f,F+.52f,10.05f),V(.90f,.14f,3.6f),oak,bench);
        foreach(float z in new[]{8.32f,11.78f})
        {
            Box("Settle arm",V(-15.05f,F+.91f,z),V(.96f,.12f,.12f),trim,bench);
            foreach(float x in new[]{-15.39f,-14.73f})Box("Settle square foot",V(x,F+.24f,z),V(.15f,.48f,.16f),walnut,bench);
        }
        var little=Prop("table-round-a-fantasy",V(-13.13f,F,10.05f),2.1f,12,nook);FurnitureObstacle(little);
        var tb=BoundsOf(little);TableDetails(V(-13.13f,0,10.05f),tb.max.y,nook,5);
        Prop("chair-folding-a-fantasy",V(-11.7f,F,10.24f),.83f,80,nook);
        var north=Group("Window-side conversation nook",furniture);
        var nt=Prop("table-round-b-fantasy",V(6.08f,F,19.08f),1.90f,11,north);FurnitureObstacle(nt);
        TableDetails(V(6.08f,0,19.08f),BoundsOf(nt).max.y,north,7);
        Prop("chair-folding-c-fantasy",V(5.0f,F,17.97f),.76f,218,north);
        Prop("chair-folding-a-fantasy",V(7.26f,F,19.52f),.80f,71,north);
        var runner=Ref("Saloon Woven Runner",V(-3.8f,F+.018f,11.73f),90,furniture);
        runner.transform.localScale=V(.92f,1,1.30f);
        var second=Ref("Saloon Woven Runner",V(6.25f,F+.018f,.65f),48,furniture,.82f);
        second.transform.localScale=V(.90f,1,.85f);
        var coat=Ref("Freestanding Coat Tree",V(-14.57f,F,14.0f),35,displays,.95f);
        Bounds cb=BoundsOf(coat);coat.transform.position+=V(0,F-cb.min.y,0);
        Prop("haversack-closed",V(-15.21f,F,13.35f),.50f,22,displays);
    }
    static Mesh Lathe(string name,Vector2[] profile,int segments)
    {
        var vs=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int j=0;j<profile.Length;j++)for(int i=0;i<=segments;i++)
        {float a=i*Mathf.PI*2/segments;vs.Add(V(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x));uv.Add(new Vector2((float)i/segments,profile[j].y));}
        for(int j=0;j<profile.Length-1;j++)for(int i=0;i<segments;i++){int a=j*(segments+1)+i,b=a+segments+1;tr.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
        var m=new Mesh{name=name};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateTangents();return m;
    }
    static void Tube(string name,IList<Vector3> points,float radius,Material mat,Transform parent)
    {
        const int sides=7;var vs=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int j=0;j<points.Count;j++)
        {
            Vector3 dir=j==points.Count-1?points[j]-points[j-1]:points[j+1]-points[j];var q=Quaternion.LookRotation(dir.normalized);
            for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;vs.Add(points[j]+q*V(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0));uv.Add(new Vector2((float)i/sides,j*.2f));}
        }
        for(int j=0;j<points.Count-1;j++)for(int i=0;i<sides;i++){int a=j*(sides+1)+i,b=a+sides+1;tr.AddRange(new[]{a,a+1,b,a+1,b+1,b});}
        var m=new Mesh{name=name};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();
        SaveMesh(m,name);MeshObject(name,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),mat,parent);
    }
    static void Ring(Vector3 p,float radius,float width,Material mat,Transform parent,float arc=360,float yaw=0)
    {
        var pts=new List<Vector3>();int n=24;
        var vs=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int i=0;i<=n;i++){float a=(yaw+arc*i/n)*Mathf.Deg2Rad;for(int j=0;j<2;j++){float r=radius+(j==0?-width:width)*.5f;vs.Add(p+V(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r));uv.Add(new Vector2(i/(float)n,j));}}
        for(int i=0;i<n;i++){int a=i*2;tr.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
        var m=new Mesh{name="Wear detail"};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();MeshObject("Local bottle ring or wax pool",m,mat,parent);
    }
    static void BarAndStill()
    {
        var back=Group("East bar - fully stocked backbar with oak lips",service);
        for(int i=0;i<3;i++)Ref("Stocked Shelf 1",V(13.70f,F,7.3f+i*2.15f),90,back,.95f);
        Ref("South -17 - Stocked Wall Shelves",V(13.68f,F,13.65f),90,back,.90f);
        var shelf=Group("North wall still-service shelving and grain stores",service);
        Ref("Stocked Shelf 1",V(10.0f,F,20.66f),0,shelf);
        Ref("Stocked Shelf 2",V(12.05f,F,20.66f),0,shelf);
        Prop("barrel-wood-closed",V(13.05f,F,15.40f),.90f,15,service);
        Prop("barrel-wood-closed",V(13.10f,F,16.45f),.86f,-12,service);
        Prop("bucket-wooden-a-fantasy",V(11.48f,F,15.48f),.45f,8,service);
        Prop("broom-old",V(13.76f,F,14.92f),.60f,20,service);
        Prop("bag-standing-farm",V(12.70f,F,20.04f),.55f,20,service);
        Prop("crate-wood-a-short-fantasy",V(11.22f,F,20.18f),.83f,-8,service);
        var still=Group("Decorative copper still - no refill or interaction behaviour",service);
        Vector3 c=V(12.42f,F,18.46f);
        Box("Still oak service plinth",c+V(0,.16f,0),V(1.65f,.32f,1.55f),walnut,still);
        Box("Iron firebox plate",c+V(0,.35f,0),V(1.36f,.08f,1.26f),iron,still);
        var body=Lathe("Z1 Low Poly Copper Boiler",new[]{new Vector2(0,.39f),new Vector2(.45f,.39f),new Vector2(.68f,.60f),new Vector2(.71f,1.20f),new Vector2(.61f,1.43f),new Vector2(.24f,1.78f),new Vector2(.18f,1.82f),new Vector2(.18f,2.03f),new Vector2(0,2.03f)},14);
        SaveMesh(body,"Z1 Low Poly Copper Boiler");var boiler=MeshObject("Hammered copper boiler",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z1 Low Poly Copper Boiler.asset"),copper,still);boiler.transform.position=c;
        foreach(float y in new[]{.62f,1.22f})
        {var band=Lathe("Boiler iron hoop",new[]{new Vector2(.711f,y),new Vector2(.711f,y+.055f)},14);var g=MeshObject("Thin riveted boiler hoop",band,iron,still);g.transform.position=c;}
        for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Box("Small hammered boiler rivet",c+V(Mathf.Cos(a)*.722f,.66f,Mathf.Sin(a)*.722f),V(.035f,.035f,.035f),brass,still);}
        Tube("Z1 Swan Neck Copper Pipe",new[]{c+V(0,2.02f,0),c+V(0,2.43f,0),c+V(-.28f,2.68f,0),c+V(-1.27f,2.68f,.07f),c+V(-1.54f,2.37f,.07f),c+V(-1.54f,2.03f,.07f)},.073f,copper,still);
        Vector3 coil=c+V(-1.54f,1.12f,.07f);var points=new List<Vector3>();
        for(int i=0;i<=96;i++){float a=i*Mathf.PI*2/24;points.Add(coil+V(Mathf.Cos(a)*.35f,i/96f*.93f,Mathf.Sin(a)*.35f));}
        Tube("Z1 Condensing Copper Coil",points,.042f,copper,still);
        Tube("Z1 Condenser Upper Connection",new[]{c+V(-1.54f,2.03f,.07f),coil+V(.35f,.93f,0)},.047f,copper,still);
        Tube("Z1 Condenser Drain",new[]{coil+V(.35f,0,0),coil+V(.64f,0,0),coil+V(.67f,-.30f,-.4f),coil+V(.67f,-.48f,-.4f)},.037f,copper,still);
        Box("Condenser oak support",coil+V(0,-.55f,0),V(.94f,1.09f,.83f),walnut,still);
        Box("Condenser oak rim",coil+V(0,.02f,0),V(1.03f,.10f,.92f),oak,still);
        Prop("bucket-wooden-b-fantasy",V(coil.x+.67f,F,coil.z-.40f),.41f,17,still);
        Prop("bottle-beer-full-summer-camp",V(11.40f,7.56f,13.70f),.22f,22,service);
        Prop("beer-glass-wood-a-fantasy",V(12.64f,7.57f,10.88f),.29f,77,service);
        Lantern(V(13.75f,9.35f,18.58f),90,service,4.0f,6.2f);
        Lantern(V(13.73f,9.20f,8.15f),90,service,3.0f,5.5f);
        Sign("Still house label",V(12.42f,7.35f,17.66f),V(.82f,.36f,.04f),"GREEN WELL\nSMALL BATCH No. 2",0,service,.11f);
        foreach(float z in new[]{6.45f,10.05f,13.95f})
            Prop("stool-wooden",V(11.17f,F,z),.75f,z*6,service);
        foreach(float z in new[]{7.10f,11.70f})
        {Ring(V(12.54f,7.579f,z),.13f,.014f,stain,wear,300,z*10);Prop("bottle-beer-empty-summer-camp",V(12.60f,7.58f,z+.23f),.18f,z*11,service);}
        BakeRecursive(still);
    }
    static void Sign(string name,Vector3 p,Vector3 size,string message,float yaw,Transform parent,float charHeight=.28f)
    {
        var q=Quaternion.Euler(0,yaw,0);var sign=Group(name,parent);
        Box("Fitted timber sign back",p,size,walnut,sign,q);
        Box("Recessed sign face",p+q*V(0,0,-size.z*.55f),V(size.x-.12f,size.y-.10f,.026f),chalk,sign,q);
        var g=Group("Hand lettered house notice",sign).gameObject;g.transform.SetPositionAndRotation(p+q*V(0,0,-size.z*.75f-.023f),q);
        var text=g.AddComponent<TextMesh>();text.text=message;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=64;text.characterSize=charHeight*.13f;
        text.color=new Color(.89f,.79f,.55f);text.lineSpacing=1.12f;
        g.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
    }
    static void Displays()
    {
        var windows=Group("Amber six-pane windows in the existing saloon language",displays);
        foreach(var p in new[]{V(14.02f,8.97f,1.7f),V(14.02f,8.97f,16.4f)})
            Ref("Southwest Six-Pane Window",p,180,windows,.95f);
        Ref("Southwest Six-Pane Window",V(6.2f,8.97f,21.00f),270,windows,.95f);
        Ref("Southwest Six-Pane Window",V(-16.04f,8.97f,6.0f),0,windows,.90f);
        var wall=Group("Deliberate notice and trophy clusters",displays);
        Ref("Wanted notice - 1",V(-10.80f,8.88f,-4.34f),180,wall,.82f);
        Ref("Wanted notice - 2",V(-8.96f,8.87f,-4.34f),0,wall,.74f);
        Sign("House specials",V(13.83f,9.00f,4.77f),V(2.5f,1.86f,.10f),"HOUSE SPECIALS\nOAK AGED ALE\nWARM BREAD & NUTS\nMIND THE STAIRS",90,wall,.25f);
        Sign("Piano lounge wayfinding",V(9.50f,10.15f,-4.22f),V(3.2f,.58f,.12f),"PIANO LOUNGE  /  NEXT ROOM",180,wall,.22f);
        Sign("Upstairs house rules",V(-16.0f,8.98f,12.57f),V(1.62f,1.36f,.10f),"UPSTAIRS AT\nTHE GREEN WELL\nHANG YOUR HAT\nSETTLE YOUR TAB",270,wall,.21f);
        Ref("Bison trophy - west wall",V(-16.00f,9.42f,1.92f),0,wall,.75f);
        Ref("South Antlers and Shotgun",V(-.5f,9.24f,-4.34f),0,wall,.82f);
        Ref("Wagon wheel - southeast wall",V(13.83f,8.57f,-2.3f),0,wall,.76f);
        foreach(var p in new[]{V(-16.0f,9.02f,-2.25f),V(-16.0f,9.02f,9.0f),V(5.9f,9.25f,-4.15f)})
            Lantern(p,p.x<-15?270:180,wall,3.3f,6.0f);
        var storage=Group("Service edge - supplies, swept dirt and personal belongings",displays);
        Prop("crate-wood-a-short-fantasy",V(-14.55f,F,-3.45f),1.12f,5,storage);
        Prop("crate-wood-b-short-fantasy",V(-15.55f,F,-2.99f),.88f,-12,storage);
        Prop("bag-standing-farm",V(-15.01f,F,-2.5f),.61f,31,storage);
        Prop("bucket-wooden-a-fantasy",V(-14.25f,F,-2.86f),.45f,-8,storage);
        Prop("broom-old",V(-15.9f,F,-3.72f),.56f,-13,storage);
        Prop("boot-rain-dirty-a",V(-15.15f,F,14.40f),.34f,72,displays);
        Prop("boot-rain-dirty-b",V(-14.85f,F,14.56f),.33f,87,displays);
        storage.position+=V(0,0,3.30f);
        for(int i=0;i<7;i++)
        {
            Vector3 p=V(-14.7f+i*.07f,F+.012f,-2.01f+(i%3)*.12f);
            Box("Swept perimeter scuff",p,V(.12f+i*.018f,.003f,.014f),stain,wear,Quaternion.Euler(0,17+i*8,0));
        }
        foreach(var p in new[]{V(-5.8f,F+.012f,6f),V(2.4f,F+.012f,3.4f),V(11.15f,F+.012f,10.0f)})
            for(int i=0;i<4;i++)Box("Local chair-foot wear",p+V(i*.16f,0,(i%2)*.23f),V(.13f,.003f,.016f),stain,wear,Quaternion.Euler(0,i*12+16,0));
        BakeRecursive(wear);
    }
    static void Door()
    {
        var progression=Object.FindFirstObjectByType<RoomProgression>();var gate=progression.rooms[0].exitDoor;
        if(!gate)throw new InvalidOperationException("Z1 authoritative gate is missing.");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Saloon Doors/Louvred Oak Saloon Doors.prefab");
        var doors=(GameObject)PrefabUtility.InstantiatePrefab(prefab,SceneManager.GetActiveScene());
        doors.name="Z1 Louvred Oak Saloon Doors - presentation only";doors.transform.SetParent(connector,true);
        doors.transform.position=V(9.5f,F,-4.52f);doors.transform.localScale=V(.84f,.97f,1f);
        Sanitize(doors);
        var presentation=doors.AddComponent<Z1SaloonDoorPresentation>();presentation.authoritativeGate=gate;
        presentation.westLeaf=doors.GetComponentsInChildren<Transform>().First(t=>t.name=="West leaf");
        presentation.eastLeaf=doors.GetComponentsInChildren<Transform>().First(t=>t.name=="East leaf");
        presentation.westLeaf.localPosition=V(-1.88f,0,0);presentation.eastLeaf.localPosition=V(1.88f,0,0);
        presentation.westLeaf.localScale=V(1.065f,1,1);presentation.eastLeaf.localScale=V(1.065f,1,1);
        foreach(var r in gate.GetComponents<Renderer>())r.enabled=false;
        // Existing doorway jamb geometry and all colliders keep their original transforms.
        var frame=gate.transform.parent.GetComponent<Renderer>();if(frame)frame.enabled=false;
        Beam("Flush oak doorway threshold",V(7.89f,F+.012f,-4.52f),V(11.11f,F+.012f,-4.52f),.38f,.035f,oak,connector);
        Lantern(V(7.64f,9.02f,-4.10f),180,connector,2.4f,4.5f);
        Lantern(V(11.36f,9.02f,-4.10f),180,connector,2.4f,4.5f);
        var prefabPath=Art+"/Assemblies/Z1 Gate Driven Saloon Doors.prefab";
        var copy=Object.Instantiate(doors);copy.GetComponent<Z1SaloonDoorPresentation>().authoritativeGate=null;
        PrefabUtility.SaveAsPrefabAsset(copy,prefabPath);Object.DestroyImmediate(copy);created.Add(prefabPath);
        BakeRecursive(connector);
    }

    public static void RefineArchitecture()
    {
        root=GameObject.Find(RootName).transform;
        architecture=root.Find("01 - Fitted wall finishes and stair joinery");
        roof=root.Find("02 - East wing gable, Z1 bay only");
        roofOak=LoadMat(Art+"/Materials/Z1 Roof Board Oak.mat");
        walls=LoadMat(Art+"/Materials/Z1 Warm Horizontal Timber.mat");
        floor=LoadMat(Art+"/Materials/Z1 Worn Deck Oak.mat");
        oak=LoadMat("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        walnut=LoadMat("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        foreach(Transform t in architecture.Cast<Transform>().Where(t=>t.name=="Existing shell visual - Z1 ceiling opened only"||t.name=="Z1 Horizontal Timber Wall Skin"||t.name=="Z1 Oak Wainscot Skin"||t.name=="Z1 Existing Deck Surface Finish").ToArray())Object.DestroyImmediate(t.gameObject);
        FitExistingShell(SceneManager.GetActiveScene());
        RoofBacking();
        foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - chandelier-candle-a-fantasy"))
        {
            t.localScale=Vector3.Scale(t.localScale,V(1,1.68f/BoundsOf(t.gameObject).size.y,1));
            var b=BoundsOf(t.gameObject);t.position+=V(0,10.46f-b.max.y,0);
        }
        foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Iron suspension rod"))
        {
            // The short link joins the existing tie-beam mounting block to the shortened chain.
            t.position=V(t.position.x,10.565f,t.position.z);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
    static void RoofBacking()
    {
        var backing=roof.Find("Solid roof backing behind the readable board seams");
        if(!backing)backing=Group("Solid roof backing behind the readable board seams",roof);
        if(backing.childCount==0)for(int side=-1;side<=1;side+=2)
        {
            float x=RidgeX+side*7.58f;
            Box("Solid oak weather layer",V(x,RoofY(x)+.17f,(Z0+Z1)*.5f),V(15.66f,.09f,Z1-Z0+.30f),roofOak,backing,Quaternion.Euler(0,0,-side*14.29f));
        }
        BakeRecursive(backing);
        if(roof.Find("Solid dark gable boarding"))return;
        var poly=new PolyMesh();
        foreach(float z in new[]{Z0-.07f,Z1+.07f})
        {
            var a=V(-16.26f,10.52f,z);var b=V(RidgeX,Ridge+.12f,z);var c=V(14.18f,10.52f,z);
            poly.Add(new List<Vertex>{new Vertex(a,Vector3.back,Vector2.zero),new Vertex(b,Vector3.back,Vector2.up),new Vertex(c,Vector3.back,Vector2.right)});
        }
        var mesh=poly.Create("Z1 Solid Gable Backing");SaveMesh(mesh,"Z1 Solid Gable Backing");
        MeshObject("Solid dark gable boarding",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z1 Solid Gable Backing.asset"),walnut,roof);
    }
}
#endif
