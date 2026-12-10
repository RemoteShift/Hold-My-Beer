#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Object=UnityEngine.Object;

/// <summary>World-only lettering with a private depth-tested SDF material. Shared UI remains unchanged.</summary>
public static class Z1WorldLettering
{
    public static int Apply()
    {
        var root=GameObject.Find(Z1LandingLoungeArt.RootName);
        string dir=Z1LandingLoungeArt.Art+"/Text",sp=dir+"/Z1 World Lettering.shader";
        Directory.CreateDirectory(dir);
        if(!File.Exists(sp))
        {
            string source=File.ReadAllText("Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader");
            source=source.Replace("Shader \"TextMeshPro/Mobile/Distance Field\"","Shader \"HoldMyBeer/Level2/Z1 World Lettering\"")
                .Replace("ZTest [unity_GUIZTestMode]","ZTest LEqual")
                .Replace("#include \"TMPro_Properties.cginc\"","#include \"Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc\"");
            File.WriteAllText(sp,source);
            AssetDatabase.ImportAsset(sp,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        }
        var font=TMP_Settings.defaultFontAsset;
        string mp=Z1LandingLoungeArt.Art+"/Materials/Z1 Depth Tested World Lettering.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(mp);
        if(!material)
        {
            material=new Material(font.material){name="Z1 Depth Tested World Lettering",shader=AssetDatabase.LoadAssetAtPath<Shader>(sp)};
            AssetDatabase.CreateAsset(material,mp);
        }
        int count=0;
        foreach(var old in root.GetComponentsInChildren<TextMesh>(true).ToArray())
        {
            var go=old.gameObject;var renderer=go.GetComponent<MeshRenderer>();var local=renderer.localBounds;
            Vector3 centre=renderer.bounds.center;string text=old.text;Color color=old.color;
            float width=local.size.x*.94f,height=local.size.y+0.015f;
            // Fit lettering inside its timber backing, including signs already combined into meshes.
            var filters=old.transform.parent.GetComponentsInChildren<MeshFilter>().Where(f=>f.transform.parent==old.transform.parent).ToArray();
            if(filters.Length>0)
            {
                float min=float.MaxValue,max=float.MinValue;
                foreach(var f in filters)foreach(var p in f.sharedMesh.vertices)
                {float x=old.transform.InverseTransformPoint(f.transform.TransformPoint(p)).x;min=Mathf.Min(min,x);max=Mathf.Max(max,x);}
                if(max>min)width=Mathf.Min(width,max-min-.16f);
            }
            Object.DestroyImmediate(old);Object.DestroyImmediate(renderer);
            var tmp=go.AddComponent<TextMeshPro>();tmp.font=font;tmp.fontSharedMaterial=material;tmp.text=text;tmp.color=color;
            tmp.alignment=TextAlignmentOptions.Center;tmp.enableAutoSizing=true;tmp.fontSizeMin=.1f;tmp.fontSizeMax=100f;
            tmp.enableWordWrapping=false;tmp.overflowMode=TextOverflowModes.Overflow;tmp.rectTransform.pivot=new Vector2(.5f,.5f);
            tmp.rectTransform.sizeDelta=new Vector2(Mathf.Max(.1f,width),Mathf.Max(.04f,height));tmp.transform.position=centre;
            tmp.ForceMeshUpdate(true,true);count++;
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);return count;
    }
}
#endif
