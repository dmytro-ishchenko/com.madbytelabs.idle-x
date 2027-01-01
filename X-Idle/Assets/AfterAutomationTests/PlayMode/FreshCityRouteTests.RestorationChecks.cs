using System;
using System.Collections;
using Data.Restoration;
using NUnit.Framework;
using TMPro;
using UI.Config;
using UI.Controller;
using UI.Enum;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using R = Data.Enum.GameResourceType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class FreshCityRouteTests
    {
        [UnityTest]
        public IEnumerator RestorationFinalQuoteExpiresAcrossOverlappingFocusAndPause()
        {
            yield return PrepareFinalDelivery();
            var quote = m_data.GetRestorationQuote();
            Assert.That(quote.CompletesObjective, Is.True);
            m_data.SetFocus(false);
            m_data.SetPaused(true);
            m_data.SetPaused(false);
            yield return null;
            Assert.That(m_ticks.IsStarted, Is.False, "Focus is still lost");
            Assert.That(m_data.GetRestorationQuote(), Is.Null);
            Assert.That(m_data.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.NotRunning));
            m_ticks.ElapseOffline(60);
            m_data.SetFocus(true);
            yield return Until(() => m_popups.IsShowing(PopupType.OfflineReward), "one return report");
            m_popups.CloseAllPopups();
            yield return Ready("CityCore");
            Assert.That(m_ticks.IsStarted, Is.True);
            Assert.That(m_data.ConfirmRestorationDelivery(quote), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((25000f, 6000f)));
            Assert.That(Reopen("after-focus").Restoration.ObjectiveId, Is.EqualTo("10"));
            var fresh = m_data.GetRestorationQuote();
            Assert.That(m_data.ConfirmRestorationDelivery(fresh), Is.EqualTo(DeliveryResult.Completed));
            Assert.That(m_data.ConfirmRestorationDelivery(fresh), Is.EqualTo(DeliveryResult.StaleQuote));
            Assert.That(Reopen("after-retry").RestorationArchiveUnlocked, Is.True);
        }

        [UnityTest]
        public IEnumerator ProtocolHudKeepsItsFrameWhenDeliveryBecomesUnavailable()
        {
            yield return PrepareFinalDelivery();
            var hud = Field<RestorationHud>(Find<GameUIController>(), "m_restoration");
            var root = hud.Root;
            var frame = root.GetComponent<Image>();
            var track = (RectTransform)root.Find("Details/Track");
            var fill = (RectTransform)track.Find("Progress");
            var count = root.Find("Details/Count").GetComponent<TMP_Text>();
            var step = root.Find("Token/Step").GetComponent<TMP_Text>();
            var check = root.Find("Token/Ready").GetComponent<Image>();
            var fold = root.Find("Details/Fold");

            Assert.That(hud.View.Ready, Is.True);
            Assert.That(frame.sprite, Is.SameAs(UIConfig.Instance.StatusFrame));
            Assert.That(Vector2.Distance(root.rect.size, new Vector2(652, 150)), Is.LessThan(.01f));
            Assert.That(track.rect.size, Is.EqualTo(new Vector2(220, 8)));
            Assert.That(fill.rect.width, Is.EqualTo(track.rect.width));
            Assert.That(count.text, Is.EqualTo("Ready"));
            Assert.That(count.color, Is.EqualTo(fill.GetComponent<Image>().color));
            Assert.That(fold.Find("Chevron").GetComponent<Image>().sprite, Is.Not.Null);
            AssertProtocolFits(root);
            yield return CapturePilot("protocol-ready");

            TapTarget(fold);
            yield return CheckManualTransition(hud, compact: true);
            Assert.That(Vector2.Distance(root.rect.size, new Vector2(134, 134)), Is.LessThan(.01f));
            var icon = (RectTransform)root.Find("Emblem");
            Assert.That(icon.rect.size, Is.EqualTo(new Vector2(88, 88)));
            Assert.That(icon.anchoredPosition.x + icon.rect.center.x, Is.EqualTo(root.rect.width / 2).Within(.01f));
            Assert.That(check.sprite, Is.Not.Null);
            Assert.That(check.isActiveAndEnabled, Is.True);
            Assert.That(step.isActiveAndEnabled, Is.False);
            yield return CapturePilot("protocol-ready-folded");

            m_data.UserResources.SetGameResource(R.Parts, 0);
            m_data.UserResources.SetGameResource(R.Data, 0);
            m_data.UserResources.InvokeUpdateResources();
            yield return Until(() => !hud.View.Ready, "refresh folded protocol after stock changes");
            Assert.That(check.isActiveAndEnabled, Is.False);
            Assert.That(step.isActiveAndEnabled, Is.True);
            Assert.That(step.text, Is.EqualTo("10"));
            TapTarget(root);
            yield return CheckManualTransition(hud, compact: false);
            Assert.That(frame.sprite, Is.SameAs(UIConfig.Instance.StatusFrame));
            Assert.That(count.color, Is.EqualTo(WorkDisplay.Cream));
            AssertProtocolFits(root);
        }

        private static IEnumerator CheckManualTransition(RestorationHud hud, bool compact)
        {
            var root = hud.Root;
            var details = root.Find("Details").GetComponent<CanvasGroup>();
            var token = root.Find("Token").GetComponent<CanvasGroup>();
            double start = Time.unscaledTimeAsDouble;
            bool sawIntermediateFrame = false;
            while (true)
            {
                // Sample this frame's layout even when the test coroutine resumes before LateUpdate.
                hud.Tick();
                float t = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - start) / .22));
                float amount = Mathf.SmoothStep(0, 1, compact ? 1 - t : t);
                Assert.That(root.rect.width, Is.EqualTo(Mathf.Lerp(134, 652, amount)).Within(.01f));
                Assert.That(details.alpha, Is.EqualTo(amount).Within(.001f));
                Assert.That(token.alpha, Is.EqualTo(1 - amount).Within(.001f));
                if (t >= 1) break;
                Assert.IsFalse(details.blocksRaycasts);
                sawIntermediateFrame |= t > 0;
                yield return null;
            }
            Assert.IsTrue(sawIntermediateFrame);
            Assert.That(details.gameObject.activeSelf, Is.EqualTo(!compact));
            Assert.That(token.gameObject.activeSelf, Is.EqualTo(compact));
            Assert.That(details.blocksRaycasts, Is.EqualTo(!compact));
        }

        [UnityTest]
        public IEnumerator ProtocolHudReversesManualFoldWithoutOpeningThePopup()
        {
            yield return PrepareFinalDelivery();
            var root = Field<RestorationHud>(Find<GameUIController>(), "m_restoration").Root;
            var fold = root.Find("Details/Fold");
            TapTarget(fold);
            yield return Until(() => root.rect.width < 600, "fold in progress");
            float width = root.rect.width;
            Assert.That(width, Is.GreaterThan(134));
            TapTarget(root);
            Assert.That(root.rect.width, Is.EqualTo(width).Within(.01f));
            Assert.IsFalse(m_popups.IsPopupOpen);
            yield return WaitForProtocolExpansion(root);
            AssertWorkTarget(fold);
            TapTarget(root);
            Assert.IsTrue(m_popups.IsShowing(PopupType.Restoration));
            m_popups.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator RestorationHudReusesViewsAndMeasuresFinalChecklist()
        {
            yield return PrepareFinalDelivery();
            var hud = Field<RestorationHud>(Find<GameUIController>(), "m_restoration");
            TapTarget(hud.Root);
            var popup = m_popups.Restoration;
            yield return Until(() => popup.IsActive && popup.Panel.anchoredPosition == popup.RestingPosition,
                "final checklist");
            var action = popup.Panel.Find("Action");
            var back = popup.Panel.Find("Back");
            // Render both states before taking the baseline. TMP creates fallback
            // submeshes only when it lays out the confirmation's balance arrows.
            TapTarget(action);
            Canvas.ForceUpdateCanvases();
            yield return null;
            TapTarget(back);
            Canvas.ForceUpdateCanvases();
            yield return null;
            var rows = popup.Panel.GetComponentsInChildren<Transform>(true);
            var widgets = hud.Root.GetComponentsInChildren<Transform>(true);
            hud.Refresh();
            var view = hud.View;
            Assert.That(view.Preview.Step, Is.EqualTo(10));

            // Time just the presenter on the Unity main thread. Keep assertions, TMP layout,
            // input events, frame scheduling and scene loads outside the sample.
            var probe = MeasureRestoration(() => GC.KeepAlive(new byte[1024]), 1);
            Assert.That(probe.allocations, Is.Positive, "GC.Alloc missed a known allocation");
            var idle = MeasureRestoration(hud.Tick, 10000);
            Assert.That(hud.View, Is.SameAs(view));
            Assert.That(idle.allocations, Is.Zero, "Idle HUD allocated managed memory");
            var dirty = MeasureRestoration(() => { hud.Invalidate(); hud.Tick(); }, 100);
            var render = MeasureRestoration(() => popup.Render(hud.View), 100);
            for (int i = 0; i < 10; i++)
            {
                TapTarget(action);
                yield return null;
                TapTarget(back);
                yield return null;
            }
            CollectionAssert.AreEqual(rows, popup.Panel.GetComponentsInChildren<Transform>(true));
            CollectionAssert.AreEqual(widgets, hud.Root.GetComponentsInChildren<Transform>(true));
            Assert.That(m_data.Restoration.ObjectiveId, Is.EqualTo("10"));
            Assert.That((Stock(R.Parts), Stock(R.Data)), Is.EqualTo((25000f, 6000f)));
            Debug.Log("PROTOCOL_QA " +
                FormattableString.Invariant($"idle_us={idle.us:F3} idle_allocs={idle.allocations} ") +
                FormattableString.Invariant($"refresh_us={dirty.us:F3} refresh_allocs={dirty.allocations} ") +
                FormattableString.Invariant($"render_us={render.us:F3} render_allocs={render.allocations} ") +
                $"probe_allocs={probe.allocations} hud_nodes={widgets.Length} panel_nodes={rows.Length}");
        }

        private static (double us, long allocations) MeasureRestoration(Action sample, int count)
        {
            sample();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < count; i++) sample();
            timer.Stop();

            // The Editor's managed thread byte counter can stay zero even for a new array.
            // Use the same current-thread counter as the Unity Test Framework, outside timing.
            using var recorder = new ProfilerRecorder("GC.Alloc", 1,
                ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            Assert.That(recorder.Valid, Is.True);
            recorder.Start();
            for (int i = 0; i < count; i++) sample();
            recorder.Stop();
            long allocations = recorder.Count > 0 ? recorder.GetSample(0).Count : 0;
            return (timer.Elapsed.TotalMilliseconds * 1000 / count, allocations);
        }
    }
}
