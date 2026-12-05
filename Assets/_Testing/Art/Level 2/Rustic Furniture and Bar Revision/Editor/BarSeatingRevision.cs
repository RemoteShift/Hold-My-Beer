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
using Object = UnityEngine.Object;

/// <summary>Scene-local art construction. No gameplay scripts or shared assets are rewritten.</summary>
public static class BarSeatingRevision
{
    public const string Art = "Assets/_Testing/Art/Level 2/Rustic Furniture and Bar Revision";
    public const string RootName = "Level 2 - Grounded doors, working bars and rustic seating";
    const float Floor = 6.327f;
    static Transform root, doorJoinery, furniture, navigation;
    static Material oak, walnut, iron, chairOak, exposedOak, fadedPaint;
    static readonly List<string> assets = new List<string>();
    static readonly List<object> placement = new List<object>();
    static readonly List<object> hingeReport = new List<object>();
    static readonly List<object> barReport = new List<object>();
    static Vector3 V(float x,float y,float z) { return new Vector3(x,y,z); }
    static float[] Vec(Vector3 p) { return new[] {p.x,p.y,p.z}; }
    static string PathOf(Transform t) { return t.parent ? PathOf(t.parent)+"/"+t.name : t.name; }
    static Transform[] All() { return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray(); }
    static Transform Group(string name,Transform parent)
    { var g=new GameObject(name);g.transform.SetParent(parent,true);return g.transform; }
    static Bounds BoundsOf(Transform t)
    {
        var rr=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!(r is SpriteRenderer)).ToArray();
        if(rr.Length==0)return new Bounds(t.position,Vector3.zero);
        var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static Bounds MeshBounds(Transform t)
    {
        var points=t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh).SelectMany(f=>f.sharedMesh.vertices.Select(p=>f.transform.TransformPoint(p))).ToArray();
        if(points.Length==0)throw new Exception("No geometry: "+t.name);
        var b=new Bounds(points[0],Vector3.zero);foreach(var p in points.Skip(1))b.Encapsulate(p);return b;
    }
    static void EnsureFolder(string path)
    { if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');EnsureFolder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1)); }
    static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Art+"/Meshes/"+name+".asset";mesh.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
        AssetDatabase.SaveAssetIfDirty(mesh);assets.Add(path);return mesh;
    }
    static Material Variant(Material source,string name,Color? tint=null)
    {
        string path=Art+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(source){name=name};AssetDatabase.CreateAsset(mat,path);}
        if(tint.HasValue)foreach(string key in new[]{"_BaseColor","_Color"})if(mat.HasProperty(key))mat.SetColor(key,tint.Value);
        foreach(string key in new[]{"_Smoothness","_Glossiness"})if(mat.HasProperty(key))mat.SetFloat(key,.12f);
        if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0);
        AssetDatabase.SaveAssetIfDirty(mat);assets.Add(path);return mat;
    }
    static GameObject MeshObject(string name,Mesh mesh,Material material,Transform parent)
    { var t=Group(name,parent);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;return t.gameObject; }
    static void Box(string name,Vector3 p,Vector3 size,Material material,Transform parent,Quaternion? rotation=null)
    {
        var mesh=(Mesh)typeof(Z1LandingLoungeArt).GetMethod("BevelBox",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{size});
        var g=MeshObject(name,mesh,material,parent);g.transform.SetPositionAndRotation(p,rotation??Quaternion.identity);
    }
    static void Beam(string name,Vector3 a,Vector3 b,float width,float height,Material mat,Transform parent)
    { Box(name,(a+b)*.5f,V(width,height,Vector3.Distance(a,b)),mat,parent,Quaternion.LookRotation(b-a)); }
    static Mesh Turned(Vector3 start,Vector3 end,float radius,bool leg)
    {
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
        var profile=leg?new[]{V(0,1,0),V(.07f,1.10f,0),V(.20f,.78f,0),V(.54f,.85f,0),V(.71f,1.16f,0),V(.78f,.85f,0),V(1,.91f,0)}:new[]{V(0,1,0),V(.12f,.82f,0),V(.40f,.78f,0),V(.52f,1.12f,0),V(.62f,.78f,0),V(.9f,.82f,0),V(1,1,0)};
        var axis=(end-start).normalized;var q=Quaternion.FromToRotation(Vector3.up,axis);float length=Vector3.Distance(start,end);const int sides=8;
        for(int row=0;row<profile.Length;row++)for(int i=0;i<=sides;i++){
            float angle=i*Mathf.PI*2/sides;var p=start+axis*(profile[row].x*length)+q*V(Mathf.Cos(angle)*radius*profile[row].y,0,Mathf.Sin(angle)*radius*profile[row].y);
            if(leg&&row==0)p.y=0;vertices.Add(p);uv.Add(new Vector2((float)i/sides,profile[row].x*length/.55f));
        }
        for(int row=0;row<profile.Length-1;row++)for(int i=0;i<sides;i++){int a=row*(sides+1)+i,b=a+sides+1;triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
        for(int cap=0;cap<2;cap++){int ring=cap==0?0:(profile.Length-1)*(sides+1),center=vertices.Count;vertices.Add(cap==0?start:end);uv.Add(Vector2.one*.5f);for(int i=0;i<sides;i++)triangles.AddRange(cap==0?new[]{center,ring+i,ring+i+1}:new[]{center,ring+i+1,ring+i});}
        var m=new Mesh();m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateTangents();return m;
    }
    static void Rod(string name,Vector3 a,Vector3 b,float radius,Material mat,Transform parent,bool leg=false)
    { MeshObject(name,Turned(a,b,radius,leg),mat,parent); }
    static void Bow(string name,Vector3[] points,float width,float height,Material mat,Transform parent)
    {
        var vv=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();float distance=0;
        for(int i=0;i<points.Length;i++){
            Vector3 direction=i==0?points[1]-points[0]:i==points.Length-1?points[i]-points[i-1]:points[i+1]-points[i-1];direction.y=0;
            var side=Vector3.Cross(Vector3.up,direction.normalized)*width*.5f;if(i>0)distance+=Vector3.Distance(points[i],points[i-1]);
            vv.AddRange(new[]{points[i]-side-Vector3.up*height*.5f,points[i]+side-Vector3.up*height*.5f,points[i]+side+Vector3.up*height*.5f,points[i]-side+Vector3.up*height*.5f});
            uv.AddRange(new[]{new Vector2(0,distance/.6f),new Vector2(.2f,distance/.6f),new Vector2(.6f,distance/.6f),new Vector2(.8f,distance/.6f)});
            if(i>0)for(int j=0;j<4;j++){int a=(i-1)*4+j,b=(i-1)*4+(j+1)%4,c=i*4+j,d=i*4+(j+1)%4;tri.AddRange(new[]{a,b,c,c,b,d});}
        }
        tri.AddRange(new[]{0,2,1,0,3,2});int last=vv.Count-4;tri.AddRange(new[]{last,last+1,last+2,last,last+2,last+3});
        var m=new Mesh();m.SetVertices(vv);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();MeshObject(name,m,mat,parent);
    }
    static void Patch(string name,Vector3 centre,float rx,float rz,int seed,Material mat,Transform parent)
    {
        var vv=new List<Vector3>{centre};var uv=new List<Vector2>{Vector2.one*.5f};var tri=new List<int>();
        for(int i=0;i<7;i++){float a=i*Mathf.PI*2/7;float r=.70f+.26f*Mathf.Sin(i*2.71f+seed);vv.Add(centre+V(Mathf.Cos(a)*rx*r,0,Mathf.Sin(a)*rz*r));uv.Add(new Vector2(Mathf.Cos(a)*.5f+.5f,Mathf.Sin(a)*.5f+.5f));}
        for(int i=0;i<7;i++)tri.AddRange(new[]{0,1+(i+1)%7,1+i});var m=new Mesh();m.SetVertices(vv);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();MeshObject(name,m,mat,parent);
    }
    static void Bake(Transform group,string prefix)
    {
        var filters=group.Cast<Transform>().Select(t=>t.GetComponent<MeshFilter>()).Where(f=>f&&!AssetDatabase.Contains(f.sharedMesh)).ToArray();
        foreach(var g in filters.GroupBy(f=>f.GetComponent<Renderer>().sharedMaterial)){
            var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(g.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
            MeshObject(prefix+" "+g.Key.name,SaveMesh(m,prefix+" "+g.Key.name),g.Key,group);
        }
        foreach(var f in filters){var mesh=f.sharedMesh;Object.DestroyImmediate(f.gameObject);Object.DestroyImmediate(mesh);}
    }
    static void Solid(Transform t)
    {
        var points=t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh).SelectMany(f=>f.sharedMesh.vertices.Select(p=>t.InverseTransformPoint(f.transform.TransformPoint(p)))).ToArray();var local=new Bounds(points[0],Vector3.zero);foreach(var p in points.Skip(1))local.Encapsulate(p);
        var collider=t.gameObject.AddComponent<BoxCollider>();collider.center=local.center;collider.size=local.size;
        var obstacle=t.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=local.center;obstacle.size=local.size;obstacle.carving=true;
    }
    static GameObject SavePrefab(GameObject go,string name)
    { string path=Art+"/Prefabs/"+name+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);assets.Add(path);Object.DestroyImmediate(go);return prefab; }
    static GameObject BuildChair()
    {
        var g=new GameObject("Rustic bow-back captain chair");var p=g.transform;
        foreach(float x in new[]{-.27f,.27f})foreach(float z in new[]{-.27f,.27f})Rod("Splayed turned oak leg",V(x,0,z),V(x*.80f,.515f,z*.76f),.031f,chairOak,p,true);
        foreach(float z in new[]{-.235f,.235f})Rod("Turned cross stretcher",V(-.25f,.205f,z),V(.25f,.205f,z),.018f,chairOak,p);
        foreach(float x in new[]{-.25f,.25f})Rod("Turned side stretcher",V(x,.255f,-.235f),V(x,.255f,.235f),.017f,chairOak,p);
        for(int i=0;i<3;i++)Box("Thick worn oak seat plank",V(0,.54f,(i-1)*.194f),V(.65f,.09f,.184f),i==1?chairOak:exposedOak,p);
        Box("Recessed seat underframe front",V(0,.465f,.24f),V(.52f,.075f,.045f),chairOak,p);
        foreach(float x in new[]{-.245f,.245f})Box("Seat side bearing",V(x,.466f,0),V(.045f,.075f,.49f),chairOak,p);
        var bow=new[]{V(-.315f,1.00f,.24f),V(-.345f,1.015f,.11f),V(-.35f,1.055f,-.06f),V(-.31f,1.105f,-.23f),V(-.23f,1.135f,-.305f),V(-.12f,1.15f,-.345f),V(0,1.155f,-.355f),V(.12f,1.15f,-.345f),V(.23f,1.135f,-.305f),V(.31f,1.105f,-.23f),V(.35f,1.055f,-.06f),V(.345f,1.015f,.11f),V(.315f,1.00f,.24f)};
        Bow("Continuous horseshoe arm and back bow",bow,.065f,.105f,chairOak,p);
        foreach(float x in new[]{-.27f,-.18f,-.09f,0,.09f,.18f,.27f}){
            float topZ=-.035f-.32f*Mathf.Sqrt(1-(x/.35f)*(x/.35f));float topY=1.10f+.055f*(1-Mathf.Abs(x)/.35f);
            Rod("Turned rear spindle",V(x*.85f,.58f,-.245f),V(x,topY,topZ),.017f,chairOak,p);
        }
        foreach(float side in new[]{-1f,1f})Bow("Bent oak arm support",new[]{V(side*.245f,.57f,.225f),V(side*.29f,.73f,.22f),V(side*.32f,.88f,.225f),V(side*.315f,.99f,.24f)},.045f,.046f,chairOak,p);
        // Small remnants of old paint and exposed contact edges, following the photo.
        Patch("Seat old paint remnant left",V(-.21f,.5857f,-.185f),.075f,.065f,1,fadedPaint,p);
        Patch("Seat old paint remnant right",V(.235f,.5857f,.13f),.055f,.09f,5,fadedPaint,p);
        Patch("Worn front seat contact",V(.05f,.5858f,.235f),.12f,.028f,4,exposedOak,p);
        foreach(float x in new[]{-.27f,.27f})Box("Old timber seat peg",V(x,.586f,.12f),V(.022f,.004f,.022f),chairOak,p);
        Bake(p,"Rustic captain chair");return SavePrefab(g,"Rustic bow-back captain chair");
    }
    static GameObject DecorativeNative(string source,string name)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source));
        PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);go.name=name;
        foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        foreach(var r in go.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(r);
        foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true))if(b)Object.DestroyImmediate(b);
        go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);go.transform.localScale=Vector3.one;return SavePrefab(go,name);
    }
    static void FitCentreAndFloor(Transform t,Vector3 centre,float floor)
    { var b=MeshBounds(t);t.position+=V(centre.x-b.center.x,floor-b.min.y,centre.z-b.center.z); }
    static void ReplaceSeating()
    {
        var benchPrefab=DecorativeNative("Assets/Plugins/polyperfect/Poly Universal Pack/- Prefabs/Farm/Furniture Farm/bench-garden-wooden-a.prefab","Rustic slatted saloon bench");
        var stoolPrefab=DecorativeNative("Assets/Plugins/polyperfect/Poly Universal Pack/- Prefabs/Fantasy/Furniture Fantasy/stool-wooden-a-fantasy.prefab","Level 1 wooden stool - decorative");
        var chairPrefab=BuildChair();var all=All();
        var chairs=all.Where(t=>t.gameObject.activeInHierarchy&&PathOf(t).StartsWith("Z3 -")&&t.name.StartsWith("Decor - chair-dinner-farm")).ToArray();
        foreach(var old in chairs){
            var b=BoundsOf(old);var f=old.GetComponent<MeshFilter>();var points=f.sharedMesh.vertices.Select(x=>old.TransformPoint(x)).ToArray();float high=points.Max(x=>x.y);
            var top=points.Where(x=>x.y>high-.10f).ToArray();var back=top.Aggregate(Vector3.zero,(sum,x)=>sum+x)/top.Length-b.center;back.y=0;
            var t=Group("Rustic bow-back chair - "+old.parent.name+" "+placement.Count,furniture);var model=(GameObject)PrefabUtility.InstantiatePrefab(chairPrefab,t);
            model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;t.rotation=Quaternion.LookRotation(-back.normalized);FitCentreAndFloor(t,b.center,b.min.y);Solid(t);
            old.gameObject.SetActive(false);placement.Add(new{kind="chair",replaces=PathOf(old),model=PathOf(t),floorError=MeshBounds(t).min.y-b.min.y});
        }
        var stools=all.Where(t=>t.gameObject.activeInHierarchy&&PathOf(t).StartsWith("Z3 -")&&t.name.StartsWith("Braced oak bar stool ")).ToArray();
        foreach(var old in stools){
            var b=BoundsOf(old);bool bar=PathOf(old).Contains("05 - Existing bar");var t=Group("Level 1 wooden stool - "+old.name,furniture);var model=(GameObject)PrefabUtility.InstantiatePrefab(stoolPrefab,t);
            model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;var raw=MeshBounds(model.transform);model.transform.localScale=V(1.15f,(bar?.82f:.76f)/raw.size.y,1.15f);
            t.rotation=Quaternion.Euler(0,old.position.x*11,0);FitCentreAndFloor(t,b.center,b.min.y);Solid(t);old.gameObject.SetActive(false);
            placement.Add(new{kind="stool",replaces=PathOf(old),model=PathOf(t),floorError=MeshBounds(t).min.y-b.min.y,sourceMesh="stool-wooden-a-fantasy.fbx"});
        }
        var specs=new[]{
            new{suffix="/Handcrafted oak settle",yaw=180f,seat=.590f},
            new{suffix="/North wall oak settle - clear central passage",yaw=180f,seat=.590f},
            new{suffix="/South wall oak settle with musician satchel",yaw=0f,seat=.590f},
            new{suffix="/West window settle and unfinished small supper",yaw=90f,seat=.600f}
        };
        var rawBench=MeshBounds(benchPrefab.transform);
        foreach(var spec in specs){
            var old=all.First(t=>t.gameObject.activeInHierarchy&&PathOf(t).EndsWith(spec.suffix));var b=BoundsOf(old);bool rotated=spec.yaw==90;
            float length=rotated?b.size.z:b.size.x,depth=rotated?b.size.x:b.size.z;
            var t=Group("Rustic slatted bench - "+old.name,furniture);var model=(GameObject)PrefabUtility.InstantiatePrefab(benchPrefab,t);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
            model.transform.localScale=V(length/rawBench.size.x,spec.seat/.5f,depth/rawBench.size.z);t.rotation=Quaternion.Euler(0,spec.yaw,0);FitCentreAndFloor(t,b.center,b.min.y);Solid(t);
            old.gameObject.SetActive(false);placement.Add(new{kind="bench",replaces=PathOf(old),model=PathOf(t),floorError=MeshBounds(t).min.y-b.min.y,seatHeight=spec.seat});
        }
    }
    static void TrueHingedDoor()
    {
        var door=Object.FindObjectsByType<Z1SaloonDoorPresentation>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(d=>d.name.Contains("Z2 Louvred"));
        var obsolete=door.transform.parent.Find("Fitted Z2 to Z3 portal - original passage/Z2 fitted portal Z1 Aged Iron");if(obsolete)obsolete.gameObject.SetActive(false);
        foreach(var leaf in new[]{door.westLeaf,door.eastLeaf}){
            var before=BoundsOf(leaf);float top=before.max.y,targetBottom=Floor+.38f;float stretch=(top-targetBottom)/(top-before.min.y);
            var scale=leaf.localScale;scale.y*=stretch;leaf.localScale=scale;leaf.position+=Vector3.up*(targetBottom-BoundsOf(leaf).min.y);
            var hinges=leaf.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Iron hinge barrel").OrderBy(r=>r.bounds.center.y).ToArray();
            var axis=hinges.Aggregate(Vector3.zero,(p,r)=>p+r.bounds.center)/hinges.Length;
            var children=leaf.Cast<Transform>().Select(t=>new{t=t,p=t.position}).ToArray();leaf.position=axis;foreach(var c in children)c.t.position=c.p;
            float side=Mathf.Sign(axis.z-door.transform.position.z);float receiverBack=hinges.Max(r=>r.bounds.max.x)+.004f;
            float receiverCentreZ=door.transform.position.z+side*1.34f;
            Box("Floor-seated walnut hinge receiver",V((receiverBack-7.29f)*.5f,(Floor+10.32f)*.5f,receiverCentreZ),V(-7.29f-receiverBack,10.32f-Floor,.20f),walnut,doorJoinery);
            foreach(var h in hinges){
                var b=h.bounds;float plateX=receiverBack-.009f;
                Box("Hinge leaf screwed directly to receiver",V(plateX,b.center.y,receiverCentreZ),V(.018f,b.size.y+.10f,.15f),iron,doorJoinery);
                foreach(float y in new[]{b.min.y-.017f,b.max.y+.017f}){
                    Rod("Fixed hinge knuckle",V(axis.x,y-.017f,axis.z),V(axis.x,y+.017f,axis.z),.031f,iron,doorJoinery);
                    Beam("Short receiver hinge tang",V(axis.x,y,axis.z),V(plateX,y,receiverCentreZ),.038f,.026f,iron,doorJoinery);
                }
                Rod("Continuous hinge pin",V(axis.x,b.min.y-.04f,axis.z),V(axis.x,b.max.y+.04f,axis.z),.009f,iron,doorJoinery);
                foreach(float y in new[]{b.center.y-.07f,b.center.y+.07f})Box("Hinge receiver bolt head",V(plateX-.014f,y,receiverCentreZ),V(.018f,.032f,.032f),iron,doorJoinery);
            }
            hingeReport.Add(new{leaf=leaf.name,bottomGap=BoundsOf(leaf).min.y-Floor,axis=Vec(axis),barrelAxisError=hinges.Max(h=>Vector2.Distance(new Vector2(h.bounds.center.x,h.bounds.center.z),new Vector2(leaf.position.x,leaf.position.z))),receiverBackFace=receiverBack});
        }
        Bake(doorJoinery,"Door receiver and hinge mounting");
    }
    static void TranslateLocalDetails(Bounds area,Vector3 delta,string prefix)
    {
        foreach(var f in All().Where(t=>t.gameObject.activeInHierarchy&&PathOf(t).StartsWith(prefix)).Select(t=>t.GetComponent<MeshFilter>()).Where(f=>f&&f.sharedMesh&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().enabled).ToArray()){
            var m=f.sharedMesh;var vv=m.vertices;var inside=vv.Select(p=>area.Contains(f.transform.TransformPoint(p))).ToArray();if(!inside.Any(x=>x))continue;
            var tr=m.triangles;var move=new HashSet<int>();for(int i=0;i<tr.Length;i+=3)if(inside[tr[i]]&&inside[tr[i+1]]&&inside[tr[i+2]]){move.Add(tr[i]);move.Add(tr[i+1]);move.Add(tr[i+2]);}
            if(move.Count==0)continue;var copy=Object.Instantiate(m);var next=copy.vertices;foreach(int i in move)next[i]+=f.transform.InverseTransformVector(delta);copy.vertices=next;copy.RecalculateBounds();
            string name="Relocated counter detail "+assets.Count+" "+f.name;f.sharedMesh=SaveMesh(copy,name);
        }
    }
    static void WorkingBars()
    {
        var sources=Object.FindObjectsByType<BeerSource>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(s=>s.gameObject.scene==SceneManager.GetActiveScene()).ToDictionary(s=>s,s=>s.transform.position);
        var all=All();var movements=new[]{new{name="East Bar",delta=V(-2.85f,0,0),prefix="Z1 -"},new{name="South Bar",delta=V(0,0,1.85f),prefix="Z3 -"}};
        foreach(var move in movements){
            var bar=all.First(t=>t.name==move.name&&PathOf(t).StartsWith("Environment/"));var cabinets=bar.Find("Cabinets and Countertops");var panels=bar.Find("Panels and Joinery");var top=BoundsOf(cabinets);var oldCounter=BoundsOf(cabinets);oldCounter.Encapsulate(BoundsOf(panels));
            foreach(var child in bar.Cast<Transform>().ToArray()){
                if(child.name=="Counter Props and Lighting")foreach(var prop in child.Cast<Transform>().ToArray()){if(prop.GetComponentsInChildren<BeerSource>(true).Length==0)prop.position+=move.delta;}
                else if(child.GetComponentsInChildren<BeerSource>(true).Length==0)child.position+=move.delta;
            }
            var wearArea=new Bounds(V(top.center.x,top.max.y+.035f,top.center.z),V(top.size.x+.32f,.15f,top.size.z+.32f));
            // Loose supplementary tabletop arrangements are outside the original bar hierarchy.
            if(move.name=="South Bar"){
                var cashier=GameObject.Find("Z3 - Green Well Gambling Hall/05 - Existing bar and stocked cashier service").transform;
                foreach(var child in cashier.Cast<Transform>().ToArray()){
                    if(child.name=="South wall stocked cashier backbar"||child.name.StartsWith("Braced oak bar stool"))continue;
                    var b=BoundsOf(child);if(b.min.y>7.54f&&b.min.y<7.70f&&b.center.x>-29.8f&&b.center.x<-20.8f&&b.center.z<-23.0f&&b.center.z>-24.1f)child.position+=move.delta;
                }
                foreach(var stool in all.Where(t=>t.gameObject.activeInHierarchy&&PathOf(t).StartsWith("Z3 -")&&t.name.StartsWith("Braced oak bar stool")&&PathOf(t).Contains("05 - Existing bar")))stool.position+=move.delta;
            }else{
                var stools=GameObject.Find("Z1 - Green Well Landing Lounge/08 - Reviewed stair enclosure and inhabited details/Proper bar-height oak stools - clear of the Powder Keg");if(stools)stools.transform.position+=move.delta;
            }
            TranslateLocalDetails(wearArea,move.delta,move.prefix);
            var now=BoundsOf(cabinets);now.Encapsulate(BoundsOf(panels));
            var nav=Group(move.name+" navigation footprint",navigation);nav.position=now.center;
            var obstacle=nav.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=now.size;obstacle.carving=true;
            barReport.Add(new{bar=PathOf(bar),shift=Vec(move.delta),beforeMin=Vec(oldCounter.min),beforeMax=Vec(oldCounter.max),afterMin=Vec(now.min),afterMax=Vec(now.max)});
        }
        foreach(var source in sources)if((source.Key.transform.position-source.Value).sqrMagnitude>1e-10f)throw new Exception("Refill moved: "+source.Key.name);
    }
    [MenuItem("Tools/Hold My Beer/Level 2/Grounded Doors Working Bars and Rustic Seating")]
    public static void Apply()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new Exception("Open Level 2 in Edit Mode.");
        if(GameObject.Find(RootName))throw new Exception("Revision already applied; inspect before repeating.");
        foreach(var folder in new[]{"Meshes","Materials","Prefabs"})EnsureFolder(Art+"/"+folder);
        assets.Clear();placement.Clear();hingeReport.Clear();barReport.Clear();
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");iron=AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art+"/Materials/Z1 Aged Iron.mat");
        var doorOak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Environment/Saloon Doors/Warm oak frame.mat");
        Color c=doorOak.HasProperty("_BaseColor")?doorOak.GetColor("_BaseColor"):doorOak.color;
        chairOak=Variant(doorOak,"Rustic chair weathered oak",new Color(c.r*.91f,c.g*.94f,c.b*.92f,1));
        exposedOak=Variant(doorOak,"Rustic chair worn contact edges",new Color(Mathf.Min(1,c.r*1.12f),Mathf.Min(1,c.g*1.10f),Mathf.Min(1,c.b*1.07f),1));
        fadedPaint=Variant(doorOak,"Rustic chair old grey green paint remnants",new Color(.30f,.32f,.245f,1));
        root=Group(RootName,null);doorJoinery=Group("01 - Floor seated receivers and barrel-axis hinges",root);furniture=Group("02 - Rustic seating fitted to existing footprints",root);navigation=Group("03 - Moved counter navigation footprints",root);
        TrueHingedDoor();WorkingBars();ReplaceSeating();
        Directory.CreateDirectory("Captures/BarSeatingRevision");
        File.WriteAllText("Captures/BarSeatingRevision/revision.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{hinges=hingeReport,bars=barReport,seating=placement,assets=assets},Newtonsoft.Json.Formatting.Indented));
        File.WriteAllLines("Captures/BarSeatingRevision/created-assets.txt",assets.Distinct());
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
#endif
