using Data.Enum;
using UnityEngine;

namespace Data.Model
{
    public class PlaceholderModel
    {
        public PlaceholderModel(string id, DistrictName districtOwner, string templateId, PlaceHolderStatus status,
            PlaceHolderType placeHolderType)
        {
            Id = id;
            DistrictOwner = districtOwner;
            Status = status;
            PlaceHolderType = placeHolderType;
            TemplateId = templateId;
            Transform = null;
        }

        public string Id { get; }

        public DistrictName DistrictOwner { get; }
        public string TemplateId { get; }
        public PlaceHolderStatus Status { get; }
        public bool HasRubble => Status == PlaceHolderStatus.Blocked ||
                                 (Status == PlaceHolderStatus.Locked && DistrictOwner == DistrictName.CityCore);
        public PlaceHolderType PlaceHolderType { get; }
        public Transform Transform { get; private set; }

        public void SetTransform(Transform transform)
        {
            Transform = transform;
        }
    }
}
