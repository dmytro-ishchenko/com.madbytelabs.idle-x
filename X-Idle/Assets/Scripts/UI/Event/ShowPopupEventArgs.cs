using Common.Pattern.BobbleEvent;
using UI.Event.Context;

namespace UI.Event
{
    internal class ShowPopupEventArgs : IEventArgs
    {
        public ShowPopupEventArgs(IShowPopupContext context)
        {
            Context = context;
        }

        public IShowPopupContext Context { get; }
    }
}
