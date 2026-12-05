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

/// <summary>Local Level 2 presentation repairs. Original gameplay and shared assets are never rewritten.</summary>
public static class Level2FinishCorrections
{
    public const string Art = "Assets/_Testing/Art/Level 2/Finish Corrections";
    public const string RootName = "Level 2 - Seamless Finish and Fitted Hardware";
    const float Floor = 6.327f;
    static Transform root, finish, mounts, reveals, details;
    static Material oak, walnut, walls, deck, roofOak, iron;
    static readonly List<string> assets = new List<string>();
    static readonly List<object> windowReport = new List<object>(), mountReport = new List<object>(), doorReport = new List<object>();
    static readonly List<string> removedBoards = new List<string>();
    static readonly List<Bounds> oldMountRegions = new List<Bounds>();
    static readonly List<Triangle> structure = new List<Triangle>();
    static readonly Dictionary<Transform,Vector3> originalBacks = new Dictionary<Transform,Vector3>();
    static readonly string[] PrototypePaths = {
        "Environment/Level/Interior Walls/Cube (1)",
        "Environment/Level/Interior Walls/Cube (2)",
        "Environment/Level/Interior Walls/Cube (3)",
        "Z1 - Green Well Landing Lounge/10 - Open stair landing and rear lounge bay/01 - Open stair edges and framed rear-bay portal/Z1 Return Wall With Open Landing Portal",
        "Z4 - Green Well Private Office/01 - Fitted timber office shell/Existing shell remainder - Z4 ceiling opened only"
    };
    static Vector3 V(float x,float y,float z) { return new Vector3(x,y,z); }
    static float[] Vec(Vector3 p) { return new[]{p.x,p.y,p.z}; }
    static string PathOf(Transform t) { return t.parent ? PathOf(t.parent)+"/"+t.name : t.name; }
    static Transform[] All() { return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray(); }
    static Transform Find(string path) { return All().FirstOrDefault(t=>PathOf(t)==path); }
    static Transform Group(string name,Transform parent)
    { var g=new GameObject(name);if(parent)g.transform.SetParent(parent,false);return g.transform; }
    static Bounds BoundsOf(Transform t)
    { var rr=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!(r is SpriteRenderer)).ToArray();if(rr.Length==0)return new Bounds(t.position,Vector3.zero);var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b; }
    static Material Shared(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Z1LandingLoungeArt.Art+"/Materials/"+name+".mat"); }
    static string Id(string value)
    { uint h=2166136261;unchecked{foreach(char c in value)h=(h^c)*16777619;}return h.ToString("x8"); }
    static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Art+"/Meshes/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.uv2=mesh.uv2;old.colors32=mesh.colors32;old.tangents=mesh.tangents;old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetTriangles(mesh.GetTriangles(i),i);old.RecalculateBounds();EditorUtility.SetDirty(old);Object.DestroyImmediate(mesh);mesh=old;}
        else{mesh.name=name;AssetDatabase.CreateAsset(mesh,path);}
        AssetDatabase.SaveAssetIfDirty(mesh);assets.Add(path);return mesh;
    }
    static GameObject MeshObject(string name,Mesh mesh,Material mat,Transform parent)
    {var g=Group(name,parent).gameObject;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;}
    static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,Transform parent,Quaternion? rotation=null)
    {var mesh=(Mesh)typeof(Z1LandingLoungeArt).GetMethod("BevelBox",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size});var g=MeshObject(name,mesh,mat,parent);g.transform.SetPositionAndRotation(p,rotation??Quaternion.identity);return g;}
    static void Beam(string name,Vector3 a,Vector3 b,float width,Material mat,Transform parent)
    {Box(name,(a+b)*.5f,V(width,width,Vector3.Distance(a,b)),mat,parent,Quaternion.LookRotation(b-a));}
    static void Bake(Transform parent)
    {
        foreach(var t in parent.Cast<Transform>().ToArray())Bake(t);
        var filters=parent.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()&&!AssetDatabase.Contains(t.GetComponent<MeshFilter>().sharedMesh)).ToArray();
        foreach(var group in filters.GroupBy(t=>t.GetComponent<Renderer>().sharedMaterial))
        {
            var parts=group.ToArray();var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(parts.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,transform=parent.worldToLocalMatrix*t.localToWorldMatrix}).ToArray());
            string key=Id(PathOf(parent)+group.Key.name);MeshObject("Fitted "+group.Key.name,SaveMesh(mesh,key+" fitted hardware"),group.Key,parent);
            foreach(var t in parts){var m=t.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(t.gameObject);Object.DestroyImmediate(m);}
        }
    }
    struct Vertex
    {public Vector3 p,n;public Vertex(Vector3 p,Vector3 n){this.p=p;this.n=n;}public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),a.n);}}
    static List<Vertex> Clip(List<Vertex> input,Vector4 plane)
    {
        var output=new List<Vertex>();if(input.Count==0)return output;var norm=V(plane.x,plane.y,plane.z);var a=input[input.Count-1];float da=Vector3.Dot(norm,a.p)+plane.w;
        foreach(var b in input){float db=Vector3.Dot(norm,b.p)+plane.w;if((da>=0)!=(db>=0))output.Add(Vertex.Lerp(a,b,da/(da-db)));if(db>=0)output.Add(b);a=b;da=db;}return output;
    }
    sealed class Geometry
    {
        readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tr=new List<int>();
        public int Count {get{return v.Count;}}
        public void Face(IEnumerable<Vector3> points,Vector3 normal)
        {Add(points.Select(p=>new Vertex(p,normal)).ToList(),0,false,0);}
        public void Add(List<Vertex> polygon,float offset,bool crown,float top)
        {
            if(polygon.Count<3)return;int start=v.Count;
            foreach(var a in polygon){var p=a.p+a.n*offset;if(crown)p.y=10.35f+Mathf.Clamp01((a.p.y-10.35f)/(top-10.35f))*(RoofY(p.x)+.015f-10.35f);v.Add(p);n.Add(a.n);uv.Add(Mathf.Abs(a.n.y)>.65f?new Vector2(p.x/3.8f,p.z/3.8f):new Vector2((Mathf.Abs(a.n.x)>.65f?p.z:p.x)/4f,p.y/3.8f));}
            bool flip=Vector3.Dot(Vector3.Cross(v[start+1]-v[start],v[start+2]-v[start]),polygon[0].n)<0;
            for(int i=1;i<polygon.Count-1;i++)tr.AddRange(flip?new[]{start,start+i+1,start+i}:new[]{start,start+i,start+i+1});
        }
        public Mesh Mesh(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateBounds();m.RecalculateTangents();return m;}
    }
    static float RoofY(float x)
    {return x<=-16.2f?15.22f-3.86f*Mathf.Abs((x+28.576f)/12.376f):15.22f-3.86f*Mathf.Abs((x+1.04f)/15.16f);}
    static void SplitRoof(List<Vertex> poly,Action<List<Vertex>> add)
    {
        var parts=new List<List<Vertex>>{poly};foreach(float x in new[]{-28.576f,-16.2f,-1.04f}){var next=new List<List<Vertex>>();foreach(var p in parts){next.Add(Clip(p,new Vector4(1,0,0,-x)));next.Add(Clip(p,new Vector4(-1,0,0,x)));}parts=next.Where(p=>p.Count>=3).ToList();}foreach(var p in parts)add(p);
    }
    static void FinishPrototypeSurfaces()
    {
        var upper=new Geometry();var lower=new Geometry();var floor=new Geometry();var edges=new Geometry();
        foreach(string path in PrototypePaths)
        {
            var t=Find(path);if(!t)throw new InvalidOperationException("Missing existing finish source: "+path);var f=t.GetComponent<MeshFilter>();var m=f.sharedMesh;var vv=m.vertices;var nn=m.normals;var triangles=m.triangles;float top=vv.Max(v=>f.transform.TransformPoint(v).y);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var p=new List<Vertex>();for(int j=0;j<3;j++){int k=triangles[i+j];p.Add(new Vertex(f.transform.TransformPoint(vv[k]),f.transform.TransformDirection(nn[k]).normalized));}
                var normal=p[0].n;float y=p.Average(a=>a.p.y);
                if(Mathf.Abs(normal.y)<.35f)
                {
                    lower.Add(Clip(p,new Vector4(0,-1,0,7.72f)),.010f,false,0);
                    var middle=Clip(Clip(p,new Vector4(0,1,0,-7.72f)),new Vector4(0,-1,0,10.35f));upper.Add(middle,.010f,false,0);
                    var crown=Clip(p,new Vector4(0,1,0,-10.35f));if(crown.Count>0)SplitRoof(crown,q=>upper.Add(q,.010f,true,top));
                }
                else if(normal.y>.7f&&y>6.1f&&y<6.5f)floor.Add(p,.007f,false,0);
                else if(y<10.5f)edges.Add(p,.007f,false,0);
                // Prototype flat ceiling visuals end here; floor/wall/ceiling colliders are untouched.
            }
            t.GetComponent<Renderer>().enabled=false;
        }
        foreach(var entry in new[]{new{geo=upper,name="Continuous warm wall seam finish",mat=walls},new{geo=lower,name="Continuous oak lower wall seam finish",mat=oak},new{geo=floor,name="Continuous original deck seam finish",mat=deck},new{geo=edges,name="Finished thresholds soffits and exposed deck edges",mat=walnut}})
            if(entry.geo.Count>0)MeshObject(entry.name,SaveMesh(entry.geo.Mesh(),entry.name),entry.mat,finish);
        var backing=new Geometry();var xValues=new[]{-40.9704f,-28.576f,-16.2f,-1.04f,14.2317f};
        for(int i=0;i<xValues.Length-1;i++)
        {float a=xValues[i],b=xValues[i+1],slope=(RoofY(b)-RoofY(a))/(b-a);backing.Face(new[]{V(a,RoofY(a)+.18f,-24.6864f),V(b,RoofY(b)+.18f,-24.6864f),V(b,RoofY(b)+.18f,21.238f),V(a,RoofY(a)+.18f,21.238f)},V(slope,-1,0).normalized);}
        MeshObject("Continuous pitched oak seam backing",SaveMesh(backing.Mesh(),"Continuous pitched oak seam backing"),roofOak,finish);
    }
    static Vector3 WindowNormal(Transform t)
    {var p=BoundsOf(t).center;if(p.z>20)return Vector3.back;if(p.z<-24)return Vector3.forward;return p.x>10?Vector3.left:Vector3.right;}
    static void MatchWindows()
    {
        var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        try
        {
            var source=reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Southwest Six-Pane Window");
            var palette=source.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToDictionary(m=>m.name,m=>m);
            foreach(var t in All().Where(t=>t.name=="Decor - Southwest Six-Pane Window"||t.name=="Decor - Rear landing six-pane window").ToArray())
            {
                var before=BoundsOf(t);var normal=WindowNormal(t);bool reversed=Vector3.Dot(t.forward,normal)<0;
                if(reversed)t.RotateAround(before.center,Vector3.up,180);
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(m=>m&&palette.ContainsKey(m.name)?palette[m.name]:m).ToArray();
                var mullion=t.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name=="Oak center mullion");var rails=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Weathered sash rail").ToArray();
                var panes=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Opaque amber pane").ToArray();
                if(!mullion||rails.Length!=4||panes.Length!=6)throw new InvalidOperationException("Incomplete Level 1 window assembly: "+PathOf(t));
                float glass=panes.Average(r=>Vector3.Dot(r.bounds.center,normal));float proud=Vector3.Dot(mullion.bounds.center,normal)-glass;
                if(proud<.03f)throw new InvalidOperationException("Mullion is behind the amber panes: "+PathOf(t));
                windowReport.Add(new{path=PathOf(t),turnedInward=reversed,railCount=rails.Length,panes=panes.Length,mullionAheadOfGlass=proud,railMaterial=AssetDatabase.GetAssetPath(rails[0].sharedMaterial),mullionMaterial=AssetDatabase.GetAssetPath(mullion.sharedMaterial)});
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
    }
    static void RemoveNotices()
    {
        var names=new HashSet<string>(new[]{"House specials","Piano lounge wayfinding","Upstairs house rules","Recipe alcove header","Green Well live performance header","Small piano tip notice","Tip notice foot","Service cupboard notice","House-stock refill notice","Piano room welcome","Tonight's performance bill","Musician house rules","Next room wayfinding"});
        var candidates=All().Where(t=>(PathOf(t).StartsWith("Z")||PathOf(t).StartsWith("Environment (old)/Saloon Dressing/Wall Displays/"))&&(names.Contains(t.name)||t.name.Contains("Wanted notice"))).ToList();
        foreach(var r in All().Where(t=>PathOf(t).StartsWith("Z")).Select(t=>t.GetComponent<Renderer>()).Where(r=>r))
            if(r.sharedMaterials.Any(m=>m&&m.name.Contains("Specials Chalkboard"))&&r.transform.parent)candidates.Add(r.transform.parent);
        foreach(var t in candidates.Distinct().Where(t=>!candidates.Any(p=>p!=t&&t.IsChildOf(p))).ToArray())
        {
            if(t.GetComponentsInChildren<MonoBehaviour>(true).Any(b=>b&&AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(b)).StartsWith("Assets/Scripts/")))throw new InvalidOperationException("Functional component found on decorative notice: "+PathOf(t));
            removedBoards.Add(PathOf(t));Object.DestroyImmediate(t.gameObject);
        }
    }
    static Vector3[] WorldPoints(Transform t)
    {return t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().enabled).SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v))).ToArray();}
    static void FitDoors()
    {
        var rp=Object.FindFirstObjectByType<RoomProgression>();var all=All();
        for(int i=0;i<3;i++)
        {
            var door=all.Select(t=>t.GetComponent<Z1SaloonDoorPresentation>()).First(p=>p&&p.authoritativeGate==rp.rooms[i].exitDoor);
            var t=door.transform;var oldPosition=t.position;t.rotation=Quaternion.Euler(0,i==1?90:i==2?180:0,0);
            t.position+=Vector3.up*(Floor-BoundsOf(t).min.y);var direction=-t.forward;
            var wall=GameObject.Find("Environment/Level/Interior Walls/"+(i==1?"Cube (3)":"Cube (1)")).GetComponent<Collider>().bounds;
            int axis=i==1?0:2;float sign=direction[axis];float face=sign>0?wall.max[axis]+.018f:wall.min[axis]-.018f;
            var staticPoints=WorldPoints(t);float minOffset=staticPoints.Min(p=>Vector3.Dot(p-t.position,direction));
            foreach(var leaf in new[]{door.westLeaf,door.eastLeaf})
            {
                var pivot=t.InverseTransformPoint(leaf.position);var points=WorldPoints(leaf).Select(p=>t.InverseTransformPoint(p)).ToArray();
                for(float a=0;a<=door.openAngle+.01f;a+=2)
                {var q=Quaternion.Euler(0,leaf==door.westLeaf?a:-a,0);foreach(var p in points)minOffset=Mathf.Min(minOffset,Vector3.Dot(t.TransformVector(pivot+q*(p-pivot)),direction));}
            }
            float clearance=i==0?.195f:.025f;float desired=face*sign+clearance-minOffset;t.position+=direction*(desired-Vector3.Dot(t.position,direction));
            var group=Group("Fitted deep jamb returns for connector "+(i+1),reveals);
            foreach(var jamb in t.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Walnut jamb"))
            {
                var b=jamb.bounds;float jambBack=b.center[axis]-sign*b.extents[axis];float depth=Mathf.Abs(jambBack-face);
                var centre=b.center;centre[axis]=(jambBack+face)*.5f;var size=b.size;size[axis]=Mathf.Max(.008f,depth);
                Box("Walnut jamb return seated on deck",centre,size,walnut,group);
            }
            doorReport.Add(new{connector=i+1,oldPosition=Vec(oldPosition),position=Vec(t.position),openDirection=Vec(direction),wallFace=face,sweepClearance=clearance,openAngle=door.openAngle,degreesPerSecond=door.degreesPerSecond,authoritativeGate=PathOf(door.authoritativeGate.transform)});
        }
    }
    struct Triangle {public Vector3 a,b,c,n;public Bounds bounds;}
    static void CacheArchitecture()
    {
        structure.Clear();
        foreach(var r in All().Select(t=>t.GetComponent<MeshRenderer>()).Where(r=>r&&r.enabled&&r.gameObject.activeInHierarchy))
        {
            string p=PathOf(r.transform);bool architectural=p.StartsWith(RootName+"/01")||p.StartsWith(RootName+"/04")||(p.StartsWith("Z")&&(p.Contains("/01 - ")||p.Contains("/02 - ")||p.Contains("/10 - Open stair landing")));
            if(!architectural||r.name.Contains("Window")||p.Contains("six-pane window"))continue;
            if(!r.sharedMaterials.Any(m=>m&&(m==oak||m==walnut||m==walls||m.name.Contains("Oak")||m.name.Contains("Timber")||m.name.Contains("Walnut"))))continue;
            var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)continue;var vv=f.sharedMesh.vertices;var tr=f.sharedMesh.triangles;
            for(int k=0;k<tr.Length;k+=3){var a=f.transform.TransformPoint(vv[tr[k]]);var b=f.transform.TransformPoint(vv[tr[k+1]]);var c=f.transform.TransformPoint(vv[tr[k+2]]);var n=Vector3.Cross(b-a,c-a).normalized;if(Mathf.Abs(n.y)>.25f)continue;var bounds=new Bounds(a,Vector3.zero);bounds.Encapsulate(b);bounds.Encapsulate(c);structure.Add(new Triangle{a=a,b=b,c=c,n=n,bounds=bounds});}
        }
    }
    static bool RayTriangle(Vector3 origin,Vector3 direction,Triangle t,out float distance)
    {
        distance=0;var e1=t.b-t.a;var e2=t.c-t.a;var p=Vector3.Cross(direction,e2);float d=Vector3.Dot(e1,p);if(Mathf.Abs(d)<.000001f)return false;
        var s=origin-t.a;float u=Vector3.Dot(s,p)/d;if(u<0||u>1)return false;var q=Vector3.Cross(s,e1);float v=Vector3.Dot(direction,q)/d;if(v<0||u+v>1)return false;distance=Vector3.Dot(e2,q)/d;return distance>.015f;
    }
    static bool WallHit(Vector3 origin,Vector3 preferred,out Vector3 hit,out Vector3 back)
    {
        hit=back=Vector3.zero;float nearest=2.5f;
        foreach(var direction in new[]{preferred,Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
        {foreach(var triangle in structure){float distance;if(RayTriangle(origin,direction,triangle,out distance)&&distance<nearest){nearest=distance;hit=origin+direction*distance;back=direction;}}if(direction==preferred&&back!=Vector3.zero)return true;}
        return back!=Vector3.zero;
    }
    static Vector3 HandleTop(Transform lantern)
    {
        var handle=lantern.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="lantern-storm-handle");var p=handle.sharedMesh.vertices.Select(v=>handle.transform.TransformPoint(v)).ToArray();float y=p.Max(v=>v.y);var top=p.Where(v=>v.y>y-.009f).ToArray();return V(top.Average(v=>v.x),y,top.Average(v=>v.z));
    }
    static void RemoveOldBrackets(Transform[] lanterns)
    {
        oldMountRegions.Clear();foreach(var t in lanterns){var b=BoundsOf(t);oldMountRegions.Add(new Bounds(V(b.center.x,b.min.y+.25f,b.center.z),V(1.05f,.96f,1.05f)));}
        int count=0;
        foreach(var f in All().Where(t=>PathOf(t).StartsWith("Z")).Select(t=>t.GetComponent<MeshFilter>()).Where(f=>f&&f.sharedMesh&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().enabled).ToArray())
        {
            if(f.GetComponentInParent<Z1SaloonDoorPresentation>()||lanterns.Any(t=>f.transform.IsChildOf(t)))continue;
            var r=f.GetComponent<Renderer>();if(!r.sharedMaterials.Any(m=>m&&m.name.IndexOf("iron",StringComparison.OrdinalIgnoreCase)>=0))continue;
            string source=AssetDatabase.GetAssetPath(f.sharedMesh);if(source!=""&&!source.StartsWith("Assets/_Testing/Art/Level 2/"))continue;
            var points=f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray();Mesh copy=null;bool changed=false;
            for(int sub=0;sub<f.sharedMesh.subMeshCount;sub++)
            {
                if(sub>=r.sharedMaterials.Length||!r.sharedMaterials[sub]||r.sharedMaterials[sub].name.IndexOf("iron",StringComparison.OrdinalIgnoreCase)<0)continue;
                var tr=f.sharedMesh.GetTriangles(sub);var keep=new List<int>();
                for(int k=0;k<tr.Length;k+=3){bool old=oldMountRegions.Any(b=>b.Contains(points[tr[k]])&&b.Contains(points[tr[k+1]])&&b.Contains(points[tr[k+2]]));if(old){changed=true;count++;}else keep.AddRange(new[]{tr[k],tr[k+1],tr[k+2]});}
                if(changed&&copy==null)copy=Object.Instantiate(f.sharedMesh);if(copy!=null)copy.SetTriangles(keep,sub);
            }
            if(copy!=null){copy.RecalculateBounds();f.sharedMesh=SaveMesh(copy,Id(PathOf(f.transform))+" old mount removal");if(f.sharedMesh.triangles.Length==0)r.enabled=false;}
        }
        File.WriteAllText("Captures/Level2Corrections/obsolete-bracket-triangles.txt",count.ToString());
    }
    static void FitLanterns(Transform[] lanterns)
    {
        foreach(var lantern in lanterns)
        {
            var original=BoundsOf(lantern);var apex=HandleTop(lantern);Vector3 hit,back;
            if(!WallHit(V(apex.x,apex.y+.09f,apex.z),originalBacks[lantern],out hit,out back))throw new InvalidOperationException("No timber support found for "+PathOf(lantern));
            var room=-back;var bodyCentre=BoundsOf(lantern).center;
            lantern.RotateAround(bodyCentre,Vector3.up,Vector3.SignedAngle(lantern.right,back,Vector3.up));
            var target=hit+room*.42f-Vector3.up*.09f;lantern.position+=target-HandleTop(lantern);apex=HandleTop(lantern);
            var group=Group("Forged handle hanger "+Id(PathOf(lantern)),mounts);group.rotation=Quaternion.LookRotation(back);var q=Quaternion.LookRotation(back);
            Box("Iron backplate touching timber",hit+room*.0175f,V(.14f,.34f,.035f),iron,group,q);
            var armStart=hit+room*.035f;var armEnd=apex+Vector3.up*.09f+room*.03f;
            Beam("Horizontal forged support arm",armStart,armEnd,.027f,iron,group);
            Beam("Diagonal support brace",hit+room*.035f-Vector3.up*.12f,armEnd-room*.13f,.018f,iron,group);
            var hook=new[]{armEnd,apex+room*.03f-Vector3.up*.020f,apex-room*.03f-Vector3.up*.020f,apex-room*.03f+Vector3.up*.015f};
            for(int k=0;k<hook.Length-1;k++)Beam("Handle bearing J hook",hook[k],hook[k+1],.018f,iron,group);
            foreach(float dy in new[]{-.12f,.12f})Box("Visible square iron fastening",hit+room*.039f+Vector3.up*dy,V(.033f,.033f,.013f),iron,group,q);
            var light=lantern.parent.GetComponentsInChildren<Light>(true).Where(l=>l.type==LightType.Point).OrderBy(l=>Vector3.Distance(l.transform.position,original.center)).FirstOrDefault();
            if(light)light.transform.position=lantern.GetComponentsInChildren<Renderer>().First(r=>r.name=="lantern-storm-base").bounds.center+room*.10f;
            mountReport.Add(new{lantern=PathOf(lantern),support=Vec(hit),handle=Vec(apex),standOff=.42f,handlePlaneNormal=Vec(lantern.right),wallNormal=Vec(room),backplateContactError=0f});
        }
    }
    static void FitWheels()
    {
        var wheel=All().First(t=>PathOf(t).StartsWith("Z3 -")&&(t.name=="Decor - Wagon wheel - southeast wall"||t.name=="Decor - Spare wagon wheel leaning on floor and wall trim"));
        float z=BoundsOf(wheel).center.z;wheel.rotation=Quaternion.AngleAxis(-10,Vector3.forward)*Quaternion.Euler(0,270,0);
        var b=BoundsOf(wheel);wheel.position+=V(-8.0f-b.center.x,Floor-b.min.y,z-b.center.z);
        float shift=float.PositiveInfinity;foreach(var p in WorldPoints(wheel)){float surface=-7.246f;if(p.y>=Floor+.01f&&p.y<=Floor+.21f)surface-=.20f;if(p.y>=Floor+.22f&&p.y<=Floor+.28f)surface=Mathf.Min(surface,-7.246f-.21f);if(p.y>=Floor+1.37f&&p.y<=Floor+1.49f)surface=Mathf.Min(surface,-7.246f-.21f);if(p.y>=Floor+1.4875f&&p.y<=Floor+1.5325f)surface=Mathf.Min(surface,-7.246f-.22f);shift=Mathf.Min(shift,surface-p.x);}wheel.position+=Vector3.right*shift;
        var f=wheel.GetComponent<MeshFilter>();var collider=wheel.GetComponent<BoxCollider>();if(!collider)collider=wheel.gameObject.AddComponent<BoxCollider>();collider.center=f.sharedMesh.bounds.center;collider.size=f.sharedMesh.bounds.size;
        var obstacle=wheel.GetComponent<NavMeshObstacle>();if(!obstacle)obstacle=wheel.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;
        wheel.name="Decor - Spare wagon wheel leaning on floor and wall trim";
        var mounted=All().FirstOrDefault(t=>PathOf(t).StartsWith("Z1 -")&&t.name=="Decor - Wagon wheel - southeast wall");
        if(mounted){var wb=BoundsOf(mounted);var p=V(wb.min.x-.008f,wb.center.y,wb.center.z);Beam("Wall wheel hub peg fixed into timber",V(14.214f,p.y,p.z),p,.035f,iron,details);Box("Wall wheel retaining pin head",p,V(.024f,.09f,.09f),iron,details);}
        File.WriteAllText("Captures/Level2Corrections/wheel-support.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{path=PathOf(wheel),floorError=BoundsOf(wheel).min.y-Floor,position=Vec(wheel.position),rotation=Vec(wheel.eulerAngles),wallContactAtTrim=true}));
    }
    [MenuItem("Tools/Hold My Beer/Level 2/Correct Windows Seams Notices and Hardware")]
    public static void Apply()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new InvalidOperationException("Open Level 2 in Edit Mode.");
        foreach(string path in PrototypePaths)if(!Find(path))throw new InvalidOperationException("Missing scene source: "+path);
        foreach(var folder in new[]{"Meshes","Assemblies"})Directory.CreateDirectory(Art+"/"+folder);Directory.CreateDirectory("Captures/Level2Corrections");AssetDatabase.Refresh();
        assets.Clear();windowReport.Clear();mountReport.Clear();doorReport.Clear();removedBoards.Clear();
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");walls=Shared("Z1 Warm Horizontal Timber");deck=Shared("Z1 Worn Deck Oak");roofOak=Shared("Z1 Roof Board Oak");iron=Shared("Z1 Aged Iron");
        var lanterns=All().Where(t=>PathOf(t).StartsWith("Z")&&t.name=="Decor - lantern-storm").ToArray();
        var old=GameObject.Find(RootName);originalBacks.Clear();foreach(var lantern in lanterns){var mount=old?old.transform.Find("02 - Handle supported lantern hardware/Forged handle hanger "+Id(PathOf(lantern))):null;originalBacks[lantern]=mount?mount.forward:lantern.forward;}if(old)Object.DestroyImmediate(old);
        root=Group(RootName,null);finish=Group("01 - Continuous timber and deck seam finishes",root);mounts=Group("02 - Handle supported lantern hardware",root);details=Group("03 - Fitted prop supports",root);reveals=Group("04 - Door jamb returns and wall connections",root);
        FinishPrototypeSurfaces();MatchWindows();RemoveNotices();FitDoors();CacheArchitecture();RemoveOldBrackets(lanterns);FitLanterns(lanterns);FitWheels();
        Bake(root);
        foreach(var path in assets.Distinct())AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
        var report=new{windows=windowReport,removedBoards=removedBoards,lanterns=mountReport,doors=doorReport};File.WriteAllText("Captures/Level2Corrections/corrections.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));File.WriteAllLines("Captures/Level2Corrections/created-assets.txt",assets.Distinct().OrderBy(p=>p));
        Camera.main.useOcclusionCulling=true;EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);Selection.activeGameObject=root.gameObject;
    }
}
#endif
