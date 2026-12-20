using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public static class IronworksB02Study
{
    const string Root="Assets/Scenes/InProgress/Ironwork";
    const string Folder=Root+"/IronworksB02Study";
    const string Output="../B02/";
    const string Kit="Assets/AssetDataBase/Prefabs/";
    static readonly Vector2[] Sites={new(-17,-21),new(17,21),new(-23,27),new(-55,-23),
        new(53,-18),new(22,-31),new(52,30),new(-53,18)};
    static readonly string[] Models={"Workshop","RadioTower","Greenhouse","EnergyFarm",
        "Warehouse","WaterExtractor","SkrapYard","Workshop"};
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
    static void Road(float x,bool alongZ)
    {
        void Strip(string n,float u,float v,float width,float length,float y,string c)
        {
            if(alongZ)Box(n,x+u,y,v,width,.02f,length,c);
            else Box(n,v,y,u,length,.02f,width,c);
        }
        Strip("Road",0,0,9,320,.022f,"515453");
        foreach(int sign in new[]{-1,1})
        {
            for(int i=-146;i<146;i+=2)
            {
                if(alongZ?Mathf.Abs(i)<6:Mathf.Abs(i)<6||Mathf.Abs(Mathf.Abs(i)-74)<6)continue;
                Strip("Kerb",sign*5.2f,i,1.4f,1.97f,.075f,"AAA491");
                Strip("Edge",sign*4.14f,i,.11f,1.95f,.038f,"D2C9A5");
            }
        }
        for(int i=-126;i<126;i+=7)
            if(Mathf.Abs(i)>7 && (alongZ||Mathf.Abs(Mathf.Abs(i)-74)>7))
                Strip("Lane",0,i,.18f,3,.039f,"D1AF65");
    }
    static void Perimeter()
    {
        void Hall(string id,float x,float z,float w,float h,float d)
            =>Prop("Buildings/SM_Bld_"+id+"_01",x,z,w,h,d);
        Hall("Warehouse_Brick",54,58,30,15,23);
        Hall("Industrial_Medium",19,50,22,14,23);
        Hall("Warehouse_Concrete",-27,65,36,17,22);
        Hall("Industrial_Small",-56,46,20,14,22);
        Hall("Industrial_Large",-98,10,32,20,35);
        Hall("Warehouse_Brick",96,-13,28,16,33);
        Hall("Warehouse_Concrete",-53,-69,35,14,23);
        Hall("Industrial_Small",-20,-68,22,11,19);
        Hall("Industrial_Medium",30,-64,26,14,21);
        Hall("Warehouse_Brick",61,-65,20,12,22);
        Hall("SmokeStack",34,53,8,24,8);
        Hall("SmokeStack",41,44,7,21,7);
        foreach(var q in new[]{new Vector2(12,72),new(25,72),new(-55,66),new(-33,-53),new(61,-50),new(50,-54)})
            Hall("WaterTank",q.x,q.y,10,12,10);
        foreach(int x in new[]{-34,-12})
        {
            foreach(int z in new[]{41,45})Box("Crane leg",x,4,z,.7f,8,.7f,"BD7A2D");
            Box("Crane base",x,.32f,43,1.4f,.64f,6,"444444");
            Box("End carriage",x,8,43,1.25f,1,6,"C58831");
        }
        foreach(int z in new[]{41,45})Box("Bridge",-23,9,z,25,1.3f,1,"DB952E");
        Box("Trolley",-20,9.6f,43,3,1.5f,6,"AA6321");
        Box("Cable",-20,6,43,.12f,6,.12f,"303632");
        Box("Hoist",-20,3,43,.85f,1,.85f,"E09C36");
        foreach(var p in new[]{new Vector2(-55,-46),new(-42,-41),new(14,-51),new(31,37),new(-27,45),new(-21,-43)})
            Prop("Environment/Containers/SM_Prop_Container_01",p.x,p.y,10,4,6);
        var rng=new System.Random(19);
        for(int i=0;i<100;i++)
        {
            float x=rng.Next(-100,100),z=rng.Next(-105,105);
            if(Mathf.Abs(z)<36||Mathf.Abs(x)<8||Mathf.Abs(Mathf.Abs(x)-74)<8)continue;
            if(z>0&&x>-40&&x<70&&z<65)continue;
            if(z<0&&z>-56)continue;
            Prop("Environment/Tree/SM_Generic_Tree_01",x,z,6,rng.Next(4,10),6);
        }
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
    public static void Build()
    {
        Directory.CreateDirectory(Output);
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Root,"IronworksB02Study");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yard=Group("Ironworks • freight yards");
        Box("Ground",0,-.53f,0,360,1,360,"787961");
        foreach(int x in new[]{-38,38})Box("Concrete apron",x,-.05f,0,66,.1f,64,"A69C88");
        foreach(var p in Sites)
        {
            if(Mathf.Abs(p.y)<=21)continue;
            float depth=Mathf.Abs(p.y)-18;
            Box("Apron extension",p.x,-.05f,Mathf.Sign(p.y)*(32+depth/2),26,.1f,depth,"A69C88");
        }
        Road(0,false);
        foreach(int x in new[]{-74,0,74})Road(x,true);
        Perimeter();
        var pads=Group("Sites");
        var examples=Group("Occupied preview");
        var blocked=Group("IronworksDataGate");
        var ids=Regex.Matches(File.ReadAllText("Assets/AssetDataBase/Resources/Districts/Ironworks.asset"),@"m_id: (\w+)").Cast<Match>().Select(m=>m.Groups[1].Value).ToArray();
        if(ids.Distinct().Count()!=8||ids[7]!="8df548e0311657061adbf97")throw new System.Exception("Site mismatch");
        var csv=new List<string>{"id,x,z,model,bounds"};
        for(int i=0;i<8;i++)
        {
            float x=Sites[i].x,z=Sites[i].y,sign=Mathf.Sign(z);
            var pad=Group(ids[i],pads);
            pad.position=new Vector3(x,0,z);
            Box("Foundation",x,.17f,z,20,.34f,20,"C6BDA8",pad);
            Box("Access",x,.105f,sign*(Mathf.Abs(z)-5.5f)/2,6,.04f,Mathf.Abs(z)-14.5f,"B7AF9E",pad);
            Box("Ramp",x,.219f,z-sign*11,6,.035f,2.04f,"C6BDA8",pad).rotation=Quaternion.Euler(-sign*6,0,0);
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
            {
                Box("Corner",x+a*9.62f,.354f,z+b*8.46f,.32f,.022f,2.65f,"E8B44F",pad);
                Box("Corner",x+a*8.46f,.354f,z+b*9.62f,2.65f,.022f,.32f,"E8B44F",pad);
            }
            if(i==7)
                {
                Prop("Environment/Containers/SM_Prop_Container_01",x-2,z+3,12,5,7,.34f,blocked);
                for(int j=0;j<7;j++)Prop("Environment/Containers/SM_Bld_Wall_Chunk_0"+(j+1),x+j%4*4-6,z+j/4*4-4,6,4,6,.34f,blocked);
                for(int j=0;j<3;j++)Prop("Environment/Ground/SM_Env_Rubble_Pebbles_0"+(j+1),x+j*4-4,z-5,6,2,6,.35f,blocked);
            }
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetDataBase/Buildings/Model/Prefabs/Buildings/"+Models[i]+".prefab");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.transform.SetParent(examples,false);
            model.transform.SetPositionAndRotation(new Vector3(x,.34f,z),Quaternion.identity);
            csv.Add($"{ids[i]},{x},{z},{Models[i]},\"{Measure(model)}\"");
        }
        File.WriteAllLines(Output+"sites.csv",csv);
        var sun=Group("Afternoon").gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(51,-26,0);
        sun.color=new Color(1,.935f,.83f);
        sun.intensity=1.15f;
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.68f;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.68f,.73f,.8f);
        var cam=Group("Entry").gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.orthographic=true;
        cam.orthographicSize=64;
        cam.transform.rotation=Quaternion.Euler(35,40,0);
        cam.transform.position=cam.transform.up*3-cam.transform.forward*180;
        var pan=cam.gameObject.AddComponent<IronworksPan>();
        pan.populatedPreview=examples.gameObject;
        pan.blockedPreview=blocked.gameObject;
        examples.gameObject.SetActive(false);
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B02.unity"))throw new System.Exception("Save failed");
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

