#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace CMS.Editor
{
    internal static class CompilerBootstrap
    {
        public static void Build(Locator locator)
        {
            var metadataPipeline = locator.Get<MetadataGenerationPipeline>();
            metadataPipeline.BuildStaticSource();

            foreach (var onCompile in locator.Get<Registrator<Action>>().GetInstances())
                onCompile();

            var unregisteredFileCompiler = new UnregisteredFileCompiler(
                CmsConstants.CompileRoot,
                locator.Get<IMetadataResolver<ContentId>>(),
                locator.Get<IReaderIdService>(),
                locator.Get<IRegistrationResolver<FileExtension>>());

            var pipeline = new ContentCompilePipeline(
                unregisteredFileCompiler,
                locator.Get<IRegistrationResolver<ICustomContentCompiler>>(),
                metadataPipeline);

            locator.Register(pipeline);
            pipeline.Build();

            AssetDatabase.Refresh();
            Debug.Log("Successfully compiled CMS content");
        }
    }
}
#endif
