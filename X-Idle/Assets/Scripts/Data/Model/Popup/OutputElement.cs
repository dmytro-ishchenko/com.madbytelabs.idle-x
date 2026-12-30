namespace Data.Model.Popup
{
    public class OutputElement
    {
        public OutputElement(float currentOutput, float nextOutput)
        {
            CurrentOutput = currentOutput;
            NextOutput = nextOutput;
        }

        public float CurrentOutput { get; }
        public float NextOutput { get; }
    }
}