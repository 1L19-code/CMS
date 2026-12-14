using System;
using System.Threading.Tasks;

namespace CMS
{
    internal class ContentManager : IContent
    {
        private ContentIndex _index;
        private IRegistrationResolver<ReaderId, ICmsPlugin> _plugins;

        public void Index()
        {
            var plugins = CreatePlugins();
            var index = ContentIndex.Index(new ResourcesContainerFileReader());
            _plugins = plugins;
            _index = index;
        }

        public async ValueTask IndexAsync()
        {
            var plugins = CreatePlugins();
            var index = await ContentIndex.IndexAsync(new ResourcesContainerFileReader());
            _plugins = plugins;
            _index = index;
        }

        private Registrator<ReaderId, ICmsPlugin> CreatePlugins()
        {
            var locator = new Locator();
            locator.Register(this);
            var plugins = new Registrator<ReaderId, ICmsPlugin>(new DefaultCmsPlugin());
            locator.Register(plugins);

            var installers = ExtensionsBootstrapUtility.GetInstallers<RuntimeExtensionInstaller>();

            foreach (var installer in installers)
            {
                installer.TryInstall(locator, plugins);
            }

            return plugins;
        }

        public T Get<T>(ContentId contentId)
        {
            if (_index == null)
            {
                throw new InvalidOperationException("Call Index or await IndexAsync first.");
            }

            var reader = _index.GetReader(contentId);
            var segment = _index.GetSegment(contentId);

            return _plugins.GetInstanceOrDefault(reader).Get<T>(segment);
        }
    }
}
