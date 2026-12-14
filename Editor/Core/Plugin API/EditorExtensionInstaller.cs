namespace CMS.Editor
{
    public abstract class ExtensionInstaller
    {
        /// <summary>
        /// Use it to cast object registrator to generic Registrator
        /// </summary>
        /// <param name="locator"></param>
        /// <param name="registrator"></param>
        internal abstract bool TryInstall(Locator locator, IRegistrationResolver registrator);
    }

    public abstract class EditorExtensionInstaller<TKey, TInstance> : ExtensionInstaller
    {
        internal override bool TryInstall(Locator locator, IRegistrationResolver registrator)
        {
            if (registrator is not Registrator<TKey, TInstance> casted)
                return false;

            Install(locator, casted);
            return true;
        }

        public abstract void Install(Locator locator, Registrator<TKey, TInstance> registrator);
    }

    public abstract class EditorExtensionInstaller<TInstance> : ExtensionInstaller
    {
        internal override bool TryInstall(Locator locator, IRegistrationResolver registrator)
        {
            if (registrator is not Registrator<TInstance> casted)
                return false;

            Install(locator, casted);
            return true;
        }

        public abstract void Install(Locator locator, Registrator<TInstance> registrator);
    }
}