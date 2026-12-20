using UnityEngine;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class IronworksB07Study
{
    const string Folder="Assets/Scenes/InProgress/Ironwork/IronworksB07Study";
    const string Output="../B07/";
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
    static readonly Vector2[] Sites={new(-17,-21),new(17,21),new(-23,27),new(-55,-23),
        new(53,-18),new(22,-31),new(52,30),new(-53,18)};
    static readonly string[] Models={"Workshop","RadioTower","Greenhouse","EnergyFarm",
        "Warehouse","WaterExtractor","SkrapYard","Workshop"};
    static void IndustrialSurface(Transform face,int index)
    {
        const int N=512;
        var a=new Color32[N*N];
        var rng=new System.Random(1033+index*71);
        float Noise(float x,float z,float f)=>Mathf.PerlinNoise(x*f+42+index*10,z*f+17)-.5f;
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
            float tread=Mathf.Abs(Mathf.Abs(z-((index%2==0?1:-1)*(.006f+.002f*index))*(x+10)*(x+10))-1.1f);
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
        string image=Folder + "/Foundry"+index+".png";
        File.WriteAllBytes(image,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(image,ImportAssetOptions.ForceSynchronousImport);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Foundry"+index+".mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Folder + "/Foundry"+index+".mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        mat.SetFloat("_Smoothness",.045f);
        EditorUtility.SetDirty(mat);
        face.GetComponent<Renderer>().sharedMaterial=mat;
    }
    static void BatchTrim()
    {
        var parts=yard.Cast<Transform>().Where(t=>!PrefabUtility.IsPartOfPrefabInstance(t.gameObject)&&t.GetComponent<MeshFilter>())
            .GroupBy(t=>t.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
        foreach(var batch in parts)
        {
            var mesh=new Mesh{name="Street trim "+batch.Key.name};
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
    // One continuous surface across junctions. The outermost 28 m of each road
    // can repeat beyond the camera, while the entire visible area has unique wear.
    const int Pixels=4096;
    const float Span=224;
    static readonly float[] Feed={-38,0,-38,-74,36,0,36,-74};
    static float LoopDist(float x,float step)=>Abs(x-step*Round(x/step));
    static float Junction(float x)=>x<-37?-74:x>37?74:0;
    static float Opening(float road,float z)
    {
        if(road==-74)return Min(Abs(z-18),Abs(z+23));
        if(road==0)return Min(Abs(z-21),Abs(z+31));
        return 100;
    }
    static float Turnoff(float x)=>Min(Abs(x-36),Abs(x+38));
    static Color32 Finish(float r,float g,float b,float v)=>
        new Color32((byte)Clamp(r+v,0,255),(byte)Clamp(g+v,0,255),(byte)Clamp(b+v,0,255),255);
    static Color32 Pixel(float x,float z,int grain)
    {
        float c=Junction(x),dx=Abs(x-c),dz=Abs(z);
        float edge=Min(dx,dz),s=Max(dx,dz);
        bool horizontal=dz<=dx;
        float p=horizontal?x:z;
        float cut=horizontal?Turnoff(x):x>c?Opening(c,z):100;
        float Noise(float freq)=>PerlinNoise(124+x*freq,111+z*freq)-.5f;
        float stain=Noise(.48f)+Noise(1.7f)*.44f+Noise(5.6f)*.25f;
        float damage=Noise(.17f)*26+stain*30+grain;
        float flake=Clamp01(.74f+stain*1.65f+grain*.063f);
        if(edge<4.5f || dx+dz<10.56f)
        {
            // Old tar, resurfaced rectangles and wheel tracks around the intersections.
            float g=damage*.74f;
            if(stain<-.31f)g-=11;
            if(stain<-.43f)g-=7;
            float radius=Sqrt((dx-7)*(dx-7)+(dz-7)*(dz-7));
            if(s<7 && Abs(Abs(radius-4.93f)-1.08f)<.19f+stain*.2f)g-=10*flake;
            if(s>6 && Abs(Abs(edge-2.09f)-1.06f)<.2f+stain*.2f)g-=6;
            if(s>9 && Abs(edge-1.9f+Sin(p*.58f)*.67f)<1+stain*.4f &&
                LoopDist(p+(horizontal?17:c*.65f),29)<2.32f+stain*.37f)g-=11;
            if(edge>4.21f && s>6 && cut>2.7f)g-=15;
            bool shoulder=Abs(edge-4.095f)<.073f && s>6.8f && cut>3.2f;
            bool lane=edge<.107f && s>9.7f && LoopDist(p,7)<1.52f;
            if(shoulder||lane)
                return Finish(76+121*flake,79+104*flake,78+(lane?26:71)*flake,g);
            // Only the pedestrian paths between the workshops have zebra paint.
            bool crossing=(horizontal && x>0 && x<37 || !horizontal && c==0 && z<0 ||
                horizontal && c==-74 && x>c || !horizontal && c==74 && z>0);
            if(crossing && s>6.65f && s<8.7f && edge<3.7f && LoopDist(edge,.89f)<.23f)
                return Finish(77+121*flake,79+117*flake,78+99*flake,g);
            if(!horizontal && dx<3.85f && (x-c)*z<0 && Abs(dz-(crossing?9.3f:7.35f))<.155f)
                g+=94*flake;
            return Finish(76,79,78,g);
        }

        // Two paired spurs and four drives cut through the paving, always on -X.
        float side=x<0?-38:36;
        float length=x<0?(z>0?27:21):(z>0?33:18);
        float path=Max(Abs(x-side),dz-length);
        float tire=dz<length-2?Abs(Abs(x-side)-1.09f):20;
        float pad=200;
        for(int n=0;n<8;n++)
        {
            var spot=Sites[n];
            float xGate=spot.x-10,az=Abs(z-spot.y);
            pad=Min(pad,Max(Abs(x-spot.x),az)-10);
            if(x<Feed[n]-3 || x>xGate+.45f || az>7)continue;
            bool direct=Feed[n]==0||Feed[n]==-74;
            float start=Feed[n]+(direct?4.5f:0);
            float strip=Max(az,Max(start-x,x-xGate+2.2f));
            path=Min(path,strip);
            if(direct||x>=start+2)tire=Min(tire,Abs(az-1.09f));
            if(!direct && x<start+3.5f && dz<Abs(spot.y) && az<=4)
            {
                float a=x-start-3.5f,b=az-3.5f;
                tire=Min(tire,Abs(Abs(Sqrt(a*a+b*b)-3.5f)-1.09f));
                path=Min(path,Sqrt(a*a+b*b)-3.5f);
            }
        }
        float joint=Min(LoopDist(x+2,5),LoopDist(z-1,5));
        float grey=damage*.93f+16*(PerlinNoise(Floor((x+2)/5)*3.72f+45,Floor((z-1)/5)*4.31f+68)-.5f);
        grey-=Clamp01(1-joint*5)*9;
        if(joint<.04f+stain*.05f)grey-=21;
        if(pad<2)grey-=Clamp01(1-pad*.57f)*32;
        if(stain<-.28f)grey-=9;
        if(stain<-.39f)grey-=11;
        float rust=Clamp01((Noise(.33f)+stain*.5f-.3f)*4);
        float width=2.53f+Clamp01((6.9f-edge)*.54f)*.72f;
        if(path<width+.06f*stain)
        {
            if(tire<.22f+stain*.21f)grey-=20+stain*16;
            if(path>width-.15f && stain>-.07f)grey+=41*flake;
            return Finish(105,104-10*rust,97-14*rust,grey*.9f);
        }
        if(edge<6.4f)grey-=14;
        if(Abs(path-width)<.36f)grey-=12;
        return Finish(139,132-15*rust,117-22*rust,grey);
    }
    static void Groundwork(Transform parent)
    {
        var verts=new List<Vector3>();
        var uv=new List<Vector2>();
        var tri=new List<int>();
        void Quad(float x,float z,float w,float d,float du=0,float dv=0)
        {
            int n=verts.Count;
            foreach(var pt in new[]{new Vector3(x,.03f,z),new(x,.03f,z+d),new(x+w,.03f,z+d),new(x+w,.03f,z)})
            {
                verts.Add(pt);
                uv.Add(new Vector2(.5f+(pt.x+du)/Span,.5f+(pt.z+dv)/Span));
            }
            tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        Quad(-112,-6,224,12);
        foreach(int sign in new[]{-1,1})
        {
            for(int k=1;k<=2;k++)Quad(sign>0?84+28*k:-112-28*k,-6,28,12,-28*k*sign);
            foreach(int center in new[]{-74,0,74})
            {
                Quad(center-6,sign>0?6:-112,12,106);
                for(int k=1;k<=2;k++)Quad(center-6,sign>0?84+28*k:-112-28*k,12,28,0,-28*k*sign);
            }
        }
        Quad(-68,6,62,26);
        Quad(-39,32,31,16);
        Quad(-68,-36,62,30);
        Quad(6,6,62,35);
        Quad(6,-34,62,28);
        Quad(9,-44,26,10);
        var mesh=new Mesh{name="Pavement"};
        mesh.SetVertices(verts); mesh.SetUVs(0,uv); mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        string path=Folder+"/Pavement.asset";
        var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(stored)EditorUtility.CopySerialized(mesh,stored);
        else AssetDatabase.CreateAsset(mesh,path);
        var data=new Color32[Pixels*Pixels];
        var rng=new System.Random(5277);
        for(int j=0;j<Pixels;j++)
        {
            float z=((j+.5f)/Pixels-.5f)*Span;
            for(int i=0;i<Pixels;i++)
            {
                float x=((i+.5f)/Pixels-.5f)*Span;
                if(Abs(z)>6.5f && Abs(x-Junction(x))>6.5f && (Abs(z)>49||Abs(x)>69))
                    data[i+j*Pixels]=new Color32(123,119,104,255);
                else data[i+j*Pixels]=Pixel(x,z,rng.Next(-6,7));
            }
        }
        for(int n=0;n<340;n++)
        {
            int i=rng.Next(810,3280),j=rng.Next(1380,2690),di=rng.Next(-2,3),dj=rng.Next(-2,3);
            for(int k=0;k<rng.Next(16,71);k++)
            {
                int at=i+j*Pixels;
                data[at]=(Color)data[at]*.57f;
                data[at-1]=(Color)data[at-1]*.82f;
                i+=di+rng.Next(-1,2);
                j+=dj+rng.Next(-1,2);
                if(k%8==0){di=rng.Next(-2,3);dj=rng.Next(-2,3);}
            }
        }
        var tex=new Texture2D(Pixels,Pixels,TextureFormat.RGB24,false);
        tex.SetPixels32(data);tex.Apply();
        string image=Folder+"/Pavement.png";
        File.WriteAllBytes(image,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(image,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(image);
        importer.maxTextureSize=Pixels;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.anisoLevel=4;
        importer.SaveAndReimport();
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Pavement.mat");
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Folder+"/Pavement.mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        mat.SetFloat("_Smoothness",.055f);
        EditorUtility.SetDirty(mat);
        var surface=Group("Street and yard surfaces",parent).gameObject;
        surface.AddComponent<MeshFilter>().sharedMesh=stored?stored:mesh;
        surface.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    static void Sidewalks(Transform parent)
    {
        yard=Group("Footpaths and gullies",parent);
        var rng=new System.Random(618);
        // Each metre of the pavement can drop independently at a driveway.
        void Street(bool alongZ,int c)
        {
            foreach(int sign in new[]{-1,1})
            for(int i=-145;i<145;i++)
            {
                float p=i+.5f;
                float dist=alongZ?Abs(p):Abs(p-Junction(p));
                if(dist<6)continue;
                float access=alongZ?(sign==1?Opening(c,p):100):Turnoff(p);
                if(access<3)continue;
                void Part(float u,float v,float w,float h,float d,float y,string colour)
                {
                    if(alongZ)Box("Paving",c+sign*u,y,p+v,w,h,d,colour);
                    else Box("Paving",p+v,y,sign*u,d,h,w,colour);
                }
                float top=access<4?.083f:.143f;
                string stone=rng.Next(6) switch{0=>"AAA38F",1=>"908B7C",_=>"9D9786"};
                Part(5.31f,0,1.35f,top-.023f,.975f,(top+.023f)*.5f,stone);
                Part(4.57f,0,.134f,top-.014f,.978f,(top+.036f)*.5f,"B0A991");
                if(access<4 || dist<8 || rng.Next(18)!=1)continue;
                Part(4.294f,0,.37f,.014f,.96f,.041f,"343837");
                for(int n=0;n<7;n++)Part(4.295f,-.41f+n*.137f,.33f,.012f,.043f,.055f,"7E7C71");
            }
        }
        Street(false,0);
        foreach(int x in new[]{-74,0,74})
        {
            Street(true,x);
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
            {
                // A triangular prism fills the mitre without overlapping the slabs.
                Transform wedge=Box("Mitre",x,.03f,0,1,1,1,"9D9786");
                var shape=new Mesh{name="Mitre"};
                Vector3 P(float px,float pz,float y)=>new Vector3(a*px,y,b*pz);
                var verts=new List<Vector3>();
                var triangles=new List<int>();
                void Face(Vector3 p,Vector3 q,Vector3 r)
                {
                    int j=verts.Count;
                    verts.Add(p);verts.Add(q);verts.Add(r);
                    triangles.Add(j);triangles.Add(j+(a==b?1:2));triangles.Add(j+(a==b?2:1));
                }
                var l=P(4.50f,5.994f,.113f);var r=P(5.994f,4.50f,.113f);
                var lo=l-Vector3.up*.113f;var ro=r-Vector3.up*.113f;
                Face(l,P(5.994f,5.994f,.113f),r);
                Face(l,r,ro);Face(l,ro,lo);
                shape.SetVertices(verts);shape.SetTriangles(triangles,0);
                shape.RecalculateNormals();shape.RecalculateBounds();
                shape.uv=verts.Select(v=>new Vector2(v.x,v.z)).ToArray();
                shape.RecalculateTangents();
                wedge.GetComponent<MeshFilter>().sharedMesh=shape;
            }
        }
        BatchTrim();
    }
    static void Resurface(Transform streets)
    {
        string[] old={"Road","Edge","Kerb","Lane","Concrete apron","Apron extension"};
        foreach(var part in streets.Cast<Transform>().Where(t=>old.Contains(t.name)).ToArray())
            Object.DestroyImmediate(part.gameObject);
        var sample=streets.Find("Boiler yard • sample");
        foreach(var t in sample.Cast<Transform>().Where(t=>t.name!="Paint remnant"&&!PrefabUtility.IsPartOfPrefabInstance(t.gameObject)).ToArray())
            Object.DestroyImmediate(t.gameObject);
        var roads=Group("Works access",streets);
        Groundwork(roads);
        Sidewalks(roads);
    }
    static void Pads(IronworksPan pan)
    {
        var preview=pan.populatedPreview.transform;
        var start=pan.blockedPreview.transform;
        var original=start.Find("Vacant • foundry yard");
        var example=preview.Find("Occupied • foundry yard");
        var blocked=start.Find("IronworksDataGate");
        foreach(var t in preview.Cast<Transform>().Where(t=>t!=example).ToArray())Object.DestroyImmediate(t.gameObject);
        var anchors=GameObject.Find("Sites").transform.Cast<Transform>().ToArray();
        for(int i=0;i<8;i++)
        {
            var anchor=anchors[i];
            var point=new Vector3(Sites[i].x,0,Sites[i].y);
            if((anchor.position-point).sqrMagnitude>.00001f)throw new System.Exception("Anchor moved");
            foreach(var t in anchor.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
            if(i==1)continue;
            var empty=Object.Instantiate(original.gameObject,start,false).transform;
            empty.name="Vacant • "+anchor.name;
            empty.position=point+Vector3.up*.37f;
            IndustrialSurface(empty.Find("Old surface 02"),i+1);
            var occupied=Group("Occupied • "+anchor.name,preview);
            occupied.position=empty.position;
            foreach(string part in new[]{"Settlement 02","Chosen 02"})
                Object.Instantiate(example.Find(part).gameObject,occupied,false).name=part;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/District/CityCoreArt/"+Models[i]+".prefab");
            var model=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            model.SetParent(occupied,false);
            model.localPosition=Vector3.zero;
            model.localRotation=Quaternion.identity;
            if(i==7)
            {
                blocked.position+=Vector3.up*.03f;
                var covered=Object.Instantiate(empty.gameObject,blocked,true).transform;
                covered.name="Obstructed base";
                foreach(string key in new[]{"Corners 02","Old corner seal 02"})
                    Object.DestroyImmediate(covered.Find(key).gameObject);
                empty.gameObject.SetActive(false);
            }
        }
    }
    // Project every raised triangle down the orthographic view direction. A ray
    // arriving at a pad cannot hit a static surface below the top of the pad.
    static void Clearance(Camera cam,List<string> report)
    {
        var fwd=cam.transform.forward;
        var overlaps=new HashSet<string>();
        var intruders=new HashSet<string>();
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
                    if(Hit(a,b,c,.37f,s.x-10,s.x+10,s.y-10,s.y+10,true))overlaps.Add(key);
                    bool spur=Abs(Feed[i])<40 && Feed[i]!=0;
                    if(Hit(a,b,c,.15f,Feed[i],s.x-10,s.y-2.37f,s.y+2.37f,false) ||
                        spur && Hit(a,b,c,.15f,Feed[i]-2.37f,Feed[i]+2.37f,Min(0,s.y),Max(0,s.y),false))
                        intruders.Add(key);
                }
            }
        }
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
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(root,"IronworksB07Study");
        var scene=EditorSceneManager.OpenScene(root+"/IronworksB06Study/Ironworks_B06.unity");
        Pads(GameObject.Find("Entry").GetComponent<IronworksPan>());
        Resurface(GameObject.Find("Ironworks • freight yards").transform);
        AssetDatabase.SaveAssets();
        foreach(string asset in Directory.GetFiles(Folder,"*.asset"))
            AssetDatabase.ImportAsset(asset.Replace('\\','/'),ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        if(!EditorSceneManager.SaveScene(scene,Folder+"/Ironworks_B07.unity",true))throw new System.Exception("Save failed");
        EditorSceneManager.OpenScene(Folder+"/Ironworks_B07.unity");
        var cam=GameObject.Find("Entry").GetComponent<Camera>();
        var pan=cam.GetComponent<IronworksPan>();
        var examples=pan.populatedPreview.transform;
        var blocked=pan.blockedPreview.transform;
        Capture(cam,pan,0,"warmup",648,1440);
        Check(cam,pan);
        var original=cam.transform.position;
        foreach(string label in new[]{"drive","spur"})
        {
            cam.transform.position=(label=="drive"?new Vector3(8,1,20):new Vector3(-32,1,-17))-cam.transform.forward*180;
            cam.orthographicSize=16;
            Capture(cam,null,float.NaN,label,1500,1080);
        }
        cam.transform.position=original;
        cam.orthographicSize=64;
        foreach(string state in new[]{"entry","full"})
        {
            examples.gameObject.SetActive(state=="full");
            blocked.gameObject.SetActive(state=="entry");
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
