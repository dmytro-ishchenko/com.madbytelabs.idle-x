#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Common.Enum;
using Data.Enum;
using Data.Events;
using GameEnvironment.Controller;
using SceneLoader;
using UI;
using UI.Controller;
using UI.Enum;
using UI.Popup;
using UI.Popup.Create;
using UI.Popup.Info;
using UI.Popup.Locked;
using UI.Popup.Select;
using UI.Popup.Upgrade;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static MadByteLabs.After.Trailer.TrailerCapture;

namespace MadByteLabs.After.Trailer
{
    internal sealed class TrailerTake
    {
        string root;
        TrailerRoute route;
        PopupManager popups;
        Texture2D frame;
        static string Scene => SceneManager.GetActiveScene().name;
        static IWorldPlotController World => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<IWorldPlotController>()).Single();

        internal static async void Run(string output, string mode)
        {
            var session = new TrailerTake {root = output};
            Application.logMessageReceived += Errors;
            try
            {
                await Awaitable.NextFrameAsync();
                var tests = new TrailerRouteTests();
                tests.ConstructionFinishesOnFrameNinetyBetweenProductionTicks();
                Log("PASS 3 second construction at frame 90, offset 17; first Energy production");
                tests.SessionsNeverReuseAnExistingSaveOrAcceptEscapingLabels();
                Log("PASS Isolated saves and path guard");
                tests.ProductionRoutePersistsAllFiveStages();
                Log("PASS Production route E0-E4 and snapshot reloads");
                if (mode != "test") await session.Film(mode == "preview");
                Log("COMPLETE " + mode);
            }
            catch (Exception e) { Log("FAILED " + e); }
            finally
            {
                Application.logMessageReceived -= Errors;
                if (session.frame) Object.Destroy(session.frame);
                Stop();
            }
        }

        static void Errors(string message, string stack, LogType kind)
        {
            if (kind == LogType.Exception || kind == LogType.Error || kind == LogType.Assert)
                Log(kind + " " + message + "\n" + stack);
        }

        static void Require(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
        }

        static T Find<T>() where T : Component => Object.FindAnyObjectByType<T>();
        static T Field<T>(object owner, string key) => (T)owner.GetType().GetField(key,
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(owner);
        static void Tap(Button b)
        {
            Require(b && b.isActiveAndEnabled && b.IsInteractable(), "Unavailable button: " + b);
            ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }
        // Use the real button's pressed state for sync shots. The existing onClick
        // listener remains responsible for all purchases and navigation.
        static void Press(object owner, string key)
        {
            var button = Field<Button>(owner, key);
            Require(button && button.isActiveAndEnabled && button.IsInteractable(), "Unavailable press " + key);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
            Log($"Press {owner.GetType().Name} / {key}");
        }
        static void Click(object owner, string key)
        {
            var button = Field<Button>(owner, key);
            if (Sync) ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerUpHandler);
            Tap(button);
        }
        static void Select(string plot)
        {
            var world = World;
            Require(!world.InputBlocked(), "World interaction blocked");
            world.Node.TriggerEvent(new BuildingRequestEventArgs(plot));
        }

        static async Task Wait(int frames)
        {
            for (int i = 0; i < frames; i++) await Awaitable.NextFrameAsync();
        }

        async Task Ready(string scene)
        {
            await Wait(2);
            var limit = Time.realtimeSinceStartupAsDouble + 45;
            while (Time.realtimeSinceStartupAsDouble < limit)
            {
                if (Scene == scene && !popups.IsPopupOpen) { await Wait(12); return; }
                await Wait(1);
            }
            throw new TimeoutException("Expected " + scene + ", got " + Scene + " / " + popups.ActivePopup);
        }

        async Task Focus(string id)
        {
            Require(await World.FocusBuilding(id, () => false), "Missing plot " + id);
            await Wait(5);
        }

