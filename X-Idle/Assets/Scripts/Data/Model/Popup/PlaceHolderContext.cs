namespace Data.Model.Popup
{
    public struct PlaceHolderContext
    {
        public PlaceHolderContext(string id, PlaceHolderRequirementsModel requirementsModel)
        {
            Id = id;
            RequirementsModel = requirementsModel;
        }

        public string Id { get; }
        public PlaceHolderRequirementsModel RequirementsModel { get; }
    }
}
