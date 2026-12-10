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
using Unity.AI.Navigation;
using Object=UnityEngine.Object;

/// <summary>Opens the existing rear deck bay. Stair flights, floor/void geometry and encounter anchors are retained.</summary>
public static class Z1OpenLandingArt
{
    public const string Art="Assets/_Testing/Art/Level 2/Z1 Open Landing";
    public const string RootName="10 - Open stair landing and rear lounge bay";
    const float F=6.327f;
    static Transform root,revision,architecture,nook;
    static Material oak,walnut,trim,iron,walls;
    static Dictionary<string,string> prefabs;
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Static;
    static readonly List<string> assets=new List<string>();
    static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    static object Helper(string name,params object[] args){return typeof(Z1LandingLoungeArt).GetMethod(name,Private).Invoke(null,args);}
    static Transform Group(string name,Transform parent){var g=new GameObject(name);SceneManager.MoveGameObjectToScene(g,SceneManager.GetActiveScene());if(parent)g.transform.SetParent(parent,false);return g.transform;}
    static GameObject MeshObject(string name,Mesh mesh,Material mat,Transform parent){var g=Group(name,parent).gameObject;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;}
    static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,Transform parent,Quaternion? q=null){var g=MeshObject(name,(Mesh)Helper("BevelBox",size),mat,parent);g.transform.SetPositionAndRotation(p,q??Quaternion.identity);return g;}
    static void Beam(string name,Vector3 a,Vector3 b,float width,float depth,Material mat,Transform parent){Box(name,(a+b)*.5f,V(width,depth,Vector3.Distance(a,b)),mat,parent,Quaternion.LookRotation((b-a).normalized,Vector3.up));}
    static Bounds BoundsOf(Transform t){var rr=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!(r is SpriteRenderer)).ToArray();if(rr.Length==0)return new Bounds(t.position,Vector3.zero);var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;}
    static void Ground(Transform t,float height=F){t.position+=V(0,height-BoundsOf(t).min.y,0);}
    static void Centre(Transform t,float x,float z){var b=BoundsOf(t);t.position+=V(x-b.center.x,0,z-b.center.z);}
    static Transform Named(string name){return root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);}
    static void Obstacle(GameObject g){Helper("FurnitureObstacle",g);}
    static GameObject Prop(string name,Vector3 p,float width,float yaw,Transform parent)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[name]),SceneManager.GetActiveScene());Helper("Sanitize",g);g.name="Decor - "+name;g.transform.SetParent(parent,true);g.transform.rotation=Quaternion.Euler(0,yaw,0);var b=BoundsOf(g.transform);g.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);Centre(g.transform,p.x,p.z);Ground(g.transform,p.y);return g;
    }
    static void SaveMesh(Mesh mesh,string name)
    {
        string path=Art+"/Meshes/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.uv2=mesh.uv2;old.uv3=mesh.uv3;old.uv4=mesh.uv4;old.colors32=mesh.colors32;old.tangents=mesh.tangents;old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetTriangles(mesh.GetTriangles(i),i);old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);Object.DestroyImmediate(mesh);}else AssetDatabase.CreateAsset(mesh,path);assets.Add(path);
    }
    static void Bake(Transform parent)
    {
        foreach(var child in parent.Cast<Transform>().ToArray())if(child.childCount>0)Bake(child);
        foreach(var t in parent.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()&&!AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)&&(t.GetComponent<Collider>()||t.GetComponent<NavMeshObstacle>())).ToArray())
        {string savedName=parent.name+" "+t.name+" "+t.position.z.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);SaveMesh(t.GetComponent<MeshFilter>().sharedMesh,savedName);t.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+savedName+".asset");}
        var children=parent.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()&&t.GetComponent<Renderer>()&&!t.GetComponent<TMPro.TMP_Text>()&&!AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)).ToArray();
        foreach(var group in children.GroupBy(t=>t.GetComponent<Renderer>().sharedMaterial))
        {
            var ts=group.ToArray();string name=parent.name+" "+group.Key.name;name=new string(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray());var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(ts.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,transform=parent.worldToLocalMatrix*t.localToWorldMatrix}).ToArray(),true,true);mesh.RecalculateBounds();SaveMesh(mesh,name);MeshObject(group.Key.name+" - fitted joinery",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),group.Key,parent);
            foreach(var t in ts){var m=t.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(t.gameObject);Object.DestroyImmediate(m);}
        }
    }
    [MenuItem("Tools/Hold My Beer/Level 2/Open Z1 Stair Landing")]
    public static void Apply()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new InvalidOperationException("Open Level 2 in Edit mode.");root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;if(root.Find(RootName))throw new InvalidOperationException("Open landing revision already exists.");
        Directory.CreateDirectory(Art+"/Meshes");AssetDatabase.Refresh();oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");trim=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");iron=AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art+"/Materials/Z1 Aged Iron.mat");walls=AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art+"/Materials/Z1 Warm Horizontal Timber.mat");
        prefabs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var guid in AssetDatabase.FindAssets("t:Prefab")){var path=AssetDatabase.GUIDToAssetPath(guid);var n=Path.GetFileNameWithoutExtension(path);if(!prefabs.ContainsKey(n))prefabs.Add(n,path);}
        revision=Group(RootName,root);architecture=Group("01 - Open stair edges and framed rear-bay portal",revision);nook=Group("02 - Accessible landing sitting and coat bay",revision);
        RemoveEnclosure();RestoreRealStairGuards();OpenPortal();PortalJoinery();DressBay();
        Bake(architecture);Bake(nook);FinishOpenSide();OpenHiddenBoundary();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);Directory.CreateDirectory("Captures/Z1/OpenLanding");File.WriteAllLines("Captures/Z1/OpenLanding/created-assets.txt",assets.Distinct().OrderBy(p=>p));Selection.activeGameObject=revision.gameObject;
    }
    static void RemoveEnclosure()
    {
        var enclosure=Named("Solid timber stairwell enclosure - existing collision retained");
        foreach(var filter in enclosure.Cast<Transform>().Select(t=>t.GetComponent<MeshFilter>()).Where(m=>m))
        {
            var renderer=filter.GetComponent<Renderer>();if(renderer.sharedMaterial!=walnut){renderer.enabled=false;continue;}
            var source=filter.sharedMesh;var vs=source.vertices;var ns=source.normals;var uv=source.uv;var tr=source.triangles;var keep=new HashSet<int>();
            for(int i=0;i<vs.Length;i+=48){var b=new Bounds(filter.transform.TransformPoint(vs[i]),Vector3.zero);for(int j=1;j<48;j++)b.Encapsulate(filter.transform.TransformPoint(vs[i+j]));if(b.size.z>25&&b.size.x<.7f&&b.center.y>10.5f)for(int j=0;j<48;j++)keep.Add(i+j);}
            var indices=new List<int>();for(int i=0;i<tr.Length;i+=3)if(keep.Contains(tr[i])&&keep.Contains(tr[i+1])&&keep.Contains(tr[i+2]))indices.AddRange(new[]{tr[i],tr[i+1],tr[i+2]});
            var map=new Dictionary<int,int>();var compactV=new List<Vector3>();var compactN=new List<Vector3>();var compactUV=new List<Vector2>();var compactT=new List<int>();foreach(int index in indices){int j;if(!map.TryGetValue(index,out j)){j=compactV.Count;map.Add(index,j);compactV.Add(vs[index]);compactN.Add(ns[index]);compactUV.Add(uv[index]);}compactT.Add(j);}
            var mesh=new Mesh{name="Z1 Retained Eave Closures",indexFormat=IndexFormat.UInt32};mesh.SetVertices(compactV);mesh.SetNormals(compactN);mesh.SetUVs(0,compactUV);mesh.SetTriangles(compactT,0);mesh.RecalculateBounds();mesh.RecalculateTangents();SaveMesh(mesh,"Z1 Retained Eave Closures");var copy=MeshObject("Eave closures retained without the stair enclosure",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z1 Retained Eave Closures.asset"),walnut,architecture);copy.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);copy.transform.localScale=filter.transform.lossyScale;renderer.enabled=false;
        }
    }
    static string PathBelow(Transform t,Transform parent){string p=t.name;while(t.parent&&t.parent!=parent){t=t.parent;p=t.name+"/"+p;}return p;}
    static void RestoreRealStairGuards()
    {
        var stair=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="North Quarter-Turn Stair");var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        try
        {
            var original=reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="North Quarter-Turn Stair");var states=original.GetComponentsInChildren<Renderer>(true).GroupBy(r=>PathBelow(r.transform,original)).ToDictionary(g=>g.Key,g=>g.First().enabled);
            foreach(var group in stair.GetComponentsInChildren<Transform>(true).Where(t=>new[]{"Deck edge above recess","Deck notch west","Deck notch south","Upper landing west"}.Contains(t.name)))
                foreach(var renderer in group.GetComponentsInChildren<Renderer>(true)){bool enabled;renderer.enabled=states.TryGetValue(PathBelow(renderer.transform,stair),out enabled)?enabled:!renderer.name.Contains("guard collision");}
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
        // These rails border an existing wall/deck, rather than a drop. The portal now opens through that return.
        foreach(var group in stair.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Upper landing outside"||t.name=="Upper landing back"))
        {foreach(var r in group.GetComponentsInChildren<Renderer>(true))r.enabled=false;foreach(var c in group.GetComponentsInChildren<Collider>(true))c.enabled=false;}
    }
    struct Vertex
    {
        public Vector3 p,n;public Vector2 uv;public Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
        public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.uv,b.uv,t));}
    }
    static List<Vertex> Clip(List<Vertex> polygon,Vector4 plane,bool inside)
    {
        var output=new List<Vertex>();if(polygon.Count==0)return output;var normal=new Vector3(plane.x,plane.y,plane.z);var a=polygon[polygon.Count-1];float da=Vector3.Dot(normal,a.p)+plane.w;
        foreach(var b in polygon){float db=Vector3.Dot(normal,b.p)+plane.w;bool ia=inside?da>=0:da<=0,ib=inside?db>=0:db<=0;if(ia!=ib)output.Add(Vertex.Lerp(a,b,da/(da-db)));if(ib)output.Add(b);a=b;da=db;}return output;
    }
    static Mesh CutPortal(MeshFilter source,string name)
    {
        var mesh=source.sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var triangles=mesh.triangles;var v=new List<Vector3>();var n=new List<Vector3>();var u=new List<Vector2>();var tr=new List<int>();
        Action<List<Vertex>> add=poly=>{if(poly.Count<3)return;int start=v.Count;foreach(var a in poly){v.Add(source.transform.InverseTransformPoint(a.p));n.Add(source.transform.InverseTransformDirection(a.n));u.Add(a.uv);}for(int i=1;i<poly.Count-1;i++)if(Vector3.Cross(poly[i].p-poly[0].p,poly[i+1].p-poly[0].p).sqrMagnitude>1e-12f)tr.AddRange(new[]{start,start+i,start+i+1});};
        for(int i=0;i<triangles.Length;i+=3)
        {
            var poly=new List<Vertex>();for(int j=0;j<3;j++){int k=triangles[i+j];poly.Add(new Vertex(source.transform.TransformPoint(vertices[k]),source.transform.TransformDirection(normals[k]),uv.Length>k?uv[k]:Vector2.zero));}
            foreach(var plane in new[]{new Vector4(1,0,0,4.78f),new Vector4(-1,0,0,-3.96f),new Vector4(0,0,1,-18.1f),new Vector4(0,0,-1,20.3f),new Vector4(0,1,0,-6.20f),new Vector4(0,-1,0,9.58f)}){add(Clip(poly,plane,false));poly=Clip(poly,plane,true);}
        }
        var result=new Mesh{name=name,indexFormat=IndexFormat.UInt32};result.SetVertices(v);result.SetNormals(n);result.SetUVs(0,u);result.SetTriangles(tr,0);result.RecalculateBounds();result.RecalculateTangents();return result;
    }
    static GameObject PortalVariant(MeshFilter source,string name,Transform parent)
    {
        SaveMesh(CutPortal(source,name),name);var go=MeshObject(name,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),source.GetComponent<Renderer>().sharedMaterial,parent);go.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);go.transform.localScale=source.transform.lossyScale;source.GetComponent<Renderer>().enabled=false;return go;
    }
    static void OpenPortal()
    {
        var cube=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Interior Walls").Find("Cube").GetComponent<MeshFilter>();var replacement=PortalVariant(cube,"Z1 Return Wall With Open Landing Portal",architecture);replacement.AddComponent<MeshCollider>().sharedMesh=replacement.GetComponent<MeshFilter>().sharedMesh;cube.GetComponent<MeshCollider>().enabled=false;
        PortalVariant(Named("Z1 Horizontal Timber Wall Skin").GetComponent<MeshFilter>(),"Z1 Upper Wall Skin With Open Landing Portal",architecture);PortalVariant(Named("Z1 Oak Wainscot Skin").GetComponent<MeshFilter>(),"Z1 Lower Wall Skin With Open Landing Portal",architecture);
        var link=Group("Walk-through navigation across the inherited wall footprint",architecture).gameObject.AddComponent<NavMeshLink>();link.agentTypeID=0;link.startPoint=V(-5.55f,6.333333f,19.2f);link.endPoint=V(-2.8f,6.333333f,19.2f);link.width=1.6f;link.bidirectional=true;link.area=0;link.autoUpdate=false;link.UpdateLink();
    }
    static void PortalJoinery()
    {
        var frame=Group("Mortised oak passage frame - no gate or trigger",architecture);
        foreach(float z in new[]{18.04f,20.36f})
        {
            var post=Box("Walnut portal jamb",V(-4.34f,(F+9.84f)*.5f,z),V(.52f,9.84f-F,.20f),walnut,frame);Obstacle(post);
            Box("Oak jamb bearing foot",V(-4.34f,F+.12f,z),V(.62f,.24f,.30f),oak,frame);Box("Oak portal capital",V(-4.34f,9.65f,z),V(.62f,.20f,.30f),oak,frame);
            foreach(float x in new[]{-4.615f,-4.065f})Box("Housed portal peg",V(x,9.45f,z),V(.026f,.05f,.05f),trim,frame);
        }
        Box("Load-carrying portal lintel",V(-4.34f,9.72f,19.2f),V(.54f,.28f,2.62f),walnut,frame);Box("Oak lintel cap",V(-4.34f,9.91f,19.2f),V(.62f,.10f,2.72f),oak,frame);
        // A shallow bevelled ramp joins the 6.30 landing and 6.327 finished deck; no stair flight is covered.
        var vs=new[]{V(-4.76f,6.30f,18.16f),V(-4.76f,6.30f,20.24f),V(-3.97f,F,20.24f),V(-3.97f,F,18.16f),V(-4.76f,6.24f,18.16f),V(-4.76f,6.24f,20.24f),V(-3.97f,F-.06f,20.24f),V(-3.97f,F-.06f,18.16f)};
        var tr=new[]{0,1,2,0,2,3,4,7,6,4,6,5,0,4,5,0,5,1,3,2,6,3,6,7,0,3,7,0,7,4,1,5,6,1,6,2};var mesh=new Mesh{name="Z1 Fitted Landing Threshold"};mesh.vertices=vs;mesh.uv=vs.Select(p=>new Vector2(p.x/3,p.z/3)).ToArray();mesh.triangles=tr;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();SaveMesh(mesh,"Z1 Fitted Landing Threshold");var threshold=MeshObject("Oak transition sill - continuous existing floor levels",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z1 Fitted Landing Threshold.asset"),oak,architecture);threshold.AddComponent<MeshCollider>().sharedMesh=threshold.GetComponent<MeshFilter>().sharedMesh;
    }
    static float MinProjection(Transform t,Vector3 normal,Func<Renderer,bool> include=null)
    {
        float min=float.MaxValue;foreach(var filter in t.GetComponentsInChildren<MeshFilter>(true)){var r=filter.GetComponent<Renderer>();if(!r||!r.enabled||(include!=null&&!include(r)))continue;foreach(var v in filter.sharedMesh.vertices)min=Mathf.Min(min,Vector3.Dot(filter.transform.TransformPoint(v),normal));}return min;
    }
    static void FitBack(Transform t,Vector3 normal,Vector3 plane,Func<Renderer,bool> include=null){t.position+=normal*(Vector3.Dot(plane,normal)-MinProjection(t,normal,include));}
    static RaycastHit SouthWall(float x,float y)
    {
        return Physics.RaycastAll(V(x,y,18.0f),Vector3.back,3f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.name=="Z1 Return Wall With Open Landing Portal").OrderBy(h=>h.distance).First();
    }
    static void MoveLantern(Transform fixture,float x)
    {
        fixture.SetParent(nook,true);var lamp=fixture.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - lantern-storm");var b=BoundsOf(lamp);fixture.position+=V(x-b.center.x,8.95f-b.min.y,21.0f-b.center.z);FitBack(fixture,Vector3.back,V(x,9,21.220f),r=>r.sharedMaterial==iron);
    }
    static void NookRails(Transform group,Vector3 a,Vector3 b)
    {
        Beam("Walnut skirting",a+Vector3.up*.11f,b+Vector3.up*.11f,.16f,.20f,walnut,group);Beam("Oak skirting lip",a+Vector3.up*.25f,b+Vector3.up*.25f,.18f,.05f,trim,group);Beam("Walnut chair rail",a+Vector3.up*1.43f,b+Vector3.up*1.43f,.20f,.12f,walnut,group);Beam("Oak chair-rail cap",a+Vector3.up*1.51f,b+Vector3.up*1.51f,.22f,.045f,trim,group);
        int count=Mathf.CeilToInt(Vector3.Distance(a,b)/1.2f);for(int i=0;i<=count;i++){var p=Vector3.Lerp(a,b,i/(float)count);Beam("Oak panel stile",p+Vector3.up*.28f,p+Vector3.up*1.36f,.07f,.08f,trim,group);}
    }
    static void DressBay()
    {
        Physics.SyncTransforms();var trimGroup=Group("Rear bay fitted wainscot and wall posts",nook);
        NookRails(trimGroup,V(-4.10f,F,21.11f),V(3.70f,F,21.11f));var sa=SouthWall(-3.9f,7);var sb=SouthWall(3.4f,7);NookRails(trimGroup,sa.point+sa.normal*.11f+V(0,F-7,0),sb.point+sb.normal*.11f+V(0,F-7,0));
        foreach(float x in new[]{-3.95f,-.50f,3.4f}){Box("North bay bearing post",V(x,8.78f,21.07f),V(.28f,4.906f,.30f),walnut,trimGroup);Box("Oak post head",V(x,11.08f,21.07f),V(.38f,.20f,.38f),oak,trimGroup);}
        foreach(float x in new[]{-3.95f,3.4f}){var h=SouthWall(x,8.6f);Box("South bay wall post",h.point+h.normal*.14f+V(0,.18f,0),V(.28f,4.906f,.28f),walnut,trimGroup,Quaternion.LookRotation(h.normal));}
        var welcome=Named("Landing welcome notice");welcome.SetParent(nook,true);var hit=SouthWall(0,9.1f);var current=BoundsOf(welcome).center;welcome.RotateAround(current,Vector3.up,Quaternion.LookRotation(-hit.normal).eulerAngles.y);Centre(welcome,0,17);welcome.position+=V(0,9.10f-BoundsOf(welcome).center.y,0);FitBack(welcome,hit.normal,hit.point+hit.normal*.018f);
        var sconces=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Fitted wall sconce -15.16835 15.68905"||t.name=="Fitted wall sconce -9.118353 15.68905").ToArray();if(sconces.Length!=2)sconces=root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Fitted wall sconce -15.168")||t.name.StartsWith("Fitted wall sconce -9.118")).ToArray();MoveLantern(sconces[0],-2.7f);MoveLantern(sconces[1],3.0f);
        var northWindow=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - Southwest Six-Pane Window").First(t=>BoundsOf(t).center.z>20&&BoundsOf(t).center.x>4);var window=Object.Instantiate(northWindow.gameObject);SceneManager.MoveGameObjectToScene(window,root.gameObject.scene);Helper("Sanitize",window);window.name="Decor - Rear landing six-pane window";window.transform.SetParent(nook,true);Centre(window.transform,1.6f,BoundsOf(northWindow).center.z);
        var bench=Group("North wall oak settle - clear central passage",nook);var c=V(-1.7f,F,20.47f);Box("Thick oak settle seat",c+V(0,.52f,0),V(3,.14f,.78f),oak,bench);Box("Walnut settle back",V(c.x,7.225f,20.86f),V(3,.85f,.10f),walnut,bench);
        foreach(float x in new[]{-1.37f,1.37f}){Box("Settle arm",c+V(x,.90f,0),V(.12f,.12f,.82f),trim,bench);foreach(float z in new[]{-.27f,.27f})Box("Oak settle leg",c+V(x,.24f,z),V(.14f,.48f,.14f),walnut,bench);}Obstacle(bench.gameObject);
        var cabinet=Prop("cabinet-ground-wood",V(2.25f,F,17.0f),1.65f,1.52f,nook);var wall=SouthWall(2.25f,7);FitBack(cabinet.transform,wall.normal,wall.point+wall.normal*.20f);Obstacle(cabinet);var cb=BoundsOf(cabinet.transform);Prop("jug-milk-metal-a",V(cb.center.x-.43f,cb.max.y,cb.center.z+.08f),.24f,15,nook);Prop("beer-glass-wood-a-fantasy",V(cb.center.x+.30f,cb.max.y,cb.center.z+.10f),.22f,30,nook);var candle=Prop("candle-table-a-lit-fantasy",V(cb.center.x,cb.max.y,cb.center.z+.05f),.20f,0,nook);var light=Group("Warm sideboard candle pool",nook).gameObject;light.transform.position=V(cb.center.x,cb.max.y+.47f,cb.center.z+.05f);var practical=light.AddComponent<Light>();practical.type=LightType.Point;practical.color=new Color(1,.74f,.43f);practical.intensity=1.8f;practical.range=4.5f;practical.shadows=LightShadows.None;var flicker=light.AddComponent<Z1PracticalFlicker>();flicker.practical=practical;flicker.phase=2.7f;
        var coat=Named("Decor - Freestanding Coat Tree");coat.SetParent(nook,true);Centre(coat,-3.20f,17.15f);Ground(coat);if(!coat.GetComponent<Collider>())Obstacle(coat.gameObject);
        var boots=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - boot-rain-dirty-a"||t.name=="Decor - boot-rain-dirty-b").ToArray();for(int i=0;i<boots.Length;i++){boots[i].SetParent(nook,true);Centre(boots[i],-3.55f+i*.36f,17.94f-i*.03f);Ground(boots[i]);}
        var weave=AssetDatabase.LoadAllAssetsAtPath("Assets/_Testing/Art/Saloon Woven Runner.asset").OfType<Material>().First(m=>m.name=="Faded Saloon Weave");var rug=new Mesh{name="Z1 Rear Bay Woven Rug"};rug.vertices=new[]{V(-3.3f,F+.002f,19.25f),V(-3.3f,F+.002f,20.08f),V(.1f,F+.002f,20.08f),V(.1f,F+.002f,19.25f)};rug.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};rug.triangles=new[]{0,1,2,0,2,3};rug.RecalculateNormals();rug.RecalculateTangents();rug.RecalculateBounds();SaveMesh(rug,"Z1 Rear Bay Woven Rug");MeshObject("Faded woven rug by the settle",AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/Z1 Rear Bay Woven Rug.asset"),weave,nook);
    }
    static Mesh SelectChunks(MeshFilter filter,string name,Func<Bounds,bool> keep,Action<Vector3[],int,Bounds> edit=null)
    {
        var old=filter.sharedMesh;var vs=old.vertices;var ns=old.normals;var uv=old.uv;var tr=old.triangles;var selected=new HashSet<int>();
        for(int i=0;i<vs.Length;i+=48){var b=new Bounds(filter.transform.TransformPoint(vs[i]),Vector3.zero);for(int j=1;j<48;j++)b.Encapsulate(filter.transform.TransformPoint(vs[i+j]));if(!keep(b))continue;if(edit!=null)edit(vs,i,b);for(int j=0;j<48;j++)selected.Add(i+j);}
        var map=new Dictionary<int,int>();var v=new List<Vector3>();var n=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
        for(int i=0;i<tr.Length;i+=3){if(!selected.Contains(tr[i])||!selected.Contains(tr[i+1])||!selected.Contains(tr[i+2]))continue;for(int k=0;k<3;k++){int index=tr[i+k],mapped;if(!map.TryGetValue(index,out mapped)){mapped=v.Count;map.Add(index,mapped);v.Add(vs[index]);n.Add(ns[index]);u.Add(uv[index]);}t.Add(mapped);}}
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,u);mesh.SetTriangles(t,0);mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
    }
    public static void FinishOpenSide()
    {
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;revision=root.Find(RootName);architecture=revision.Find("01 - Open stair edges and framed rear-bay portal");nook=revision.Find("02 - Accessible landing sitting and coat bay");if(architecture.Find("Open east connection - low joinery removed"))return;
        var opened=Group("Open east connection - low joinery removed",architecture);var source=Named("Oak panels, chair rails and bearing plates");
        foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
        {
            string name="Z1 Rear Bay Open Side "+filter.GetComponent<Renderer>().sharedMaterial.name;
            var mesh=SelectChunks(filter,name,b=>!(b.center.x>3.70f&&b.center.x<4.25f&&b.center.z>16.0f&&b.center.z<21.2f&&b.max.y<8.5f));SaveMesh(mesh,name);
            var g=MeshObject(name,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset"),filter.GetComponent<Renderer>().sharedMaterial,opened);g.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);g.transform.localScale=filter.transform.lossyScale;filter.GetComponent<Renderer>().enabled=false;
        }
        var bayTrim=nook.Find("Rear bay fitted wainscot and wall posts");
        foreach(var filter in bayTrim.GetComponentsInChildren<MeshFilter>().ToArray())
        {
            string name=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(filter.sharedMesh));
            var mesh=SelectChunks(filter,name,b=>!(Mathf.Abs(b.center.x-3.4f)<.1f&&b.center.z>20.8f&&(b.size.y>4||b.min.y>10)),(v,i,b)=>{
                bool move=Mathf.Abs(b.center.x-3.4f)<.1f&&b.center.z<17&&b.size.y>4;bool extend=b.size.x>7&&b.center.z>20.9f&&b.max.y<8.5f;
                for(int j=0;j<48;j++){var p=filter.transform.TransformPoint(v[i+j]);if(move)p+=V(.45f,0,-.011925f);if(extend&&p.x>3.68f)p.x+=.32f;v[i+j]=filter.transform.InverseTransformPoint(p);}
            });SaveMesh(mesh,name);filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset");
        }
        var dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");var light=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        var post=Box("Fitted arrival corner pilaster",V(-4.55f,(F+11.35f)*.5f,16.08f),V(.20f,11.35f-F,.24f),dark,opened);Obstacle(post);Box("Arrival post bearing capital",V(-4.50f,11.21f,16.08f),V(.36f,.24f,.34f),light,opened);Bake(opened);EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }
    public static void OpenHiddenBoundary()
    {
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;revision=root.Find(RootName);architecture=revision.Find("01 - Open stair edges and framed rear-bay portal");if(architecture.Find("Hidden stair boundary with bidirectional portal opening"))return;
        var collider=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshCollider>(true)).First(c=>c.name=="Plane (1)"&&Mathf.Abs(c.bounds.center.x+4.6f)<.1f&&c.bounds.size.x<.1f);var filter=collider.GetComponent<MeshFilter>();string name="Z1 Hidden Stair Boundary With Portal Opening";SaveMesh(CutPortal(filter,name),name);
        var go=Group("Hidden stair boundary with bidirectional portal opening",architecture).gameObject;go.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);go.transform.localScale=filter.transform.lossyScale;go.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/"+name+".asset");go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;collider.enabled=false;EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }
    // Notice boards were removed by the user. This retained API deliberately never recreates them.
    public static void RestoreStockNotice() { }
}
#endif
