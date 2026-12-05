#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;
using Object=UnityEngine.Object;

/// <summary>Room-two environmental presentation. Original gameplay anchors and shared assets are retained.</summary>
public static class Z2PianoLoungeArt
{
    public const string Art="Assets/_Testing/Art/Level 2/Z2 Piano Lounge";
    public const string RootName="Z2 - Green Well Piano Lounge";
    const float F=6.327f,W=-7.011f,E=14.228f,S=-24.682f,N=-4.727f,RidgeX=-1.04f,Eave=11.36f,Ridge=15.22f;
    static Transform root,architecture,roof,piano,seating,service,displays,connector,wear;
    static Material oak,walnut,trim,walls,floor,roofOak,iron,brass,parchment,ink,stain,wax,chalk;
    static Dictionary<string,GameObject> refs;
    static Dictionary<string,string> prefabs;
    static readonly List<string> created=new List<string>();
    static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Static;
    static object Helper(string name,params object[] args){return typeof(Z1LandingLoungeArt).GetMethod(name,Private).Invoke(null,args);}
    static Transform Group(string name,Transform parent)
    {
        var g=new GameObject(name);SceneManager.MoveGameObjectToScene(g,SceneManager.GetActiveScene());if(parent)g.transform.SetParent(parent,false);return g.transform;
    }
    static GameObject MeshObject(string name,Mesh m,Material mat,Transform parent)
    {var g=Group(name,parent).gameObject;g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;}
    static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,Transform parent,Quaternion? rot=null)
    {var g=MeshObject(name,(Mesh)Helper("BevelBox",size),mat,parent);g.transform.SetPositionAndRotation(p,rot??Quaternion.identity);return g;}
    static void Beam(string name,Vector3 a,Vector3 b,float width,float depth,Material mat,Transform parent)
    {Box(name,(a+b)*.5f,V(width,depth,Vector3.Distance(a,b)),mat,parent,Quaternion.LookRotation((b-a).normalized,Vector3.up));}
    static Bounds BoundsOf(Transform t)
    {
        var rs=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!(r is SpriteRenderer)).ToArray();if(rs.Length==0)return new Bounds(t.position,Vector3.zero);
        var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static void Ground(Transform t,float y=F){t.position+=V(0,y-BoundsOf(t).min.y,0);}
    static void Centre(Transform t,float x,float z){var b=BoundsOf(t);t.position+=V(x-b.center.x,0,z-b.center.z);}
    static void Wall(Transform t,int axis,float plane,bool high){var b=BoundsOf(t);var p=t.position;p[axis]+=plane-(high?b.max[axis]:b.min[axis]);t.position=p;}
    static void Sanitize(GameObject g){Helper("Sanitize",g);}
    static void Obstacle(GameObject g){Helper("FurnitureObstacle",g);}
    static Material Mat(string name){return AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art+"/Materials/"+name+".mat");}
    static Material Solid(string name,Color color)
    {
        string path=Art+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
        m=new Material(oak){name=name};foreach(string key in new[]{"_BaseMap","_MainTex","_BumpMap","_OcclusionMap","_ParallaxMap","_DetailTex"})if(m.HasProperty(key))m.SetTexture(key,null);
        foreach(string key in new[]{"_BaseColor","_Color"})if(m.HasProperty(key))m.SetColor(key,color);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.10f);
        AssetDatabase.CreateAsset(m,path);created.Add(path);return m;
    }
    static void SaveMesh(Mesh mesh,string name)
    {
        string path=Art+"/Meshes/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){existing.Clear();existing.indexFormat=mesh.indexFormat;existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;existing.tangents=mesh.tangents;existing.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)existing.SetTriangles(mesh.GetTriangles(i),i);existing.RecalculateBounds();existing.UploadMeshData(false);EditorUtility.SetDirty(existing);Object.DestroyImmediate(mesh);}
        else AssetDatabase.CreateAsset(mesh,path);created.Add(path);
    }
    static void Bake(Transform parent)
    {
        foreach(var t in parent.Cast<Transform>().ToArray())if(t.childCount>0)Bake(t);
        var children=parent.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()&&t.GetComponent<Renderer>()&&!AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)).ToArray();
        foreach(var group in children.GroupBy(t=>t.GetComponent<Renderer>().sharedMaterial))
        {
            var ts=group.ToArray();var combine=ts.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,transform=parent.worldToLocalMatrix*t.localToWorldMatrix}).ToArray();
            string name=parent.name+" "+group.Key.name;name=new string(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray());
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(combine,true,true);mesh.RecalculateBounds();SaveMesh(mesh,name);
            MeshObject(group.Key.name+" - fitted geometry",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),group.Key,parent);
            foreach(var t in ts){var old=t.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(t.gameObject);Object.DestroyImmediate(old);}
        }
    }
    static GameObject Prop(string name,Vector3 p,float width,float yaw,Transform parent)
    {
        string path;if(!prefabs.TryGetValue(name,out path))throw new InvalidOperationException("Missing prefab "+name);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),SceneManager.GetActiveScene());Sanitize(g);g.name="Decor - "+name;g.transform.SetParent(parent,true);g.transform.rotation=Quaternion.Euler(0,yaw,0);
        var b=BoundsOf(g.transform);g.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);Centre(g.transform,p.x,p.z);Ground(g.transform,p.y);return g;
    }
    static GameObject Ref(string name,Vector3 p,float yaw,Transform parent,float scale=1)
    {
        var source=refs[name];var g=Object.Instantiate(source);SceneManager.MoveGameObjectToScene(g,SceneManager.GetActiveScene());Sanitize(g);g.name="Decor - "+name;g.transform.SetParent(parent,true);g.transform.rotation=Quaternion.Euler(0,yaw,0)*source.transform.rotation;g.transform.localScale=source.transform.lossyScale*scale;g.SetActive(true);Centre(g.transform,p.x,p.z);Ground(g.transform,p.y);return g;
    }
    static Light Practical(string name,Vector3 p,float intensity,float range,Transform parent)
    {
        var g=Group(name,parent).gameObject;g.transform.position=p;var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.74f,.43f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;
        var flicker=g.AddComponent<Z1PracticalFlicker>();flicker.practical=l;flicker.phase=p.x*.73f+p.z*.51f;return l;
    }
    static void Sconce(Vector3 p,float yaw,Transform parent,float intensity=3.4f)
    {
        var q=Quaternion.Euler(0,yaw,0);var fixture=Group("Fitted lantern "+p.x+" "+p.z,parent);
        var lamp=Prop("lantern-storm",p,.30f,yaw,fixture);var back=p+q*V(0,.10f,.18f);
        Box("Backplate",back,V(.13f,.36f,.035f),iron,fixture,q);Beam("Forged bracket",p+q*V(0,.38f,.19f),p+q*V(0,.38f,-.03f),.04f,.04f,iron,fixture);
        Practical("Amber wall pool",p+q*V(0,.22f,-.12f),intensity,6.2f,fixture);
        int axis=Mathf.Abs(p.x-E)<1?0:Mathf.Abs(p.x-W)<1?0:2;bool high=axis==0?p.x>0:p.z>-10;float plane=axis==0?(high?E:W):(high?N:S);
        var plate=fixture.Cast<Transform>().First(t=>t.name=="Backplate");var b=BoundsOf(plate);fixture.position+=axis==0?V(plane-(high?b.max.x:b.min.x),0,0):V(0,0,plane-(high?b.max.z:b.min.z));
    }
    static Transform Sign(string name,Vector3 p,Vector2 size,string text,float yaw,Transform parent,bool paper=false)
    {
        var sign=Group(name,parent);var q=Quaternion.Euler(0,yaw,0);Box("Timber notice backing",p,V(size.x,size.y,.10f),walnut,sign,q);
        Box("Inset notice face",p+q*V(0,0,-.060f),V(size.x-.12f,size.y-.10f,.018f),paper?parchment:chalk,sign,q);
        var go=Group("Set saloon lettering",sign).gameObject;go.transform.SetPositionAndRotation(p+q*V(0,0,-.071f),q);var tmp=go.AddComponent<TextMeshPro>();tmp.font=TMP_Settings.defaultFontAsset;tmp.fontSharedMaterial=Mat("Z1 Depth Tested World Lettering");tmp.text=text;tmp.color=paper?new Color(.18f,.105f,.055f):new Color(.89f,.79f,.55f);tmp.alignment=TextAlignmentOptions.Center;tmp.enableAutoSizing=true;tmp.fontSizeMin=.1f;tmp.fontSizeMax=100;tmp.enableWordWrapping=false;tmp.rectTransform.sizeDelta=V(size.x-(size.x<.5f?.14f:.24f),size.y-(size.y<.3f?.08f:.18f),0);tmp.ForceMeshUpdate(true,true);return sign;
    }

    [MenuItem("Tools/Hold My Beer/Level 2/Build Z2 Piano Lounge")]
    public static void Build()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new InvalidOperationException("Open Level 2 in Edit mode.");
        if(GameObject.Find(RootName))throw new InvalidOperationException("Z2 art already exists; refine it instead of duplicating it.");
        foreach(string dir in new[]{"Meshes","Materials","Assemblies"})Directory.CreateDirectory(Art+"/"+dir);AssetDatabase.Refresh();
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");trim=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        walls=Mat("Z1 Warm Horizontal Timber");floor=Mat("Z1 Worn Deck Oak");roofOak=Mat("Z1 Roof Board Oak");iron=Mat("Z1 Aged Iron");brass=Mat("Z1 Aged Brass");stain=Mat("Z1 Drink Rings and Scuffs");wax=Mat("Z1 Pooled Candle Wax");chalk=Mat("Z1 Specials Chalkboard");
        parchment=Solid("Z2 Aged Sheet Music",new Color(.71f,.61f,.41f));ink=Solid("Z2 Music Ink",new Color(.10f,.065f,.035f));
        prefabs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var guid in AssetDatabase.FindAssets("t:Prefab")){var path=AssetDatabase.GUIDToAssetPath(guid);var n=Path.GetFileNameWithoutExtension(path);if(!prefabs.ContainsKey(n))prefabs.Add(n,path);}
        var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");refs=new Dictionary<string,GameObject>();foreach(var t in reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))if(!refs.ContainsKey(t.name))refs.Add(t.name,t.gameObject);
        try
        {
            root=Group(RootName,null);architecture=Group("01 - Oak room shell and fitted walnut joinery",root);roof=Group("02 - Raised east-wing gable continuation",root);piano=Group("03 - Piano performance corner and musician belongings",root);seating=Group("04 - Listening tables and worn woven rugs",root);service=Group("05 - Service cupboard and refill setting",root);displays=Group("06 - Windows, performance notices and personal details",root);connector=Group("07 - Gate-driven saloon doors to Z3",root);wear=Group("08 - Local wear and candle details",root);
            Shell();Joinery();Roof();PerformanceCorner();ListeningTables();ServiceCorner();WallDisplays();Door();FinishContacts();
            foreach(var group in new[]{architecture,roof,piano,seating,service,displays,connector,wear})Bake(group);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);Directory.CreateDirectory("Captures/Z2");File.WriteAllLines("Captures/Z2/created-assets.txt",created.Distinct().OrderBy(p=>p));Selection.activeGameObject=root.gameObject;
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
    }

    struct Vertex
    {
        public Vector3 p,n;public Vector2 uv;public Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
        public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.uv,b.uv,t));}
    }
    static List<Vertex> Clip(List<Vertex> p,Vector4 plane,bool inside=true)
    {
        var result=new List<Vertex>();if(p.Count==0)return result;var n=new Vector3(plane.x,plane.y,plane.z);var a=p[p.Count-1];float da=Vector3.Dot(n,a.p)+plane.w;
        foreach(var b in p){float db=Vector3.Dot(n,b.p)+plane.w;bool ia=inside?da>=-.000001f:da<=.000001f,ib=inside?db>=-.000001f:db<=.000001f;if(ia!=ib)result.Add(Vertex.Lerp(a,b,da/(da-db)));if(ib)result.Add(b);a=b;da=db;}return result;
    }
    static List<Vertex> Region(List<Vertex> p)
    {foreach(var plane in new[]{new Vector4(1,0,0,7.04f),new Vector4(-1,0,0,14.26f),new Vector4(0,0,1,24.72f),new Vector4(0,0,-1,-4.70f)})p=Clip(p,plane);return p;}
    sealed class Poly
    {
        public List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<int> tr=new List<int>();
        public void Add(List<Vertex> p,Transform local=null,float offset=0,bool worldUV=false,bool lift=false)
        {
            if(p.Count<3)return;int start=v.Count;foreach(var a in p){var q=a.p+a.n*offset;if(lift)q.y+=.78f*Mathf.Clamp01((q.y-7.72f)/(10.596f-7.72f));v.Add(local?local.InverseTransformPoint(q):q);n.Add(local?local.InverseTransformDirection(a.n):a.n);uv.Add(worldUV?(Mathf.Abs(a.n.y)>.6f?new Vector2(q.x/3.8f,q.z/3.8f):new Vector2((Mathf.Abs(a.n.x)>.6f?q.z:q.x)/4f,q.y/3.8f)):a.uv);}for(int i=1;i<p.Count-1;i++)tr.AddRange(new[]{start,start+i,start+i+1});
        }
        public Mesh Create(string name){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateBounds();m.RecalculateTangents();return m;}
    }
    static void SavePoly(Poly p,string name,Material mat,Transform parent)
    {SaveMesh(p.Create(name),name);MeshObject(name,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),mat,parent);}
    static void Shell()
    {
        var scene=SceneManager.GetActiveScene();var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var shell=all.First(t=>t.name=="Exterior Walls").GetComponent<MeshFilter>();var interior=all.First(t=>t.name=="Interior Walls");var upper=new Poly();var lower=new Poly();var deck=new Poly();
        foreach(var filter in new[]{shell}.Concat(interior.GetComponentsInChildren<MeshFilter>()))
        {
            var mesh=filter.sharedMesh;var vs=mesh.vertices;var ns=mesh.normals;var u=mesh.uv;var tr=mesh.triangles;
            for(int i=0;i<tr.Length;i+=3)
            {
                var p=new List<Vertex>();for(int k=0;k<3;k++){int j=tr[i+k];p.Add(new Vertex(filter.transform.TransformPoint(vs[j]),filter.transform.TransformDirection(ns[j]),u.Length>j?u[j]:Vector2.zero));}
                var normal=p[0].n;float y=p.Average(a=>a.p.y);var clipped=Region(p);
                if(normal.y>.7f&&y<6.5f&&y>6.1f)deck.Add(clipped,null,.009f,true);
                if(Mathf.Abs(normal.y)<.3f)
                {
                    // Only faces looking into Z2; the reverse side belongs to later rooms.
                    if(p.All(a=>a.p.x<-7.04f)||p.All(a=>a.p.z>-4.70f))continue;
                    lower.Add(Clip(clipped,new Vector4(0,-1,0,7.72f)),null,.004f,true);
                    upper.Add(Clip(clipped,new Vector4(0,1,0,-7.72f)),null,.004f,true,true);
                }
            }
        }
        SavePoly(upper,"Z2 Warm Boarded Wall Faces",walls,architecture);SavePoly(lower,"Z2 Lower Oak Wall Panels",oak,architecture);SavePoly(deck,"Z2 Finished Oak Deck",floor,architecture);
        // Clone the remainder visual instead of changing Z1's mesh asset or the original floor/shell collider.
        var current=all.First(t=>t.name=="Existing shell visual - Z1 ceiling opened only").GetComponent<MeshFilter>();var remainder=new Poly();var cm=current.sharedMesh;var cv=cm.vertices;var cn=cm.normals;var cu=cm.uv;var ct=cm.triangles;
        for(int i=0;i<ct.Length;i+=3)
        {
            var p=new List<Vertex>();for(int k=0;k<3;k++){int j=ct[i+k];p.Add(new Vertex(current.transform.TransformPoint(cv[j]),current.transform.TransformDirection(cn[j]),cu[j]));}
            if(p.All(a=>a.p.y>10.5f)&&Mathf.Abs(p[0].p.y-p[1].p.y)<.02f&&Mathf.Abs(p[1].p.y-p[2].p.y)<.02f)
            {foreach(var plane in new[]{new Vector4(1,0,0,7.04f),new Vector4(-1,0,0,14.30f),new Vector4(0,0,1,24.73f),new Vector4(0,0,-1,-4.70f)}){remainder.Add(Clip(p,plane,false),current.transform);p=Clip(p,plane);}}
            else remainder.Add(p,current.transform);
        }
        string name="Z2 Ceiling Cutout Shell Remainder";SaveMesh(remainder.Create(name),name);var replacement=MeshObject("Existing shell remainder - Z2 ceiling opened only",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),current.GetComponent<Renderer>().sharedMaterial,architecture);
        replacement.transform.SetPositionAndRotation(current.transform.position,current.transform.rotation);replacement.transform.localScale=current.transform.lossyScale;current.GetComponent<Renderer>().enabled=false;
    }
    static float RoofY(float x){return Ridge-(Ridge-Eave)*Mathf.Abs((x-RidgeX)/15.16f);}
    static void WallRun(Vector3 a,Vector3 b,Transform parent,bool chairRail=true)
    {
        Beam("Walnut skirting",a+Vector3.up*.11f,b+Vector3.up*.11f,.18f,.20f,walnut,parent);Beam("Skirting oak cap",a+Vector3.up*.25f,b+Vector3.up*.25f,.20f,.06f,trim,parent);
        if(chairRail){Beam("Walnut chair rail",a+Vector3.up*1.43f,b+Vector3.up*1.43f,.20f,.12f,walnut,parent);Beam("Chair rail lip",a+Vector3.up*1.51f,b+Vector3.up*1.51f,.22f,.045f,trim,parent);}
        int count=Mathf.CeilToInt(Vector3.Distance(a,b)/1.23f);for(int i=0;i<=count;i++){var p=Vector3.Lerp(a,b,i/(float)count);Beam("Panel stile",p+Vector3.up*.28f,p+Vector3.up*1.36f,.075f,.08f,trim,parent);}
    }
    static void Post(float x,float z,float height,Transform parent)
    {
        Box("Bearing post",V(x,(F+height)*.5f,z),V(.30f,height-F,.30f),walnut,parent);Box("Post foot",V(x,F+.16f,z),V(.38f,.32f,.38f),walnut,parent);Box("Housed post capital",V(x,height-.20f,z),V(.42f,.24f,.42f),oak,parent);
        Box("Iron post strap",V(x,height-.43f,z-.16f),V(.31f,.09f,.025f),iron,parent);
    }
    static void Joinery()
    {
        var lower=Group("Chair rails terminating at piano and recipe alcove",architecture);
        WallRun(V(E-.11f,F,S+.16f),V(E-.11f,F,-19.36f),lower);WallRun(V(E-.11f,F,-16.76f),V(E-.11f,F,N-.16f),lower);
        WallRun(V(W+.11f,F,S+.16f),V(W+.11f,F,-17.40f),lower);WallRun(V(W+.11f,F,-13.63f),V(W+.11f,F,-10.65f),lower);WallRun(V(W+.11f,F,-5.57f),V(W+.11f,F,N-.16f),lower);
        WallRun(V(W+.16f,F,S+.11f),V(E-.16f,F,S+.11f),lower);WallRun(V(W+.16f,F,N-.11f),V(7.76f,F,N-.11f),lower);WallRun(V(11.24f,F,N-.11f),V(E-.16f,F,N-.11f),lower);
        var posts=Group("Supported room bay posts and bearing plates",architecture);
        foreach(float z in new[]{-4.98f,-11.20f,-15.60f,-20.50f,-24.43f})Post(E-.15f,z,Eave,posts);
        foreach(float z in new[]{-4.98f,-11.45f,-13.45f,-17.56f,-24.43f})Post(W+.15f,z,RoofY(W)-.10f,posts);
        foreach(float x in new[]{-6.65f,1.7f,9.3f,13.94f})Post(x,S+.15f,Eave,posts);
        foreach(float x in new[]{-6.65f,1.7f,7.68f,11.32f,13.94f})Post(x,N-.15f,Eave,posts);
        foreach(float x in new[]{W+.15f,E-.15f})Beam("Continuous side bearing plate",V(x,RoofY(x)-.10f,S+.03f),V(x,RoofY(x)-.10f,N-.03f),.32f,.30f,walnut,posts);
        var alcove=Group("Framed recipe alcove - original board retained",architecture);
        foreach(float z in new[]{-10.70f,-5.45f})Box("Recipe pilaster",V(W+.14f,8.60f,z),V(.28f,4.546f,.20f),walnut,alcove);
        Sign("Recipe alcove header",V(W+.07f,10.40f,-8.1f),new Vector2(4.65f,.45f),"KNOW YOUR MIX  /  ENJOY THE MUSIC",270,alcove);
        Sconce(V(W+.25f,8.90f,-11.0f),270,alcove,3.0f);
    }
    static void Roof()
    {
        var boards=Group("Seamed oak underside continuing Z1 ridge",roof);const float pitch=.39f;float start=W-.01f,end=E-.01f;
        for(float xa=start;xa<end;xa+=pitch)
        {
            float xb=Mathf.Min(end,xa+pitch-.012f),x=(xa+xb)*.5f;float angle=x<RidgeX?14.29f:-14.29f;
            for(float za=S-.02f;za<N+.05f;za+=3.67f){float zb=Mathf.Min(N+.05f,za+3.658f);Box("Oak roof board",V(x,RoofY(x)+.07f,(za+zb)*.5f),V(xb-xa,.115f,zb-za),roofOak,boards,Quaternion.Euler(0,0,angle));}
        }
        var backing=new Poly();foreach(int side in new[]{-1,1})
        {
            float a=side<0?W-.05f:RidgeX,b=side<0?RidgeX:E+.02f;var normal=new Vector3(side*.247f,-.969f,0);
            backing.Add(new List<Vertex>{new Vertex(V(a,RoofY(a)+.16f,S-.1f),normal,Vector2.zero),new Vertex(V(b,RoofY(b)+.16f,S-.1f),normal,Vector2.right),new Vertex(V(b,RoofY(b)+.16f,N+.1f),normal,Vector2.one),new Vertex(V(a,RoofY(a)+.16f,N+.1f),normal,Vector2.up)});
        }
        SavePoly(backing,"Z2 Solid Oak Roof Backing",roofOak,roof);
        var trusses=Group("Walnut trusses with housed braces and iron saddles",roof);
        foreach(float z in new[]{-5.03f,-11.20f,-15.60f,-20.50f,-24.40f})
        {
            Beam("West slope principal",V(W+.10f,RoofY(W)-.10f,z),V(RidgeX,Ridge-.12f,z),.29f,.31f,walnut,trusses);Beam("East principal",V(RidgeX,Ridge-.12f,z),V(E-.15f,Eave-.10f,z),.29f,.31f,walnut,trusses);
            Beam("Supported tie beam",V(W+.15f,Eave-.16f,z),V(E-.15f,Eave-.16f,z),.30f,.40f,walnut,trusses);Beam("Central king post",V(RidgeX,Eave-.16f,z),V(RidgeX,Ridge-.12f,z),.26f,.28f,walnut,trusses);
            foreach(int side in new[]{-1,1}){float x=side<0?W+.15f:E-.15f;Beam("Housed knee brace",V(x,Eave-1.20f,z),V(x-side*1.05f,Eave-.25f,z),.18f,.20f,walnut,trusses);Box("Truss iron strap",V(x,Eave-.40f,z-.17f),V(.31f,.11f,.025f),iron,trusses);Box("Oak joint peg",V(x+(side<0?.16f:-.16f),Eave-.55f,z-.18f),V(.05f,.05f,.025f),trim,trusses);}
            Beam("East king strut",V(RidgeX,Eave+.10f,z),V(4.7f,RoofY(4.7f)-.24f,z),.19f,.21f,walnut,trusses);Box("King post saddle",V(RidgeX,Eave-.15f,z),V(.36f,.45f,.35f),iron,trusses);
        }
        foreach(float x in new[]{W+.1f,-3.8f,RidgeX,3.95f,8.95f,E-.16f})Beam("Longitudinal ridge or purlin",V(x,RoofY(x)-.18f,S-.02f),V(x,RoofY(x)-.18f,N+.02f),x==RidgeX?.32f:.19f,x==RidgeX?.38f:.22f,walnut,trusses);
        var ends=Group("Boarded gable ends and raised west partition",roof);
        foreach(float z in new[]{S-.001f,N+.001f})for(float xa=W;xa<E;xa+=.45f)
        {
            float xb=Mathf.Min(E,xa+.44f),x=(xa+xb)*.5f,h=RoofY(x)-11.10f;if(h<=0)continue;Box("Gable oak board",V(x,11.10f+h*.5f,z),V(xb-xa,h,.10f),roofOak,ends);
        }
        Box("Upper west wall boarding",V(W-.002f,(11.10f+RoofY(W))*.5f,(S+N)*.5f),V(.10f,RoofY(W)-11.10f,N-S),walls,ends);
        foreach(float z in new[]{S+.1f,-17.56f,-11.45f,N-.1f})Beam("Upper west wall stud",V(W+.10f,11.10f,z),V(W+.10f,RoofY(W)-.15f,z),.16f,.18f,walnut,ends);
        var hung=Group("Chandeliers seated on roof tie beams",roof);
        foreach(var p in new[]{V(4.7f,9.85f,-11.20f),V(7.0f,9.85f,-20.50f)})
        {
            var fixture=Group("Suspended candle chandelier "+p.z,hung);var g=Prop("chandelier-candle-a-fantasy",p,1.9f,0,fixture);g.transform.localScale=Vector3.Scale(g.transform.localScale,V(1,.52f,1));Ground(g.transform,9.85f);var b=BoundsOf(g.transform);
            Box("Oak hanger bearing block",V(p.x,Eave-.42f,p.z),V(.62f,.16f,.54f),oak,fixture);Beam("Fixed iron suspension",V(p.x,Eave-.50f,p.z),V(p.x,b.max.y,p.z),.04f,.04f,iron,fixture);Practical("Warm listening pool",V(p.x,9.45f,p.z),8.0f,9.5f,fixture);
        }
    }

    static void Sheet(string name,Vector3 p,Quaternion q,float scale,Transform parent)
    {
        var group=Group(name,parent);Action<string,Vector3,Vector3,Material> local=(n,v,s,m)=>Box(n,p+q*(v*scale),s*scale,m,group,q);
        local("Aged music paper",Vector3.zero,V(.28f,.38f,.004f),parchment);
        for(int staff=0;staff<2;staff++)for(int i=0;i<5;i++)local("Five-line stave",V(0,.09f-staff*.18f+i*.010f,-.0025f),V(.22f,.0014f,.0008f),ink);
        for(int i=0;i<12;i++)
        {float x=-.095f+(i%6)*.036f,y=.1f-(i/6)*.18f+((i*3)%5)*.005f;local("Quarter note",V(x,y,-.0032f),V(.010f,.006f,.001f),ink);local("Note stem",V(x+.004f,y+.013f,-.0032f),V(.0014f,.028f,.001f),ink);}
        local("Music title rule",V(0,.159f,-.0025f),V(.13f,.003f,.001f),ink);
    }
    static void PerformanceCorner()
    {
        Sign("Green Well live performance header",V(E-.052f,9.63f,-18.06f),new Vector2(3.65f,.68f),"THE GREEN WELL\nEVENING PIANO",90,piano);
        Sconce(V(E-.25f,8.95f,-16.02f),90,piano,4.2f);Sconce(V(E-.25f,8.95f,-20.08f),90,piano,4.2f);
        // The piano, seat, occupant and performer anchor are never reparented or moved.
        Prop("mason-jar-4july",V(13.84f,8.296f,-17.30f),.23f,5,piano);
        var tip=Sign("Small piano tip notice",V(13.60f,8.414f,-17.30f),new Vector2(.28f,.18f),"TIPS",90,piano,true);
        Box("Tip notice foot",V(13.68f,8.31f,-17.30f),V(.20f,.028f,.29f),walnut,piano);
        var candle=Prop("candle-table-a-lit-fantasy",V(13.85f,8.296f,-18.85f),.22f,7,piano);Practical("Piano candle pool",V(13.70f,8.78f,-18.85f),2.4f,4.2f,piano);
        // A small score rests on a fitted music ledge, clear of the pianist's hands and keys.
        Box("Oak music-rest lip",V(13.475f,7.737f,-18.06f),V(.16f,.024f,.82f),oak,piano);
        Box("Fitted score backing",V(13.516f,7.949f,-18.06f),V(.012f,.40f,.82f),walnut,piano);
        foreach(float z in new[]{-18.25f,-17.88f})Sheet("Score on existing piano "+z,V(13.508f,7.939f,z),Quaternion.Euler(0,90,0),1.0f,piano);
        var stand=Group("Companion music stand - clear of pianist",piano);var c=V(12.65f,F,-16.0f);
        Box("Music stand stem",c+V(0,.64f,0),V(.065f,1.28f,.065f),walnut,stand);foreach(float a in new[]{30f,150f,270f}){float r=a*Mathf.Deg2Rad;Beam("Splayed stand foot",c+V(0,.08f,0),c+V(Mathf.Cos(r)*.34f,.025f,Mathf.Sin(r)*.34f),.055f,.05f,walnut,stand);}
        Box("Supported music desk",c+V(0,1.43f,0),V(.64f,.47f,.045f),walnut,stand,Quaternion.Euler(0,90,0));Box("Music desk bottom ledge",c+V(-.04f,1.21f,0),V(.13f,.035f,.66f),oak,stand);
        Sheet("Stand score",c+V(-.027f,1.43f,0),Quaternion.Euler(0,90,0),1.08f,stand);Obstacle(stand.gameObject);
        var rug=Ref("Saloon Woven Runner",V(10.0f,F+.003f,-18.05f),0,piano,.78f);var rb=BoundsOf(rug.transform);rug.transform.localScale=Vector3.Scale(rug.transform.localScale,V(2.7f/rb.size.x,1,3.85f/rb.size.z));Centre(rug.transform,10,-18.05f);Ground(rug.transform,F+.003f);
        var chest=Prop("chest-wooden-round-small-fantasy",V(13.42f,F,-19.80f),.95f,270,piano);Wall(chest.transform,0,E-.23f,true);Obstacle(chest);
        var cb=BoundsOf(chest.transform);Prop("book-fantasy-a",V(cb.center.x,cb.max.y,cb.center.z),.38f,90,piano);
    }
    static float TableTop(Transform table,float x,float z)
    {
        var filters=table.GetComponentsInChildren<MeshFilter>();float best=F;foreach(var mf in filters)
        {
            var mc=mf.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;RaycastHit hit;if(mc.Raycast(new Ray(V(x,15,z),Vector3.down),out hit,20))best=Mathf.Max(best,hit.point.y);Object.DestroyImmediate(mc);
        }
        return best;
    }
    static void TableGroup(string name,Vector3 c,float width,Vector3 a,Vector3 b,int seed)
    {
        var group=Group(name,seating);var table=Prop(seed%2==0?"table-round-a-fantasy":"table-round-b-fantasy",V(c.x,F,c.z),width,seed*7,group);Obstacle(table);float top=TableTop(table.transform,c.x,c.z);
        foreach(var seat in new[]{a,b}){float yaw=Quaternion.LookRotation((V(c.x,0,c.z)-V(seat.x,0,seat.z)).normalized).eulerAngles.y+180;var chair=Prop("chair-folding-a-fantasy",V(seat.x,F,seat.z),.68f,yaw+(seed%2==0?-6:7),group);Obstacle(chair);}
        foreach(var p in new[]{c+V(-.34f,0,-.12f),c+V(.31f,0,.11f)})Prop("beer-glass-wood-a-fantasy",V(p.x,top,p.z),.21f,seed*17,group);
        Prop("bottle-beer-empty-summer-camp",V(c.x+.08f,top,c.z+.36f),.17f,seed*13,group);
        var candle=Prop("candle-table-a-lit-fantasy",V(c.x-.11f,top,c.z+.09f),.18f,0,group);Practical("Table candle pool "+seed,V(c.x-.11f,top+.48f,c.z+.09f),1.7f,3.7f,group);
        Prop("bread-bowl",V(c.x+.27f,top,c.z-.30f),.28f,seed*11,group);
        for(int i=0;i<4;i++)Box("Crumb",V(c.x+.2f+i*.018f,top+.0015f,c.z-.10f+(i%2)*.024f),V(.009f,.003f,.012f),parchment,group);
        Box("Small pooled candle wax",V(c.x-.09f,top+.001f,c.z+.08f),V(.11f,.002f,.10f),wax,wear);
        for(int i=0;i<3;i++)Box("Local chair foot scuff",V(a.x+i*.14f,F+.001f,a.z),V(.12f,.002f,.015f),stain,wear,Quaternion.Euler(0,seed*11+i*15,0));
    }
    static void ListeningTables()
    {
        TableGroup("North listening pair - clear recipe approach",V(-2.2f,0,-10.35f),1.78f,V(-3.65f,0,-10.35f),V(-2.10f,0,-11.80f),2);
        TableGroup("Central listening pair with an empty chair",V(6.0f,0,-11.70f),1.85f,V(4.48f,0,-11.52f),V(6.20f,0,-13.22f),3);
        TableGroup("South listening pair facing the piano",V(5.45f,0,-20.55f),1.78f,V(3.95f,0,-20.55f),V(5.65f,0,-22.05f),4);
        var bench=Group("South wall oak settle with musician satchel",seating);Vector3 c=V(-2.0f,F,S+.62f);
        Box("Settle oak seat",c+V(0,.52f,0),V(2.35f,.14f,.70f),oak,bench);Box("Settle back",c+V(0,.90f,-.35f),V(2.35f,1.36f,.10f),walnut,bench);
        foreach(float x in new[]{-1.08f,1.08f}){Box("Settle arm",c+V(x,.89f,0),V(.12f,.11f,.78f),trim,bench);foreach(float z in new[]{-.24f,.24f})Box("Settle foot",c+V(x,.24f,z),V(.13f,.48f,.13f),walnut,bench);}Obstacle(bench.gameObject);
        Prop("haversack-closed",V(c.x-.60f,F+.59f,c.z+.06f),.40f,12,seating);
        var coat=Ref("Freestanding Coat Tree",V(13.0f,F,-22.95f),25,displays,.86f);Ground(coat.transform);
        var runner=Ref("Saloon Woven Runner",V(3.0f,F+.003f,-6.50f),90,seating,.61f);Ground(runner.transform,F+.003f);
    }
    static void ServiceCorner()
    {
        var cupboard=Prop("cabinet-ground-wood",V(W+.6f,F,-18.95f),1.75f,90,service);Wall(cupboard.transform,0,W+.221f,false);Obstacle(cupboard);var cb=BoundsOf(cupboard.transform);
        Prop("jug-milk-metal-a",V(cb.center.x+.10f,cb.max.y,-19.35f),.26f,25,service);Prop("basket-bread-braided-fantasy",V(cb.center.x+.09f,cb.max.y,-18.85f),.43f,65,service);Prop("beer-glass-wood-a-fantasy",V(cb.center.x+.05f,cb.max.y,-18.35f),.22f,8,service);
        Sign("Service cupboard notice",V(W+.052f,8.72f,-18.95f),new Vector2(1.65f,.65f),"A DRINK AND A SONG\nSETTLE IN",270,service);
        var shelf=Group("Supported clean-mug shelf",service);var bearings=Group("Housed wall bearings - clean mugs",shelf);Box("Oak shelf board",V(W+.24f,8.02f,-18.95f),V(.48f,.08f,1.70f),oak,shelf);foreach(float z in new[]{-19.60f,-18.30f}){Beam("Housed shelf corbel",V(W+.0375f,7.72f,z),V(W+.36f,7.97f,z),.075f,.08f,walnut,shelf);Box("Shelf wall bearing block",V(W+.04f,7.80f,z),V(.08f,.26f,.09f),walnut,bearings);}
        foreach(float z in new[]{-19.45f,-18.95f,-18.45f})Prop("beer-glass-wood-a-fantasy",V(W+.31f,8.06f,z),.20f,80,shelf);
        var source=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BeerSource>(true)).First(b=>b.name=="Barrel Right");var sb=BoundsOf(source.transform);float h=sb.min.y-F;
        Box("Refill stand bearing plinth",V(sb.center.x,F+h*.5f,sb.center.z),V(sb.size.x+.09f,h,sb.size.z+.09f),oak,service);
        var reference=refs["Warm Tap Accent - Barrel Centre"];var accent=Object.Instantiate(reference);SceneManager.MoveGameObjectToScene(accent,SceneManager.GetActiveScene());accent.name="Z2 Barrel Refill Accent - matched to Level 1";accent.transform.SetParent(service,true);accent.transform.position=source.transform.position+V(.66f,2.92f,.17f);accent.SetActive(true);
        Sign("House-stock refill notice",V(W+.052f,8.85f,-21.82f),new Vector2(1.63f,.48f),"GREEN WELL / HOUSE ALE",270,service);
        var broom=Ref("broom-farm",V(W+.5f,F,-12.45f),95,service,1);Wall(broom.transform,0,W+.225f,false);Ground(broom.transform);
        var bucket=Prop("bucket-wooden-a-fantasy",V(W+.78f,F,-11.95f),.39f,4,service);
    }
    static void Window(Vector3 c,float yaw,float width,Transform parent)
    {
        var g=Ref("Southwest Six-Pane Window",c,yaw,parent,width/2.16f);var b=BoundsOf(g.transform);g.transform.position+=V(0,9.35f-b.center.y,0);
        if(c.x>13)Wall(g.transform,0,E,true);else Wall(g.transform,2,S,false);
    }
    static void WallDisplays()
    {
        Window(V(E-.1f,9.35f,-7.75f),180,1.80f,displays);Window(V(E-.1f,9.35f,-22.6f),180,1.80f,displays);Window(V(-2.8f,9.35f,S+.1f),90,1.80f,displays);Window(V(6.1f,9.35f,S+.1f),90,1.80f,displays);
        Sign("Piano room welcome",V(4.4f,9.52f,N-.052f),new Vector2(3.25f,.88f),"THE GREEN WELL\nPIANO LOUNGE",0,displays);
        Sign("Tonight's performance bill",V(11.50f,9.32f,S+.052f),new Vector2(1.65f,1.68f),"TONIGHT\nRAGTIME & REQUESTS\nFROM DUSK TILL LATE\nTIPS WELCOME",180,displays,true);
        Sign("Musician house rules",V(W+.052f,9.15f,-12.45f),new Vector2(1.58f,1.14f),"A WORD TO PATRONS\nKEEP YOUR DRINKS\nOFF THE KEYS",270,displays,true);
        Sign("Next room wayfinding",V(W+.098f,11.80f,-15.514f),new Vector2(3.15f,.50f),"GAMBLING HALL  /  NEXT ROOM",270,displays);
        Ref("Wanted notice - 1",V(-3.4f,8.65f,N-.06f),180,displays,.73f);var wanted=displays.Cast<Transform>().First(t=>t.name=="Decor - Wanted notice - 1");Wall(wanted,2,N,true);
        foreach(var p in new[]{V(E-.26f,8.95f,-12.95f),V(13.15f,8.95f,S+.26f),V(-5.4f,8.95f,S+.26f),V(6.8f,8.95f,N-.26f),V(-.8f,8.95f,N-.26f)})Sconce(p,p.x>13.9f?90:p.z<-24?180:0,displays);
        Prop("boot-rain-dirty-a",V(12.55f,F,-23.65f),.29f,35,displays);Prop("boot-rain-dirty-b",V(12.95f,F,-24.00f),.29f,27,displays);
    }
    static void Door()
    {
        var rp=Object.FindFirstObjectByType<RoomProgression>();var gate=rp.rooms[1].exitDoor;
        var doors=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Saloon Doors/Louvred Oak Saloon Doors.prefab"),SceneManager.GetActiveScene());Sanitize(doors);doors.name="Z2 Louvred Oak Saloon Doors - gate presentation";doors.transform.SetParent(connector,true);doors.transform.SetPositionAndRotation(V(-7.12f,F,-15.514f),Quaternion.Euler(0,90,0));doors.transform.localScale=V(.87f,.97f,1);
        var adapter=doors.AddComponent<Z1SaloonDoorPresentation>();adapter.authoritativeGate=gate;adapter.westLeaf=doors.GetComponentsInChildren<Transform>().First(t=>t.name=="West leaf");adapter.eastLeaf=doors.GetComponentsInChildren<Transform>().First(t=>t.name=="East leaf");adapter.westLeaf.localPosition=V(-1.88f,0,0);adapter.eastLeaf.localPosition=V(1.88f,0,0);adapter.westLeaf.localScale=V(1.065f,1,1);adapter.eastLeaf.localScale=V(1.065f,1,1);
        foreach(var r in gate.GetComponents<Renderer>())r.enabled=false;var frame=gate.transform.parent.GetComponent<Renderer>();if(frame)frame.enabled=false;
        Box("Fitted oak doorway threshold",V(-7.12f,F+.012f,-15.514f),V(.36f,.024f,3.27f),oak,connector);
        var copy=Object.Instantiate(doors);copy.GetComponent<Z1SaloonDoorPresentation>().authoritativeGate=null;string path=Art+"/Assemblies/Z2 Gate Driven Saloon Doors.prefab";PrefabUtility.SaveAsPrefabAsset(copy,path);Object.DestroyImmediate(copy);created.Add(path);FinishDoorHead();
    }
    static void FitRug(Transform rug,Vector3 centre,float width,float depth,string name)
    {
        var b=BoundsOf(rug);int count=0;
        foreach(var filter in rug.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=Object.Instantiate(filter.sharedMesh);var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=filter.transform.TransformPoint(vertices[i]);p=V(centre.x+(p.x-b.center.x)*width/b.size.x,F+.002f+(p.y-b.min.y)*.006f/Mathf.Max(.0001f,b.size.y),centre.z+(p.z-b.center.z)*depth/b.size.z);vertices[i]=filter.transform.InverseTransformPoint(p);
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();string meshName=name+" "+count++;SaveMesh(mesh,meshName);filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+meshName+".asset");
        }
    }
    public static void FinishContacts()
    {
        root=GameObject.Find(RootName).transform;
        foreach(var rug in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - Saloon Woven Runner"))
        {bool stage=rug.parent.name.StartsWith("03");FitRug(rug,stage?V(10,F,-18.05f):V(9.5f,F,-7.4f),stage?2.7f:1.6f,stage?3.85f:4.4f,stage?"Z2 Piano Woven Rug":"Z2 Arrival Woven Runner");}
        var broom=root.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - broom-farm");
        var points=broom.GetComponentsInChildren<MeshFilter>().SelectMany(m=>m.sharedMesh.vertices.Select(v=>m.transform.TransformPoint(v))).ToArray();float lo=points.Min(p=>p.y),hi=points.Max(p=>p.y);
        var top=points.Where(p=>p.y>hi-.12f).Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count(p=>p.y>hi-.12f);var bottom=points.Where(p=>p.y<lo+.12f).Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count(p=>p.y<lo+.12f);var lean=top-bottom;lean.y=0;
        if(lean.sqrMagnitude>.0001f)broom.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(lean,Vector3.left,Vector3.up),Vector3.up)*broom.rotation;
        Centre(broom,BoundsOf(broom).center.x,-12.45f);Ground(broom);Wall(broom,0,W+.221f,false);
        var boot=root.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - boot-rain-dirty-b");Centre(boot,12.95f,-24);Ground(boot);
        FitChandelierChains();FitTabletopProps();FitShelfBacking();FitListeningChairs();CloseGableSeams();FitTipLettering();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }
    static void FitChandelierChains()
    {
        foreach(var fixture in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Suspended candle chandelier ")))
        {
            var prop=fixture.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - chandelier-candle-a-fantasy");float high=BoundsOf(prop).max.y;
            foreach(var filter in prop.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=Object.Instantiate(filter.sharedMesh);var vs=mesh.vertices;
                for(int i=0;i<vs.Length;i++){var p=filter.transform.TransformPoint(vs[i]);if(p.y>10.2f)p.y=10.2f+(p.y-10.2f)*.64f/(high-10.2f);vs[i]=filter.transform.InverseTransformPoint(p);}
                mesh.vertices=vs;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();string name="Z2 Shortened Chandelier "+fixture.name;SaveMesh(mesh,name);filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset");
            }
            foreach(var filter in fixture.GetComponentsInChildren<MeshFilter>().Where(m=>!m.transform.IsChildOf(prop)&&m.GetComponent<Renderer>().sharedMaterial.name=="Z1 Aged Iron"))
            {
                var mesh=Object.Instantiate(filter.sharedMesh);var vs=mesh.vertices;float lo=vs.Min(v=>filter.transform.TransformPoint(v).y),hi=vs.Max(v=>filter.transform.TransformPoint(v).y);
                for(int i=0;i<vs.Length;i++){var p=filter.transform.TransformPoint(vs[i]);p.y=10.84f+(p.y-lo)*.02f/(hi-lo);vs[i]=filter.transform.InverseTransformPoint(p);}
                mesh.vertices=vs;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();string name="Z2 Chandelier Clevis "+fixture.name;SaveMesh(mesh,name);filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset");
            }
        }
    }
    static void FitTabletopProps()
    {
        foreach(var group in root.Find("04 - Listening tables and worn woven rugs").Cast<Transform>().Where(t=>t.name.Contains("pair")))
        {
            var table=group.Cast<Transform>().First(t=>t.name.Contains("Decor - table-round"));
            foreach(var prop in group.Cast<Transform>().Where(t=>t.name.StartsWith("Decor -")&&!t.name.Contains("table-round")&&!t.name.Contains("chair")))
            {var b=BoundsOf(prop);Ground(prop,TableTop(table,b.center.x,b.center.z));}
        }
    }
    static void FitShelfBacking()
    {
        var shelf=root.GetComponentsInChildren<Transform>().First(t=>t.name=="Supported clean-mug shelf");
        foreach(var filter in shelf.GetComponentsInChildren<MeshFilter>().Where(m=>m.GetComponent<Renderer>().sharedMaterial.name=="Counter Polished Oak"))
        {
            var mesh=filter.sharedMesh;var vs=mesh.vertices;float delta=W-vs.Min(v=>filter.transform.TransformPoint(v).x);
            for(int i=0;i<vs.Length;i++){var p=filter.transform.TransformPoint(vs[i]);p.x+=delta;vs[i]=filter.transform.InverseTransformPoint(p);}mesh.vertices=vs;mesh.RecalculateBounds();mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);
        }
        if(!shelf.Find("Housed wall bearings - clean mugs"))
        {
            var bearings=Group("Housed wall bearings - clean mugs",shelf);var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
            foreach(float z in new[]{-19.60f,-18.30f})Box("Shelf wall bearing block",V(W+.04f,7.80f,z),V(.08f,.26f,.09f),material,bearings);Bake(bearings);
        }
    }
    static void FitListeningChairs()
    {
        var old=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - chair-folding-a-fantasy").ToArray();if(old.Length==0)return;
        var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        try
        {
            var source=reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="T4 Chair 1");int index=0;
            foreach(var previous in old)
            {
                var b=BoundsOf(previous);var table=previous.parent.Cast<Transform>().First(t=>t.name.Contains("Decor - table-round"));var tb=BoundsOf(table);
                var copy=Object.Instantiate(source.gameObject);SceneManager.MoveGameObjectToScene(copy,SceneManager.GetActiveScene());Sanitize(copy);copy.name="Decor - Level 1 oak listening chair";copy.transform.SetParent(previous.parent,true);copy.transform.localScale=source.lossyScale*.82f;
                float yaw=Quaternion.LookRotation(V(tb.center.x-b.center.x,0,tb.center.z-b.center.z)).eulerAngles.y+(index++%2==0?-6:7);copy.transform.rotation=Quaternion.Euler(0,yaw,0);Centre(copy.transform,b.center.x,b.center.z);Ground(copy.transform);Obstacle(copy);Object.DestroyImmediate(previous.gameObject);
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
    }
    static void CloseGableSeams()
    {
        var roofGroup=root.Find("02 - Raised east-wing gable continuation");if(roofGroup.Find("Z2 Solid Gable End Backing"))return;var poly=new Poly();
        foreach(float z in new[]{S-.061f,N+.061f})
        {
            var normal=z<-20?Vector3.forward:Vector3.back;
            var face=new List<Vertex>{new Vertex(V(W-.02f,11.02f,z),normal,Vector2.zero),new Vertex(V(E+.02f,11.02f,z),normal,Vector2.right),new Vertex(V(E+.02f,RoofY(E)+.14f,z),normal,Vector2.one),new Vertex(V(RidgeX,Ridge+.14f,z),normal,Vector2.up),new Vertex(V(W-.02f,RoofY(W)+.14f,z),normal,Vector2.up)};
            if(z>-20)face.Reverse();poly.Add(face,null,0,true);
        }
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");SavePoly(poly,"Z2 Solid Gable End Backing",material,roofGroup);
    }
    static void FitTipLettering()
    {
        var sign=root.GetComponentsInChildren<Transform>().First(t=>t.name=="Small piano tip notice");
        var filter=sign.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m=>m.GetComponent<Renderer>().sharedMaterial.name=="Z1 Depth Tested World Lettering");if(!filter)return;
        var bounds=filter.GetComponent<Renderer>().bounds;float scale=Mathf.Min(.115f/Mathf.Max(.00001f,bounds.size.z),.08f/Mathf.Max(.00001f,bounds.size.y));
        var mesh=Object.Instantiate(filter.sharedMesh);var vertices=mesh.vertices;
        for(int i=0;i<vertices.Length;i++){var p=filter.transform.TransformPoint(vertices[i]);p=V(p.x,bounds.center.y+(p.y-bounds.center.y)*scale,bounds.center.z+(p.z-bounds.center.z)*scale);vertices[i]=filter.transform.InverseTransformPoint(p);}
        mesh.vertices=vertices;mesh.RecalculateBounds();SaveMesh(mesh,"Z2 Piano Tip Lettering");filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z2 Piano Tip Lettering.asset");
    }
    public static void FinishDoorHead()
    {
        root=GameObject.Find(RootName).transform;var connector=root.Find("07 - Gate-driven saloon doors to Z3");if(connector.Find("Fitted doorway head to raised west partition"))return;
        var head=Group("Fitted doorway head to raised west partition",connector);var boards=Mat("Z1 Warm Horizontal Timber");var dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        Box("Solid boarded door spandrel",V(W-.022f,10.79f,-15.514f),V(.14f,.72f,3.70f),boards,head);
        Box("Walnut spandrel cap",V(W+.025f,11.10f,-15.514f),V(.22f,.12f,3.78f),dark,head);Bake(head);
    }
}
#endif
