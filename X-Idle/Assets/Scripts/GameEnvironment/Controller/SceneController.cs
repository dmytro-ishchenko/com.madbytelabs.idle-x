using System;
using System.Collections.Generic;
using System.Linq;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Model;
using GameEnvironment.Factory;
using UnityEngine;

namespace GameEnvironment.Controller
{
    internal class SceneController : MonoBehaviour, ISceneController
    {
        [SerializeField] private PlaceholderRoot m_placeholderRoot;
        private IEnvironmentFactory m_factory;
        private DistrictName m_currentDistrict;
        public event Action OnSceneInitialized;
        public Node Node { get; } = new();

        public void InitContent(DistrictName currentDistrict, IList<BuildingModel> userBuildings,
            IEnvironmentFactory factory)
        {
            m_factory = factory;
            m_currentDistrict = currentDistrict;

            foreach (var placeHolder in m_placeholderRoot.PlaceHolders)
            {
                ClearContent(placeHolder);
                var building = userBuildings.FirstOrDefault(b =>
                    b.DistrictOwner == currentDistrict && b.Id == placeHolder.Id);

                if (building == null)
                    continue;

                var view = m_factory.GetView(m_currentDistrict, building.Id, building.Template);

                placeHolder.AddContent(view);
                Node.AddChild(view.Node);
            }

            OnSceneInitialized?.Invoke();
        }

        public void CreateBuilding(BuildingModel model, IEnvironmentFactory factory)
        {
            var placeHolder = m_placeholderRoot.PlaceHolders.FirstOrDefault(b => b.Id == model.Id);

            if (placeHolder == null)
                return;

            var view = m_factory.GetView(m_currentDistrict, model.Id, model.Template);

            ClearContent(placeHolder);
            placeHolder.AddContent(view);
            Node.AddChild(view.Node);
        }

        private void ClearContent(PlaceHolder placeHolder)
        {
            if (placeHolder.View == null)
                return;

            Node.RemoveChild(placeHolder.View.Node);
            placeHolder.RemoveContent();
        }

        public Transform GetPlaceholderTransform(string id)
        {
            foreach (var element in m_placeholderRoot.PlaceHolders)
            {
                if (element.Id.Equals(id))
                {
                    return element.transform;
                }
            }

            return null;
        }
    }
}