        async Task Film(bool preview)
        {
            route = new TrailerRoute(root);
            var data = route.Data;
            var loader = new AppSceneLoader();
            var ui = new UISystem(data, new GameEnvironment.Environment(data), loader);
            data.InitApplicationData(null);
            await ui.ShowUI(await loader.SwitchToScene(SceneName.UI));
            popups = Find<GameUIController>().PopupManager;
            await Ready("Map");
            Log($"Game View {Screen.width}x{Screen.height}, dt={Time.deltaTime}, frame={Time.frameCount}");
            Require(Screen.width == Width && Screen.height == Height &&
                Mathf.Abs(Time.deltaTime - 1f / Fps) < .0001f, "Unexpected Game View size or frame clock");
            frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            await Wait(30);
            var skip = GameObject.Find("Tutorial Overlay/Instruction/Skip");
            if (skip) { Tap(skip.GetComponent<Button>()); await Wait(15); Log("Tutorial skipped via UI"); }
            Tap(Find<MapController>().GetDistrictTarget(DistrictName.CityCore).GetComponent<Button>());
            await Wait(21);
            Click(Find<DistrictInfoPopup>(), "m_enterButton");
            await Ready("CityCore");
            var camera = Camera.main;
            Log($"Camera {camera.name} size={camera.orthographicSize} pos={camera.transform.position:F4} " +
                $"rotation={camera.transform.eulerAngles:F3} near={camera.nearClipPlane} far={camera.farClipPlane}");
            Require(camera.orthographic && Mathf.Approximately(camera.orthographicSize, 64), "Check hybrid projection");
            Require(route.Building(BuildingType.MainBuilding).Level == 1 &&
                data.UserResources.Resources.Values.All(v => v == 0) && route.ScrapCapacity == 100, "Expected fresh HQ1");
            route.Snapshot("E0");
            var hq = route.Building(BuildingType.MainBuilding).Id;
            await Take("C09_Early", 150, hq, "HQ1 fixed");
            await Build("C02_Energy", BuildingType.EnergyFarm);
            if (preview) return;
            await Build("C02_Scrap", BuildingType.ScrapYard);
            await Build("C03_Warehouse", BuildingType.Warehouse);
            Require(route.ScrapCapacity == 200, "Warehouse cap");
            route.Snapshot("E1");
            await Info("C03_Cap", BuildingType.Warehouse);
            route.Upgrade(BuildingType.ScrapYard);
            await Upgrade("C04_HQ2");
            await Info("C04_Level", BuildingType.MainBuilding);
            route.Build(BuildingType.WaterExtractor);
            route.Build(BuildingType.Greenhouse);
            await Wait(110);
            await Info("C05_Water", BuildingType.WaterExtractor);
            await Info("C05_Greenhouse", BuildingType.Greenhouse);
            route.Upgrade(BuildingType.Warehouse);
            route.Snapshot("E2");
            await Upgrade("C04_HQ3");
            Require(data.CanEnterDistrict(DistrictName.Ironworks), "Ironworks locked");
            route.Build(BuildingType.Workshop);
            await Wait(110);
            await Info("C06_Workshop", BuildingType.Workshop);
            route.WaitForUnlock();
            route.Snapshot("E3");
            var locked = route.LockedPlot().Id;
            await Focus(locked);
            await Take("C07_Clear", 240, locked, "Clear rubble", i =>
            {
                if (i == 60) Select(locked);
                if (Sync && i == 115) Press(Find<LockedPlaceholderPopup>(), "m_unlock");
                if (i == 120)
                {
                    var scrap = route.Stock(GameResourceType.Scrap);
                    var parts = route.Stock(GameResourceType.Parts);
                    Click(Find<LockedPlaceholderPopup>(), "m_unlock");
                    LockEffect(locked, true);
                    route.VerifyUnlock(locked);
                    Require(Mathf.Abs(scrap - route.Stock(GameResourceType.Scrap) - 150) < .001f &&
                        Mathf.Abs(parts - route.Stock(GameResourceType.Parts) - 10) < .001f, "Clear cost");
                    Log("PASS C07 paid 150 Scrap, 10 Parts and persisted");
                }
            });
            route.Upgrade(BuildingType.MainBuilding);
            route.Upgrade(BuildingType.EnergyFarm);
            route.Upgrade(BuildingType.EnergyFarm);
            route.Build(BuildingType.RadioTower);
            route.Upgrade(BuildingType.Warehouse);
            route.Advance(10);
            await Wait(110);
            Require(route.Stock(GameResourceType.Data) > 0, "Radio Tower output");
            route.Snapshot("E4");
            await Info("C06_Radio", BuildingType.RadioTower);
            var pan = Camera.main.GetComponent("CityCorePortraitPan");
            var move = (Action<float>)pan.GetType().GetMethod("SetPan").CreateDelegate(typeof(Action<float>), pan);
            move(0);
            await Wait(10);
            if (Sync)
                await Take("C09_Late", 180, hq, "HQ4 match and pan", i =>
                    move(Mathf.SmoothStep(0, 22, (i - 54) / 106f)));
            else
                await Take("C09_Late", 180, hq, "HQ4 fixed");
            move(-22);
            await Take("C01_City", 270, hq, "City Core pan", i =>
                move(Minute ? Mathf.SmoothStep(-25, 27, (i - 5) / 249f) : Mathf.SmoothStep(-22, 23, (i - 39) / 192f)));
            var menu = Find<MenuController>();
            menu.ToggleTarget.GetComponent<Toggle>().isOn = true;
            await Wait(18);
            Click(menu.GetComponentsInChildren<MenuElementController>()
                .Single(item => item.Type == MenuElement.CityOverview), "m_elementButton");
            await Ready("Map");
            Action<float> ironPan = null;
            int entered = 0;
            await Take("C08_Map", 390, "", "City Map to Ironworks", i =>
            {
                if (i == (Minute ? 81 : 75)) Tap(Find<MapController>().GetDistrictTarget(DistrictName.Ironworks).GetComponent<Button>());
                if (Sync && i == 136) Press(Find<DistrictInfoPopup>(), "m_enterButton");
                if (i == 141) Click(Find<DistrictInfoPopup>(), "m_enterButton");
                if (Minute && Scene == "Ironworks" && !popups.IsPopupOpen)
                {
                    if (ironPan == null)
                    {
                        var control = Camera.main.GetComponent("IronworksPan");
                        if (!control) return;
                        ironPan = PanControl(control);
                        entered = i;
                    }
                    ironPan(Mathf.SmoothStep(0, 26, (i - entered) / 151f));
                }
            });
            await Ready("Ironworks");
            await Take("C08_Ironworks", 150, "", "Ironworks loaded");
        }

