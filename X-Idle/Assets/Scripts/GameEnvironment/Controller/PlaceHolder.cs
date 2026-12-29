using Data.Enum;
using Data.Interface;
using Data.Model;
using UnityEditor;
using UnityEngine;

namespace GameEnvironment.Controller
{
    public class PlaceHolder : MonoBehaviour
    {
        [SerializeField] private string m_id;
        [SerializeField] private string m_contentId;
        [SerializeField] private PlaceHolderType m_placeholderType;
        [SerializeField] private PlaceHolderStatus m_placeholderStatus;
        public string Id => m_id;
        public string ContentId => m_contentId;
        public PlaceHolderType Type => m_placeholderType;
        public Bounds PlotBounds
        {
            get
            {
                float width = Type == PlaceHolderType.Core ? 30f : 20f;
                return new Bounds(transform.position, new Vector3(width, .15f, width));
            }
        }

        public PlaceHolderStatus Status => m_placeholderStatus;
        public IBuildingView View { get; private set; }
        public SpriteRenderer PlotPaint { get; set; }
        internal GameObject[] Rubble { get; private set; }

        public void ShowObstacles(PlaceholderModel plot, GameObject[] obstacles)
        {
            Rubble = plot.HasRubble ? obstacles : null;
            foreach (var item in obstacles)
                item.SetActive(plot.Status is PlaceHolderStatus.Blocked or PlaceHolderStatus.Locked);
        }

#if UNITY_EDITOR
        public void SetId(string id)
        {
            m_id = id;
            EditorUtility.SetDirty(this);
        }

        public void SetContentId(string id)
        {
            m_contentId = id;
            EditorUtility.SetDirty(this);
        }

        public void SetType(PlaceHolderType type)
        {
            m_placeholderType = type;
            EditorUtility.SetDirty(this);
        }

        public void SetStatus(PlaceHolderStatus status)
        {
            m_placeholderStatus = status;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawCube(transform.localPosition, Vector3.one * 5f);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawCube(transform.localPosition, Vector3.one * 5f);
        }
#endif
        public void AddContent(IBuildingView view)
        {
            if (View != null)
            {
                Destroy(View.GameObject);
            }

            view.GameObject.transform.SetParent(transform);
            view.GameObject.transform.localPosition = Vector3.zero;
            view.GameObject.transform.localEulerAngles = Vector3.zero;

            View = view;
        }

        public void RemoveContent()
        {
            View.GameObject.SetActive(false);
            Destroy(View.GameObject);
            View = null;
        }
    }
}
