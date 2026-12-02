using Core.Bootstrapper;

namespace Core
{
    public class Application
    {
        private IBootstrapper m_bootstrapper;

        public Application(IBootstrapper bootstrapper)
        {
            bootstrapper.Bootstrap();
        }
    }
}
