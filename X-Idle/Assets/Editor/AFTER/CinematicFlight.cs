#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DG.Tweening;
using GameEnvironment.View;
using GameEnvironment.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Film
{
    // The approved, fully modelled city is loaded only in an isolated Play Mode session.
    [InitializeOnLoad]
    internal static class CinematicFlight
    {
        const string Menu = "AFTER/Cinematic Flight/";
        const string ScenePath = "Assets/Scenes/Approved/CityCore.unity";
        const string Key = "After.CityFilm.";
        const string Config = "../Tools/AFTER_Cinematic60.json";
        static readonly string Root = Path.GetFullPath("Logs/CinematicFlight");
        static string Folder => SessionState.GetString(Key+"output","");
        static bool Active => !string.IsNullOrEmpty(Folder);
        static RenderPipelineAsset previous;
        static UniversalRenderPipelineAsset pipeline;
        static bool background;
        static float clock;
        static bool abort;
        const int Fps=30;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        #pragma warning disable CS0649 // Shot data is read by JsonUtility.
        [Serializable] internal class Reel { public Shot[] shots; }
        [Serializable] internal class Shot
        {
            public string name;
            public int frames,site,action,delay,duration;
            public float[] from,to,second,exit;
            public bool stock,weld,unload;
            public int angle;
            public float poseIn,poseOut;
        }
        #pragma warning restore CS0649
        static readonly string[] Models = {
            "HQ-Relay/HQ Relay 30x30","Energy-Farm/Energy Farm 20x20","Scrap-Yard/Scrap Yard 20x20",
            "Warehouse/Warehouse 20x20","Greenhouse/Greenhouse 20x20","Workshop/Workshop 20x20",
            "WaterExtractor/Water Extractor 20x20","RadioTower/Radio Tower 20x20"
        };
        static CinematicFlight()
        {
            EditorApplication.playModeStateChanged += Mode;
        }
        [MenuItem(Menu+"Preview Shot Bank")]
        static void Preview() => Begin("preview");
        [MenuItem(Menu+"Render 60 seconds")]
        static void Render() => Begin("render");
        [MenuItem(Menu+"Industrial Dawn/Preview pickup shots")]
        static void PreviewSync() => Begin("proof");
        [MenuItem(Menu+"Industrial Dawn/Record pickup shots")]
        static void RecordSync() => Begin("industrial");
        [MenuItem(Menu+"Stop and Restore")]
        static void Stop()
        {
            if (!Active) return;
            abort=true;
            EditorApplication.isPlaying=false;
        }
        static void Log(string text)
        {
            if(Active) File.AppendAllText(Path.Combine(Folder,"flight.log"),DateTime.UtcNow.ToString("o")+" "+text+"\n");
        }
        static void Begin(string mode)
        {
            if (Active || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var dir=Path.Combine(Root, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+"_"+mode);
            Directory.CreateDirectory(dir);
            SessionState.SetString(Key+"output",dir);
            SessionState.SetString(Key+"mode",mode);
            try
            {
                var s=SceneManager.GetActiveScene();
                if (s.isDirty || !s.isLoaded || string.IsNullOrEmpty(s.path) || SceneManager.sceneCount!=1 ||
                    EditorSceneManager.playModeStartScene)
                    throw new InvalidOperationException("Requires one saved, clean scene and no Play Mode override.");
                var profile=File.ReadAllText(mode=="industrial" || mode=="proof" ? "../Tools/AFTER_Industrial60.json":Config);
                var shots=JsonUtility.FromJson<Reel>(profile).shots;
                if (shots.Sum(c=>c.frames)!=60*Fps || shots.Select(c=>c.name).Distinct().Count()!=shots.Length || shots.Any(c=>c.frames<2 || c.site<0 || c.site>=Models.Length ||
                    (c.action!=0 && (c.action<1 || c.action>3 || c.duration<=0 || c.delay<0 || c.delay+c.duration>=c.frames)) ||
                    (c.angle>0 && (c.second?.Length!=7 || c.exit?.Length!=7 || c.angle>=c.frames-1)) || c.from.Length!=7 || c.to.Length!=7 || string.IsNullOrEmpty(c.name) || c.name.Any(ch=>!char.IsLetterOrDigit(ch) && ch!='_')))
                    throw new InvalidDataException("Invalid shot or total frame count.");
                File.WriteAllText(Path.Combine(dir,"shots.json"),profile);
                Log($"BEGIN {mode} from {s.path} in {Application.unityVersion} on {SystemInfo.graphicsDeviceName}");
                SessionState.SetString(Key+"previous",s.path);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
            catch(Exception e){Log("FAILED "+e);Restore();}
        }
        static void Restore()
        {
            try
            {
                var path=SessionState.GetString(Key+"previous","");
                var s=SceneManager.GetActiveScene();
                if(path.Length>0 && string.IsNullOrEmpty(s.path) && !s.isDirty)
                    EditorSceneManager.OpenScene(path);
                Log("Returned to "+SceneManager.GetActiveScene().path);
            }
            finally
            {
                SessionState.EraseString(Key+"output");
                SessionState.EraseString(Key+"mode");
                SessionState.EraseString(Key+"previous");
            }
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!Active) return;
            if (state==PlayModeStateChange.EnteredEditMode){ Restore(); return; }
            if (state==PlayModeStateChange.ExitingPlayMode)
            {
                abort=true;
                if(pipeline)
                {
                    Time.captureDeltaTime=clock;
                    Application.runInBackground=background;
                    QualitySettings.renderPipeline=previous;
                    Object.DestroyImmediate(pipeline);
                    Log("Clock and rendering restored");
                }
                return;
            }
            if(state!=PlayModeStateChange.EnteredPlayMode) return;
            abort=false;
            clock=Time.captureDeltaTime;
            background=Application.runInBackground;
            previous=QualitySettings.renderPipeline;
            Run();
        }
        static void Errors(string message,string stack,LogType kind)
        {
            if(kind==LogType.Error || kind==LogType.Assert || kind==LogType.Exception)
                Log(kind+" "+message+"\n"+stack);
        }
        static async void Run()
        {
            Application.logMessageReceived+=Errors;
            try
            {
                pipeline=Object.Instantiate(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"));
                pipeline.hideFlags=HideFlags.HideAndDontSave;
                pipeline.renderScale=2;
                pipeline.msaaSampleCount=8;
                pipeline.supportsHDR=true;
                pipeline.hdrColorBufferPrecision=HDRColorBufferPrecision._64Bits;
                pipeline.mainLightShadowmapResolution=8192;
                pipeline.additionalLightsShadowmapResolution=4096;
                pipeline.colorGradingLutSize=65;
                pipeline.shadowDistance=150;
                pipeline.supportsCameraDepthTexture=true;
                pipeline.shadowCascadeCount=4;
                pipeline.cascade4Split=new Vector3(.12f,.32f,.61f);
                QualitySettings.renderPipeline=pipeline;
                Application.runInBackground=true;
                Time.captureFramerate=Fps;
                await Awaitable.NextFrameAsync();
                await EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
                await Awaitable.NextFrameAsync();
                var film=new Film();
                var mode=SessionState.GetString(Key+"mode","");
                await film.Play(mode=="preview" || mode=="proof",mode=="industrial");
                Log("COMPLETE 1800");
            }
            catch (Exception ex){Log("FAILED "+ex);}
            finally
            {
                Application.logMessageReceived-=Errors;
                if (!abort) Stop();
            }
        }

        sealed class Film
        {
            readonly Transform[] model=new Transform[8];
            readonly Vector3[] sites=new Vector3[8];
            Camera view;
            DepthOfField focus;
            RenderTexture rt;
            Texture2D pixels;
            ScrapYardCrane crane;
            Action poseCrane;
            Transform wire, hook;
            float wireFit;
            float[] pose;
            EnergyFarmRotor[] rotors;
            Quaternion[] initial;
            Sequence sequence;
            ParticleSystem completion;
            Transform working;

            void Setup()
            {
                if(SceneManager.GetActiveScene().path!=ScenePath) throw new Exception("Not in full City Core");
                var review=Object.FindAnyObjectByType<CityCoreDaylightReview>();
                if(Object.FindObjectsByType<Transform>().Any(t=>t.name=="Rally pennant" && t.parent && t.parent.name=="HQ signal colours"))
                    throw new InvalidOperationException("Please reimport the updated CityCore scene without the HQ pennant.");
                Log("HQ verified with pennant disabled");
                var pan=review.GetComponent<CityCorePortraitPan>();
                pan.populatedPreview.SetActive(true);
                review.Refresh();
                foreach(var g in review.selection) g.SetActive(false);
                foreach(var cam in Object.FindObjectsByType<Camera>()) cam.enabled=false;
                review.enabled=false; pan.enabled=false;
                foreach(var script in Object.FindObjectsByType<CityCoreCrossingReview>()) script.enabled=false;
                foreach(var script in Object.FindObjectsByType<ChurchLaneColorReview>()) script.enabled=false;
                for (int i=0;i<8;i++)
                {
                    var old=review.models[i];
                    // District paving removes the former building footprints embedded in the review atlas.
                    // The actual model, crane and effects cast their own shadows as they appear.
                    var slab=review.selection[i].transform.parent.Find($"Settlement {i+1:00}").GetComponent<MeshRenderer>();
                    var mats=slab.sharedMaterials;
                    const string art="Assets/Scenes/District/CityCoreArt/";
                    string[] paths={"HQ", "Energy-Farm/Energy Farm", "Scrap-Yard/Scrap Yard", "Warehouse/Warehouse",
                        "Greenhouse/Greenhouse","Workshop/Workshop","WaterExtractor/Water Extractor","RadioTower/Radio Tower"};
                    mats[5]=AssetDatabase.LoadAssetAtPath<Material>(art+paths[i]+" concrete.mat");
                    mats[6]=i==0?AssetDatabase.LoadAssetAtPath<Material>(art+"HQ replacement slab.mat"):mats[5];
                    if(!mats[5] || !mats[6]) throw new InvalidOperationException("Missing clean paving for "+slab.name);
                    slab.sharedMaterials=mats;
                    Log("Clean slab "+slab.name+" "+mats[5].name);
                    sites[i]=old.position;
                    var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/InProgress/"+Models[i]+".prefab");
                    if(!asset) throw new Exception("Missing "+Models[i]);
                    var live=Object.Instantiate(asset,old.position,old.rotation);
                    old.gameObject.SetActive(false);
                    model[i]=live.transform;
                    live.transform.localScale=Vector3.one*(i==0?.8f:1f);
                    live.SetActive(true);
                    Report(live.transform);
                }
                foreach(var r in Object.FindObjectsByType<MeshRenderer>())
                    if (r.name.StartsWith("Street shadows",StringComparison.Ordinal)) r.enabled=false;

                crane=model[2].GetComponent<ScrapYardCrane>();
                crane.enabled=false;
                pose=(float[])typeof(ScrapYardCrane).GetField("m_pose",Private).GetValue(crane);
                poseCrane=(Action)typeof(ScrapYardCrane).GetMethod("ApplyPose",Private).CreateDelegate(typeof(Action),crane);
                wire=(Transform)typeof(ScrapYardCrane).GetField("m_cable",Private).GetValue(crane);
                hook=(Transform)typeof(ScrapYardCrane).GetField("m_hook",Private).GetValue(crane);
                float meshTop=wire.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
                // The yard prefab stretches the mesh above the pin. Fit the two strands
                // to the authored attachment while leaving the player's rig unchanged.
                wireFit=hook.localPosition.y/meshTop;
                if(hook.parent!=wire || !(wireFit>0f && wireFit<=1.01f))
                    throw new InvalidOperationException("Unexpected crane mesh or hook hierarchy");
                Log($"Wire adjustment: mesh top {meshTop:F5}, rest pin {hook.localPosition.y:F5}, factor {wireFit:F5}");
                rotors=model[1].GetComponentsInChildren<EnergyFarmRotor>();
                if(rotors.Length!=2)throw new Exception("Expected both turbines");
                foreach(var r in rotors) r.enabled=false;
                initial=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/InProgress/"+Models[1]+".prefab")
                    .GetComponentsInChildren<EnergyFarmRotor>(true).Select(r=>r.transform.localRotation).ToArray();
                model[1].gameObject.SetActive(false);
                model[5].gameObject.SetActive(false);
                model[7].gameObject.SetActive(false);
                lots=review;
                foreach (int i in new[]{1,5,7}) review.occupied[i-1].SetActive(false);
                foreach (var obj in review.startOnly) if(obj.name.StartsWith("Vacant 02") || obj.name.StartsWith("Vacant 06") || !obj.name.StartsWith("Vacant")) obj.SetActive(true);
                blocked = new[]{review.startOnly[3],review.startOnly[1],review.startOnly[4],review.startOnly[2]};
                plot=new GameObject("08 - Rubble").AddComponent<PlaceHolder>();
                plot.transform.position=sites[7];
                typeof(PlaceHolder).GetProperty("Rubble",Private).SetValue(plot,blocked);
                fx=Resources.Load<BuildingEffects>("BuildingEffects");
                if(!fx)throw new Exception("Effects missing");
                foreach(var lod in Object.FindObjectsByType<LODGroup>()) lod.ForceLOD(0);
                var rig=new GameObject("Cinematic Flight");
                view=rig.AddComponent<Camera>();
                view.enabled=false;
                view.orthographic=false;
                view.allowHDR=true;
                view.allowMSAA=true;
                view.nearClipPlane=.25f;view.farClipPlane=255;
                view.clearFlags=CameraClearFlags.SolidColor;
                view.backgroundColor=RenderSettings.fogColor;
                var data=view.GetUniversalAdditionalCameraData();
                data.renderPostProcessing=true;
                data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality=AntialiasingQuality.High;
                data.requiresDepthTexture=true;
                data.volumeLayerMask=~0;
                data.volumeTrigger=rig.transform;
                RenderSettings.fog=true;
                RenderSettings.fogMode=FogMode.Linear;
                foreach (var vol in Object.FindObjectsByType<Volume>())
                    Log("Volume "+vol.name+" "+vol.sharedProfile?.name+" "+vol.isGlobal);
                var volume=rig.AddComponent<Volume>();
                volume.isGlobal=true;volume.priority=50;
                var post=ScriptableObject.CreateInstance<VolumeProfile>();
                volume.sharedProfile=post;
                focus=post.Add<DepthOfField>(true);
                focus.mode.Override(DepthOfFieldMode.Gaussian);
                focus.highQualitySampling.Override(true);
                focus.gaussianMaxRadius.Override(1.15f);
                var lens=post.Add<Vignette>(true);
                lens.intensity.Override(.155f);
                lens.smoothness.Override(.42f);
                Log($"Mesh renderers {Object.FindObjectsByType<MeshRenderer>().Length}, active profile {GraphicsSettings.currentRenderPipeline.name}");
            }
            void Report(Transform root)
            {
                foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t==root || t.parent?.name=="View" ||
                    t.GetComponent<EnergyFarmRotor>() || t.name=="Magnetic lift" || t.name=="Forklift"))
                {
                    var mesh=t.GetComponentsInChildren<MeshRenderer>();
                    if(mesh.Length==0)continue;
                    var b=mesh[0].bounds;
                    foreach(var m in mesh) b.Encapsulate(m.bounds);
                    Log($"{t.name}: world {t.position:F2} local center {b.center-root.position:F2} extent {b.size:F2} meshes {mesh.Length}");
                }
            }

            PlaceHolder plot;
            CityCoreDaylightReview lots;
            GameObject[] blocked;
            BuildingEffects fx;
            void ActionAt(Shot s)
            {
                int i=s.site;
                working=model[i];
                if(s.action==3)
                {
                    typeof(BuildingEffects).GetMethod("ClearRubble",Private).Invoke(fx,new object[]{plot});
                    sequence=(Sequence)DOTween.TweensById(plot).Single();
                    sequence.OnComplete(null); // This isolated take has no SoundSystem.
                    foreach(var root in blocked) root.SetActive(false);
                    lots.occupied[6].SetActive(true);
                }
                else
                {
                    if(i!=0) lots.occupied[i-1].SetActive(true);
                    if(i==1 || i==5) lots.startOnly[i+4].SetActive(false);
                    working.gameObject.SetActive(true);
                    var args=new object[]{working,s.action==2,i==0,null};
                    sequence=(Sequence)typeof(BuildingEffects).GetMethod("Play",Private).Invoke(fx,args);
                    completion=(ParticleSystem)args[3];
                }
                sequence.SetUpdate(UpdateType.Manual,false).SetAutoKill(false);
                sequence.timeScale=sequence.Duration()*Fps/s.duration;
                var construction=(s.action==3 ? plot.transform : working).Find(s.action==3 ? "Dismantle" : "Construction");
                foreach(var emitter in construction.GetComponentsInChildren<ParticleSystem>(true))
                {
                    bool finished=completion && emitter.transform.IsChildOf(completion.transform);
                    var main=emitter.main;
                    main.useUnscaledTime=false;
                    main.simulationSpeed*=finished ? 1.78f : sequence.timeScale;
                }
                sequence.Play();
                Log($"Touch {s.name} frame {s.delay} speed {sequence.timeScale}");
            }
            void FitHoist()
            {
                // ApplyPose restores the original transforms each frame. Compensate
                // the child hook so the winch travel and magnet position are identical.
                var scale=wire.localScale;
                var childPos=hook.localPosition;
                var childScale=hook.localScale;
                var pin=hook.position;
                scale.y*=wireFit;
                childPos.y/=wireFit;
                childScale.y/=wireFit;
                wire.localScale=scale;
                hook.localPosition=childPos;
                hook.localScale=childScale;
                if((hook.position-pin).sqrMagnitude>1e-8f)
                    throw new InvalidOperationException("Crane hook shifted during cable adjustment");
            }

            Transform forklift;
            Light arcLight;
            void Inserts(Shot shot, int frame)
            {
                if (shot.unload)
                {
                    if (frame==0)
                        forklift=model[3].GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Forklift");
                    forklift.localPosition=Vector3.right*Mathf.SmoothStep(1.3f,0,frame/48f);
                }
                if (!shot.weld) return;
                if (frame==0)
                {
                    var sparks=model[5].GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Welding sparks");
                    arcLight=new GameObject("Weld illumination").AddComponent<Light>();
                    arcLight.transform.position=sparks.position+Vector3.up*.27f;
                    arcLight.color=new Color(.38f,.76f,1);
                    arcLight.range=2.9f;
                    foreach (var emitter in sparks.GetComponentsInChildren<ParticleSystem>(true))
                        emitter.Play(false);
                }
                int phase=frame%15;
                arcLight.intensity=phase>=7 ? 0 : Mathf.Lerp(7,0,phase/7f)*(phase==2 ? .45f:1);
                if(frame==shot.frames-1)Object.Destroy(arcLight.gameObject);
            }

            void Advance(Shot s,int f,int total)
            {
                Inserts(s,f);
                float time=total/(float)Fps;
                if(s.poseOut>s.poseIn) time=Mathf.Lerp(s.poseIn,s.poseOut,f/(float)(s.frames-1));
                for(int j=0;j<rotors.Length;j++)
                    rotors[j].transform.localRotation=initial[j]*Quaternion.AngleAxis((time-22)*(j==0?31:34),Vector3.forward);
                pose[0]=-Mathf.Cos((time-30)*1.42f);
                pose[1]=Mathf.Sin((time-30)*1.18f-.85f);
                pose[2]=-Mathf.Cos((time-30)*1.04f);
                poseCrane();
                FitHoist();
                if(s.action!=0)
                {
                    if(f==5) lots.selection[s.site].SetActive(true);
                    if(f==s.delay)
                    {
                        lots.selection[s.site].SetActive(false);
                        ActionAt(s);
                    }
                    if(sequence!=null)
                    {
                        DOTween.ManualUpdate(1f/Fps,1f/Fps);
                        if(f>=s.delay+s.duration)
                        {
                            if(completion)
                            {
                                completion.transform.SetParent(working,true);
                                completion.Play();
                                completion=null;
                            }
                            sequence.Kill(true);
                            sequence=null;
                        }
                    }
                }
                float t=f/(float)(s.frames-1);
                float u=Mathf.Lerp(t,Mathf.SmoothStep(0,1,t),.32f);
                if(s.action!=0){
                    float a=s.delay/(float)s.frames;
                    u=t<a ? t*.35f : Mathf.Lerp(a*.35f,1,Mathf.Lerp((t-a)/(1-a),Mathf.SmoothStep(0,1,(t-a)/(1-a)),.64f));
                }
                bool detail=s.angle>0 && f>=s.angle;
                if(detail)u=(f-s.angle)/(float)(s.frames-1-s.angle);
                float V(int k)=>detail?Mathf.Lerp(s.second[k],s.exit[k],u):Mathf.Lerp(s.from[k],s.to[k],u);
                Vector3 target=sites[s.site]+new Vector3(V(0),V(1),V(2));
                float arc=Mathf.Sin(Mathf.PI*Mathf.Clamp01((f-s.delay)/(float)Math.Max(1,s.frames-1-s.delay)));
                if(detail)arc=0;
                float distance=V(5)-arc*arc*(s.action==3?11f:s.action==2?7.5f:s.action==1?3:0);
                var rot=Quaternion.Euler(V(4)-(s.action==3?11:0)*arc*arc,V(3),s.action==0?0:1.35f*arc*arc*Mathf.Sign(s.to[3]-s.from[3]));
                view.transform.SetPositionAndRotation(target-rot*Vector3.forward*distance,rot);
                view.fieldOfView=V(6);
                RenderSettings.fogStartDistance=distance+13;
                RenderSettings.fogEndDistance=distance+93;
                focus.gaussianStart.Override(distance+6);
                focus.gaussianEnd.Override(distance+31);
            }
            void Capture()
            {
                var old=RenderTexture.active;
                try {
                    view.Render();
                    RenderTexture.active=rt;
                    pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                }
                finally { RenderTexture.active=old; }
            }
            public async Task Play(bool preview, bool pickups)
            {
                Setup();
                var shots=JsonUtility.FromJson<Reel>(File.ReadAllText(Path.Combine(Folder,"shots.json"))).shots;
                int w=preview?832:3840,h=w*9/16;
                rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){antiAliasing=8};
                rt.Create();
                view.targetTexture=rt;
                view.aspect=16f/9;
                pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
                int total=0;
                try
                {
                    for(int j=0;j<3;j++){await Awaitable.NextFrameAsync();Capture();}
                    var aa=view.GetUniversalAdditionalCameraData();
                    Log($"CAPTURE {rt.width}x{rt.height} {Fps}fps RT MSAA {rt.antiAliasing}x hardware {SystemInfo.GetRenderTextureSupportedMSAASampleCount(rt.descriptor)}x | {aa.antialiasing} {aa.antialiasingQuality} | Render scale {pipeline.renderScale} | HDR {pipeline.hdrColorBufferPrecision} | shadows {pipeline.mainLightShadowmapResolution}");
                    foreach(var target in Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t=>t.width>=w && t.IsCreated()))
                        Log($"GPU {target.name} {target.width}x{target.height} {target.graphicsFormat} MSAA {target.antiAliasing}x");
                    foreach(var s in shots)
                    {
                        Log($"SHOT {s.name} {total} ({s.frames} frames)");
                        var work=new System.Collections.Generic.Queue<Task>();
                        using var stream=preview || pickups?null:new FileStream(Path.Combine(Folder,s.name+".rgb"),FileMode.CreateNew,FileAccess.Write,FileShare.Read,1024*1024);
                        for(int f=0;f<s.frames;f++)
                        {
                            if(abort || !Application.isPlaying)throw new OperationCanceledException();
                            Advance(s,f,total);
                            if(s.stock){total++; await Awaitable.NextFrameAsync();continue;}
                            bool sample=f==0 || f==s.angle || (s.angle>0 && f==s.angle-1) || f==s.frames-1 || f==s.frames/2 || f==s.frames/4 || f==s.frames*3/4 ||
                                 (s.action!=0 && (f==s.delay-2 || f==s.delay+s.duration/3 || f==s.delay+s.duration-5 || f==s.delay+s.duration+5));
                            if(!preview || sample)
                            {
                                Capture();
                                if(sample) File.WriteAllBytes(Path.Combine(Folder,s.name+"_"+f.ToString("000")+".jpg"),pixels.EncodeToJPG(92));
                                if(pickups)
                                {
                                    // Encode real 4K frames losslessly on workers, with bounded memory.
                                    if(work.Count>=5)await work.Dequeue();
                                    var rgb=pixels.GetRawTextureData();
                                    string dest=Path.Combine(Folder,s.name+"_"+f.ToString("000")+".png");
                                    work.Enqueue(Task.Run(()=>File.WriteAllBytes(dest,
                                        ImageConversion.EncodeArrayToPNG(rgb,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8_UNorm,(uint)w,(uint)h))));
                                }
                                else if(!preview) stream.Write(pixels.GetRawTextureData<byte>().AsReadOnlySpan());
                            }
                            total++;
                            await Awaitable.NextFrameAsync();
                        }
                        await Task.WhenAll(work);
                    }
                }
                finally
                {
                    if(view) view.targetTexture=null;
                    if(rt) {rt.Release();Object.Destroy(rt);}
                    if(pixels) Object.Destroy(pixels);
                }
            }
        }
    }
}
#endif
