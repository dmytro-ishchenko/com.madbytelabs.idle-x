using System;
using Common.Pattern.BobbleEvent;
using Data.Model;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class MapController : MonoBehaviour, IMapController
    {
        [SerializeField] private ResourcesViewController resources;
        [SerializeField] private DistrictBlock m_districtBlock;

        public Node Node { get; private set; }


        private void Awake()
        {
            Node = new Node();
            Node.AddChild(resources.Node);
        }

        public void UpdateUserInfo(UserResources resources) => this.resources.UpdateUserResources(resources);

        [Serializable]
        public class DistrictBlock
        {
            public Button Button;
            public GameObject Highlight;
        }
    }
}
