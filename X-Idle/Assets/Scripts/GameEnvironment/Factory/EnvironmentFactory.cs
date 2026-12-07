using Data.Enum;
using Data.Interface;
using Data.Model;
using GameEnvironment.View;
using UnityEngine;

namespace GameEnvironment.Factory
{
    internal class EnvironmentFactory : IEnvironmentFactory
    {
        public IBuildingView GetView(DistrictName districtName, string placeHolderId, IBuildingTemplate contentTemplate)
        {
            var view = Object.Instantiate(contentTemplate.View);

            var component = view.GetComponent<BuildingView>();

            component.Init(new BuildingModel(placeHolderId, districtName, contentTemplate, 1));

            return view.GetComponent<BuildingView>();
        }
    }
}