        async Task Build(string shot, BuildingType kind)
        {
            route.WaitForBuild(kind);
            string id = route.NextPlot().Id;
            await Focus(id);
            var pan = Camera.main.GetComponent("CityCorePortraitPan");
            var move = Minute ? PanControl(pan) : null;
            float end = Minute ? (float)pan.GetType().GetProperty("Offset").GetValue(pan) : 0f;
            float start = end > 0 ? -19f : 19f;
            bool first = kind == BuildingType.EnergyFarm;
            if (Minute) Log($"Plot {kind} offset {end}");
            await Take(shot, 330, id, "Create " + kind, i =>
            {
                if (move != null && first && i <= 74)
                    move(Mathf.SmoothStep(start, end, i / 74f));
                if (i == (Minute ? (first ? 78 : 84) : Sync ? 93 : 60)) Select(id);
                if (i == (Minute ? 114 : Sync ? 110 : 94)) Click(Find<CreateBuildingPopup>().GetAvailableRow(kind), "m_elementButton");
                if (Sync && i == 139) Press(Find<CreateBuildingPopup>(), "m_createButton");
                if (i == 144)
                {
                    var popup = Find<CreateBuildingPopup>();
                    var costs = route.Data.GetCreateBuildingContext(popup.Selection.Template).Resources;
                    Require(kind == BuildingType.Warehouse ? costs.Single().RequireAmount == 25 :
                        costs == null || !costs.Any(), "Unexpected cost");
                    Click(popup, "m_createButton");
                    LockEffect(id);
                    Require(route.Building(kind).Id == id && route.Building(kind).IsConstructing, "Create failed");
                    if (costs != null)
                        foreach (var c in costs)
                            Require(Mathf.Abs(c.Count - c.RequireAmount - route.Stock(c.ResourceType)) < .001f, "Payment failed");
                }
                if (i == 234) Require(!route.Building(kind).IsBusy, "Construction did not finish");
            });
        }

        async Task Upgrade(string shot)
        {
            var hq = route.Building(BuildingType.MainBuilding);
            route.WaitForUpgrade(BuildingType.MainBuilding);
            int level = hq.Level;
            await Focus(hq.Id);
            await Take(shot, 330, hq.Id, "Upgrade MainBuilding", i =>
            {
                if (i == 60) Select(hq.Id);
                if (i == (Minute ? 93 : 96)) Click(Find<SelectBuildingPopup>(), "m_upgrade");
                if (Sync && i == 148) Press(Find<UpgradeBuildingPopup>(), "m_upgrade");
                if (i == 153)
                {
                    var stock = route.Stock(GameResourceType.Scrap);
                    Click(Find<UpgradeBuildingPopup>(), "m_upgrade");
                    LockEffect(hq.Id);
                    Require(hq.IsBusy && Mathf.Abs(stock - route.Stock(GameResourceType.Scrap) - 115 * level) < .001f,
                        "HQ payment failed");
                }
                if (i == 243) Require(hq.Level == level + 1, "HQ upgrade did not finish");
            });
        }

