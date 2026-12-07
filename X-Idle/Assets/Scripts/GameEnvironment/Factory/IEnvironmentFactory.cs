using Common.Interface;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Interface;

namespace GameEnvironment.Factory
{
    public interface IEnvironmentFactory
    {
        IBuildingView GetView(DistrictName districtName, string placeHolderId, IBuildingTemplate contentTemplate);
    }
}
