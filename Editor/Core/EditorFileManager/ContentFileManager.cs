using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CMS.Editor
{
    public class ContentFileManager : IFileManager, IRootDirectoryChangeObserver
    {
        private readonly IRegistrationResolver<FileExtension> _metadataExtensions;

        public ContentFileManager()
        {
        }

        internal ContentFileManager(IRegistrationResolver<FileExtension> metadataExtensions)
        {
            _metadataExtensions = metadataExtensions;
        }

        public event Action Changed;

        public void Save(byte[] data, string relativePath)
        {
            RawFileManager.Save(data, relativePath);
            Changed?.Invoke();
        }

        public byte[] Load(string relativePath)
        {
            return RawFileManager.Load(relativePath);
        }

        public string LoadUtf8(string relativePath)
        {
            return Encoding.UTF8.GetString(Load(relativePath));
        }

        public void Delete(string relativePath)
        {
            var path = Path.GetFullPath(relativePath);

            if (string.IsNullOrEmpty(path))
            {
                throw new System.ArgumentNullException(relativePath);
            }

            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                var meta = GetAllMetaFilesPaths(path);

                File.Delete(path);

                foreach (var metaEntry in meta)
                {
                    File.Delete(metaEntry);
                }
            }

            Changed?.Invoke();
        }

        public void Move(string sourcePath, string destPath)
        {
            var allMetaFilePaths = GetAllMetaFilesPaths(sourcePath);

            RawFileManager.Move(sourcePath, destPath);

            foreach (var meta in allMetaFilePaths)
            {
                var destinationDirectory = Directory.Exists(destPath) ? destPath : Path.GetDirectoryName(destPath);

                RawFileManager.Move(meta, destinationDirectory);
            }

            Changed?.Invoke();
        }

        public FileEntry Rename(FileEntry entry, string newName)
        {
            if (entry.IsDirectory)
                throw new ArgumentException("Select a file to rename.", nameof(entry));

            if (string.IsNullOrWhiteSpace(newName) || newName == "." || newName == ".." ||
                newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("Enter a valid file name.", nameof(newName));

            var sourcePath = Path.GetFullPath(entry.Path);
            var directory = Path.GetDirectoryName(sourcePath);
            var destinationPath = Path.Combine(directory, newName + Path.GetExtension(sourcePath));
            if (string.Equals(sourcePath, destinationPath, StringComparison.Ordinal))
                return entry;

            var extensions = new[]
            {
                new FileExtension(CmsConstants.ContentIdFileExtension),
                new FileExtension(CmsConstants.ReaderIdFileExtension)
            }.Concat(_metadataExtensions?.GetInstances() ?? Array.Empty<FileExtension>()).Distinct();
            var paths = new List<(string Source, string Destination)> { (sourcePath, destinationPath) };
            foreach (var extension in extensions)
            {
                paths.Add((MetadataFileUtility.GetPath(sourcePath, extension),
                    MetadataFileUtility.GetPath(destinationPath, extension)));
            }

            // Use the stored spelling to distinguish case-only renames from a separate destination file.
            var existingNames = Directory.EnumerateFileSystemEntries(directory)
                .Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
            foreach (var (source, destination) in paths)
            {
                var sameFileWithDifferentCase = File.Exists(source) &&
                    string.Equals(source, destination, StringComparison.OrdinalIgnoreCase) &&
                    !existingNames.Contains(Path.GetFileName(destination));
                if (!sameFileWithDifferentCase && (File.Exists(destination) || Directory.Exists(destination)))
                    throw new IOException($"'{Path.GetFileName(destination)}' already exists.");
            }

            var moves = paths.Where(path => path.Source == sourcePath || File.Exists(path.Source)).ToArray();
            var movedCount = 0;
            try
            {
                for (; movedCount < moves.Length; movedCount++)
                    File.Move(moves[movedCount].Source, moves[movedCount].Destination);
            }
            catch
            {
                for (var i = movedCount - 1; i >= 0; i--)
                    File.Move(moves[i].Destination, moves[i].Source);
                throw;
            }

            Changed?.Invoke();
            return new FileEntry(destinationPath, isDirectory: false);
        }

        public void TryCreateDirectory(string relativePath)
        {
            if (Directory.Exists(relativePath))
                return;

            var path = Path.GetFullPath(relativePath);
            Directory.CreateDirectory(path);

            Changed?.Invoke();
        }

        public void Save(byte[] data, FileEntry entry)
        {
            Save(data, entry.Path);
        }

        public byte[] Load(FileEntry entry)
        {
            return Load(entry.Path);
        }

        public string LoadUtf8(FileEntry entry)
        {
            return LoadUtf8(entry.Path);
        }

        public void Delete(FileEntry entry)
        {
            Delete(entry.Path);
        }

        public FileEntry[] Find(string searchPattern)
        {
            var fileEnumerable =
                Directory.EnumerateFiles(CmsConstants.PreCompilePath, searchPattern, SearchOption.AllDirectories);
            
            return fileEnumerable.Select(path => new FileEntry(path, Directory.Exists(path))).ToArray();
        }

        private static string[] GetAllMetaFilesPaths(string filePath)
        {
            var name = Path.GetFileName(filePath);
            var nameWithoutExtensions = name.Split('.').First();
            var directory = Path.GetDirectoryName(filePath);

            var entries =
                RawFileManager.GetEntriesInDirectory(directory, $"*{nameWithoutExtensions}.*");

            return entries
                .Where(entry => !entry.IsDirectory)
                .Where(entry => Path.GetFileName(entry.Path) != name)
                .Select(entry => entry.Path)
                .ToArray();
        }
    }
}
