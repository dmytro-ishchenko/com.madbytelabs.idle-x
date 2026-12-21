using System.Reflection;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Events;
using Data.Model;
using GameEnvironment.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class BuildingPointerTests
    {
        private BuildingView m_view;
        private int m_requests;

        [SetUp]
        public void SetUp()
        {
            m_requests = 0;
            m_view = new GameObject("Building pointer test").AddComponent<BuildingView>();
            m_view.Init(new BuildingModel("test-plot", DistrictName.CityCore, null, 1));
            var dispatcher = new BobbleDispatcher();
            dispatcher.Subscribe<BuildingRequestEventArgs>(request =>
            {
                Assert.That(request.BuildingId, Is.EqualTo("test-plot"));
                m_requests++;
            });
            m_view.Node.SetDispatcher(dispatcher);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_view.gameObject);
        }

        private static PointerEventData Pointer(int id) => new(null)
        {
            pointerId = id,
            position = new Vector2(100, 200),
            button = PointerEventData.InputButton.Left
        };

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(137)]
        public void PrimaryPointerWithMinorJitterDispatchesOnce(int id)
        {
            var pointer = Pointer(id);
            m_view.OnPointerDown(pointer);
            pointer.position += new Vector2(1, -1);
            m_view.OnPointerUp(pointer);
            m_view.OnPointerUp(pointer);
            Assert.That(m_requests, Is.EqualTo(1));
        }

        [TestCase(PointerEventData.InputButton.Right)]
        [TestCase(PointerEventData.InputButton.Middle)]
        public void SecondaryButtonDoesNotSelectBuilding(PointerEventData.InputButton button)
        {
            var pointer = Pointer(-1);
            pointer.button = button;
            m_view.OnPointerDown(pointer);
            m_view.OnPointerUp(pointer);
            Assert.That(m_requests, Is.Zero);
        }

        [Test]
        public void UnmatchedReleaseAndSecondFingerCannotSelect()
        {
            var first = Pointer(0);
            var second = Pointer(1);
            m_view.OnPointerUp(first);
            m_view.OnPointerDown(first);
            m_view.OnPointerUp(second);
            m_view.OnPointerDown(second);
            m_view.OnPointerUp(first);
            m_view.OnPointerUp(second);
            Assert.That(m_requests, Is.Zero);
        }

        [Test]
        public void DragReturningToOriginDoesNotSelect()
        {
            var pointer = Pointer(15);
            m_view.OnPointerDown(pointer);
            var origin = pointer.position;
            pointer.position += new Vector2(1000, 0);
            m_view.OnDrag(pointer);
            pointer.position = origin;
            m_view.OnPointerUp(pointer);
            Assert.That(m_requests, Is.Zero);
        }

        [Test]
        public void ActiveEventSystemDragCannotDispatchEvenNearOrigin()
        {
            var pointer = Pointer(-1);
            m_view.OnPointerDown(pointer);
            pointer.dragging = true;
            m_view.OnPointerUp(pointer);
            Assert.That(m_requests, Is.Zero);
        }

        [Test]
        public void DisableClearsPendingTap()
        {
            var pointer = Pointer(5);
            m_view.OnPointerDown(pointer);
            // EditMode does not run MonoBehaviour lifecycle callbacks on SetActive.
            typeof(BuildingView).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(m_view, null);
            m_view.OnPointerUp(pointer);
            Assert.That(m_requests, Is.Zero);
        }
    }

    public sealed class DistrictPointerTests : InputTestFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void SingleDeviceTapWithJitter(bool touchscreen)
        {
            var origin = new Vector2(100, 200);
            var end = origin + new Vector2(2, -1);
            if (touchscreen)
            {
                InputSystem.AddDevice<Touchscreen>();
                Assert.That(Mouse.current, Is.Null);
                BeginTouch(1, origin);
            }
            else
            {
                var mouse = InputSystem.AddDevice<Mouse>();
                Assert.That(Touchscreen.current, Is.Null);
                Set(mouse.position, origin);
                Press(mouse.leftButton);
            }

            Assert.That(DistrictPointer.TryRead(out var down, out var start), Is.True);
            Assert.That(down.wasPressedThisFrame, Is.True);
            Assert.That(start, Is.EqualTo(origin));
            var tap = new PointerTap();
            tap.Begin(down.device.deviceId, start, 10);
            if (touchscreen)
            {
                EndTouch(1, end);
            }
            else
            {
                Set(Mouse.current.position, end);
                Release(Mouse.current.leftButton);
            }

            Assert.That(DistrictPointer.TryRead(out var up, out var finish), Is.True);
            Assert.That(up.wasReleasedThisFrame, Is.True);
            Assert.That(finish, Is.EqualTo(end));
            Assert.That(tap.Sample(up.device.deviceId, finish, true), Is.True);
        }

        [Test]
        public void NoDeviceAndDisconnectedMouseHaveNoSample()
        {
            Assert.That(DistrictPointer.TryRead(out _, out _), Is.False);
            var mouse = InputSystem.AddDevice<Mouse>();
            Press(mouse.leftButton);
            Assert.That(DistrictPointer.TryRead(out _, out _), Is.True);
            InputSystem.RemoveDevice(mouse);
            Assert.That(DistrictPointer.TryRead(out _, out _), Is.False);
        }

        [Test]
        public void SecondFingerCancelsTap()
        {
            InputSystem.AddDevice<Touchscreen>();
            BeginTouch(1, new Vector2(100, 200));
            BeginTouch(2, new Vector2(200, 300));
            Assert.That(DistrictPointer.TryRead(out _, out _), Is.False);
        }
    }

    public sealed class PointerTapTests
    {
        [TestCase(-1, 10f, 1f, 2f, true)]
        [TestCase(0, 10f, 6f, 8f, true)]
        [TestCase(42, 10f, 7f, 8f, false)]
        [TestCase(12, 5f, 4f, 4f, false)]
        [TestCase(12, 17.28f, 8f, 8f, true)]
        public void UsesTotalMovementAndConfiguredThreshold(int id, float threshold, float x, float y, bool expected)
        {
            var tap = new PointerTap();
            tap.Begin(id, Vector2.zero, threshold);
            Assert.That(tap.Sample(id, new Vector2(x, y), true), Is.EqualTo(expected));
            Assert.That(tap.Sample(id, Vector2.zero, true), Is.False);
        }

        [Test]
        public void CancelledInputCannotFinishAfterFocusReturns()
        {
            var tap = new PointerTap();
            tap.Begin(4, Vector2.zero, 10);
            tap.Cancel();
            Assert.That(tap.Sample(4, Vector2.zero, true), Is.False);
            tap.Begin(5, Vector2.zero, 10);
            Assert.That(tap.Sample(5, Vector2.zero, true), Is.True);
        }

        [Test]
        public void DragStaysCancelledUntilNextPress()
        {
            var tap = new PointerTap();
            tap.Begin(2, Vector2.zero, 10);
            Assert.That(tap.Sample(2, new Vector2(11, 0), false), Is.False);
            Assert.That(tap.Sample(2, Vector2.zero, true), Is.False);
        }
    }
}
