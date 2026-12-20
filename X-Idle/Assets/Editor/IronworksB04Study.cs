using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public static class IronworksB04Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB04Study";
    const string Output="../B04/";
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
    // One material per surface. Joints and weathering stay in the albedo.
    static void Surface(Transform t,string name,int w,int h,int style)
    {
        var rng=new System.Random(31+style);
        int W=w*32,H=h*32;
        var a=new Color32[W*H];
        float Noise(float x,float z,float f)=>Mathf.PerlinNoise(25+x*f,31+z*f)-.5f;
        for(int j=0;j<H;j++)for(int i=0;i<W;i++)
        {
            float x=i/32f,z=j/32f;
            float grain=Noise(x,z,.28f)*23+Noise(x,z,1.13f)*11+Noise(x,z,4)*7+rng.Next(-3,4);
            float edge=Mathf.Min(x,w-x,z,h-z);
            float slab=style==0?5:4;
            float seam=Mathf.Min(Mathf.Abs(Mathf.Repeat(x+slab/2,slab)-slab/2),Mathf.Abs(Mathf.Repeat(z+slab/2,slab)-slab/2));
            float v=grain;
            if(style<2)
            {
                v+=16*Noise(Mathf.Floor(x/slab),Mathf.Floor(z/slab),4.32f);
                v-=Mathf.Max(0,1-seam*5)*19;
                if(seam<.029f+.018f*Noise(x,z,6))v-=40;
                v-=Mathf.Max(0,1-edge*1.25f)*19;
                if(style==0 && edge<1.4f)v-=Mathf.Max(0,.32f-Noise(x,z,.88f))*14;
                if(style==1)
                {
                    float dist=Mathf.Max(Mathf.Abs(x-13),Mathf.Abs(z-13))-10;
                    if(dist>0)v-=Mathf.Max(0,1-dist*1.8f)*33;
                }
            }
            else if(style==2)
            {
                v-=Mathf.Max(0,1-edge*1.6f)*16;
                v+=Mathf.Max(0,1-Mathf.Abs(Mathf.Abs(z-4.5f)-2.35f))*6;
            }
            else if(Mathf.Abs(Mathf.Abs(x-3)-1.12f)<.23f+grain*.009f)v-=13;
            float oil=Noise(x,z,.5f)+.45f*Noise(x,z,2.5f);
            if(oil>.29f)v-=11;
            if(oil>.37f)v-=9;
            Color32 c=style==0?new Color32(182,174,155,255):style==1?new Color32(148,141,125,255):style==2?new Color32(82,84,81,255):new Color32(162,156,141,255);
            byte Shift(byte k)=>(byte)Mathf.Clamp(k+v,0,255);
            a[i+j*W]=new Color32(Shift(c.r),Shift(c.g),Shift(c.b),255);
        }
        for(int n=0;n<w*h/23;n++)
        {
            int i=rng.Next(W),j=rng.Next(H),sign=rng.Next(2)*2-1;
            int dx=rng.Next(-2,3);
            for(int k=0;k<55;k++)
            {
                if(i<1||j<1||i>=W-1||j>=H-1)break;
                int m=i+j*W;
                a[m]=(Color)a[m]*.68f;
                a[m+1]=(Color)a[m+1]*.83f;
                i+=rng.Next(-1,2)+(k%2==0?dx:0);j+=sign;
                if(k%9==0)dx=rng.Next(-2,3);
            }
        }
        var texture=new Texture2D(W,H,TextureFormat.RGBA32,true);
        texture.SetPixels32(a);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;
        string asset=Folder+"/"+name;
        File.WriteAllBytes(asset+".png",texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(asset+".png",ImportAssetOptions.ForceSynchronousImport);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(asset+".mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,asset+".mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(asset+".png");
        mat.SetFloat("_Smoothness",.04f);
        EditorUtility.SetDirty(mat);
        t.GetComponent<Renderer>().sharedMaterial=mat;
    }
    static void Sample(Transform pad,Transform old)
    {
        yard=Group("Boiler yard • sample",old);
        Surface(pad.Find("Foundation"),"Slab",20,20,0);
        Surface(Box("Yard paving",18,.015f,20,24,.03f,28,"867D71"),"Paving",24,28,1);
        Surface(Box("Street wear",18,.036f,0,24,.006f,9,"515453"),"Asphalt",24,9,2);
        var drive=pad.Find("Access");
        drive.position=new Vector3(17,.07f,6.75f);
        drive.localScale=new Vector3(6,.09f,4.5f);
        Surface(drive,"Drive",6,5,3);
        var ramp=pad.Find("Ramp");
        ramp.position=new Vector3(17,.211f,10);
        ramp.localScale=new Vector3(6,.033f,2.011f);
        ramp.rotation=Quaternion.Euler(-6.42f,0,0);
        Surface(ramp,"Ramp",6,2,3);
        foreach(var t in pad.Cast<Transform>().Where(t=>t.name=="Corner"))
        {
            var s=t.localScale;
            t.localScale=new Vector3(s.x>.4f?2.56f:.32f,.018f,s.z>.4f?2.56f:.32f);
        }
        foreach(var t in old.Cast<Transform>().Where(t=>((t.name=="Kerb"&&t.position.z>5&&t.position.z<5.4f)||(t.name=="Edge"&&Mathf.Abs(t.position.z-4.14f)<.01f))&&t.position.x>=6&&t.position.x<30).ToArray())
            Object.DestroyImmediate(t.gameObject);
        for(int i=6;i<30;i++)
        {
            if(i>=14&&i<20)continue;
            Box("Kerbstone",i+.5f,.078f,5.24f,.973f,.13f,1.45f,i%5==1?"ABA391":"A09987");
            if(i!=10 && i!=11 && i!=23 && i!=24)
                Box("Faded shoulder",i+.5f,.049f,4.14f,i%4==0?.77f:.98f,.008f,.103f,"BEB490");
            Box("Gutter",i+.5f,.047f,4.36f,.99f,.013f,.27f,"4A4840");
        }
        foreach(int x in new[]{11,24})
        {
            Box("Drain",x,.062f,4.25f,1.6f,.03f,.45f,"33393A");
            for(int n=0;n<10;n++)Box("Grating",x-.72f+.16f*n,.084f,4.25f,.062f,.02f,.42f,"797469");
        }
        foreach(float x in new[]{14.23f,19.77f})
        {
            Box("Ramp lip",x,.263f,10,.18f,.092f,2.02f,"918877",pad).rotation=ramp.rotation;
            for(int n=0;n<3;n++)Box("Worn paint",x,.25f+.063f*n,9.43f+.56f*n,.17f,.014f,.3f,"DCAD4B",pad).rotation=ramp.rotation;
        }
        foreach(int x in new[]{10,24})
            for(int k=0;k<3;k++)Box("Paint remnant",x+k*.7f,.041f,7,.12f,.012f,1.4f,"BEA264").rotation=Quaternion.Euler(0,32,0);
        Prop("Environment/Barier/SM_Prop_Barrier_Concrete_Half_Bare_01",10,35,4,1.3f,2);
        Prop("Props/Crate/SM_Prop_Crate_01",11,37.5f,2,1.6f,2);
        Prop("Environment/Barrel/SM_Prop_Barrel_01",12,36,1.1f,1.25f,1.1f);
        Prop("Environment/Barrel/SM_Prop_Barrel_03",13,35.8f,1,1.15f,1);
        foreach(var q in new[]{new Vector2(8,34),new(14,35),new(25,33),new(30,22),new(31,21),new(30,8),new(7,7)})
        {
            Prop("Environment/Grass/SM_Env_Grass_Patch_01",q.x,q.y,1.8f,.48f,1.6f,.015f);
            if(q.y>32 || q.x>29)
                Prop("Environment/Bush/SM_Env_Bush_02",q.x+.32f,q.y+.46f,1.6f,.92f,1.4f,.01f);
            Prop("Environment/Ground/SM_Env_Rubble_Pebbles_02",q.x-.31f,q.y-.31f,1.25f,.24f,1.25f,.035f);
            Prop("Environment/Grass/SM_Env_Grass_Tuft_02",q.x+.47f,q.y+.1f,.8f,.7f,.8f,.03f);
        }
    }
    public static void Build()
    {
        Directory.CreateDirectory(Output);
        const string root="Assets/Scenes/InProgress/Ironwork";
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB04Study");
        var scene=EditorSceneManager.OpenScene(root+"/IronworksB03Study/Ironworks_B03.unity");
        var old=GameObject.Find("Ironworks • freight yards").transform;
        var pad=GameObject.Find("Sites/8df548e031164d0b7684555").transform;
        if(pad.position!=new Vector3(17,0,21))throw new System.Exception("Unexpected location");
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var blocked=pan.blockedPreview.transform;
        var original=cam.transform.position;
        void Frame(string label)
        {
            cam.transform.position=new Vector3(17,2,19)-cam.transform.forward*180;
            cam.orthographicSize=16;
            Capture(cam,pan,float.NaN,label,1440,960);
            cam.orthographicSize=64;
            cam.transform.position=original;
        }
        Frame("warm");
        Frame("before");
        Sample(pad,old);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B04.unity",true))throw new System.Exception("Save failed");
        Frame("empty");
        foreach(string id in new[]{"Greenhouse","RadioTower"})
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetDataBase/Buildings/Model/Prefabs/Buildings/"+id+".prefab"));
            model.transform.SetPositionAndRotation(new Vector3(17,.34f,21),Quaternion.identity);
            Frame(id);
            Capture(cam,pan,0,id+"-phone",648,1440);
            Object.DestroyImmediate(model);
        }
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