        async Task Info(string shot, BuildingType type)
        {
            var id = route.Building(type).Id;
            await Focus(id);
            await Take(shot, 255, id, type + " Info", i =>
            {
                if (i == 78) Select(id);
                if (i == 112) Click(Find<SelectBuildingPopup>(), "m_info");
                if (i == 148) Require(popups.ActivePopup is BuildingInfoPopup, "No Info");
            });
            popups.CloseAllPopups();
            await Ready("CityCore");
        }

        string State() => $"t={route.Seconds} HQ{route.Building(BuildingType.MainBuilding).Level} " +
            string.Join(", ", route.Data.GetResourceBalance().Select(r => $"{r.Type} {r.Stored:0.###}/{r.Capacity}"));

        // Keep edit handles at UHD without writing over 100 GiB. Still run and validate
        // every action and frame of all 17 takes, including the unused preparation takes.
        static (int first, int end) Range(string shot, int count) => !Uhd ? (0, count) : shot switch
        {
            "C01_City" => (66, 258),
            "C02_Energy" => (43, 269),
            "C03_Warehouse" => (97, 266),
            "C03_Cap" => (119, 168),
            "C04_HQ2" => (93, 272),
            "C04_Level" => (121, 161),
            "C05_Water" or "C05_Greenhouse" => (117, 189),
            "C06_Workshop" => (124, 169),
            "C07_Clear" => (92, 146),
            "C08_Map" => (49, count),
            "C09_Early" => (54, 96),
            "C09_Late" => (54, 126),
            _ => (0, 0)
        };

        // Frame intervals include edit handles around every action. The map's
        // real-time curtain is aligned to the captured Ironworks reveal in the edit.
        static bool SyncFrame(string shot, int i) => shot switch
        {
            "C01_City" => i >= 44 && i < 165,
            "C02_Energy" or "C03_Warehouse" => i >= 68 && i < 190 || i >= 209 && i < 288,
            "C03_Cap" or "C04_Level" or "C05_Water" or "C05_Greenhouse" or "C06_Workshop" =>
                i >= 102 && i < 198,
            "C04_HQ2" => i >= 88 && i < 284,
            "C07_Clear" => i >= 52 && i < 183,
            "C08_Map" => i >= 42 && i < 310,
            "C09_Early" => i >= 49 && i < 105,
            "C09_Late" => i >= 14 && i < 175,
            _ => false
        };

