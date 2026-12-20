using UnityEngine;
using static UnityEngine.Mathf;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;


public static class IronworksB08Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB08Study";
    const string Output="../B08/";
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
    static readonly Vector2[] Sites={new(-17,-21),new(17,21),new(-23,27),new(-55,-23),
        new(53,-18),new(22,-31),new(52,30),new(-53,18)};
    static readonly string[] Models={"Workshop","RadioTower","Greenhouse","EnergyFarm",
        "Warehouse","WaterExtractor","SkrapYard","Workshop"};
    static readonly float[] Feed={-38,0,-38,-74,36,0,36,-74};
    const string Yellow="D9993A", Gold="E4B259", Paint="B36A29", Charcoal="272D30", Glass="43606B", Stone="827F74", Red="923D2A", Pale="BFB497";
    const float FloorY=.058f;
    const string Prior="Assets/Scenes/InProgress/Ironwork/IronworksB07Study/";
    static Transform Place(string path,float x,float z,float y=FloorY,float angle=0,float scale=1)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+path+".prefab");
        if(!prefab)throw new System.Exception(path);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var t=g.transform;
        t.SetParent(yard,false);
        t.rotation=Quaternion.Euler(0,angle,0)*t.rotation;
        t.localScale*=scale;
        var b=Measure(g);
        t.position+=new Vector3(x-b.center.x,y-b.min.y,z-b.center.z);
        return t;
    }
    static Material Finish(string label,Texture2D tex)
    {
        string stem=Folder+"/"+label;
        File.WriteAllBytes(stem+".png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(stem+".png",ImportAssetOptions.ForceSynchronousImport);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,stem+".mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(stem+".png");
        mat.SetFloat("_Smoothness",.055f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
    static Color32 RGB(float r,float g,float b,float bias=0)=>new Color32(
        (byte)Clamp(r+bias,0,255),(byte)Clamp(g+bias,0,255),(byte)Clamp(b+bias,0,255),255);
    static Material Enamel()
    {
        const int W=1024,H=128;
        var pixels=new Color32[W*H];
        for(int j=0;j<H;j++)for(int i=0;i<W;i++)
        {
            float x=i*.025f,y=j*.013f;
            float N(float k)=>PerlinNoise(47+x*k,11+y*k)-.5f;
            float edge=Abs(2f*j/H-1);
            float drip=PerlinNoise(8+x*7,20+y*.54f);
            float wear=N(1.35f)+N(6)*.74f+N(19)*.61f+edge*edge*.35f+drip*.24f;
            float tone=Range(-6,6)+N(.87f)*19-23*edge-35*Max(0,drip-.5f);
            var col=RGB(212,144,51,tone);
            if(wear>.66f)col=RGB(158,91,44,tone);
            if(wear>.78f)col=RGB(113,67,53,tone);
            if(wear>.91f)col=RGB(78,73,65,tone);
            pixels[i+j*W]=col;
        }
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        tex.SetPixels32(pixels);tex.Apply();
        return Finish("Weathered ochre",tex);
    }
    static void Apron()
    {
        // Match the surrounding pavement at its exact world UVs. The new surface
        // extends into the loading hall only above the last player foundation.
        var original=new Texture2D(2,2);
        original.LoadImage(File.ReadAllBytes(Prior+"Pavement.png"));
        const int W=1024,H=768;
        var colors=new Color32[W*H];
        for(int j=0;j<H;j++)for(int i=0;i<W;i++)
        {
            float x=-46+(i+.5f)*40/W,z=26+(j+.5f)*30/H;
            Color32 baseCol=original.GetPixelBilinear(.5f+x/224,.5f+z/224);
            if(z>48.5f)baseCol=original.GetPixelBilinear(.5f+(x-10)/224,.5f+(z-25)/224);
            float N(float k)=>PerlinNoise(48+x*k,41+z*k)-.5f;
            float scuff=N(.67f)+N(2.4f)*.55f+N(7)*.45f+Range(-.09f,.09f);
            float road=Max(Abs(x+38),z-39.8f);
            road=Min(road,Max(Abs(z-39.8f),Max(-38-x,x+20)));
            float radius=Sqrt(Pow(x+33,2)+Pow(z-34.8f,2));
            if(x< -33 && z>34.8f)road=Min(road,radius-5);
            float tracks=Abs(x+38);
            if(z>34.8f)tracks=x< -33?Abs(radius-5):Abs(z-39.8f);
            float fade=Clamp01((z-27.3f)*.58f)*Clamp01((-x-18)*.24f);
            float grime=0;
            float iron=0;
            if(road<2.53f+scuff*.13f && z>27)
            {
                grime-=fade*29;
                if(Abs(tracks-1.05f)<.21f+scuff*.15f)grime-=fade*(16+scuff*16);
                if(road>2.38f&&scuff>0)grime+=fade*41;
            }
            float rail=Min(Abs(x+34),Abs(x+12));
            if(z>38 && z<53)
            {
                grime-=Clamp01(1.2f-rail)*23;
                iron+=Clamp01(1-rail*.78f+scuff)*46;
                if(rail>.69f && rail<1.58f && z>42.6f && Repeat(x+z,1.09f)<.47f && scuff>-.21f)
                    colors[i+j*W]=RGB(193,148,71,scuff*43);
            }
            if(x< -41 && z<41 && N(.69f)+scuff*.42f>.22f)grime-=32+scuff*16;
            if(z>42.5f && z<49.7f && x> -32 && x< -15)grime-=12+scuff*19;
            if(z>53.35f && x> -33 && x< -21)grime-=24;
            if(z>48.5f && z<53.7f && x> -29 && x< -25 &&
               Abs(Abs(x+27)-1.08f)<.24f+scuff*.16f)grime-=17;
            // Diffuse dirt beneath long-parked equipment and between the rails.
            float Bed(float cx,float cz,float w,float d,float k=0)
            {
                float u=x-cx+(z-cz)*k,v=z-cz-(x-cx)*k;
                return Clamp01(.65f-Max(Abs(u)-w,Abs(v)-d)*.95f+scuff*.27f);
            }
            grime-=Bed(-43.39f,36.96f,1.32f,2.89f,.194f)*49;
            grime-=Bed(-28.75f,46.92f,3.32f,1.42f)*42;
            grime-=Bed(-20.4f,46,4.18f,1.41f)*38;
            grime-=Bed(-14.58f,48.24f,.71f,1.36f,-.26f)*28;
            grime-=Bed(-44,41.35f,1.23f,.65f)*16;
            grime-=Bed(-29.29f,44,2.35f,.82f)*27;
            grime-=Bed(-43.67f,43.44f,.55f,.81f)*21;
            if(colors[i+j*W].a==0)
                colors[i+j*W]=RGB(baseCol.r-iron*.27f,baseCol.g-iron*.75f,baseCol.b-iron,grime);
        }
        Object.DestroyImmediate(original);
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        tex.SetPixels32(colors);tex.Apply();
        var mat=Finish("Transfer apron",tex);
        var verts=new List<Vector3>();
        var uv=new List<Vector2>();
        var tri=new List<int>();
        void Slab(float x0,float x1,float z0,float z1)
        {
            int n=verts.Count;
            foreach(Vector3 p in new[]{new Vector3(x0,FloorY,z0),new(x0,FloorY,z1),new(x1,FloorY,z1),new(x1,FloorY,z0)})
            {
                verts.Add(p);uv.Add(new Vector2((p.x+46)/40,(p.z-26)/30));
            }
            tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        Slab(-41.45f,-33.5f,27,32);
        Slab(-46,-33.5f,32,37.14f);
        Slab(-46,-8,37.14f,50.4f);
        Slab(-38,-10,50.4f,54);
        var mesh=new Mesh{name="Loading court"};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
        mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
        var pad=Group(mesh.name,yard).gameObject;
        pad.AddComponent<MeshFilter>().sharedMesh=mesh;
        pad.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static void TracksAndFrames()
    {
        foreach(int x in new[]{-34,-12})
        {
            // Flush track across the vehicle lane. Stops sit inside the ends.
            Box("Channel",x,.072f,45.6f,.65f,.032f,15.1f,Charcoal);
            Box("Rail",x,.097f,45.6f,.194f,.055f,15.1f,Zinc);
            foreach(float z in new[]{38.26f,52.94f})
            {
                Box("End plate",x,.106f,z,.84f,.056f,.4f,Steel);
                if(z>50)Box("Rail stop",x,.385f,z,.53f,.49f,.34f,Red);
            }
            for(int n=0;n<16;n++)
                foreach(int sign in new[]{-1,1})Box("Clip",x+sign*.2f,.104f,38.54f+n*.93f,.16f,.067f,.18f,Rust);
            foreach(int sign in new[]{-1,1})
            {
                float foot=46+2.57f*sign,cap=46+1.93f*sign;
                foreach(float offset in new[]{-.46f,.46f})
                {
                    Bar("Bogie wheel",new(x-.4f,.51f,foot+offset),new(x+.4f,.51f,foot+offset),.77f,Charcoal,true);
                    Bar("Hub",new(x-.5f,.51f,foot+offset),new(x+.5f,.51f,foot+offset),.31f,Rust,true);
                }
                Box("Drive",x,.94f,foot,1.07f,.69f,1.97f,Steel);
                Box("Shoe",x,1.36f,foot,1.28f,.21f,1.46f,Paint);
                Bar("Post",new(x,1.42f,foot),new(x,9.03f,cap),.72f,Ochre);
                foreach(int edge in new[]{-1,1})
                    Bar("Flange",new(x+edge*.365f,1.42f,foot),new(x+edge*.365f,9.03f,cap),.11f,Gold).localScale+=new Vector3(0,0,.77f);
                Bar("Boot",new(x,1.45f,foot),new(x,2.43f,foot-.082f*sign),.9f,Rust);
                Box("Tie plate",x,2.48f,foot-.09f*sign,.97f,.13f,.98f,Yellow);
                Bar("Knee",new(x,6.22f,cap+.23f*sign),new(x+(x==-34?2.62f:-2.62f),8.89f,cap),.33f,Paint);
                Box("Head",x,8.67f,cap,1.22f,.66f,1.35f,Paint);
                for(int k=0;k<3;k++)
                    Box("Stripe",x,1.02f,foot-.56f+k*.55f,1.1f,.53f,.22f,Yellow).rotation=Quaternion.Euler(25,0,0);
            }
            Box("End tie",x,8.89f,46,1.18f,.59f,5.78f,Ochre);
            Box("Running beam",x,1.43f,46,.77f,.33f,5.48f,Steel);
            Bar("Diagonal",new(x,2.61f,43.51f),new(x,8.42f,47.97f),.19f,Steel);
            Bar("Diagonal",new(x,2.61f,48.49f),new(x,8.42f,44.03f),.19f,Steel);
            Box("Fishplate",x,5.76f,46,.38f,.55f,.57f,Rust);
            Box("Drive motor",x-.63f,1.82f,47.54f,.68f,.88f,1.17f,Steel);
            foreach(int k in new[]{-1,1})Box("Warning lamp",x,10.99f,46+2*k,.18f,.35f,.18f,Red);
        }
        // Service ladder on the outer face of the near end frame.
        foreach(float z in new[]{45.55f,46.39f})
        {
            Box("Stile",-35.08f,6.24f,z,.096f,10.6f,.094f,Ochre);
            foreach(float y in new[]{1.43f,5.70f,8.95f})
                Box("Brackets",-34.57f,y,z,1.11f,.09f,.09f,Steel);
        }
        for(int k=0;k<29;k++)Box("Rung",-35.08f,1.15f+k*.337f,45.97f,.1f,.074f,.83f,Zinc);
        for(int k=0;k<5;k++)
        {
            float y=3.65f+k*1.6f;
            for(int i=0;i<6;i++)
            {
                Vector3 P(float a)=>new(-35.08f-.88f*Sin(a),y,45.97f-.6f*Cos(a));
                Bar("Cage",P(i*PI/6),P((i+1)*PI/6),.062f,Steel);
                if(k==0&&i%2==1)Bar("Guard",P(i*PI/6),P(i*PI/6)+Vector3.up*6.4f,.056f,Steel);
            }
        }
    }
    static void Bridge()
    {
        var enamel=Enamel();
        foreach(int z in new[]{44,48})
        {
            // Double girder with a worn boxed front and open bracing at the back.
            if(z==44)
                Box("Box web",-23,9.87f,z,25,1.39f,.82f,Ochre).GetComponent<Renderer>().sharedMaterial=enamel;
            else
                for(int n=0;n<16;n++)
                    Bar("Lattice",new(-35.5f+n*1.5625f,n%2==0?9.24f:10.48f,z),
                        new(-35.5f+(n+1)*1.5625f,n%2==0?10.48f:9.24f,z),.24f,Paint);
            Box("Lower flange",-23,9.22f,z,25.21f,.18f,1.03f,Paint);
            Box("Cap",-23,10.53f,z,25.23f,.19f,1.03f,Yellow);
            Box("Hoist track",-23,10.68f,z,24.87f,.14f,.22f,Steel);
            foreach(float x in new[]{-35.36f,-10.64f})
            {
                Box("Stop",x,10.82f,z,.26f,.4f,.53f,Rust);
                Box("End",x,9.87f,z,.3f,1.45f,1.08f,Paint);
            }
            for(int i=0;i<11;i++)
            {
                float x=-34.3f+i*2.26f;
                Box("Web stiffener",x,9.88f,z,.096f,1.25f,1, i%4==1?Paint:Yellow);
                if(z==48)continue;
                foreach(float y in new[]{9.41f,10.35f})Box("Rivet",x,y,z-.525f,.079f,.082f,.08f,Steel);
            }
            foreach(float x in new[]{-33.8f,-12.2f})
            {
                Box("Stripe backing",x,9.87f,z-.53f,2.13f,.89f,.055f,Yellow);
                for(int i=-1;i<2;i++)
                    Box("Warning",x+.62f*i,9.87f,z-.565f,.31f,.96f,.042f,Charcoal).rotation=Quaternion.Euler(0,0,-28);
            }
        }
        Box("Catwalk",-23,10.22f,48.98f,24.44f,.14f,1.09f,Steel);
        for(int i=0;i<=14;i++)
        {
            float x=-35.08f+i*1.72f;
            Box("Post",x,10.82f,49.47f,.072f,1.16f,.073f,Paint);
            Box("Corbel",x,10.05f,48.93f,.18f,.21f,1.16f,Rust);
            if(i==14)continue;
            foreach(float y in new[]{10.84f,11.38f})
                Bar("Guard rail",new(x,y,49.47f),new(x+1.72f,y-(i==4?.41f:0),49.47f),.068f,Ochre);
        }
        Box("Walkover",-34.55f,10.27f,46,1.1f,.13f,3.42f,Steel);
        Box("Cab gangway",-32.71f,5.96f,43.76f,2.57f,.157f,1.17f,Steel);
        Box("Landing",-34.87f,5.96f,44.15f,1.74f,.16f,1.98f,Steel);
        for(int i=0;i<5;i++)
            Box("Rail post",-35.56f+i*.97f,6.53f,43.21f,.075f,1.11f,.076f,Ochre);
        foreach(float y in new[]{6.52f,7.063f})
            Box("Railing",-33.52f,y,43.21f,4.14f,.07f,.077f,Ochre);
        Bar("Support",new(-33.27f,8.95f,43.41f),new(-33.27f,5.89f,43.41f),.094f,Steel);
        Bar("Support",new(-31.79f,8.95f,43.91f),new(-31.79f,5.89f,43.91f),.094f,Steel);
        int firstCabPiece=yard.childCount;
        // An enclosed operator cab, bolted to the bridge under the near girder.
        float cx=-30.13f;
        Box("Hanger",cx,8.91f,43.2f,2.79f,.61f,1.62f,Steel);
        Box("Cab",cx,6.42f,42.92f,2.67f,1.15f,2.24f,Paint);
        Box("Kickplate",cx,5.92f,42.89f,2.82f,.2f,2.34f,Steel);
        Box("Glass",cx,7.72f,42.92f,2.52f,1.57f,2.16f,Glass);
        Box("Cab rail",cx,6.97f,42.92f,2.72f,.13f,2.28f,Yellow);
        Box("Roof trim",cx,8.54f,42.9f,2.95f,.19f,2.48f,Ochre);
        Box("Roof",cx,8.68f,42.9f,3.06f,.14f,2.53f,Steel);
        for(int i=-1;i<=1;i++)
        {
            foreach(int side in new[]{-1,1})
            {
                Box("Corner",cx+1.29f*i,7.74f,42.92f+side*1.1f,.125f,1.57f,.12f,Ochre);
                if(i==0)Box("Mullion",cx+1.29f*side,7.73f,42.92f,.09f,1.58f,.09f,Ochre);
            }
            Box("Vent",cx-.79f,6.43f+i*.154f,41.78f,.73f,.07f,.056f,Charcoal);
        }
        Bar("Wiper",new(cx+.37f,7.04f,41.81f),new(cx+1.03f,8,41.81f),.043f,Charcoal);
        Box("Lamp",cx+1,6.38f,41.74f,.33f,.23f,.17f,Pale);
        for(int part=firstCabPiece;part<yard.childCount;part++)
            yard.GetChild(part).position+=Vector3.forward*.79f;
        Place("Props/PowerBoxes/SM_Prop_PowerBoxes_01",-33.99f,42.66f,2.47f,180,.64f);
    }
    static void Hoist()
    {
        const float x=-20.22f;
        foreach(int sign in new[]{-1,1})
        {
            float z=46+sign*2;
            foreach(float dx in new[]{-1.4f,1.4f})
                Bar("Roller",new(x+dx,11.03f,z-.26f),new(x+dx,11.03f,z+.26f),.56f,Charcoal,true);
            Box("Roller guard",x,11.31f,z,4.19f,.56f,.74f,Paint);
            Box("Cross tie",x+sign*1.76f,11.57f,46,.47f,.36f,5.17f,Steel);
            Bar("Cable",new(x+.32f*sign,12,45.76f),new(x+.19f*sign,4.25f,45.97f),.074f,Charcoal);
            Bar("Return",new(x+.38f*sign,11.6f,46.68f),new(x+.21f*sign,4.25f,46.14f),.054f,Steel);
        }
        Bar("Winch",new(x-1.31f,12.06f,46.21f),new(x+1.3f,12.06f,46.21f),1.12f,Steel,true);
        for(int i=-5;i<=5;i++)
            Bar("Coil",new(x+i*.19f-.047f,12.06f,46.21f),new(x+i*.19f+.047f,12.06f,46.21f),1.16f,Zinc,true);
        foreach(int side in new[]{-1,1})
            Bar("End cap",new(x+1.19f*side,12.06f,46.21f),new(x+1.5f*side,12.06f,46.21f),1.4f,Ochre,true);
        Box("Motor",x,11.98f,44.52f,2.55f,.83f,1.19f,Paint);
        Box("Cowl",x,12.49f,44.46f,2.69f,.23f,1.25f,Yellow);
        for(int k=-3;k<4;k++)Box("Louvre",x+k*.27f,11.98f,43.907f,.137f,.5f,.062f,Steel);
        Box("Pulley",x,4.1f,46,1.23f,1.03f,.78f,Yellow);
        for(int k=-1;k<=1;k++)
            Box("Stripe",x+k*.34f,4.1f,45.59f,.16f,.86f,.06f,Dark).rotation=Quaternion.Euler(0,0,-21);
        Bar("Neck",new(x,3.65f,46),new(x,3.22f,46),.21f,Charcoal,true);
        Vector3 last=new(x,3.26f,46);
        for(int i=0;i<=9;i++)
        {
            float a=(110+27*i)*Deg2Rad;
            Vector3 p=new(x+.43f*Cos(a),2.85f+.43f*Sin(a),46);
            Bar("Hook",last,p,.194f-i*.009f,Charcoal);
            last=p;
        }
        // Festoon cable loops carried on sliding hangers under the rear rail.
        for(int n=0;n<6;n++)
        {
            float left=-34+n*2.24f;
            for(int j=0;j<7;j++)
            {
                Vector3 P(float a)=>new(left+2.24f*a,9.23f-(1.2f+.12f*(n%3))*Sin(PI*a),47.57f);
                Bar("Festoon",P(j/7f),P((j+1)/7f),.065f,Dark);
            }
        }
    }
    static void Freight()
    {
        // An interrupted lift. Hollow rims on the exposed ends of the stock.
        foreach(float x in new[]{-22.68f,-18.12f})
            Box("Sleeper",x,.2f,46,.42f,.284f,3.38f,"78543B");
        for(int level=0;level<=1;level++)
        for(int i=0;i<4-level;i++)
        {
            float z=46+(i-1.5f+level*.5f)*.78f;
            float y=.72f+level*.67f;
            float end=-24.57f+Range(-.19f,.18f);
            Bar("Pipe",new(end,y,z),new(-16.33f,y,z),.76f,i%2==0?Rust:Steel,true);
            Bar("Rim",new(end-.048f,y,z),new(end+.06f,y,z),.774f,Zinc,true);
            Bar("Bore",new(end-.063f,y,z),new(end-.046f,y,z),.634f,Charcoal,true);
        }
        foreach(float x in new[]{-22.68f,-18.12f})
        {
            Bar("Band",new(x,1.78f,45.21f),new(x,1.78f,46.79f),.087f,Dark);
            foreach(int sign in new[]{-1,1})
            {
                Bar("Band",new(x,1.78f,46+.79f*sign),new(x,.86f,46+1.57f*sign),.091f,Dark);
                Bar("Band",new(x,.86f,46+1.57f*sign),new(x,.34f,46+1.57f*sign),.091f,Dark);
            }
        }
        Place("Environment/Containers/SM_Prop_Shipping_Container_Damaged_01",-28.75f,46.92f,FloorY,90,1.06f);
        for(int i=0;i<3;i++)
        {
            Place("Props/Pallet/SM_Prop_Pallet_01",-30.91f,44.07f,FloorY+i*.215f,i==2?7:0,1.09f);
        }
        var pallet=Place("Props/Pallet/SM_Prop_Pallet_01",-28.77f,44.12f,FloorY,3,1.21f);
        Place("Props/Crate/SM_Prop_Crate_Large_01",-28.8f,44.1f,Measure(pallet.gameObject).max.y,93,1.09f);
        Place("Props/Crate/SM_Prop_Crate_01",-26.62f,43.86f,FloorY,-12,1.14f);
        Place("Props/Floodlights/SM_Prop_Floodlights_01",-14.58f,48.24f,FloorY,18,.92f);
        Place("Environment/Barrel/SM_Prop_Barrel_01",-14.95f,45.03f,FloorY,-4,1.18f);
        Place("Environment/Barrel/SM_Prop_Barrel_03",-14.11f,45.64f,FloorY,0,1.09f);
        // The pickup is outside the through lane. Personal effects lead back
        // from the tailgate to the abandoned trolley by the building.
        Place("Vehicles/SM_Veh_Ute_01",-43.39f,36.96f,FloorY,169,1.03f);
        Place("Props/Trolley/SM_Prop_Trolley_01",-43.67f,43.44f,FloorY,141,1.17f);
        Place("Props/Luggage/SM_Prop_Luggage_Open_01",-44.84f,41.15f,FloorY,-19,1.34f);
        Place("Props/GasCan/SM_Prop_GasCan_01",-45.36f,42.5f,FloorY,32,1.32f);
        Place("Props/Luggage/SM_Prop_Luggage_Retro_01",-43.53f,41.32f,FloorY,9,1.12f);
        Place("Props/ToolBox/SM_Prop_ToolBox_01",-43.22f,42.02f,FloorY,17,1.3f);
        Place("Environment/Barier/SM_Prop_Barrier_Concrete_Half_Bare_01",-43.75f,45.76f,FloorY,3,1.2f);
        Place("Environment/Barier/SM_Prop_Barrier_Concrete_Half_Bare_01",-44.4f,49.07f,FloorY,38,1.27f);
        foreach(var p in new[]{new Vector2(-44,47),new(-45.05f,45.2f),new(-13.91f,51.38f),new(-9.48f,44.4f),new(-32.1f,51.97f),new(-42.98f,32.54f)})
        {
            Prop("Environment/Grass/SM_Env_Grass_Tuft_02",p.x+.67f,p.y-.49f,1.4f,1,1.35f,FloorY);
            Prop("Environment/Ground/SM_Env_Rubble_Pebbles_02",p.x,p.y,2.4f,.32f,1.86f,FloorY);
            Prop("Environment/Bush/SM_Env_Bush_01",p.x-.39f,p.y+.31f,2.16f,Range(.59f,1.47f),2.08f,FloorY);
        }
    }
    static void BatchTrim(string prefix)
    {
        var parts=yard.Cast<Transform>().Where(t=>!PrefabUtility.IsPartOfPrefabInstance(t.gameObject)&&t.GetComponent<MeshFilter>())
            .GroupBy(t=>t.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
        foreach(var batch in parts)
        {
            var mesh=new Mesh{name=prefix+" "+batch.Key.name};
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

    static void View(Camera cam,string label)
    {
        var p=cam.transform.position;
        var size=cam.orthographicSize;
        cam.transform.position=new Vector3(-26,4.6f,43)-cam.transform.forward*180;
        cam.orthographicSize=16.1f;
        Capture(cam,null,float.NaN,label,1856,1160);
        cam.transform.position=new Vector3(-43,1.6f,39)-cam.transform.forward*180;
        cam.orthographicSize=7.3f;
        Capture(cam,null,float.NaN,label+"-pickup",1152,864);
        cam.orthographicSize=size;
        cam.transform.position=p;
    }
    static void BuildYard(Transform parent)
    {
        string[] replace={"Crane leg","Crane base","End carriage","Bridge","Trolley","Cable","Hoist"};
        var parts=parent.Cast<Transform>().Where(t=>replace.Contains(t.name)).ToArray();
        if(parts.Length!=13)throw new System.Exception("Unexpected blockout");
        foreach(var t in parts)Object.DestroyImmediate(t.gameObject);
        Transform Find(string prefix,float x,float z)=>parent.Cast<Transform>().Single(t=>t.name.StartsWith(prefix)&&
            Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(x,z))<1);
        Object.DestroyImmediate(Find("SM_Prop_Container_01",-27,45).gameObject);
        Find("SM_Generic_Tree_01",-40,40).position+=new Vector3(-2.2f,0,12.7f);
        var group=Group("West transfer yard",parent);
        yard=Group("Apron and goods",group);
        Apron();
        Freight();
        BatchTrim("Stock");
        yard=Group("Gantry and running gear",group);
        TracksAndFrames();
        Bridge();
        Hoist();
        BatchTrim("Freight");
    }
    static void Clearance(Camera cam,List<string> report)
    {
        var fwd=cam.transform.forward;
        var overlaps=new HashSet<string>();
        var intruders=new HashSet<string>();
        var drive=new HashSet<string>();
        var roads=GameObject.Find("Ironworks • freight yards");
        var bufA=new Vector3[12];
        var bufB=new Vector3[12];
        int Clip(Vector3[] src,Vector3[] dst,int count,int axis,float value,int side)
        {
            int n=0;
            for(int j=0;j<count;j++)
            {
                var a=src[j];var b=src[(j+1)%count];
                if((a[axis]-value)*side>=0)dst[n++]=a;
                if((a[axis]-value)*(b[axis]-value)<0)
                    dst[n++]=Vector3.LerpUnclamped(a,b,(value-a[axis])/(b[axis]-a[axis]));
            }
            return n;
        }
        bool Hit(Vector3 a,Vector3 b,Vector3 c,float h,float x0,float x1,float z0,float z1,bool project)
        {
            if(a.y<h && b.y<h && c.y<h)return false;
            bufA[0]=a;bufA[1]=b;bufA[2]=c;
            int k=Clip(bufA,bufB,3,1,h,1);
            for(int n=0;n<k;n++)if(project)bufB[n]+=fwd*((h-bufB[n].y)/fwd.y);
            k=Clip(bufB,bufA,k,0,x0,1);
            k=Clip(bufA,bufB,k,0,x1,-1);
            k=Clip(bufB,bufA,k,2,z0,1);
            return Clip(bufA,bufB,k,2,z1,-1)>0;
        }
        foreach(var r in roads.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.bounds.max.y<.15f)continue;
            var m=r.GetComponent<MeshFilter>().sharedMesh;
            var v=m.vertices.Select(t=>r.transform.TransformPoint(t)).ToArray();
            var indices=m.triangles;
            for(int i=0;i<8;i++)
            {
                var s=Sites[i];
                var key=(i+1)+" / "+r.name;
                for(int j=0;j<indices.Length;j+=3)
                {
                    var a=v[indices[j]];var b=v[indices[j+1]];var c=v[indices[j+2]];
                    if(i==0 && (Hit(a,b,c,.15f,-40.37f,-35.63f,27,42.17f,false)||
                        Hit(a,b,c,.15f,-38,-20,37.43f,42.17f,false)))drive.Add(r.name);
                    if(Hit(a,b,c,.37f,s.x-10,s.x+10,s.y-10,s.y+10,true))overlaps.Add(key);
                    bool spur=Abs(Feed[i])<40 && Feed[i]!=0;
                    if(Hit(a,b,c,.15f,Feed[i],s.x-10,s.y-2.37f,s.y+2.37f,false) ||
                        spur && Hit(a,b,c,.15f,Feed[i]-2.37f,Feed[i]+2.37f,Min(0,s.y),Max(0,s.y),false))
                        intruders.Add(key);
                }
            }
        }
        File.WriteAllText(Output+"yard.txt","Obstructions on the 4.74 m transfer lane: "+drive.Count+" "+string.Join(", ",drive));
        report.Add("Static scenery over pad silhouettes: "+overlaps.Count+" "+string.Join(", ",overlaps));
        report.Add("Static scenery in 4.74 m access paths: "+intruders.Count+" "+string.Join(", ",intruders));
    }
    static void Check(Camera camera,IronworksPan pan)
    {
        var sites=GameObject.Find("Sites").transform.Cast<Transform>().ToArray();
        var entry=pan.blockedPreview.transform;
        var built=pan.populatedPreview.transform;
        var notes=new List<string>();
        if(!entry.gameObject.activeInHierarchy||built.gameObject.activeInHierarchy||
           sites.Length!=8||sites.Select(t=>t.name).Distinct().Count()!=8)throw new System.Exception("Preview state");
        var gate=entry.Find("IronworksDataGate");
        var ghost=entry.Find("Vacant • "+sites[7].name);
        if(!gate.gameObject.activeInHierarchy||ghost.gameObject.activeInHierarchy||
            entry.GetComponentsInChildren<MeshFilter>().Count(f=>f.name=="Corners 02")!=7)throw new System.Exception("Gate state");
        foreach(var root in new[]{entry,built,GameObject.Find("Ironworks • freight yards").transform})
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if(!r.GetComponent<MeshFilter>().sharedMesh || r.sharedMaterials.Any(m=>!m))
                    throw new System.Exception("Missing mesh/material: "+r.name);
        var cc=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scenes/District/CityCoreArt/Corners 02.asset");
        var court=GameObject.Find("West transfer yard").transform;
        var stock=court.Find("Apron and goods");
        var gantry=court.Find("Gantry and running gear");
        foreach(string shade in new[]{Charcoal,Steel,Zinc,Rust,Dark})
        {
            var a=stock.Find("Stock "+shade).GetComponent<MeshFilter>().sharedMesh;
            var b=gantry.Find("Freight "+shade).GetComponent<MeshFilter>().sharedMesh;
            if(!a||!b||a==b||a.vertexCount==0||b.vertexCount==0)throw new System.Exception("Shared output "+shade);
        }
        var tubing=stock.Find("Stock "+Rust).GetComponent<Renderer>().bounds;
        if(tubing.size.x<8||tubing.size.z<2||tubing.min.y<.3f||tubing.max.y>1.9f)
            throw new System.Exception("Pipe stock missing");
        Clearance(camera,notes);
        for(int i=0;i<8;i++)
        {
            string suffix=i==1?"foundry yard":sites[i].name;
            var empty=entry.Find("Vacant • "+suffix);
            var occ=built.Find("Occupied • "+suffix);
            if((empty.position-occ.position).sqrMagnitude>.00001f ||
                (empty.position-sites[i].position-Vector3.up*.37f).sqrMagnitude>.00001f ||
                empty.Find("Corners 02").GetComponent<MeshFilter>().sharedMesh!=cc ||
                occ.Find("Chosen 02").gameObject.activeSelf||
                Quaternion.Angle(occ.Find(Models[i]).rotation,Quaternion.identity)>.01f)
                throw new System.Exception("Invalid site: "+suffix);

            // Check the entire 20 by 20 footprint at rest, including intermediate frames.
            foreach(float aspect in new[]{.45f,.75f})
            {
                camera.aspect=aspect;
                float best=-1;float bestAt=0;
                pan.SetPan(100);
                float limit=pan.Offset-3.2f;
                foreach(float desired in new[]{-limit,-20,0,20,limit})
                {
                    pan.SetPan(Clamp(desired,-limit,limit));
                    float gap=1;
                    foreach(int a in new[]{-10,10})foreach(int b in new[]{-10,10})
                    {
                        Vector3 v=camera.WorldToViewportPoint(empty.position+new Vector3(a,0,b));
                        gap=Min(gap,Min(Min(v.x,1-v.x)*aspect,Min(v.y,1-v.y)));
                    }
                    if(gap>best){best=gap;bestAt=pan.Offset;}
                }
                if(best<=0)throw new System.Exception("No complete view for "+sites[i].name);
                notes.Add($"{i+1} aspect {aspect} best pan {bestAt} margin {best*1440:F1}px");
            }
        }
        pan.SetPan(0);
        gate.gameObject.SetActive(false);ghost.gameObject.SetActive(true);
        if(entry.GetComponentsInChildren<MeshFilter>().Count(f=>f.name=="Corners 02")!=8)throw new System.Exception("Cleared pads");
        ghost.gameObject.SetActive(false);gate.gameObject.SetActive(true);
        entry.gameObject.SetActive(false);built.gameObject.SetActive(true);
        if(built.GetComponentsInChildren<MeshFilter>().Count(f=>f.name=="Settlement 02")!=8)throw new System.Exception("Settlement");
        entry.gameObject.SetActive(true);built.gameObject.SetActive(false);
        File.WriteAllLines(Output+"checks.txt",notes);
        File.WriteAllLines(Output+"sites.txt",sites.Select(t=>t.name+" "+t.position));
    }
    public static void Build()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use a separate batch editor.");
        Directory.CreateDirectory(Output);
        const string root="Assets/Scenes/InProgress/Ironwork";
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB08Study");
        var scene=EditorSceneManager.OpenScene(Prior+"Ironworks_B07.unity");
        var before=GameObject.Find("Entry").GetComponent<Camera>();
        var beforePan=before.GetComponent<IronworksPan>();
        Capture(before,beforePan,0,"prewarm",648,1440);
        View(before,"before");
        Capture(before,beforePan,-39.25885f,"old-left",648,1440);
        beforePan.SetPan(0);
        BuildYard(GameObject.Find("Ironworks • freight yards").transform);
        AssetDatabase.SaveAssets();
        foreach(string asset in Directory.GetFiles(Folder,"*.asset"))
            AssetDatabase.ImportAsset(asset.Replace('\\','/'),ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B08.unity",true))throw new System.Exception("Save failed");
        EditorSceneManager.OpenScene(Folder+"/Ironworks_B08.unity");
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var blocked=pan.blockedPreview.transform;
        Capture(cam,pan,0,"warmup",648,1440);
        Check(cam,pan);
        View(cam,"after");
        foreach(string state in new[]{"entry","full"})
        {
            examples.gameObject.SetActive(state=="full");
            blocked.gameObject.SetActive(state=="entry");
            Capture(cam,pan,-39.25885f,state+"-left",648,1440);
            Capture(cam,pan,0,state+"-wide",2400,1920);
            foreach(int offset in new[]{-20,20})
                Capture(cam,pan,offset,state+"-mid"+offset,648,1440);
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
