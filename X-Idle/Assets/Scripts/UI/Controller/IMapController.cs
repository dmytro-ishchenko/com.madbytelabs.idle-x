using Common.Pattern.BobbleEvent;
using Data.Model;

namespace UI.Controller
{
    internal interface IMapController: IMonoNode
    {
        void UpdateUserInfo(UserResources resources);
    }
}
