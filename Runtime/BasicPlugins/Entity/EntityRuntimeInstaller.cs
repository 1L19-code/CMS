namespace CMS
{
    public sealed class EntityRuntimeInstaller : RuntimeExtensionInstaller<ReaderId, ICmsPlugin>
    {
        public override void Install(Locator locator, Registrator<ReaderId, ICmsPlugin> registrator)
        {
            registrator.Register(EntityConstants.ReaderId, new EntityPlugin(locator.Get<IContent>()));
        }
    }
}
