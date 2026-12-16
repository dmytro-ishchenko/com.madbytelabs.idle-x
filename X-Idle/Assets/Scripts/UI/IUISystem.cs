using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace UI
{
    public interface IUISystem
    {
        Task ShowUI(Scene scene);
    }
}
