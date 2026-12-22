#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class CityCoreHybridTests : InputTestFixture
{
    const string Path = "Assets/Scenes/InProgress/CityCore/Hybrid/CityCore_HybridReview.unity";

    [UnityTest]
    public IEnumerator SwipesOnBothSidesOfHQAndTogglesBuildings()
    {
        Assert.IsTrue(Application.isPlaying);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Additive));
        var scene = SceneManager.GetSceneByPath(Path);
        Assert.IsTrue(scene.isLoaded);
        var cam = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Camera>())
            .Single(c => c.enabled && c.CompareTag("MainCamera"));
        var pan = (MonoBehaviour)cam.GetComponent("CityCorePortraitPan");
        Assert.IsTrue(pan && pan.isActiveAndEnabled);
        var buildings = (GameObject)pan.GetType().GetField("populatedPreview").GetValue(pan);
        Assert.IsNotNull(buildings);
        Assert.IsTrue(buildings.activeSelf);
        Assert.IsTrue(cam.orthographic);
        var center = cam.transform.position;
        var rotation = Quaternion.Euler(35f, 40f, 0f);
        var target = new RenderTexture(450, 1000, 24);
        cam.targetTexture = target;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keys = InputSystem.AddDevice<Keyboard>();
        InputSystem.AddDevice<Touchscreen>();

        void Verify(float expected)
        {
            var actual = (float)pan.GetType().GetProperty("Offset").GetValue(pan);
            Assert.AreEqual(cam.transform.position, cam.transform.Find("Gameplay Camera").position);
            Assert.That(actual, Is.EqualTo(expected).Within(0.001f), "Offset");
            var position = center + rotation * Vector3.right * expected;
            Assert.That(Vector3.Distance(cam.transform.position, position), Is.LessThan(0.001f), "Camera position");
            Assert.That(Quaternion.Angle(cam.transform.rotation, rotation), Is.LessThan(0.1f), "Rotation");
        }

        try
        {
            yield return null;
            Verify(0);
            Assert.AreEqual(1000, cam.pixelHeight);
            float perPixel = 2f * cam.orthographicSize / cam.pixelHeight;
            Set(mouse.position, new Vector2(40, 480));
            Press(mouse.leftButton);
            yield return null;
            Set(mouse.position, new Vector2(140, 580));
            yield return null;
            Verify(-100 * perPixel);
            Set(mouse.position, new Vector2(410, 580));
            yield return null;
            Verify(-36.97f);
            Release(mouse.leftButton);
            Press(keys.homeKey);
            yield return null;
            Verify(0);
            Release(keys.homeKey);
            BeginTouch(1, new Vector2(410, 480), queueEventOnly: true);
            yield return null;
            MoveTouch(1, new Vector2(310, 440), queueEventOnly: true);
            yield return null;
            Verify(100 * perPixel);
            MoveTouch(1, new Vector2(40, 440), queueEventOnly: true);
            yield return null;
            Verify(41.58f);
            EndTouch(1, new Vector2(40, 440), queueEventOnly: true);
            Press(keys.homeKey);
            Press(keys.bKey);
            yield return null;
            Verify(0);
            Assert.IsFalse(buildings.activeInHierarchy);
            Release(keys.homeKey);
            Release(keys.bKey);
            yield return null;
            Press(keys.bKey);
            yield return null;
            Assert.IsTrue(buildings.activeSelf);
            Verify(0);
        }
        finally
        {
            cam.targetTexture = null;
            Object.Destroy(target);
        }
    }

    [UnityTest]
    public IEnumerator ElasticTravelAndReversalStayInsideHardLimits()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Additive));
        var scene=SceneManager.GetSceneByPath(Path);
        var cam=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).Single(c=>c.enabled && c.CompareTag("MainCamera"));
        var pan=(MonoBehaviour)cam.GetComponent("CityCorePortraitPan");
        var root=cam.transform.position;
        var right=cam.transform.right;
        float Pos()=>Vector3.Dot(cam.transform.position-root,right);
        var mouse=InputSystem.AddDevice<Mouse>();
        var rt=new RenderTexture(540,960,24);
        cam.targetTexture=rt;
        var rate=Time.captureFramerate;
        Time.captureFramerate=60;
        try
        {
            yield return null;
            foreach(int side in new[]{1,-1})
            {
                pan.GetType().GetMethod("SetPan").Invoke(pan,new object[]{0f});
                float hard=side<0?29.77f:34.38f;
                float rest=hard-3.2f;
                float origin=side>0?505:35;
                void Move(float distance)=>Set(mouse.position,new Vector2(origin-side*distance,480));
                Move(0);
                Press(mouse.leftButton);
                yield return null;
                Move((rest+2)*7.5f);
                yield return null;
                Assert.That(side*Pos(),Is.InRange(rest+.9f,rest+1.2f),"edge resistance");
                Move(450);
                yield return null;
                Assert.That(side*Pos(),Is.EqualTo(hard).Within(.001f));
                Move(430);
                yield return null;
                Assert.Less(side*Pos(),hard-.5f,"instant reversal");
                Move(450);
                yield return null;
                Release(mouse.leftButton);
                float previous=hard;
                for(float elapsed=0;elapsed<1f;elapsed+=Time.unscaledDeltaTime)
                {
                    yield return null;
                    float actual=side*Pos();
                    Assert.AreEqual(cam.transform.position, cam.transform.Find("Gameplay Camera").position);
            Assert.That(actual,Is.InRange(rest-.001f,previous+.001f),"monotonic spring");
                    previous=actual;
                }
                Assert.That(previous,Is.EqualTo(rest).Within(.002f));
            }
        }
        finally
        {
            Time.captureFramerate=rate;
            cam.targetTexture=null;
            Object.Destroy(rt);
        }
    }
    [UnityTest]

    public IEnumerator TappingChoosesBuildingAndDraggingOnlyMovesCamera()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Additive));
        var scene=SceneManager.GetSceneByPath(Path);
        var cam=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).Single(c=>c.enabled&&c.CompareTag("MainCamera"));
        var driver=cam.GetComponent("CityCoreDaylightReview");
        int Selected()=>(int)driver.GetType().GetProperty("Selected").GetValue(driver);
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var touch=InputSystem.AddDevice<Touchscreen>();
        var mouse=InputSystem.AddDevice<Mouse>();
        var rt=new RenderTexture(540,1200,24);cam.targetTexture=rt;
        try{
            yield return null;yield return null;
            Assert.IsNotNull(driver);
            var a=(Vector2)cam.WorldToScreenPoint(Vector3.zero);
            Assert.That(a.x,Is.EqualTo(270).Within(.1f)); Assert.That(a.y,Is.InRange(550f,590f));
            InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=a,buttons=1});yield return null;yield return null;
            Assert.IsTrue((bool)driver.GetType().GetField("tracking",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(driver),"Initial mouse down");
            InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=a,buttons=0});yield return null;yield return null;
            Assert.AreEqual(0,Selected(),"Mouse on HQ at "+a+" actual "+mouse.position.ReadValue());
            BeginTouch(1,a,queueEventOnly:true);yield return null;yield return null;
            EndTouch(1,a,queueEventOnly:true);yield return null;yield return null;
            Assert.AreEqual(-1,Selected(),"Second tap");
            var energy=(Vector2)cam.WorldToScreenPoint(new Vector3(26,.8f,37));
            BeginTouch(2,energy,queueEventOnly:true);yield return null;yield return null;
            EndTouch(2,energy,queueEventOnly:true);yield return null;yield return null;
            Assert.AreEqual(1,Selected(),"Touch on Energy Farm");
            BeginTouch(3,a,queueEventOnly:true);yield return null;yield return null;
            var q=a+Vector2.right*150;
            MoveTouch(3,q,queueEventOnly:true);yield return null;yield return null;
            EndTouch(3,q,queueEventOnly:true);yield return null;yield return null;
            Assert.AreEqual(1,Selected(),"Swiping must not select anything");
            Press(keyboard.bKey);yield return null;yield return null;
            Assert.AreEqual(-1,Selected(),"Removing buildings clears selection");
            Release(keyboard.bKey);
        }finally{cam.targetTexture=null;Object.Destroy(rt);}
    }

    [UnityTest]
    public IEnumerator PanelControlsAndFrameRateAreSceneLocal()
    {
        int oldTarget = Application.targetFrameRate;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Additive));
        yield return null;
        var scene = SceneManager.GetSceneByPath(Path);
        var roots = scene.GetRootGameObjects();
        var panel = roots.Single(o => o.name == "Review FPS").transform;
        var sun = roots.Single(o => o.name == "Shared daylight").GetComponent<Light>();
        var camera = roots.Single(o => o.name == "Background Camera");
        var pan = camera.GetComponent("CityCorePortraitPan");
        var buildings = (GameObject)pan.GetType().GetField("populatedPreview").GetValue(pan);
        var center = camera.transform.position;
        Assert.Greater(Application.targetFrameRate, 0);
        InputSystem.AddDevice<Touchscreen>();
        int id = 0;
        foreach (string name in new[] { "Off", "Hard", "Soft", "Start", "Clear", "Built", "Start" })
        {
            var rect = (RectTransform)panel.Find(name);
            Vector2 pos = rect.TransformPoint(rect.rect.center);
            Assert.IsTrue(Screen.safeArea.Contains(pos));
            BeginTouch(++id, pos, queueEventOnly: true);
            yield return null;
            yield return null;
            EndTouch(id, pos, queueEventOnly: true);
            yield return null;
            yield return null;
            if (name == "Start" || name == "Clear" || name == "Built")
            {
                Assert.AreEqual(name == "Built", buildings.activeSelf);
                var all = roots.SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (string item in new[] { "Quarantine paint", "Scorched paving 08", "08  •  Clearance preview", "Condemned entrance • cordon" })
                    Assert.AreEqual(name == "Start", all.Single(t => t.name == item).gameObject.activeInHierarchy, item);
                Assert.AreEqual(name == "Clear", all.Single(t => t.name == "Vacant 08").gameObject.activeInHierarchy);
            }
            else Assert.AreEqual(name == "Off" ? LightShadows.None : name == "Hard" ? LightShadows.Hard : LightShadows.Soft, sun.shadows);
            Assert.AreEqual(center, camera.transform.position);
        }
        yield return new WaitForSecondsRealtime(.7f);
        var text = panel.Find("FPS/Label").GetComponent("Text");
        string value = (string)text.GetType().GetProperty("text").GetValue(text);
        StringAssert.Contains(" ms", value);
        StringAssert.DoesNotContain("--", value);
        yield return SceneManager.UnloadSceneAsync(scene);
        Assert.AreEqual(oldTarget, Application.targetFrameRate);
    }

    [UnityTearDown]
    public IEnumerator UnloadReview()
    {
        var scene = SceneManager.GetSceneByPath(Path);
        if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);


    }
}
#endif