        // Render time on the GPU is unrelated to the game clock. Keep the authored
        // duration/timeScale of each live effect, but step it with the 30 Hz capture.
        // This test assembly intentionally has no direct DOTween dependency.
        void LockEffect(string id, bool rubble = false)
        {
            if (!Minute) return;
            popups.CloseAllPopups(); // Do not record an empty panel after its rows were cleared.
            var plot = World.GetPlaceholderTransform(id).GetComponent<PlaceHolder>();
            object sequence;
            if (rubble)
            {
                var dot = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("DG.Tweening.DOTween"))
                    .First(t => t != null);
                var lookup = dot.GetMethods().First(m => m.Name == "TweensById");
                var args = lookup.GetParameters().Select((p, i) => i == 0 ? (object)plot :
                    p.ParameterType == typeof(bool) ? (object)false : null).ToArray();
                var list = (System.Collections.IEnumerable)lookup.Invoke(null, args);
                sequence = list?.Cast<object>().FirstOrDefault();
            }
            else sequence = Field<object>(plot.View, "m_construction");
            Require(sequence != null && Mathf.Approximately(Time.timeScale, 1), "Missing effect clock " + id);
            var type = sequence.GetType();
            type.Assembly.GetType("DG.Tweening.TweenSettingsExtensions").GetMethods()
                .Single(m => m.Name == "SetUpdate" && m.GetParameters().Length == 2 &&
                    m.GetParameters()[1].ParameterType == typeof(bool)).MakeGenericMethod(type)
                .Invoke(null, new object[] {sequence, false});
            var particles = plot.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var effect in particles)
            {
                var main = effect.main;
                main.useUnscaledTime = false;
            }
            Log($"Clock {id} {type.Name} particles={particles.Length} dt={Time.deltaTime} realDT={Time.unscaledDeltaTime}");
        }

        static Action<float> PanControl(Component pan) =>
            (Action<float>)pan.GetType().GetMethod("SetPan").CreateDelegate(typeof(Action<float>), pan);

        static bool MinuteFrame(string shot, int i) => shot switch
        {
            "C02_Energy" => i < 305,
            "C03_Warehouse" => i >= 40 && i < 310,
            "C03_Cap" => i >= 40 && i < 236,
            "C04_HQ2" => i >= 20 && i < 307,
            "C05_Water" or "C05_Greenhouse" => i >= 63 && i < 231,
            "C07_Clear" => i >= 16 && i < 237,
            "C08_Map" => i >= 6,
            "C01_City" => true,
            _ => false
        };

        async Task Take(string shot, int count, string id, string action, Action<int> command = null)
        {
            var path = Path.Combine(root, shot);
            Directory.CreateDirectory(path);
            route.Snapshot(shot + "_before");
            Log($"BEGIN {shot} {Scene} {id} {action} {State()}");
            bool sync = Sync, minute = Minute;
            var jobs = new System.Collections.Generic.Queue<Task>();
            int recorded = 0;
            using var file = sync ? null : new FileStream(Path.Combine(path, "source.rgb"), FileMode.CreateNew, FileAccess.Write);
            var (first, end) = Range(shot, count);
            if (Uhd && !sync) Log($"RANGE {shot} {first} {end}");
            var previous = "";
            var pacing = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < count; i++)
            {
                await Awaitable.NextFrameAsync();
                command?.Invoke(i);
                var ui = Scene + "/" + (popups.ActivePopup ? popups.ActivePopup.GetType().Name : "HUD");
                if (ui != previous) { Log($"{shot} frame {i} {ui}"); previous = ui; }
                await Awaitable.EndOfFrameAsync();
                Require(Screen.width == Width && Screen.height == Height, "Resolution changed");
                if (Uhd && i == 1 && (shot == "C09_Early" || shot == "C01_City" || shot == "C08_Ironworks"))
                {
                    var targets = Resources.FindObjectsOfTypeAll<RenderTexture>()
                        .Where(t => t.width >= Width && t.height >= Height && t.IsCreated()).ToArray();
                    foreach (var target in targets)
                        Log($"GPU {target.name} {target.width}x{target.height} {target.graphicsFormat} MSAA {target.antiAliasing}x");
                    Require(targets.Any(t => t.width == 2 * Width && t.height == 2 * Height &&
                        t.antiAliasing == 8), "Missing supersampled MSAA target");
                }
                if (sync && (minute ? MinuteFrame(shot, i) : SyncFrame(shot, i)))
                {
                    // Bound memory and preserve every gameplay tick while encoding lossless images.
                    if (jobs.Count >= 5) jobs.Dequeue().GetAwaiter().GetResult();
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    byte[] rgb = frame.GetRawTextureData();
                    string dest = Path.Combine(path, i.ToString("0000") + ".png");
                    uint w = (uint)Width, h = (uint)Height;
                    jobs.Enqueue(Task.Run(() => File.WriteAllBytes(dest, ImageConversion.EncodeArrayToPNG(
                        rgb, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8_UNorm, w, h))));
                    recorded++;
                }
                else if (!sync && i >= first && i < end)
                {
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    file.Write(frame.GetRawTextureData<byte>().AsReadOnlySpan());
                    if (i == first || i == (first + end) / 2 || i == end - 1 || i == 125 || i == 242)
                        File.WriteAllBytes(Path.Combine(path, i.ToString("0000") + ".jpg"), frame.EncodeToJPG(93));
                }
                route.Frame();
                // The navigation curtains use an independent real-time tween.
                if (shot == "C08_Map")
                {
                    int delay = (int)((i + 1) * 1000L / Fps - pacing.ElapsedMilliseconds);
                    if (delay > 0) System.Threading.Thread.Sleep(delay);
                }
            }
            if (sync) await Task.WhenAll(jobs);
            route.Snapshot(shot + "_after");
            if (sync) Log($"END {shot} frames={count} png={recorded} {State()}");
            else Log($"END {shot} frames={count} bytes={file.Length} {State()}");
        }
    }
}
#endif
