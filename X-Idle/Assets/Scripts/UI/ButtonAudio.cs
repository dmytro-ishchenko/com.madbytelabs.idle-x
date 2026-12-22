using Sound;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI
{
    internal static class ButtonAudio
    {
        // Keep the original action removable and avoid stacking clicks when a view is rebound.
        internal static void AddWithSound(this Button.ButtonClickedEvent click, UnityAction action)
        {
            click.RemoveListener(PlayClick);
            click.AddListener(PlayClick);
            click.AddListener(action);
        }

        internal static void PlayClick() => SoundSystem.Instance.PlaySoundEffect(SoundType.Click);
    }
}
