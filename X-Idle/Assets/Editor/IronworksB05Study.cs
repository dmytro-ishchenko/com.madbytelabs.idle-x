using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class IronworksB05Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB05Study";
    const string Output="../B05/";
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
    // This sample shares the city geometry, but owns its own wear pattern.
    static void IndustrialSurface(Transform face)
    {
        var filter=face.GetComponent<MeshFilter>();
        var mesh=Object.Instantiate(filter.sharedMesh);
        mesh.name="Boiler yard surface";
        mesh.uv=mesh.vertices.Select(p=>new Vector2(.5f+p.x/19.56f,.5f+p.z/19.56f)).ToArray();
        string path=Folder+"/Yard.asset";
        var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(stored)EditorUtility.CopySerialized(mesh,stored);
        else AssetDatabase.CreateAsset(mesh,path);
        filter.sharedMesh=stored?stored:mesh;

        const int N=1024;
        var a=new Color32[N*N];
        var rng=new System.Random(1033);
        float Noise(float x,float z,float f)=>Mathf.PerlinNoise(x*f+42,z*f+17)-.5f;
        for(int j=0;j<N;j++)for(int i=0;i<N;i++)
        {
            float x=(i+.5f)*20/N-10,z=(j+.5f)*20/N-10;
            float edge=10-Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
            float g=Noise(x,z,.25f)*22+Noise(x,z,1.1f)*9+Noise(x,z,5.3f)*6+rng.Next(-3,4);
            float joint=Mathf.Min(Mathf.Abs(Mathf.Repeat(x+2.5f,5)-2.5f),Mathf.Abs(Mathf.Repeat(z+2.5f,5)-2.5f));
            g+=10*Noise(Mathf.Floor(x/5),Mathf.Floor(z/5),2.82f);
            g-=Mathf.Clamp01(1-joint*8)*8;
            if(joint<.018f+.015f*Noise(x,z,8))g-=28;
            g-=Mathf.Clamp01(1-edge*.75f)*20;
            float oil=Noise(x,z,.64f)+.37f*Noise(x,z,3);
            float wear=Mathf.Clamp01(1-edge*.27f);
            if(oil>.31f)g-=7+wear*19;
            if(oil>.41f)g-=9;
            // Paired loading tracks approaching from the same side as the gate.
            float tread=Mathf.Abs(Mathf.Abs(z-.012f*(x+10)*(x+10))-1.1f);
            if(tread<.23f+oil*.17f)g-=Mathf.Clamp01((-x+1)/7)*(12+oil*14);
            float rust=Noise(x,z,.43f)+Noise(x,z,1.62f)*.33f+Noise(x,z,4.7f)*.25f;
            float iron=rust>.36f-wear*.25f?wear*(26+rust*60):0;
            if(edge>1.04f && edge<1.15f && Mathf.Abs(x)<8 && z>0 && oil>-.13f)g+=21;
            byte C(float b)=>(byte)Mathf.Clamp(b+g,0,255);
            a[i+j*N]=new Color32(C(163-iron*.18f),C(159-iron*.70f),C(148-iron*.85f),255);
        }
        for(int n=0;n<18;n++)
        {
            int x=rng.Next(40,N-40),z=rng.Next(5,70),dx=rng.Next(-2,3);
            for(int k=0;k<rng.Next(52,108);k++)
            {
                if(x<3||x>N-4)break;
                int u=n%2==0?x:z,v=n%2==0?z:x;
                if(n%4<2){u=N-1-u;v=N-1-v;}
                int m=u+v*N;
                a[m]=(Color)a[m]*.58f;a[m+1]=(Color)a[m+1]*.75f;
                a[m-2]=(Color)a[m-2]*1.15f;
                x+=rng.Next(-1,2)+dx;z+=rng.Next(1,3);
                if(k%10==0)dx=rng.Next(-2,3);
            }
        }
        var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);
        tex.SetPixels32(a);tex.Apply();
        string image=Folder+"/Foundry.png";
        File.WriteAllBytes(image,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(image,ImportAssetOptions.ForceSynchronousImport);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Foundry.mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Folder+"/Foundry.mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        mat.SetFloat("_Smoothness",.045f);
        EditorUtility.SetDirty(mat);
        face.GetComponent<Renderer>().sharedMaterial=mat;
    }
    static void Entrance(Transform streets,Transform pad)
    {
        yard=streets.Find("Boiler yard • sample");
        // Meet the ramp on the actual gate side, preserving the plot's world axes.
        foreach(var t in streets.Cast<Transform>().Where(t=>t.position.x>4 && t.position.x<5.99f &&
          t.position.z>=18 && t.position.z<=24 && (t.name=="Kerb"||t.name=="Edge")).ToArray())
            Object.DestroyImmediate(t.gameObject);
        var drive=pad.Find("Access");
        drive.SetParent(yard,true);
        drive.position=new Vector3(5.92f,.034f,21);
        drive.localScale=new Vector3(4.74f,.028f,2.84f);
        drive.rotation=Quaternion.Euler(0,90,0);
        foreach(var t in pad.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
        for(int i=14;i<20;i++)
        {
            Box("Kerbstone",i+.5f,.078f,5.24f,.973f,.13f,1.45f,i%5==1?"ABA391":"A09987");
            Box("Faded shoulder",i+.5f,.049f,4.14f,.97f,.008f,.103f,"BEB490");
            Box("Gutter",i+.5f,.047f,4.36f,.99f,.013f,.27f,"4A4840");
        }
        foreach(int z in new[]{18,24})Box("Dropped kerb",5.2f,.055f,z,1.4f,.092f,1.19f,"A09987");
    }
    static void CloseUp(Camera cam,Vector3 center,string label)
    {
        var original=cam.transform.position;
        cam.transform.position=center+Vector3.up*2.5f-cam.transform.forward*180;
        cam.orthographicSize=14.5f;
        Capture(cam,null,float.NaN,label,1350,1080);
        cam.orthographicSize=64;
        cam.transform.position=original;
    }
    public static void Build()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use the isolated batch editor.");
        Directory.CreateDirectory(Output);
        const string root="Assets/Scenes/InProgress/Ironwork";
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB05Study");

        EditorSceneManager.OpenScene("Assets/Scenes/Approved/CityCore_ChurchLaneReview.unity");
        var cc=GameObject.Find("Portrait entry camera").GetComponent<Camera>();
        var review=cc.GetComponent<CityCoreDaylightReview>();
        cc.GetComponent<CityCorePortraitPan>().populatedPreview.SetActive(false);
        review.Refresh();
        var target=new Vector3(26,.545f,37);
        CloseUp(cc,target,"warmcity");
        CloseUp(cc,target,"city");

        cc.GetComponent<CityCorePortraitPan>().populatedPreview.SetActive(true);
        review.Refresh();
        CloseUp(cc,target,"city-built");

        EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath("da395920208a2614e92d708a7849e32e"));
        var main=Camera.main;
        var cityPan=main.GetComponent<CityCorePortraitPan>();
        cityPan.populatedPreview.SetActive(false);
        main.GetComponent<CityCoreDaylightReview>().Refresh();
        var overlay=main.GetUniversalAdditionalCameraData().cameraStack.Single();
        main.aspect=overlay.aspect=.45f;
        cityPan.SetPan(0);
        var targetTex=RenderTexture.GetTemporary(648,1440,24);
        main.targetTexture=targetTex;
        var req=new RenderPipeline.StandardRequest{destination=targetTex};
        RenderPipeline.SubmitRenderRequest(main,req);
        RenderPipeline.SubmitRenderRequest(main,req);
        var priorRt=RenderTexture.active;
        RenderTexture.active=targetTex;
        var cityImage=new Texture2D(648,1440,TextureFormat.RGB24,false);
        cityImage.ReadPixels(new Rect(0,0,648,1440),0,0);
        File.WriteAllBytes(Output+"city-phone.png",cityImage.EncodeToPNG());
        Object.DestroyImmediate(cityImage);
        RenderTexture.active=priorRt;
        main.targetTexture=null;
        RenderTexture.ReleaseTemporary(targetTex);

        var scene=EditorSceneManager.OpenScene(root+"/IronworksB04Study/Ironworks_B04.unity");
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var pad=GameObject.Find("Sites/8df548e031164d0b7684555").transform;
        var streets=GameObject.Find("Ironworks • freight yards").transform;
        var here=pad.position+Vector3.up*.37f;
        CloseUp(cam,here,"warm");
        CloseUp(cam,here,"before");
        Capture(cam,pan,0,"before-phone",648,1440);
        Entrance(streets,pad);
        var start=Group("Entry preview");
        pan.blockedPreview.transform.SetParent(start,true);
        pan.blockedPreview=start.gameObject;
        var blocked=start;
        var empty=Group("Vacant • foundry yard",start);
        var occupied=Group("Occupied • foundry yard",examples);
        occupied.position=empty.position=here;

        // Read the live reference without saving to it or copying its gameplay scripts.
        var reference=EditorSceneManager.OpenScene("Assets/Scenes/District/CityCore.unity",OpenSceneMode.Additive);
        var site=reference.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CityCoreDistrict>(true)).Single().sites[1];
        Transform Part(Transform src,Transform parent)
        {
            var obj=Group(src.name,parent);
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
            var renderer=obj.gameObject.AddComponent<MeshRenderer>();
            var original=src.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=original.sharedMaterials;
            renderer.shadowCastingMode=original.shadowCastingMode;
            renderer.receiveShadows=original.receiveShadows;
            return obj;
        }
        foreach(string n in new[]{"Footing 02","Old surface 02","Old corner seal 02","Corners 02"})
            Part(site.vacant.transform.Find(n),empty);
        Part(site.yard.transform.Find("Settlement 02"),occupied);
        Part(site.selection.transform,occupied).gameObject.SetActive(false);
        EditorSceneManager.CloseScene(reference,true);
        IndustrialSurface(empty.Find("Old surface 02"));
        var prior=examples.Cast<Transform>().Single(t=>t!=occupied && (t.position-pad.position).sqrMagnitude<1);
        Object.DestroyImmediate(prior.gameObject);
        Transform Building(string id)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/District/CityCoreArt/"+id+".prefab");
            var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            t.SetParent(occupied,false);
            t.localPosition=Vector3.zero;
            t.localRotation=Quaternion.identity;
            return t;
        }
        var tower=Building("RadioTower");
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B05.unity",true))throw new System.Exception("Save failed");
        CloseUp(cam,here,"empty");
        Capture(cam,pan,0,"empty-phone",648,1440);
        start.gameObject.SetActive(false);
        occupied.SetParent(null,true);
        var greenhouse=Building("Greenhouse");
        foreach(string id in new[]{"Greenhouse","RadioTower"})
        {
            tower.gameObject.SetActive(id=="RadioTower");
            greenhouse.gameObject.SetActive(id=="Greenhouse");
            CloseUp(cam,here,id);
            Capture(cam,pan,0,id+"-phone",648,1440);
        }
        Object.DestroyImmediate(greenhouse.gameObject);
        occupied.SetParent(examples,true);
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
        var saved=EditorSceneManager.OpenScene(Folder+"/Ironworks_B05.unity");
        var storedPan=GameObject.Find("Entry").GetComponent<IronworksPan>();
        var ids=GameObject.Find("Sites").transform.Cast<Transform>().Select(t=>t.name).ToArray();
        var emptyPad=storedPan.blockedPreview.transform.Find("Vacant • foundry yard");
        var yardPreview=storedPan.populatedPreview.transform.Find("Occupied • foundry yard");
        if(ids.Distinct().Count()!=8 || !emptyPad.gameObject.activeInHierarchy || yardPreview.gameObject.activeInHierarchy)
            throw new System.Exception("Invalid entry");
        var corners=emptyPad.Find("Corners 02").GetComponent<MeshFilter>();
        if(corners.sharedMesh!=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scenes/District/CityCoreArt/Corners 02.asset"))
            throw new System.Exception("Reference mismatch");
        if((emptyPad.position-yardPreview.position).sqrMagnitude>.00001f)throw new System.Exception("Position mismatch");
        storedPan.blockedPreview.SetActive(false);
        storedPan.populatedPreview.SetActive(true);
        if(corners.gameObject.activeInHierarchy || !yardPreview.Find("Settlement 02").gameObject.activeInHierarchy ||
            yardPreview.Find("Chosen 02").gameObject.activeInHierarchy || !yardPreview.Find("RadioTower").gameObject.activeInHierarchy)
            throw new System.Exception("Invalid occupied preview");
        foreach(var part in new[]{emptyPad,yardPreview})
            foreach(var r in part.GetComponentsInChildren<MeshRenderer>(true))
                if(!r.GetComponent<MeshFilter>().sharedMesh || r.sharedMaterials.Any(m=>m==null))
                    throw new System.Exception("Missing asset "+r.name);
        File.WriteAllLines(Output+"verified.txt",ids);
    }
}

