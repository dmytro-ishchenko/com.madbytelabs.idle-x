using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;


public static class IronworksB06Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB06Study";
    const string Output="../B06/";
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
    static Transform Prop(string file,float x,float z,float w,float h,float d,float y=0,Transform parent=null)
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
        return t;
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

    const string Steel="465157", Dark="323A3C", Ochre="C58532", Rust="924E33", Zinc="87897A";
    static readonly System.Random random=new System.Random(171);
    static float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
    static Transform Bar(string name,Vector3 a,Vector3 b,float diameter,string color,bool round=false)
    {
        var t=Box(name,0,0,0,diameter,(a-b).magnitude,diameter,color);
        t.position=(a+b)*.5f;
        t.rotation=Quaternion.FromToRotation(Vector3.up,b-a);
        if(round)
        {
            t.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            var bounds=t.GetComponent<MeshFilter>().sharedMesh.bounds;
            t.localScale=new Vector3(diameter/bounds.size.x,(b-a).magnitude/bounds.size.y,diameter/bounds.size.z);
            t.position-=t.TransformVector(bounds.center);
        }
        return t;
    }
    static void Coat(Transform t,string label,int type)
    {
        int w=type==2?1024:512,h=type==0?320:512;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var pixels=new Color32[w*h];
        float Noise(float x,float y,float k)=>Mathf.PerlinNoise(x*k+9,y*k+12)-.5f;
        for(int j=0;j<h;j++)for(int i=0;i<w;i++)
        {
            float u=(float)i/w,v=(float)j/h;
            float x=u*(type==2?55:type==3?12:16), y=v*(type==2?26:type==3?10:type==0?9:16);
            float grain=Noise(x,y,.48f)*21+Noise(x,y,2.35f)*10+Range(-2.5f,2.5f);
            float r=0,g=0,b=0;
            if(type==0)
            {
                int row=Mathf.FloorToInt(y/.29f);
                float column=x/.76f+(row%2)*.5f;
                float bed=Noise(Mathf.Floor(column),row,.76f)*25;
                grain+=bed;
                if(Mathf.Repeat(column,1)<.038f||Mathf.Repeat(y/.29f,1)<.08f)grain-=16;
                float damp=Noise(x,y,1)+Noise(x,y,4)*.4f;
                if(damp>.37f||v<.2f+damp*.17f)grain-=16;
                grain-=Mathf.Clamp01(1-(1-v)*4+Noise(x,y*.06f,1.4f))*38;
                r=150;g=79;b=55;
            }
            else
            {
                bool concrete=type>=2;
                float seam=Mathf.Min(Mathf.Repeat(x,concrete?4.2f:2.55f),Mathf.Repeat(y,concrete?4.2f:5.5f));
                if(seam<.077f)grain-=19;
                if(Noise(x,y,.82f)+Noise(x,y,2)*.35f>.23f)grain-=10;
                if(concrete)
                {
                    // The top face of the Unity cube runs in reverse on both axes.
                    float px=(type==2?63.5f:41)-x,pz=(type==2?67:42)-y;
                    if(type==3)
                    {
                        float track=Mathf.Abs(Mathf.Abs(px-36+.023f*y*y)-1.19f);
                        if(track<.27f+.07f*Noise(x,y,1.2f)) grain-=13+Noise(x,y,1)*15;
                        if(track<.14f && Mathf.Repeat(y,.35f)<.22f)grain-=5;
                        if(Noise(x,y,.35f)+Noise(x,y,3)*.23f>.21f)grain-=9;
                    }
                    float distance=Mathf.Max(Mathf.Abs(px-36)-7.5f,Mathf.Abs(pz-52)-8);
                    distance=Mathf.Min(distance,Mathf.Max(Mathf.Abs(px-54)-5.4f,Mathf.Abs(pz-57)-10.5f));
                    distance=Mathf.Min(distance,Mathf.Sqrt(Mathf.Pow((px-18)*.63f,2)+Mathf.Pow(pz-53,2))-3);
                    grain-=Mathf.Clamp01(1-distance/2.25f)*36;
                    r=123;g=117;b=102;
                }
                else
                {
                    grain-=Mathf.Max(0,1-Mathf.Min(x,16-x,y,16-y)*1.4f)*17;
                    r=72;g=78;b=81;
                }
            }
            byte L(float c)=>(byte)Mathf.Clamp(c+grain,0,255);
            pixels[j*w+i]=new Color32(L(r),L(g),L(b),255);
        }
        tex.SetPixels32(pixels);tex.Apply();
        string stem=Folder+"/"+label;
        File.WriteAllBytes(stem+".png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(stem+".png",ImportAssetOptions.ForceSynchronousImport);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,stem+".mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(stem+".png");
        mat.SetFloat("_Smoothness",.04f);
        EditorUtility.SetDirty(mat);
        t.GetComponent<Renderer>().sharedMaterial=mat;
    }

    static void Envelope(Transform f)
    {
        Coat(f.Find("Loading apron"),"Loading bay",3);
        Coat(f.Find("Plant slab"),"Kiln paving",2);
        Coat(f.Find("Boiler house"),"Firebrick",0);
        Coat(f.Find("Tar roof"),"Felt",1);
        var remove=new[]{"Duct","Loading hood","Louvre","Roof vent","Rail","Crossbar","Pipe support","Sill","Pier","Frame","Mullion","Glass","Tall windows"};
        foreach(Transform t in f.Cast<Transform>().Where(t=>remove.Contains(t.name)).ToArray())Object.DestroyImmediate(t.gameObject);
        Box("Basement",36,.46f,52,15.3f,.84f,16.22f,"63594E");
        Box("Drip cap",36,8.98f,52,15.46f,.26f,16.49f,"8E8371");
        foreach(float x in new[]{28.8f,33,36,39,43.2f})
            Box("Brick pier",x,x==36?6.45f:4.52f,43.9f,.45f,x==36?4.8f:8.94f,.46f,"854731");
        for(int j=0;j<2;j++)
        {
            int bays=j==0?4:5;
            for(int k=0;k<bays;k++)
            {
                if(j==1&&k==1)continue;
                float u=j==0?31.5f+k*3:46+k*3;
                Transform Panel(string name,float dx,float y,float off,float width,float height,float depth,string color)
                {
                    return j==0?Box(name,u+dx,y,44-off,width,height,depth,color)
                                :Box(name,28.5f-off,y,u+dx,depth,height,width,color);
                }
                Panel("Recess",0,6.12f,.036f,2.55f,3.44f,.14f,"222D30");
                Panel("Concrete sill",0,4.32f,.19f,2.74f,.21f,.52f,"A69A84");
                for(int m=0;m<3;m++)for(int n=0;n<4;n++)
                {
                    if((k==2&&m==1&&n>1)||(k==0&&n==0&&m==2)||(j==1&&k==4&&n==2))continue;
                    Panel("Glass",.81f*(m-1),4.9f+n*.815f,.114f,.74f,.74f,.041f,
                        new[]{"425961","485C62","364850","526568"}[random.Next(4)]);
                }
                foreach(int i in new[]{-1,1})
                    Panel("Window frame",i*.405f,6.12f,.143f,.063f,3.38f,.06f,Zinc);
                for(int i=0;i<3;i++)Panel("Mullion",0,5.31f+i*.815f,.145f,2.43f,.058f,.055f,"716E64");
            }
        }
        Box("Board",40.46f,5.01f,43.8f,2.76f,.44f,.11f,"967451").rotation=Quaternion.Euler(0,0,9);
        Box("Board",40.41f,5.55f,43.77f,2.74f,.31f,.1f,"786044").rotation=Quaternion.Euler(0,0,-4);
        for(int i=0;i<12;i++)
        {
            float x=33.03f+.54f*i;
            float sag=i>=10?.18f:0;
            Box("Corrugated hood",x,3.91f-sag,42.84f,.55f,.13f,2.55f,
                new[]{"5B6969","64716D","68726C","6A7777","89593D","84543B","60706D","63706D","5C6868","5D6666","6D7271","744C35"}[i]).rotation=Quaternion.Euler(-8-sag*51,0,0);
        }
        Box("Canopy lip",35.51f,3.7f,41.57f,5.56f,.19f,.16f,Dark);
        foreach(float x in new[]{33.35f,38.65f})
        {
            Bar("Strut",new(x,2.8f,43.84f),new(x,3.74f,42),.13f,Dark);
            Box("Door post",x,1.88f,43.6f,.26f,3.68f,.35f,Steel);
            for(int j=0;j<3;j++)Box("Warning stripe",x,.48f+j*.45f,43.59f,.28f,.22f,.38f,Ochre);
            Prop("Props/Light/SM_Prop_Light_Industrial_Wall_01",x,43.32f,.39f,.57f,.37f,2.13f);
        }
        Prop("Props/Pipes/SM_Prop_Pipes_Valves_01",40.91f,43.56f,2.94f,3.51f,.55f,.06f);
        var warning=Prop("Props/Danger/SM_Prop_Danger_Sign_01",32.5f,43.48f,.71f,1.79f,.21f,.08f);
        warning.RotateAround(Measure(warning.gameObject).center,Vector3.up,180);
    }
    static void Service()
    {
        // The main goes through a blind bay, then turns to meet the vessels.
        foreach(float z in new[]{48.45f,49.55f})
        {
            float x=z<49?17.47f:18.61f;
            Bar("Steam main",new(x,6.3f,z),new(28.62f,6.3f,z),.83f,Rust,true);
            Bar("Return",new(x,6.3f,z-.18f),new(x,6.3f,53.7f),.83f,Rust,true);
            Bar("Elbow",new(x-.14f,6.3f,z),new(x+.23f,6.3f,z),.86f,"784331",true);
            foreach(float u in new[]{20.8f,24.2f,27.86f})
                Bar("Sleeve",new(u-.13f,6.3f,z),new(u+.13f,6.3f,z),.99f,u>27?Dark:"704131",true);
            Bar("East main",new(43.4f,6.3f,z),new(49.2f,6.3f,z),.83f,Rust,true);
            Bar("Gasket",new(46,6.3f,z),new(46.3f,6.3f,z),1,Dark,true);
        }
        foreach(float x in new[]{26.3f,45.74f})
        {
            foreach(int s in new[]{-1,1})
            {
                float z=49+s*1.18f;
                Box("Shoe",x,.34f,z,.95f,.61f,.91f,"726860");
                Box("I beam",x,3.13f,z,.3f,5.52f,.29f,Steel);
                Bar("Knee brace",new(x,4.55f,z),new(x,5.77f,49),.155f,Steel);
            }
            Box("Bridge",x,5.74f,49,.47f,.34f,3.12f,"64412D");
        }
        var deck=Prop("Buildings Part/Props/SM_Bld_IndustrialWalkway_x2_01",27.18f,54,5.94f,.31f,2.54f,3.98f);
        deck.RotateAround(Measure(deck.gameObject).center,Vector3.up,90);
        foreach(int z in new[]{52,56})
        {
            Bar("Bracket",new(28.47f,2.31f,z),new(26.1f,3.99f,z),.2f,Steel);
            Box("Channel",27.2f,3.98f,z,2.64f,.16f,.2f,Steel);
        }
        for(int j=0;j<=4;j++)Box("Baluster",26,4.8f,51+j*1.5f,.087f,1.31f,.087f,Ochre);
        foreach(float y in new[]{4.9f,5.46f})
        {
            Box("Handrail",26,y,54,.11f,.11f,6.1f,Ochre);
            Box("Return rail",27.2f,y,51,2.44f,.11f,.11f,Ochre);
        }
        // A guarded vertical ladder from ground to the outer landing and one to the roof.
        void Ladder(float x,float z,float low,float high)
        {
            foreach(float sign in new[]{-.5f,.5f})Box("Stringer",x,(low+high+1)*.5f,z+sign,.11f,high-low+1,.1f,Steel);
            for(float y=low+.32f;y<=high;y+=.37f)Bar("Rung",new(x,y,z-.5f),new(x,y,z+.5f),.074f,Ochre,true);
            for(float y=low+.64f;y<high;y+=1.9f)
                Box("Wall tie",x+.35f,y,z+.48f,.7f,.09f,.12f,Dark);
        }
        Ladder(27.15f,57.29f,.04f,4.22f);
        Ladder(27.66f,52.08f,4.25f,9.57f);
        var cage=Prop("Environment/Ladder/SM_Prop_Ladder_Guard_01",27.12f,52.08f,1.52f,2.5f,1.44f,7.1f);
        cage.RotateAround(Measure(cage.gameObject).center,Vector3.up,90);
        foreach(float x in new[]{33.5f,39.5f})
        {
            float z=x<35?54:48;
            Bar("Iron collar",new(x,10.44f,z),new(x,11.06f,z),3.38f,Dark,true);
            Bar("Oxidised rim",new(x,11.02f,z),new(x,11.22f,z),3.53f,"845037",true);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                Box("Bolt",x+1.51f*Mathf.Cos(a),11.26f,z+1.51f*Mathf.Sin(a),.16f,.14f,.16f,Zinc);
            }
        }
        for(int i=0;i<=7;i++)Box("Stanchion",29.15f+i*1.96f,10.08f,44.37f,.11f,1.21f,.11f,"875731");
        foreach(float y in new[]{10.18f,10.66f})
            Box("Safety rail",36,y,44.37f,13.88f,.093f,.094f,Ochre);
        Prop("Props/Airconditioner/SM_Prop_Airconditioner_Large_01",39.3f,56.1f,4.3f,2.84f,3,9.57f);
        Prop("Props/Airconditioner/SM_Prop_Airconditioner_Large_01",41.1f,53.32f,2.67f,1.76f,1.8f,9.58f);
        foreach(float z in new[]{46,46.63f})
            Prop("Props/Pipes/SM_Prop_Pipes_Rusted_01",33.65f,z,6.51f,.48f,.57f,9.59f);
        for(int i=0;i<3;i++)
            Box("Roof runner",31.02f+i*3,9.69f,50.08f,.18f,.28f,6.33f,Steel);
        foreach(float x in new[]{33.5f,39.5f})
        {
            float z=x<35?54:48;
            for(int i=0;i<4;i++)
            {
                var dir=Quaternion.Euler(0,90*i,0)*Vector3.forward;
                var origin=new Vector3(x,10.38f,z);
                Bar("Brace",origin+dir*2.05f,origin+dir*.63f+Vector3.up*1.8f,.22f,"53463A");
            }
        }
    }
    static void Age()
    {
        Prop("Buildings Part/Wall/SM_Prop_Wall_Brick_Collasped_01",30.83f,42.7f,3.5f,1.56f,1.25f,.06f);
        foreach(var p in new[]{new Vector2(29.2f,41.58f),new(31.43f,41.94f),new(28.14f,44.86f),new(43.83f,43.96f)})
            Prop("Buildings Part/Wall/SM_Prop_Wall_Brick_Pile_01",p.x,p.y,1.37f,.65f,1.37f,.05f);
        foreach(var p in new[]{new Vector2(28,43),new(27,44),new(27.6f,44.4f),new(29.1f,41.35f),new(43.27f,42.8f),new(44,43.6f),new(25.3f,50.9f),new(13.6f,48.3f),new(14.8f,48.1f),new(15.3f,48.55f),new(23.9f,52)})
        {
            Prop(random.Next(2)==0?"Environment/Bush/SM_Env_Bush_02":"Environment/Bush/SM_Env_Bush_01",p.x,p.y,2.7f,Range(.52f,1.65f),2.5f,.01f);
            Prop("Environment/Ground/SM_Env_Rubble_Pebbles_02",p.x-.56f,p.y-.73f,2.5f,.31f,2.2f,.056f);
            Prop("Environment/Grass/SM_Env_Grass_Tuft_01",p.x-.65f,p.y-.58f,1.17f,.73f,1.38f,.04f);
        }
        // Roof-edge growth follows the broken gutter, leaving the loading bay clear.
        foreach(var p in new[]{new Vector2(28.6f,44.2f),new(29.53f,44.16f),new(28.6f,45.67f),new(28.6f,46.93f),new(42.88f,44.15f)})
        {
            var growth=Prop("Environment/Bush/SM_Env_Bush_01",p.x,p.y,2.62f,1.6f,2.35f,9.18f);
            var size=growth.localScale;
            growth.localScale=new Vector3(size.x,size.y*.54f,size.z);
            growth.position+=Vector3.up*(9.25f-Measure(growth.gameObject).min.y);
            bool front=p.y<44.4f;
            for(int i=0;i<3;i++)
            {
                float l=Range(1.04f,3.95f);
                var r=new Vector3(front?p.x+Range(-.52f,.52f):28.08f,9.46f,front?43.51f:p.y+Range(-.52f,.52f));
                Bar("Stem",r,r-Vector3.up*l,.064f,"566032",true);
                for(float y=0;y<l;y+=.37f)
                {
                    float f=Range(.15f,.35f);
                    var leaf=Box("Leaf",r.x+Range(-.14f,.14f),r.y-y,r.z+Range(-.115f,.115f),f,f*1.3f,f*.64f,
                    new[]{"707637","828636","566130","596C34"}[random.Next(4)]);
                    leaf.rotation=Quaternion.Euler(Range(-30,30),Range(0,180),Range(-38,38));
                }
            }
        }
    }

    static void BatchTrim()
    {
        var parts=yard.Cast<Transform>().Where(t=>!PrefabUtility.IsPartOfPrefabInstance(t.gameObject)&&t.GetComponent<MeshFilter>())
            .GroupBy(t=>t.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
        foreach(var batch in parts)
        {
            var mesh=new Mesh{name="Boiler trim "+batch.Key.name};
            mesh.CombineMeshes(batch.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,transform=yard.worldToLocalMatrix*t.localToWorldMatrix}).ToArray());
            string path=Folder+"/"+mesh.name+".asset";
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(stored)EditorUtility.CopySerialized(mesh,stored);
            else AssetDatabase.CreateAsset(mesh,path);
            var g=Group(mesh.name,yard).gameObject;
            g.AddComponent<MeshFilter>().sharedMesh=stored?stored:mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=batch.Key;
            foreach(var t in batch)Object.DestroyImmediate(t.gameObject);
        }
    }
    public static void Build()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use a separate batch editor.");
        Directory.CreateDirectory(Output);
        const string root="Assets/Scenes/InProgress/Ironwork";
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB06Study");
        var scene=EditorSceneManager.OpenScene(root+"/IronworksB05Study/Ironworks_B05.unity");
        var old=GameObject.Find("Ironworks • freight yards").transform;
        var f=old.Find("Boiler house");
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var blocked=pan.blockedPreview.transform;
        var original=cam.transform.position;
        void Frame(string label){
            cam.transform.position=new Vector3(34,11.7f,49)-cam.transform.forward*180;
            cam.orthographicSize=20.5f;
            Capture(cam,pan,float.NaN,label,1560,1080);
            cam.orthographicSize=64;
            cam.transform.position=original;
        }
        Frame("warm");
        Frame("before");
        Capture(cam,pan,0,"old-phone",648,1440);
        yard=Group("Boiler service and fabric",f);
        Envelope(f);
        Service();
        Age();
        BatchTrim();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B06.unity",true))throw new System.Exception("Save failed");
        EditorSceneManager.OpenScene(Folder+"/Ironworks_B06.unity");
        cam=GameObject.Find("Entry").GetComponent<Camera>();
        pan=cam.GetComponent<IronworksPan>();
        examples=pan.populatedPreview.transform;
        blocked=pan.blockedPreview.transform;
        Frame("after");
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
        var saved=EditorSceneManager.OpenScene(Folder+"/Ironworks_B06.unity");
        var plant=GameObject.Find("Ironworks • freight yards/Boiler house").transform;
        if(plant.Cast<Transform>().Count(t=>t.name.StartsWith("SM_Bld_SmokeStack_01"))!=2)throw new System.Exception("Chimneys");
        foreach(var r in plant.GetComponentsInChildren<MeshRenderer>())
            if(!r.GetComponent<MeshFilter>().sharedMesh || r.sharedMaterials.Any(m=>m==null))throw new System.Exception("Missing asset "+r.name);
        File.WriteAllLines(Output+"sites.txt",GameObject.Find("Sites").transform.Cast<Transform>().Select(t=>t.name+" "+t.position));
    }
}

