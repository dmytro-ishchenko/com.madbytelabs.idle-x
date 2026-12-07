using UnityEngine.SceneManagement;

namespace UI
{
    public interface IUISystem
    {
        void ShowMap(Scene scene);
        void ShowUI(Scene scene);
        void ShowGame(Scene scene);
    }
}
