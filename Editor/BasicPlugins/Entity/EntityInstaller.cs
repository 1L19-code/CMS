using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace CMS.Editor
{
    public class EntityContextMenuInstaller : EditorExtensionInstaller<ContextMenuAction>
    {
        public override void Install(Locator locator, Registrator<ContextMenuAction> registrator)
        {
            var fileManager = locator.Get<IFileManager>();

            registrator.Register(new ContextMenuAction("Create/Entity", fileEntry =>
            {
                if (!fileEntry.IsDirectory)
                    return;

                locator.Get<PopupsWrapper>().ShowPopup(PopupDefinition.CreateFilePopup
                (
                    onSave: fileName => Create(fileEntry, fileManager, fileName),
                    fileExtension: EntityConstants.FileExtension
                ));
            }));
        }

        private static void Create(FileEntry targetDirectory, IFileManager fileManager, string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name == "." || name == ".." ||
                name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.Contains(Path.DirectorySeparatorChar.ToString()) ||
                name.Contains(Path.AltDirectorySeparatorChar.ToString()))
                return;

            var path = Path.Combine(targetDirectory.Path, name + EntityConstants.FileExtension);

            if (File.Exists(path) || Directory.Exists(path))
            {
                Debug.LogWarning($"A file or directory already exists at '{path}'.");
                return;
            }

            fileManager.Save(Array.Empty<byte>(), path);
        }
    }
    
    internal class EntityIconInstaller : EditorExtensionInstaller<FileExtension, Icon>
    {
        public override void Install(Locator locator, Registrator<FileExtension, Icon> registrator)
        {
            registrator.Register(new FileExtension(EntityConstants.FileExtension), new Icon("GameObject Icon"));
        }
    }

    internal class EntityInspectorInstaller : EditorExtensionInstaller<FileExtension, IInspectorWindow>
    {
        public override void Install(Locator locator, Registrator<FileExtension, IInspectorWindow> registrator)
        {
            var fileManager = locator.Get<IFileManager>();
            var attachmentOwners = new Dictionary<ContentId, HashSet<string>>();
            var contentIds = locator.Get<IMetadataResolver<ContentId>>();

            void RefreshAttachments()
            {
                var owners = new Dictionary<ContentId, HashSet<string>>();
                foreach (var entry in fileManager.Find("*" + EntityConstants.FileExtension))
                {
                    var bytes = fileManager.Load(entry);
                    if (bytes.Length == 0)
                        continue;

                    var ownerPath = Path.GetFullPath(entry.Path);
                    foreach (var segment in EntityFileCodec.Index(bytes).Segments)
                    {
                        if (!owners.TryGetValue(segment.ContentId, out var paths))
                        {
                            paths = new HashSet<string>(StringComparer.Ordinal);
                            owners.Add(segment.ContentId, paths);
                        }

                        paths.Add(ownerPath);
                    }
                }

                attachmentOwners = owners;
            }

            RefreshAttachments();
            locator.Get<IRootDirectoryChangeObserver>().Changed += RefreshAttachments;
            locator.Get<Registrator<StaticSourceIgnore>>()
                .Register(StaticSourceIgnore.ForPredicate((entry, id) => attachmentOwners.ContainsKey(id)));
            locator.Get<Registrator<FileTreeIgnore>>()
                .Register(new FileTreeIgnore(entry => !entry.IsDirectory && attachmentOwners.ContainsKey(contentIds.Resolve(entry))));

            registrator.Register(new FileExtension(EntityConstants.FileExtension), new EntityInspector(
                fileManager, contentIds,
                locator.Get<IRegistrationResolver<FileExtension>>(),
                (id, ownerPath) => attachmentOwners.TryGetValue(id, out var owners) &&
                    (owners.Count > 1 || !owners.Contains(ownerPath)),
                entry => locator.Get<InspectorWrapper>().OpenFile(entry)));
        }
    }

    internal sealed class EntityCompileInstaller : EditorExtensionInstaller<Action>
    {
        public override void Install(Locator locator, Registrator<Action> registrator)
        {
            var slotsSource = new EntitySlotsSourceService(locator.Get<IFileManager>());
            registrator.Register(slotsSource.Build);
        }
    }
}
