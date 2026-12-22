using System.Collections.Generic;
using Common.Pattern;

namespace Common.Lifecycle
{
    public class LifecycleManager : MonoSingleton<LifecycleManager>
    {
        // Another component's Awake can register before this component's Awake.
        private readonly List<ILifecycleDelegate> m_subscribers = new();
        public event System.Action OnFrame;

        private void Update() => OnFrame?.Invoke();

        private bool m_paused;
        private bool m_focused = true;

        protected override void OnApplicationQuit()
        {
            InvokeApplicationQuit();
            base.OnApplicationQuit();
        }

        private void OnApplicationPause(bool pauseStatus) => InvokeApplicationPause(pauseStatus);

        private void OnApplicationFocus(bool hasFocus) => InvokeApplicationFocus(hasFocus);

        private void InvokeApplicationQuit()
        {
            foreach (var subscriber in m_subscribers)
                subscriber.OnApplicationQuit();
        }

        private void InvokeApplicationPause(bool pauseStatus)
        {
            m_paused = pauseStatus;
            foreach (var subscriber in m_subscribers)
                subscriber.OnApplicationPause(pauseStatus);
        }

        private void InvokeApplicationFocus(bool hasFocus)
        {
            m_focused = hasFocus;
            foreach (var subscriber in m_subscribers)
                subscriber.OnApplicationFocus(hasFocus);
        }

        public void AddDelegate(ILifecycleDelegate del)
        {
            if (m_subscribers.Contains(del))
                return;

            m_subscribers.Add(del);
            if (m_paused) del.OnApplicationPause(true);
            if (!m_focused) del.OnApplicationFocus(false);
        }

        public void RemoveDelegate(ILifecycleDelegate del)
        {
            for (var i = m_subscribers.Count - 1; i >= 0; i--)
            {
                if (m_subscribers[i] != del)
                    continue;

                m_subscribers.RemoveAt(i);
                break;
            }
        }
    }
}