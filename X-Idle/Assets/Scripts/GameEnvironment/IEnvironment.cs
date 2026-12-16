using System;
using Data.Enum;
using Data.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameEnvironment
{
    public interface IEnvironment
    {
        event Action<BuildingRequestEventArgs> OnBuildingActionRequest;
        Transform GetPlaceholderTransform(string id);
        bool HasDistrictController(Scene scene);
        void BindDistrict(Scene scene, DistrictName district);
        void ClearDistrict();
    }
}
