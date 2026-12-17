using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class PopupWiringTests
    {
        private const string Prefabs = "Assets/Scripts/UI/Prefabs/";

        [Test]
        public void CityInfoAndCityMapHaveSeparateMenuEntries()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            try
            {
                var components = scene.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<MonoBehaviour>(true)).Where(component => component != null).ToArray();
                var menu = new SerializedObject(components.Single(component => component.GetType().Name == "MenuController"));
                var items = menu.FindProperty("m_menuElements");
                var destinations = Enumerable.Range(0, items.arraySize).Select(index =>
                    new SerializedObject(items.GetArrayElementAtIndex(index).objectReferenceValue)
                        .FindProperty("m_menuElement").intValue);
                Assert.That(destinations, Is.SupersetOf(new[] { 0, 2 }));

                var manager = new SerializedObject(components.Single(component => component.GetType().Name == "PopupManager"));
                var map = manager.FindProperty("m_popupMap._serializedList");
                var registration = Enumerable.Range(0, map.arraySize).Select(map.GetArrayElementAtIndex)
                    .Single(entry => entry.FindPropertyRelative("Key").intValue == 13);
                var popup = registration.FindPropertyRelative("Value").objectReferenceValue;
                Assert.That(popup, Is.Not.Null);
                Assert.That(new SerializedObject(popup).FindProperty("m_resourceValues").arraySize, Is.EqualTo(6));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void BuildingPickerCanGrowWithTheVerticalList()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CreateBuildingPopup.prefab");
            var scroll = prefab.GetComponentInChildren<ScrollRect>(true);
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.content.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            var fitter = scroll.content.GetComponent<ContentSizeFitter>();
            Assert.That(fitter, Is.Not.Null);
            Assert.That(fitter.verticalFit, Is.EqualTo(ContentSizeFitter.FitMode.PreferredSize));
        }

        [Test]
        public void UpgradeActionRemainsOutsideTheScrollableRequirements()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "UpgradeBuildingPopup.prefab");
            var scroll = prefab.GetComponentInChildren<ScrollRect>(true);
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(scroll.content.Find("Required condition"), Is.Not.Null);
            var action = prefab.GetComponentsInChildren<Button>(true).Single(button => button.name == "Button_Upgrade");
            Assert.That(action.transform.IsChildOf(scroll.viewport), Is.False);
        }

        [Test]
        public void CurtainHasAContextDrivenMessageSlot()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Curtains.prefab");
            var curtain = prefab.GetComponents<MonoBehaviour>().Single(component =>
                component != null && component.GetType().Name == "CurtainsPopup");
            Assert.That(new SerializedObject(curtain).FindProperty("m_message").objectReferenceValue, Is.Not.Null);
        }
    }
}
