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
using Object = UnityEngine.Object;

/// <summary>Room-one review corrections. Does not move gameplay anchors or edit shared assets.</summary>
public static class Z1LandingLoungeRevision2
{
    const float Floor=6.327f, West=-16.218f, East=14.214f, North=21.220f, South=-4.536f;
    const string Art=Z1LandingLoungeArt.Art;
    static Transform root, revision, architecture, furniture, service, displays, wear;
    static Material oak, walnut, trim, walls, iron, copper, chalk, wax, stain;
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Static;
    static readonly List<string> changes=new List<string>();
    static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    static object Call(string name,params object[] args){return typeof(Z1LandingLoungeArt).GetMethod(name,Private).Invoke(null,args);}
    static void Field(string name,object value){typeof(Z1LandingLoungeArt).GetField(name,Private).SetValue(null,value);}
    static Material Mat(string name){return AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/"+name+".mat");}
    static Transform Group(string name,Transform parent){return (Transform)Call("Group",name,parent);}
    static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,Transform parent,float yaw=0)
    {return (GameObject)Call("Box",name,p,size,mat,parent,(Quaternion?)Quaternion.Euler(0,yaw,0));}
    static GameObject Prop(string name,Vector3 p,float width,float yaw,Transform parent)
    {return (GameObject)Call("Prop",name,p,width,yaw,parent);}
    static Bounds Bounds(Transform t)
    {
        var rs=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)).ToArray();
        if(rs.Length==0)return new Bounds(t.position,Vector3.zero);
        var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static void Centre(Transform t,float x,float z)
    {var b=Bounds(t);t.position+=V(x-b.center.x,0,z-b.center.z);}
    static void Ground(Transform t,float y=Floor){if(t.name.Contains("Runner")&&Mathf.Abs(y-Floor)<.01f)y+=.003f;t.position+=V(0,y-Bounds(t).min.y,0);}
    static void Wall(Transform t,int axis,float plane,bool high)
    {var b=Bounds(t);var p=t.position;p[axis]+=plane-(high?b.max[axis]:b.min[axis]);t.position=p;}
    static Transform Named(string name){return root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);}
    static void Obstacle(GameObject g){Call("FurnitureObstacle",g);}

    [MenuItem("Tools/Hold My Beer/Level 2/Apply Z1 Review Corrections")]
    public static void Apply()
    {
        if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/_Testing/Scenes/Level 2.unity")throw new InvalidOperationException("Open Level 2 in Edit mode.");
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;
        if(root.Find("08 - Reviewed stair enclosure and inhabited details"))throw new InvalidOperationException("Review corrections already applied.");
        architecture=root.Find("01 - Fitted wall finishes and stair joinery");furniture=root.Find("03 - Inhabited lounge groups");
        service=root.Find("04 - Stocked bar and copper still");displays=root.Find("05 - Notices, windows and personal belongings");wear=root.Find("06 - Local wear, wax and unfinished meals");
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        trim=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Golden Oak Trim.mat");
        walls=Mat("Z1 Warm Horizontal Timber");iron=Mat("Z1 Aged Iron");copper=Mat("Z1 Hammered Still Copper");chalk=Mat("Z1 Specials Chalkboard");wax=Mat("Z1 Pooled Candle Wax");stain=Mat("Z1 Drink Rings and Scuffs");
        foreach(var pair in new[]{new{name="oak",mat=oak},new{name="walnut",mat=walnut},new{name="trim",mat=trim},new{name="walls",mat=walls},new{name="iron",mat=iron},new{name="copper",mat=copper},new{name="chalk",mat=chalk},new{name="wax",mat=wax},new{name="stain",mat=stain}})Field(pair.name,pair.mat);
        var prefabs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab")){string p=AssetDatabase.GUIDToAssetPath(guid),n=Path.GetFileNameWithoutExtension(p);if(!prefabs.ContainsKey(n))prefabs.Add(n,p);}
        Field("prefabs",prefabs);
        revision=Group("08 - Reviewed stair enclosure and inhabited details",root);
        RefillLighting();
        StairEnclosure();
        ClearAndArrangeSeating();
        RepairServiceCorner();
        FitWallDisplays();
        ContactJoinery();
        ServiceCabinet();
        foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Decor -")))
        {var b=Bounds(t);if(b.min.y>6.15f&&b.min.y<6.60f&&!t.name.Contains("Window"))Ground(t);}
        FinishDetails();
        Call("BakeRecursive",revision);Call("BakeRecursive",wear);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);
        Directory.CreateDirectory("Captures/Z1/Revision2");File.WriteAllLines("Captures/Z1/Revision2/changes.txt",changes);
        Selection.activeGameObject=revision.gameObject;
    }

    static void RefillLighting()
    {
        var scene=root.gameObject.scene;
        var barrel=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BeerSource>(true)).First(s=>s.name=="Barrel Centre"&&s.transform.position.y>6);
        var tap=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BeerSource>(true)).First(s=>s.name=="Beer Tap"&&s.transform.position.y>6&&s.transform.position.x>0);
        if(Vector3.Distance(barrel.transform.position,V(-15.15f,6.54f,-3.38f))>.02f||Vector3.Distance(tap.transform.position,V(13.61f,6.33f,12.81f))>.02f)throw new InvalidOperationException("Refill positions differ from the original scene; inspect before continuing.");
        var reference=EditorSceneManager.OpenPreviewScene("Assets/_Testing/Scenes/Level 1.unity");
        try
        {
            var light=reference.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>(true)).First(l=>l.name=="Warm Tap Accent - Barrel Centre");
            var copy=Object.Instantiate(light.gameObject);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy,scene);copy.name="Z1 Barrel Refill Accent - matched to Level 1";copy.transform.SetParent(revision,true);
            copy.transform.position=barrel.transform.position+V(.66f,2.92f,.17f);copy.transform.rotation=light.transform.rotation;copy.SetActive(true);
        }
        finally{EditorSceneManager.ClosePreviewScene(reference);}
        // The source remains at its original height; the support meets its existing stand.
        var rs=barrel.GetComponentsInChildren<MeshRenderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
        float height=b.min.y-Floor;
        if(height>.015f)Box("Fitted oak bearing plinth under original refill stand",V(b.center.x,Floor+height*.5f,b.center.z),V(b.size.x+.12f,height,b.size.z+.12f),oak,revision);
        changes.Add("Refill locations unchanged. Tap accent retained; barrel accent copied from Level 1 (intensity 40, range 3.705794, spot angle 52.82618). Added fitted support beneath the original barrel stand.");
    }
    static void EnclosureRun(Transform p,Vector3 a,Vector3 b)
    {
        var centre=(a+b)*.5f;bool alongX=Mathf.Abs(a.x-b.x)>Mathf.Abs(a.z-b.z);float length=Vector3.Distance(a,b);float h=4.60f;
        var wall=Box("Warm boarded stairwell wall",V(centre.x,6.30f+h*.5f,centre.z),alongX?V(length,h,.22f):V(.22f,h,length),walls,p);
        var wm=wall.GetComponent<MeshFilter>().sharedMesh;var wv=wm.vertices;var wn=wm.normals;var wu=wm.uv;
        for(int i=0;i<wu.Length;i++){var q=wall.transform.TransformPoint(wv[i]);if(Mathf.Abs(wn[i].y)<.6f)wu[i]=new Vector2((alongX?q.x:q.z)/4f,q.y/3.8f);}
        wm.uv=wu;wm.RecalculateTangents();
        Box("Solid walnut lower panelling",V(centre.x,7.01f,centre.z),alongX?V(length,1.42f,.25f):V(.25f,1.42f,length),walnut,p);
        foreach(float y in new[]{6.43f,7.76f,10.76f})Box("Fitted oak enclosure rail",V(centre.x,y,centre.z),alongX?V(length+.08f,.12f,.30f):V(.30f,.12f,length+.08f),y>10?walnut:trim,p);
        int n=Mathf.CeilToInt(length/1.25f);for(int i=0;i<=n;i++){var q=Vector3.Lerp(a,b,i/(float)n);Box("Panel stile and post",V(q.x,7.02f,q.z),alongX?V(.09f,1.18f,.28f):V(.28f,1.18f,.09f),trim,p);}
        foreach(var q in new[]{a,b})Box("Walnut enclosure end post",V(q.x,8.57f,q.z),V(.28f,4.54f,.28f),walnut,p);
    }
    static void StairEnclosure()
    {
        var stair=root.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="North Quarter-Turn Stair");
        var railNames=new[]{"Deck edge above recess","Deck notch west","Deck notch south","Upper landing west","Upper landing outside","Upper landing back"};
        foreach(var group in stair.GetComponentsInChildren<Transform>(true).Where(t=>railNames.Contains(t.name)))foreach(var r in group.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        var p=Group("Solid timber stairwell enclosure - existing collision retained",revision);
        EnclosureRun(p,V(-16.18f,0,16.04f),V(-8.40f,0,16.04f));
        EnclosureRun(p,V(-8.40f,0,14.61f),V(-8.40f,0,16.04f));
        EnclosureRun(p,V(-8.40f,0,14.61f),V(-6.57f,0,14.61f));
        EnclosureRun(p,V(-6.57f,0,14.61f),V(-6.57f,0,18.56f));
        Box("Oak arrival portal lintel",V(-5.55f,10.61f,14.55f),V(2.26f,.30f,.32f),walnut,p);
        // Close the thin eave slit without changing the roof shape or the floor opening.
        foreach(float x in new[]{-16.16f,14.15f})Box("Solid eave closure and bearing ledger",V(x,10.76f,8.35f),V(.44f,.50f,26.4f),walnut,p);
        Call("Sign","Landing welcome notice",V(-12.2f,9.03f,15.90f),V(3.55f,1.05f,.10f),"UPSTAIRS AT THE GREEN WELL\nSETTLE IN / MIND THE STAIRS",0f,p,.28f);
        Call("Lantern",V(-15.15f,9.03f,15.69f),0f,p,3.1f,5.2f);
        Call("Lantern",V(-9.10f,9.03f,15.69f),0f,p,3.1f,5.2f);
        changes.Add("Blueprint dashed boundary is the stairwell railing. Replaced its lounge-facing visual with solid timber panelling; retained stair flights, real stair handrails, the arrival opening and every original collider.");
    }

    static void ClearAndArrangeSeating()
    {
        foreach(Transform t in wear.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
        foreach(var t4 in furniture.GetComponentsInChildren<Transform>(true).Where(t=>t&&t.name=="Decor - T4").ToArray())
            foreach(var t in t4.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Tabletop Props and Lighting"||t.name=="Tabletop Props").ToArray())if(t)Object.DestroyImmediate(t.gameObject);
        var groups=new[]{Named("First pair - the pulled-out chair is an existing gameplay prop"),Named("Second pair - existing pushable chair retained"),Named("West wall settle and quiet drinks table"),Named("Window-side conversation nook")};
        foreach(var group in groups)foreach(var light in group.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(light.gameObject);
        foreach(var group in groups)
            foreach(Transform t in group.Cast<Transform>().Where(t=>t.name.StartsWith("Decor -")&&!t.name.Contains("table-round")&&!t.name.Contains("chair-")&&t.name!="Decor - T4").ToArray())Object.DestroyImmediate(t.gameObject);
        var bench=Named("Handcrafted oak settle");var bb=Bounds(bench);var pivot=Group("Panelled settle by the stairwell",furniture);pivot.position=V(bb.center.x,Floor,bb.center.z);bench.SetParent(pivot,true);pivot.rotation=Quaternion.Euler(0,90,0);Centre(pivot,-12.2f,15.29f);Ground(pivot);Obstacle(bench.gameObject);
        var west=groups[2];var table=west.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - table-round-a-fantasy");Centre(table,-12.20f,13.68f);Ground(table);
        var chair=west.GetComponentsInChildren<Transform>().First(t=>t.name=="Decor - chair-folding-a-fantasy");Centre(chair,-10.60f,13.55f);Ground(chair);
        var north=groups[3];var chairs=north.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Decor - chair-")).ToArray();Centre(chairs[0],4.71f,17.72f);Centre(chairs[1],7.64f,19.57f);foreach(var t in chairs)Ground(t);
        foreach(var group in groups)
        {
            var tabletop=group.GetComponentsInChildren<Transform>().First(t=>t.name=="T4 Table"||t.name=="Decor - table-round-a-fantasy"||t.name=="Decor - table-round-b-fantasy");
            var b=Bounds(tabletop);bool round=tabletop.name.Contains("round");TableSetting(group,V(b.center.x,b.max.y,b.center.z),round?.72f:1f);
        }
        var hat=groups[0].GetComponentsInChildren<Transform>().First(t=>t.name=="Cowboy Hat");var hb=Bounds(hat);hat.localScale*=.85f/Mathf.Max(hb.size.x,hb.size.z);Centre(hat,-7.16f,7.14f);Ground(hat,Bounds(groups[0].GetComponentsInChildren<Transform>().First(t=>t.name=="T4 Table")).max.y);
        var coat=Named("Decor - Freestanding Coat Tree");Centre(coat,-15.05f,14.60f);Ground(coat);
        var boots=root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Decor - boot-rain-dirty-")).ToArray();Centre(boots[0],-15.46f,13.26f);Centre(boots[1],-15.02f,13.18f);foreach(var t in boots)Ground(t);
        var bag=Named("Decor - haversack-closed");Centre(bag,-13.1f,15.29f);Ground(bag,6.917f);
        changes.Add("Removed duplicated tabletop sets and rebuilt four separated, supported drink/snack settings. Moved the settle beside the stair enclosure, gave its coat tree/boots/bag separate footprints, and cleared chairs from the small round tables. Original pushable chairs retained.");
    }
    static void TableSetting(Transform parent,Vector3 c,float spacing)
    {
        float y=c.y;
        Prop("bottle-beer-full-summer-camp",c+V(-.55f*spacing,0,.11f*spacing),.17f,22,parent);
        Prop("bottle-beer-empty-summer-camp",c+V(.69f*spacing,0,-.23f*spacing),.16f,71,parent);
        Prop("beer-glass-wood-a-full-fantasy",c+V(-.35f*spacing,0,-.36f*spacing),.28f,18,parent);
        Prop("beer-glass-wood-a-fantasy",c+V(.51f*spacing,0,.31f*spacing),.27f,121,parent);
        var bowl=Prop("bread-bowl",c+V(.05f,0,-.05f),.34f,12,parent);
        float snackY=Bounds(bowl.transform).min.y+.065f;
        for(int i=0;i<4;i++)Prop(i%2==0?"cashew":"chestnut-a",V(c.x-.02f+i*.045f,snackY,c.z-.07f+(i%2)*.05f),.032f,37*i,parent);
        var candle=Prop("candle-table-a-lit-fantasy",c+V(-.63f*spacing,0,.33f*spacing),.20f,0,parent);
        Call("Practical","Quiet table candle pool",Bounds(candle.transform).center+V(0,.12f,0),1.4f,3.6f,parent,true);
        Call("Ring",c+V(.25f*spacing,.001f,.29f*spacing),.092f,.012f,stain,wear,286f,30f);
        Call("Ring",c+V(-.63f*spacing,.001f,.33f*spacing),.083f,.026f,wax,wear,320f,22f);
    }
    static void RepairServiceCorner()
    {
        // The original bar already has a complete counter set. Remove the redundant added copies,
        // including the bottle that was outside the counter footprint.
        foreach(var t in service.Cast<Transform>().Where(t=>t.name.StartsWith("Decor -")).ToArray())
        {var b=Bounds(t);if(b.min.y>7.3f&&b.min.y<7.9f)Object.DestroyImmediate(t.gameObject);}
        foreach(var extra in service.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - South -17 - Stocked Wall Shelves").ToArray())Object.DestroyImmediate(extra.gameObject);
        var bank=Named("East bar - fully stocked backbar with oak lips");var shelves=bank.Cast<Transform>().Where(t=>t.name=="Decor - Stocked Shelf 1").OrderBy(t=>t.position.z).ToArray();
        for(int i=0;i<shelves.Length;i++){var p=shelves[i].position;p.z=new[]{7.30f,9.45f,11.15f}[i];shelves[i].position=p;Wall(shelves[i],0,East,true);Ground(shelves[i]);}
        foreach(var t in Named("North wall still-service shelving and grain stores").Cast<Transform>()){Wall(t,2,North,true);Ground(t);}
        var crate=service.Cast<Transform>().First(t=>t.name=="Decor - crate-wood-a-short-fantasy");Centre(crate,10.95f,19.75f);Ground(crate);
        foreach(var t in service.Cast<Transform>().Where(t=>t.name=="Decor - stool-wooden").ToArray())Object.DestroyImmediate(t.gameObject);
        var stools=Group("Proper bar-height oak stools - clear of the Powder Keg",revision);
        foreach(float z in new[]{6.55f,8.55f,13.55f})
        {
            var stool=Group("Oak bar stool at "+z,stools);Vector3 c=V(11.15f,Floor,z);
            var seat=(Mesh)Call("Lathe","Round oak stool seat",new[]{new Vector2(0,.72f),new Vector2(.24f,.72f),new Vector2(.255f,.745f),new Vector2(.24f,.80f),new Vector2(0,.80f)},12);
            var sg=(GameObject)Call("MeshObject","Thick rounded oak seat",seat,oak,stool);sg.transform.position=c;
            for(int i=0;i<3;i++){float a=(30+i*120)*Mathf.Deg2Rad;var foot=c+V(Mathf.Cos(a)*.20f,.002f,Mathf.Sin(a)*.20f);var top=c+V(Mathf.Cos(a)*.15f,.745f,Mathf.Sin(a)*.15f);Call("Beam","Splayed stool leg",foot,top,.065f,.065f,walnut,stool);}
            var points=new List<Vector3>();for(int i=0;i<=24;i++){float a=i*Mathf.PI*2/24;points.Add(c+V(Mathf.Cos(a)*.18f,.28f,Mathf.Sin(a)*.18f));}
            Call("Tube","Z1 R2 Stool Foot Ring "+z,points,.018f,iron,stool);
            Ground(stool);Obstacle(stool.gameObject);
        }
        var still=Named("Decorative copper still - no refill or interaction behaviour");
        foreach(var mf in still.GetComponentsInChildren<MeshFilter>())
        {
            var path=AssetDatabase.GetAssetPath(mf.sharedMesh);if(!path.StartsWith(Art+"/Meshes/"))continue;
            var m=mf.sharedMesh;var v=m.vertices;bool edit=false;for(int i=0;i<v.Length;i++){var p=mf.transform.TransformPoint(v[i]);if(p.y>=6.30f&&p.y<6.36f){p.y=Floor;v[i]=mf.transform.InverseTransformPoint(p);edit=true;}}
            if(edit){m.vertices=v;m.RecalculateBounds();EditorUtility.SetDirty(m);}
        }
        var label=Named("Still house label");label.position+=V(0,0,.07f);
        foreach(float x in new[]{12.10f,12.74f})Box("Iron label stand-off fixed to boiler band",V(x,7.35f,17.82f),V(.08f,.07f,.19f),iron,revision);
        var edge=Named("Service edge - supplies, swept dirt and personal belongings");var sacks=edge.Cast<Transform>().Where(t=>t.name=="Decor - bag-standing-farm").ToArray();foreach(var s in sacks)Centre(s,-14.48f,1.05f);
        foreach(var broom in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - broom-old"))
        {bool east=broom.position.x>0;broom.rotation=Quaternion.AngleAxis(east?-12f:12f,Vector3.forward)*broom.rotation;Ground(broom);Wall(broom,0,east?East:West,east);}
        changes.Add("Removed the redundant overlapping shelf assembly, separated service stock, rebuilt bar stools at useful seat height and moved them out of the Powder Keg's footprint. Floor supports and boiler label brackets now meet their surfaces.");
    }
    static void FitWallDisplays()
    {
        foreach(var t in displays.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - Southwest Six-Pane Window"))
        {if(t.position.x>13)Wall(t,0,East,true);else if(t.position.x<-15)Wall(t,0,West,false);else Wall(t,2,North,true);}
        foreach(var t in displays.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Decor - Wanted notice - 1"||t.name=="Decor - Wanted notice - 2"||t.name=="Decor - South Antlers and Shotgun"))Wall(t,2,South,false);
        Wall(Named("Decor - Bison trophy - west wall"),0,West,false);Wall(Named("Decor - Wagon wheel - southeast wall"),0,East,true);
        Wall(Named("House specials"),0,East,true);Wall(Named("Upstairs house rules"),0,West,false);
        var green=Named("Green Well upper lounge");green.position+=V(0,0,.03f);
        var lamps=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - lantern-storm").ToArray();
        foreach(var lamp in lamps)
        {
            var group=lamp.parent;var centre=lamp.position;
            var plate=group.GetComponentsInChildren<Transform>().Where(t=>t.name=="Aged iron lantern wall plate").OrderBy(t=>(t.position-centre).sqrMagnitude).FirstOrDefault();
            if(!plate||Vector3.Distance(plate.position,centre)>.6f)continue;
            var fixture=Group("Fitted wall sconce "+centre.x+" "+centre.z,group);fixture.position=centre;
            var parts=group.Cast<Transform>().Where(t=>t==lamp||((t.name=="Aged iron lantern wall plate"||t.name=="Forged lantern bracket"||t.name=="Amber lantern pool")&&Vector3.Distance(t.position,centre)<.65f)).ToArray();
            foreach(var t in parts)t.SetParent(fixture,true);
            int axis;float plane;bool high;
            if(centre.x>13){axis=0;plane=East;high=true;if(centre.z>7&&centre.z<9)fixture.position+=V(0,0,8.40f-centre.z);}
            else if(centre.x<-15.5f){axis=0;plane=West;high=false;}
            else if(centre.z<0){axis=2;plane=(Mathf.Abs(centre.x-7.64f)<.1f||Mathf.Abs(centre.x-11.36f)<.1f)?-4.26f:South;high=false;}
            else if(centre.z>15.5f){axis=2;plane=15.915f;high=true;}
            else{axis=2;plane=15.52f;high=true;}
            var b=Bounds(plate);var p=fixture.position;p[axis]+=plane-(high?b.max[axis]:b.min[axis]);fixture.position=p;
        }
        changes.Add("Windows, notices, trophies, wall signs and lantern backplates fitted to their actual wall/post planes. Shifted the east bar sconce into the gap between shelf banks.");
    }
    static void ContactJoinery()
    {
        foreach(string name in new[]{"Oak panels, chair rails and bearing plates","Load bearing wall posts"})
        {
            var group=Named(name);foreach(var mf in group.GetComponentsInChildren<MeshFilter>())
            {
                if(!AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(Art+"/Meshes/"))continue;
                var m=mf.sharedMesh;var v=m.vertices;
                for(int i=0;i<v.Length;i++){if(v[i].x>13.7f)v[i].x+=.10f;if(v[i].z>20.7f)v[i].z+=.09f;if(v[i].z<-4.1f)v[i].z-=.03f;}
                m.vertices=v;m.RecalculateBounds();EditorUtility.SetDirty(m);
            }
        }
        var alcove=Group("Recipe alcove fitted bearing blocks",revision);
        foreach(float x in new[]{-4.05f,1.38f})Box("Walnut pilaster backing to wall",V(x,8.38f,15.83f),V(.22f,4.12f,.21f),walnut,alcove);
        Box("Recipe header wall connection",V(-1.34f,10.2f,15.83f),V(5.65f,.36f,.21f),walnut,alcove);
        changes.Add("East and north joinery back faces brought into the wall finish; recipe alcove pilasters/header now have fitted wall-bearing blocks.");
    }
    static void ServiceCabinet()
    {
        var p=Group("West wall service cabinet and unfinished supper",revision);
        var cabinet=Prop("cabinet-ground-wood",V(-15.55f,Floor,9.35f),1.85f,270,p);Wall(cabinet.transform,0,West,false);Ground(cabinet.transform);Obstacle(cabinet);
        var b=Bounds(cabinet.transform);float top=b.max.y;float x=b.center.x;
        Prop("jug-milk-metal-a",V(x,top,9.83f),.29f,15,p);
        Prop("basket-bread-braided-fantasy",V(x,top,9.18f),.47f,75,p);
        Prop("can-mystery-handle-closed",V(x,top,8.76f),.21f,20,p);
        Call("Sign","Service cupboard notice",V(West+.055f,8.91f,9.35f),V(1.50f,.70f,.10f),"CLEAN MUGS\nHELP YOURSELF",270f,p,.22f);
        // Local wear follows the moved seating rather than remaining suspended at its old table height.
        foreach(var c in new[]{V(-12.2f,Floor+.001f,13.68f),V(2.38f,Floor+.001f,3.34f),V(-5.87f,Floor+.001f,5.99f)})
            for(int i=0;i<3;i++)Box("Small local chair-foot scuff",c+V(i*.15f,0,(i%2)*.15f),V(.14f,.002f,.015f),stain,wear,12+i*17);
        changes.Add("Added a supported wall service cabinet with bread, a metal jug and a closed service tin; kept the centre of the room open and rebuilt wear at the new furniture positions.");
    }
    static void FinishDetails()
    {
        var cabinet=Named("Decor - cabinet-ground-wood");cabinet.rotation=Quaternion.Euler(0,90,0);Centre(cabinet,Bounds(cabinet).center.x,9.35f);Wall(cabinet,0,West,false);Ground(cabinet);
        foreach(var broom in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - broom-old"))
        {Centre(broom,Bounds(broom).center.x,broom.position.x>0?-3.80f:3.0f);Ground(broom);Wall(broom,0,broom.position.x>0?East:West,broom.position.x>0);}
        foreach(var runner in root.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Decor - Saloon Woven Runner")))Ground(runner);
        foreach(var fixture in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Fitted wall sconce ")))
        {if(fixture.position.x<-15.4f&&Mathf.Abs(fixture.position.z-9.0f)<.2f)fixture.position+=V(0,0,1.65f);}
        if(!revision.Find("Clean mug service shelf"))
        {
            var shelf=Group("Clean mug service shelf",revision);
            Box("Oak wall shelf with fitted back edge",V(-16.04f,8.08f,9.35f),V(.36f,.08f,1.65f),oak,shelf);
            foreach(float z in new[]{8.76f,9.94f})Box("Walnut shelf corbel",V(-16.10f,7.92f,z),V(.24f,.24f,.12f),walnut,shelf);
            foreach(float z in new[]{8.90f,9.35f,9.80f})Prop("beer-glass-wood-a-fantasy",V(-16.02f,8.12f,z),.24f,90,shelf);
        }
        // Set the snack pieces onto the actual interior of their bowl, then remove the authoring collider.
        foreach(var bowl in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - bread-bowl"))
        {
            var mf=bowl.GetComponent<MeshFilter>();if(!mf)continue;var mc=bowl.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;
            Physics.SyncTransforms();var bb=Bounds(bowl);
            foreach(Transform snack in bowl.parent)
            {
                if(snack.name!="Decor - cashew"&&snack.name!="Decor - chestnut-a")continue;
                var sb=Bounds(snack);if(Vector2.Distance(new Vector2(sb.center.x,sb.center.z),new Vector2(bb.center.x,bb.center.z))>.4f)continue;
                RaycastHit hit;if(mc.Raycast(new Ray(V(sb.center.x,bb.max.y+.15f,sb.center.z),Vector3.down),out hit,.5f))Ground(snack,hit.point.y+.001f);
            }
            Object.DestroyImmediate(mc);
        }
        foreach(var bank in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Decor - Stocked Shelf 1"||t.name=="Decor - Stocked Shelf 2"))
        {
            var shelf=bank.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m=>m.name=="shelf-simple-a-fantasy");if(!shelf)continue;
            var mc=shelf.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=shelf.sharedMesh;Physics.SyncTransforms();
            foreach(Transform item in bank)
            {
                if(item==shelf.transform||item.GetComponentsInChildren<Renderer>().Length==0)continue;
                var b=Bounds(item);RaycastHit hit;
                if(mc.Raycast(new Ray(V(b.center.x,b.min.y+.10f,b.center.z),Vector3.down),out hit,.50f)&&hit.normal.y>.5f)
                {float delta=hit.point.y+.001f-b.min.y;if(Mathf.Abs(delta)>.002f&&Mathf.Abs(delta)<.20f)item.position+=V(0,delta,0);}
            }
            Object.DestroyImmediate(mc);
        }
    }
    public static void FinishContactReview()
    {
        root=GameObject.Find(Z1LandingLoungeArt.RootName).transform;revision=root.Find("08 - Reviewed stair enclosure and inhabited details");
        oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Polished Oak.mat");
        walnut=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Testing/Art/Main Menu/Counter Recessed Walnut.mat");
        var prefabs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab")){string p=AssetDatabase.GUIDToAssetPath(guid),n=Path.GetFileNameWithoutExtension(p);if(!prefabs.ContainsKey(n))prefabs.Add(n,p);}Field("prefabs",prefabs);
        FinishDetails();Call("BakeRecursive",revision);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);
    }
}
#endif
