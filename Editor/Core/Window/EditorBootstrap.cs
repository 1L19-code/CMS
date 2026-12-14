using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CMS.Editor
{
    public static class EditorBootstrap
    {
        public static Locator Initialize()
        {
            var locator = InitializeServices();

            var fileTree = CreateFileTree(locator);
            locator.Register(fileTree);

            return locator;
        }

        internal static Locator InitializeServices()
        {
            ValidateRoot();

            var locator = new Locator();
            ExtensionsBootstrap.BindRegistratorsInLocator(locator);

            var customMetadataRegistrator = locator.Get<Registrator<FileExtension>>();
            customMetadataRegistrator.Register(new FileExtension(CmsConstants.ContentIdFileExtension));
            customMetadataRegistrator.Register(new FileExtension(CmsConstants.ReaderIdFileExtension));

            var fileManager = new ContentFileManager(customMetadataRegistrator);
            locator.Register(fileManager);

            var readerIdService = new ReaderIdService(
                locator.Get<IRegistrationResolver<FileExtension, IInspectorWindow>>(),
                locator.Get<IRegistrationResolver<FileExtension>>());
            locator.Register(readerIdService);

            var contentIdService = new ContentIdService(locator.Get<IRegistrationResolver<FileExtension>>());
            locator.Register(contentIdService);

            var metadataGenerators = locator.Get<Registrator<IMetadataGenerator>>();
            metadataGenerators.Register(contentIdService);
            metadataGenerators.Register(readerIdService);

            ExtensionsBootstrap.Build(locator);

            var metadataPipeline = new MetadataGenerationPipeline(
                locator.Get<IRegistrationResolver<IMetadataGenerator>>(),
                locator.Get<IRegistrationResolver<FileExtension>>(),
                customMetadataRegistrator,
                locator.Get<IRootDirectoryChangeObserver>(),
                new StaticSourceService(contentIdService,
                    locator.Get<IRegistrationResolver<StaticSourceIgnore>>()));
            locator.Register(metadataPipeline);

            locator.Register(new PopupsWrapper());

            var popupsWrapper = locator.Get<PopupsWrapper>();

            locator.Get<Registrator<ContextMenuAction>>()
                .Register(new ContextMenuAction("Rename", entry =>
                {
                    if (entry.IsDirectory)
                        return;

                    popupsWrapper.ShowPopup(PopupDefinition.WithTitle("Rename")
                        .WithTextField(new TextFieldDefinition("File name", Path.GetExtension(entry.Path),
                            Path.GetFileNameWithoutExtension(entry.Path)))
                        .WithButtons(new ButtonDefinition("Rename", name =>
                        {
                            FileEntry renamed;
                            try
                            {
                                renamed = fileManager.Rename(entry, name);
                            }
                            catch (System.Exception exception) when
                                (exception is System.ArgumentException or IOException or System.UnauthorizedAccessException)
                            {
                                Debug.LogWarning(exception.Message);
                                return;
                            }

                            if (!entry.Equals(renamed))
                                locator.Get<InspectorWrapper>().RefreshRenamedFile(entry, renamed);
                        })));
                }));

            locator.Get<Registrator<ContextMenuAction>>()
                .Register(new ContextMenuAction("Delete", entry =>
                {
                    if (entry.Path == Path.GetFullPath(CmsConstants.PreCompilePath))
                    {
                        Debug.LogWarning($"Cannot delete {CmsConstants.PreCompilePath} because it is the root directory");
                        
                        return;
                    }
                    
                    popupsWrapper.ShowPopup(PopupDefinition
                        .WithTitle("Delete?")
                        .WithButtons(
                            new ButtonDefinition("Delete", _ =>
                            {
                                fileManager.Delete(entry);
                            })));
                }));

            return locator;
        }

        private static void ValidateRoot()
        {
            var directory = Path.GetFullPath(CmsConstants.PreCompilePath);

            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        private static FileTree CreateFileTree(Locator locator)
        {
            var iconResolver = locator.Get<IRegistrationResolver<FileExtension, Icon>>();
            var contextMenuResolver = locator.Get<IRegistrationResolver<ContextMenuAction>>();
            var customMetadataResolver = locator.Get<IRegistrationResolver<FileExtension>>();
            var observer = locator.Get<IRootDirectoryChangeObserver>();

            var fileTree = new FileTree(iconResolver, contextMenuResolver, customMetadataResolver, observer,
                locator.Get<IRegistrationResolver<FileEntry>>(),
                locator.Get<IRegistrationResolver<FileTreeIgnore>>());
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Packages/com.ilya.cms/Editor/Core/FileTree/file_tree_style.uss");
            fileTree.styleSheets.Add(style);

            return fileTree;
        }
    }
}
