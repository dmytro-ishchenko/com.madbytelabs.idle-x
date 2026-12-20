using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public static class IronworksB03Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB03Study";
    const string Output="../B03/";
    const string Kit="Assets/AssetDataBase/Prefabs/";
    static readonly Dictionary<string,Material> Palette=new();
    static Transform yard;
    static Transform Group(string name,Transform parent=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    static Transform Box(string name,float x,float y,float z,float w,float h,float d,string color,Transform group=null)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name=name;
        g.transform.SetParent(group?group:yard,false);
        g.transform.position=new Vector3(x,y,z);
        g.transform.localScale=new Vector3(w,h,d);
        if(!Palette.TryGetValue(color,out var mat))
        {
            string path=Folder+"/"+color+".mat";
            mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ColorUtility.TryParseHtmlString("#"+color,out var c);
                mat.color=c;
                mat.SetFloat("_Smoothness",.05f);
                AssetDatabase.CreateAsset(mat,path);
            }
            Palette[color]=mat;
        }
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g.transform;
    }
    static Bounds Measure(GameObject g)
    {
        var rs=g.GetComponentsInChildren<MeshRenderer>();
        var b=rs.First().bounds;
        foreach(var r in rs)b.Encapsulate(r.bounds);
        return b;
    }
    static void Prop(string file,float x,float z,float w,float h,float d,float y=0,Transform parent=null)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+file+".prefab");
        if(!asset)throw new System.Exception(file);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        var t=g.transform;
        t.SetParent(parent?parent:yard,false);
        var s=Measure(g).size;
        t.localScale*=Mathf.Min(w/s.x,h/s.y,d/s.z);
        var b=Measure(g);
        t.position+=new Vector3(x-b.center.x,y-b.min.y,z-b.center.z);
    }
    static void Capture(Camera cam,IronworksPan pan,float offset,string file,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);
        var previous=RenderTexture.active;
        cam.targetTexture=rt;
        cam.aspect=(float)w/h;
        if(!float.IsNaN(offset))pan.SetPan(offset);
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);
        tex.Apply();
        File.WriteAllBytes(Output+file+".png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        RenderTexture.active=previous;
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
    }
    static void Furnace()
    {
        Box("Plant slab",36,-.08f,54,55,.24f,26,"867D71");
        Box("Boiler house",36,4.6f,52,15,9.2f,16,"9F5238");
        Box("Cornice",36,9.25f,52,15.7f,.48f,16.6f,"5C5050");
        Box("Tar roof",36,9.51f,52,14.6f,.1f,15.6f,"40454A");
        Box("Loading apron",35,.03f,37,12,.06f,10,"867D71");
        Box("Roof vent",39,10,56,5,.92f,3,"646465");
        for(int i=0;i<8;i++)Box("Louvre",37+i*.55f,10.5f,56,.28f,.14f,2.8f,"333C3F");
        Box("Sill",36,4.18f,43.8f,15.2f,.2f,.45f,"D3A06A");
        Box("Lintel",36,8.2f,43.8f,15.2f,.24f,.45f,"724635");
        foreach(int x in new[]{30,33,36,39,42})
        {
            Box("Pier",x,.5f+4,44,.45f,9,.65f,"C18257");
            if(x==42)continue;
            Box("Glass",x+1.5f,6,43.93f,2.45f,3,.2f,"273847");
            Box("Frame",x+1.5f,6,43.8f,.12f,3,.13f,"6E706B");
            Box("Mullion",x+1.5f,6,43.8f,2.45f,.14f,.13f,"6E706B");
        }
        for(int z=46;z<60;z+=3)
        {
            Box("Tall windows",28.45f,5.75f,z,.2f,4,2.3f,"31414A");
            Box("Rail",28.3f,6,z,.2f,.15f,2.4f,"94908B");
        }
        Box("Shutter",36,1.87f,43.8f,5,3.65f,.3f,"42505A");
        Box("Loading hood",36,3.96f,43,6,.34f,2.6f,"68645A");
        for(int i=0;i<8;i++)Box("Slats",36,.4f+i*.4f,43.62f,5,.07f,.08f,"30363A");
        foreach(float x in new[]{33.5f,39.5f})
        {
            float z=x<35?54:48;
            Box("Flue seat",x,10,z,5,.9f,5,"736557");
            Prop("Buildings/SM_Bld_SmokeStack_01",x,z,7,x<35?20:17,7,10.45f);
        }
        Prop("Buildings/SM_Bld_Refinery_01",18,53,19,15,21,.05f);
        Prop("Buildings/SM_Bld_Warehouse_Brick_01",54,57,20,14,21,.05f);
        foreach(float x in new[]{26,45})
        {
            foreach(float z in new[]{48,50})
                Box("Pipe support",x,3,z,.35f,6,.35f,"5A4D40");
            Box("Crossbar",x,6,49,.45f,.35f,3,"BA8449");
        }
        foreach(float z in new[]{48.3f,49.7f})
        {
            Box("Duct",25,6.58f,z,9,.8f,.8f,"925B37");
            Box("Duct",46,6.58f,z,6,.8f,.8f,"925B37");
        }
    }
    public static void Build()
    {
        Directory.CreateDirectory(Output);
        const string root="Assets/Scenes/InProgress/Ironwork";
        if(!AssetDatabase.IsValidFolder(root))AssetDatabase.CreateFolder("Assets/Scenes/InProgress","Ironwork");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB03Study");
        var scene=EditorSceneManager.OpenScene(root+"/IronworksB02Study/Ironworks_B02.unity");
        var old=GameObject.Find("Ironworks • freight yards").transform;
        var replace=old.Cast<Transform>().Where(t=>t.name.StartsWith("SM_Bld_SmokeStack")||
            ((t.name.StartsWith("SM_Bld_Industrial_Medium")||t.name.StartsWith("SM_Bld_Warehouse_Brick"))&&Measure(t.gameObject).center.z>35)).ToArray();
        if(replace.Length!=4)throw new System.Exception("Unexpected background "+replace.Length);
        foreach(var t in replace)Object.DestroyImmediate(t.gameObject);
        yard=Group("Boiler house",old);
        var freight=old.Cast<Transform>().Single(t=>t.name.StartsWith("SM_Prop_Container")&&Vector3.Distance(Measure(t.gameObject).center,new Vector3(31,1.5f,37))<4);
        Object.DestroyImmediate(freight.gameObject);
        Furnace();
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var blocked=pan.blockedPreview.transform;
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B03.unity",true))throw new System.Exception("Save failed");
        AssetDatabase.SaveAssets();
        Capture(cam,pan,0,"warmup",648,1440);
        foreach(string state in new[]{"entry","full"})
        {
            examples.gameObject.SetActive(state=="full");
            blocked.gameObject.SetActive(state=="entry");
            Capture(cam,pan,0,state+"-wide",2400,1920);
            foreach(int width in new[]{648,1080})
            foreach(int side in new[]{-1,0,1})
                Capture(cam,pan,side*100,state+"-"+width+"-"+(side+1),width,1440);
        }
        cam.aspect=.45f;
        pan.SetPan(0);
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var drag=typeof(IronworksPan).GetMethod("DragBy",flags);
        var glide=typeof(IronworksPan).GetMethod("Glide",flags);
        var offsets=new List<string>();
        Directory.CreateDirectory(Output+"motion");
        for(int frame=0;frame<138;frame++)
        {
            float delta=frame>=8 && frame<25?-2.1f:frame>=52 && frame<70 || frame>=84 && frame<102?2.15f:0;
            if(delta!=0)drag.Invoke(pan,new object[]{delta,1f/24});
            else glide.Invoke(pan,new object[]{1f/24});
            offsets.Add(pan.Offset.ToString("F5",System.Globalization.CultureInfo.InvariantCulture));
            Capture(cam,pan,float.NaN,"motion/"+frame.ToString("D3"),324,720);
        }
        File.WriteAllLines(Output+"motion/offsets.txt",offsets);
    }
}

