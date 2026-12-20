using System.Linq;
using Data.Enum;
using Data.Model;
using GameEnvironment.Controller;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class IronworksDistrictTests
    {
        [Test]
        public void ClearingAndReusingTheGateLeavesTheOtherSevenPlotsIntact()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/District/Ironworks.unity", OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var world = roots.SelectMany(r => r.GetComponents<IWorldPlotController>()).Single();
                var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Camera>()).ToArray();
                var main = cameras.Single(c => c.CompareTag("MainCamera"));
                var overlay = cameras.Single(c => c != main);
                Assert.That(overlay.transform.parent, Is.EqualTo(main.transform));
                Assert.That(overlay.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(overlay.orthographicSize, Is.EqualTo(main.orthographicSize));
                var panorama = roots.Single(r => r.name == "Ironworks panorama");
                var sprite = panorama.GetComponent<SpriteRenderer>().sprite;
                Assert.That(sprite.bounds.extents.y, Is.EqualTo(main.orthographicSize).Within(.001f));
                Assert.That(sprite.bounds.extents.x, Is.GreaterThanOrEqualTo(71.25885f));
                Assert.That(roots.Any(r => r.name.Contains("freight yards")), Is.False);

                var plots = roots.SelectMany(r => r.GetComponentsInChildren<PlaceHolder>(true)).ToArray();
                Assert.That(plots.Length, Is.EqualTo(8));
                Assert.That(plots.Any(p => p.Type == PlaceHolderType.Core), Is.False);
                var gate = plots.Single(p => p.Type == PlaceHolderType.IronworksDataGate);
                var open = plots.Where(p => p != gate).ToArray();
                GameObject Part(PlaceHolder p, string prefix) => p.transform.parent.Cast<Transform>()
                    .Single(t => t.name.StartsWith(prefix)).gameObject;
                void Show(PlaceHolder p, PlaceHolderStatus status) =>
                    world.ShowPlot(new PlaceholderModel(p.Id, DistrictName.Ironworks, p.ContentId, status, p.Type));
                foreach (var plot in open) Show(plot, PlaceHolderStatus.Unlocked);
                foreach (var status in new[] { PlaceHolderStatus.Blocked, PlaceHolderStatus.Unlocked,
                             PlaceHolderStatus.Occupied, PlaceHolderStatus.Unlocked })
                {
                    Show(gate, status);
                    Assert.That(Part(gate, "IronworksDataGate").activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Blocked));
                    Assert.That(Part(gate, "Vacant").activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Unlocked));
                    Assert.That(Part(gate, "Occupied").activeInHierarchy, Is.EqualTo(status == PlaceHolderStatus.Occupied));
                    Assert.That(open.All(p => Part(p, "Vacant").activeInHierarchy), Is.True);
                    Assert.That(open.Any(p => Part(p, "Occupied").activeInHierarchy), Is.False);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }
    }
}
