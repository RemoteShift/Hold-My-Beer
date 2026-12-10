#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Z1 only: taller fitted shell, original farm brooms and a timber barrel store.</summary>
public static class Z1LandingLoungeRevision3
{
    const float Floor=6.327f, West=-16.218f, East=14.214f, North=21.220f, South=-4.536f, Raise=.50f;
    const string Art=Z1LandingLoungeArt.Art;
    static Transform root, revision, service;
    static Material oak, walnut, trim, iron, chalk;
    static readonly BindingFlags Private=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly List<string> changes=new List<string>();
    static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    static object Call(string method,params object[] args){return typeof(Z1LandingLoungeArt).GetMethod(method,Private).Invoke(null,args);}
    static void Field(string name,object value){typeof(Z1LandingLoungeArt).GetField(name,Private).SetValue(null,value);}
    static Transform Group(string name,Transform p){return (Transform)Call("Group",name,p);}
    static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,Transform parent,float yaw=0){return (GameObject)Call("Box",name,p,size,mat,parent,(Quaternion?)Quaternion.Euler(0,yaw,0));}
    static GameObject Prop(string name,Vector3 p,float width,float yaw,Transform parent){return (GameObject)Call("Prop",name,p,width,yaw,parent);}
    static Transform Named(string name){return root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);}
    static Bounds Bounds(Transform t)
    {
        var rs=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)).ToArray();
        if(rs.Length==0)return new Bounds(t.position,Vector3.zero);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static void Ground(Transform t,float y=Floor){t.position+=V(0,y-Bounds(t).min.y,0);}
    static void Centre(Transform t,float x,float z){var b=Bounds(t);t.position+=V(x-b.center.x,0,z-b.center.z);}
    static void Wall(Transform t,int axis,float plane,bool high){var b=Bounds(t);var p=t.position;p[axis]+=plane-(high?b.max[axis]:b.min[axis]);t.position=p;}
    static void Obstacle(GameObject g){Call("FurnitureObstacle",g);}

    [MenuItem("Tools/Hold My Beer/Level 2/Apply Z1 Timber and Height Revision")]
    public static void Apply()
    {
        if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new InvalidOperationException("Open Level 2 in Edit mode.");
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;
        if(root.Find("09 - Taller lounge and timber barrel service"))throw new InvalidOperationException("Third revision already applied.");
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        trim=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        iron=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/Z1 Aged Iron.mat");chalk=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/Z1 Specials Chalkboard.mat");
        Field("oak",oak);Field("walnut",walnut);Field("trim",trim);Field("iron",iron);Field("chalk",chalk);
        var prefabs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab")){var path=AssetDatabase.GUIDToAssetPath(guid);var n=Path.GetFileNameWithoutExtension(path);if(!prefabs.ContainsKey(n))prefabs.Add(n,path);}Field("prefabs",prefabs);
        revision=Group("09 - Taller lounge and timber barrel service",root);
        service=root.Find("04 - Stocked bar and copper still");
        RaiseArchitecture();RefitWallObjects();TimberService();ReplaceBrooms();FinishFit();FinishTrimContacts();
        Call("BakeRecursive",revision);
        Z1WorldLettering.Apply();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);
        Directory.CreateDirectory("Captures/Z1/Revision3");File.WriteAllLines("Captures/Z1/Revision3/changes.txt",changes);
        Selection.activeGameObject=revision.gameObject;
    }

    // Every baked box has 48 vertices. Lift head pieces intact and lengthen tall members only above the chair rail.
    static void ExtendJoinery(Transform group)
    {
        foreach(var mf in group.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.transform.parent==group))
        {
            var m=mf.sharedMesh;if(!m||!AssetDatabase.GetAssetPath(m).StartsWith(Art+"/Meshes/"))continue;
            var vertices=m.vertices;if(vertices.Length%48!=0)throw new InvalidOperationException("Unexpected joinery chunk: "+mf.name);
            for(int i=0;i<vertices.Length;i+=48)
            {
                float low=float.MaxValue,high=float.MinValue;
                for(int j=0;j<48;j++){float y=mf.transform.TransformPoint(vertices[i+j]).y;low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
                if(high<9.7f)continue;
                for(int j=0;j<48;j++)
                {
                    var p=mf.transform.TransformPoint(vertices[i+j]);
                    p.y+=low>9.6f?Raise:Raise*Mathf.Clamp01((p.y-7.86f)/(high-7.86f));
                    vertices[i+j]=mf.transform.InverseTransformPoint(p);
                }
            }
            m.vertices=vertices;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();m.UploadMeshData(false);EditorUtility.SetDirty(m);
        }
    }
    static void RaiseArchitecture()
    {
        Named("02 - East wing gable, Z1 bay only").position+=Vector3.up*Raise;
        foreach(var name in new[]{"Oak panels, chair rails and bearing plates","Load bearing wall posts","Recipe board architectural alcove - clear approach","Recipe alcove fitted bearing blocks","Solid timber stairwell enclosure - existing collision retained"})ExtendJoinery(Named(name));
        Named("Green Well upper lounge").position+=Vector3.up*Raise;
        var wall=Named("Z1 Horizontal Timber Wall Skin");var mf=wall.GetComponent<MeshFilter>();var mesh=mf.sharedMesh;var vs=mesh.vertices;var uv=mesh.uv;var normals=mesh.normals;
        float top=vs.Max(p=>mf.transform.TransformPoint(p).y);
        for(int i=0;i<vs.Length;i++)
        {
            var p=mf.transform.TransformPoint(vs[i]);p.y+=Raise*Mathf.Clamp01((p.y-7.72f)/(top-7.72f));vs[i]=mf.transform.InverseTransformPoint(p);
            uv[i]=new Vector2(Mathf.Abs(normals[i].x)>.6f?p.z/4f:p.x/4f,p.y/3.8f);
        }
        mesh.vertices=vs;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);
        // The south gable and the stairwell return now finish at the raised bearing line.
        var doorHead=Group("Raised doorway spandrel and fitted cornice",revision);
        Box("Oak board spandrel over saloon door",V(9.5f,10.91f,-4.48f),V(3.24f,.72f,.12f),oak,doorHead);
        Box("Walnut doorway wall-head cap",V(9.5f,11.21f,-4.48f),V(3.56f,.18f,.31f),walnut,doorHead);
        changes.Add("Z1 roof, trusses, gable boarding, ridge, suspension points and chandeliers lifted 0.50 m. Wall skins, tall posts, bearing plates, recipe-alcove headwork and stairwell enclosure extended to meet them; floor/deck/stair geometry and functional anchors retained.");
    }
    static void RefitWallObjects()
    {
        foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - Southwest Six-Pane Window").ToArray())
        {
            var before=Bounds(t);bool east=before.center.x>13,west=before.center.x<-15;
            var s=t.localScale;s.y*=1.08f;t.localScale=s;
            var b=Bounds(t);t.position+=V(0,9.22f-b.center.y,0);
            if(east){Centre(t,Bounds(t).center.x,before.center.z<10?5.0f:17.65f);Wall(t,0,East,true);}
            else if(west){Centre(t,Bounds(t).center.x,5.0f);Wall(t,0,West,false);}
            else{Centre(t,6.5f,Bounds(t).center.z);Wall(t,2,North,true);}
        }
        var shelf=Named("East bar - fully stocked backbar with oak lips").Cast<Transform>().Where(t=>t.name=="Decor - Stocked Shelf 1").OrderBy(t=>Bounds(t).center.z).First();
        Centre(shelf,Bounds(shelf).center.x,6.90f);Wall(shelf,0,East,true);Ground(shelf);
        var trophy=Named("Decor - Bison trophy - west wall");Centre(trophy,Bounds(trophy).center.x,-.90f);trophy.position+=V(0,.20f,0);Wall(trophy,0,West,false);
        var special=Named("House specials");special.RotateAround(Bounds(special).center,Vector3.up,90);Centre(special,4.90f,Bounds(special).center.z);special.position+=V(0,9.42f-Bounds(special).center.y,0);Wall(special,2,South,false);
        var way=Named("Piano lounge wayfinding");way.position+=V(0,.50f,0);Wall(way,2,-4.26f,false);
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Fitted wall sconce")).ToArray())
        {
            t.position+=V(0,.25f,0);
            if(t.position.x>13&&t.position.z>7&&t.position.z<9)t.position+=V(0,0,8.44f-t.position.z);
            if(t.position.z<0&&t.position.x>5&&t.position.x<7)
            {
                t.position+=V(2.1f-t.position.x,0,0);
                var plate=t.GetComponentsInChildren<Transform>().First(x=>x.name=="Aged iron lantern wall plate");
                var p=t.position;p.z+=-4.26f-Bounds(plate).min.z;t.position=p;
            }
        }
        changes.Add("All four windows raised 0.25 m, made 8% taller and centred between bearing posts. Relocated the bison trophy, east shelf and house-specials board out of joinery; refitted sconces and doorway wayfinding to the taller walls.");
    }
    static void TimberService()
    {
        Object.DestroyImmediate(Named("Decorative copper still - no refill or interaction behaviour").gameObject);
        Object.DestroyImmediate(Named("Still house label").gameObject);
        Object.DestroyImmediate(Named("North wall still-service shelving and grain stores").gameObject);
        var detached=root.Find("08 - Reviewed stair enclosure and inhabited details").Find("Z1 Aged Iron - fitted joinery");if(detached)Object.DestroyImmediate(detached.gameObject);
        // Replace the entire decorative copper assembly, including its freestanding label and pipework.
        var store=Group("North-east barrel store and working oak cupboard",revision);
        var rack=Prop("barrel-stand-3m-double",V(11.60f,Floor,20.5f),3.30f,0,store);Wall(rack.transform,2,North,true);Ground(rack.transform);Obstacle(rack);
        var cabinet=Prop("cabinet-ground-wood",V(13.7f,Floor,18.25f),1.76f,270,store);Wall(cabinet.transform,0,East,true);Ground(cabinet.transform);Obstacle(cabinet);
        var cb=Bounds(cabinet.transform);float x=cb.center.x,top=cb.max.y;
        Prop("jug-milk-metal-a",V(x,top,18.70f),.30f,14,store);
        Prop("beer-glass-wood-a-fantasy",V(x,top,18.22f),.22f,19,store);
        Prop("bottle-beer-empty-summer-camp",V(x,top,17.79f),.17f,13,store);
        // A returned crate and grain sack sit beside the rack, outside its frame and the combat approach.
        var crate=service.Cast<Transform>().First(t=>t.name=="Decor - crate-wood-a-short-fantasy");Centre(crate,9.13f,20.33f);Ground(crate);
        var sack=service.Cast<Transform>().First(t=>t.name=="Decor - bag-standing-farm");Centre(sack,9.30f,19.36f);Ground(sack);
        // Keep the boiler-era loose bucket with the cleaning kit rather than in front of the cupboard.
        var bucket=service.Cast<Transform>().First(t=>t.name=="Decor - bucket-wooden-a-fantasy");Centre(bucket,13.53f,-2.70f);Ground(bucket);
        Call("Sign","Barrel store house notice",V(11.58f,9.76f,North-.10f),V(2.30f,.65f,.10f),"THE GREEN WELL\nOAK AGED HOUSE STOCK",0f,store,.22f);
        service.name="04 - Stocked bar and working service supplies";
        changes.Add("Removed the copper boiler, condenser, pipework, label and detached brackets. Reused the project double barrel rack and wooden cabinet, with a small service set of jug, mug and bottle; regrouped returned crates, grain and the cleaning bucket. Decorative copies have no BeerSource or interaction scripts.");
    }
    static void ReplaceBrooms()
    {
        var old=root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - broom-old").ToArray();
        var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        try
        {
            var source=reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="broom-farm");
            foreach(var t in old)
            {
                bool east=t.position.x>0;float z=east?-3.78f:3.10f;
                var clone=Object.Instantiate(source.gameObject);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone,root.gameObject.scene);
                clone.name=east?"Decor - Level 1 farm broom - east cleaning kit":"Decor - Level 1 farm broom - west service edge";
                clone.transform.SetParent(revision,true);clone.transform.localScale=source.lossyScale;clone.transform.rotation=source.rotation;clone.SetActive(true);Call("Sanitize",clone);
                // Point the original lean into the wall. The reference's proportions and head/handle model are retained.
                var points=clone.GetComponentsInChildren<MeshFilter>().SelectMany(m=>m.sharedMesh.vertices.Select(v=>m.transform.TransformPoint(v))).ToArray();
                float lo=points.Min(p=>p.y),hi=points.Max(p=>p.y);var top=points.Where(p=>p.y>hi-.12f).Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count(p=>p.y>hi-.12f);
                var bottom=points.Where(p=>p.y<lo+.12f).Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count(p=>p.y<lo+.12f);
                var lean=top-bottom;lean.y=0;if(lean.sqrMagnitude>.0001f)clone.transform.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(lean,east?Vector3.right:Vector3.left,Vector3.up),Vector3.up)*clone.transform.rotation;
                Centre(clone.transform,Bounds(clone.transform).center.x,z);Ground(clone.transform);Wall(clone.transform,0,east?East:West,east);
                Object.DestroyImmediate(t.gameObject);
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
        changes.Add("Both old stylised brooms replaced with the exact broom-farm model and proportions from Level 1's Northwest Barrels and Supplies assembly; each head rests on the floor and its original lean meets the wall.");
    }

    struct Vertex
    {
        public Vector3 p,n;public Vector2 uv;
        public Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
        public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.uv,b.uv,t));}
    }
    static List<Vertex> Clip(List<Vertex> polygon,Vector4 plane,bool inside)
    {
        var output=new List<Vertex>();if(polygon.Count==0)return output;var n=new Vector3(plane.x,plane.y,plane.z);var a=polygon[polygon.Count-1];float da=Vector3.Dot(n,a.p)+plane.w;
        foreach(var b in polygon){float db=Vector3.Dot(n,b.p)+plane.w;bool ia=inside?da>=0:da<=0,ib=inside?db>=0:db<=0;if(ia!=ib)output.Add(Vertex.Lerp(a,b,da/(da-db)));if(ib)output.Add(b);a=b;da=db;}return output;
    }
    static void TrimOldCeilingLip()
    {
        var filter=Named("Existing shell visual - Z1 ceiling opened only").GetComponent<MeshFilter>();var m=filter.sharedMesh;
        var v=m.vertices;var n=m.normals;var u=m.uv;var tr=m.triangles;var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
        Action<List<Vertex>> add=poly=>{if(poly.Count<3)return;int start=vertices.Count;foreach(var a in poly){vertices.Add(filter.transform.InverseTransformPoint(a.p));normals.Add(filter.transform.InverseTransformDirection(a.n));uv.Add(a.uv);}for(int i=1;i<poly.Count-1;i++){triangles.Add(start);triangles.Add(start+i);triangles.Add(start+i+1);}};
        for(int i=0;i<tr.Length;i+=3)
        {
            var poly=new List<Vertex>();for(int j=0;j<3;j++){int k=tr[i+j];poly.Add(new Vertex(filter.transform.TransformPoint(v[k]),filter.transform.TransformDirection(n[k]),u[k]));}
            if(poly.All(a=>a.p.y>10.5f)&&Mathf.Abs(poly[0].p.y-poly[1].p.y)<.02f&&Mathf.Abs(poly[1].p.y-poly[2].p.y)<.02f)
            {
                // Remove the thin original ceiling ledges protruding through the Z1 wall skins.
                foreach(var p in new[]{new Vector4(1,0,0,16.26f),new Vector4(-1,0,0,14.30f),new Vector4(0,0,1,4.60f),new Vector4(0,0,-1,21.30f)}){add(Clip(poly,p,false));poly=Clip(poly,p,true);}
            }
            else add(poly);
        }
        m.Clear();m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateTangents();m.RecalculateBounds();m.UploadMeshData(false);EditorUtility.SetDirty(m);
    }
    public static void FinishFit()
    {
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;
        var fixture=root.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Fitted wall sconce 13.749"));fixture.position+=V(0,0,19.55f-fixture.position.z);
        var store=Named("North-east barrel store and working oak cupboard");var cabinet=store.Cast<Transform>().First(t=>t.name=="Decor - cabinet-ground-wood");
        foreach(var t in store.Cast<Transform>().Where(t=>t.name=="Decor - jug-milk-metal-a"||t.name=="Decor - beer-glass-wood-a-fantasy"||t.name=="Decor - bottle-beer-empty-summer-camp"))Centre(t,Bounds(cabinet).center.x-.24f,Bounds(t).center.z);
        foreach(var t in root.Find("07 - Z1 to Z2 saloon door presentation").GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - lantern-storm"))Wall(t,2,-4.25f,false);
        TrimOldCeilingLip();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    static void MoveCupboardAndContents(Transform parent,float plane,bool east)
    {
        var cabinet=parent.Cast<Transform>().First(t=>t.name=="Decor - cabinet-ground-wood");float before=cabinet.position.x;Wall(cabinet,0,plane,east);float delta=cabinet.position.x-before;
        foreach(var t in parent.Cast<Transform>().Where(t=>t!=cabinet&&t.name.StartsWith("Decor -")&&!t.name.Contains("barrel-stand")))t.position+=V(delta,0,0);
    }
    static List<Vector3> BroomSlice(Transform broom,float low,float high)
    {
        var points=new List<Vector3>();
        foreach(var mf in broom.GetComponentsInChildren<MeshFilter>())
        {
            var v=mf.sharedMesh.vertices.Select(p=>mf.transform.TransformPoint(p)).ToArray();var tr=mf.sharedMesh.triangles;
            foreach(var p in v)if(p.y>=low&&p.y<=high)points.Add(p);
            for(int i=0;i<tr.Length;i+=3)for(int j=0;j<3;j++)
            {
                var a=v[tr[i+j]];var b=v[tr[i+(j+1)%3]];if(Mathf.Abs(a.y-b.y)<.000001f)continue;
                foreach(float y in new[]{low,high})if((a.y-y)*(b.y-y)<0)points.Add(Vector3.Lerp(a,b,(y-a.y)/(b.y-a.y)));
            }
        }
        return points;
    }
    public static void FinishTrimContacts()
    {
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;
        // Sills sit above the projecting chair-rail cap instead of passing through it.
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - Southwest Six-Pane Window"))t.position+=V(0,9.35f-Bounds(t).center.y,0);
        foreach(var t in Named("East bar - fully stocked backbar with oak lips").Cast<Transform>().Where(t=>t.name=="Decor - Stocked Shelf 1"))Wall(t,0,14.029f,true);
        MoveCupboardAndContents(Named("West wall service cabinet and unfinished supper"),-16.019f,false);
        MoveCupboardAndContents(Named("North-east barrel store and working oak cupboard"),14.039f,true);
        var rack=Named("Decor - barrel-stand-3m-double");Wall(rack,2,21.029f,true);
        var panels=Named("Oak panels, chair rails and bearing plates");
        foreach(var broom in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Decor - Level 1 farm broom")))
        {
            bool east=broom.position.x>0;float shift=0;var bb=Bounds(broom);
            foreach(var mf in panels.GetComponentsInChildren<MeshFilter>())
            {
                var vs=mf.sharedMesh.vertices;
                for(int i=0;i<vs.Length;i+=48)
                {
                    var b=new Bounds(mf.transform.TransformPoint(vs[i]),Vector3.zero);for(int j=1;j<48;j++)b.Encapsulate(mf.transform.TransformPoint(vs[i+j]));
                    if(b.max.y<bb.min.y||b.min.y>bb.max.y||b.max.z<bb.min.z||b.min.z>bb.max.z||b.center.x*(east?1:-1)<13)continue;
                    var points=BroomSlice(broom,b.min.y,b.max.y);if(points.Count==0)continue;
                    shift=Mathf.Max(shift,east?points.Max(p=>p.x)-b.min.x:b.max.x-points.Min(p=>p.x));
                }
            }
            if(shift>0)broom.position+=V(east?-shift-.001f:shift+.001f,0,0);Ground(broom);
        }
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }
}
#endif
