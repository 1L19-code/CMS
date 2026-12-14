using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CMS.Editor
{
    internal class DefinitionEditor : IInspectorWindow
    {
        private const string StylePath = "Packages/com.ilya.cms/Editor/src/InspectorBasicStyle.uss";

        private readonly IFileManager _fileManager;
        private readonly DefinitionsNamesMap _definitionsNamesMap;

        public DefinitionEditor(IFileManager fileManager, DefinitionsNamesMap definitionsNamesMap)
        {
            _fileManager = fileManager;
            _definitionsNamesMap = definitionsNamesMap;
        }

        public ReaderId ReaderId => DefinitionConstants.ReaderId;

        public VisualElement GetWindow(FileEntry fileEntry)
        {
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            var root = new VisualElement();
            root.styleSheets.Add(style);
            root.AddToClassList("InspectorRoot");

            var json = _fileManager.LoadUtf8(fileEntry);
            var fileData = JsonUtility.FromJson<DefinitionFileData>(json);

            if (fileData == null)
            {
                throw new FileNotFoundException("Definition file not found", fileEntry.Path);
            }

            var field = new DropdownField
            {
                name = "ChooseDefinition",
                choices = new List<string>(_definitionsNamesMap.GetFriendlyNames()),
            };

            var drawer = new BasicObjectDrawer();

            if (fileData.DefinitionType != null)
            {
                var type = Type.GetType(fileData.DefinitionType);

                if (type != null)
                {
                    field.value = type.Name;

                    object instance = null;

                    if (!string.IsNullOrEmpty(fileData.Data))
                    {
                        instance = JsonUtility.FromJson(fileData.Data, type);
                    }

                    if (instance != null)
                    {
                        instance = DeserializeManualData(fileData.ManualData, instance);
                    }

                    drawer.Draw(type, instance);
                }
            }

            field.RegisterValueChangedCallback(evt =>
            {
                var typeName = _definitionsNamesMap.ConvertToAssemblyQualifiedName(evt.newValue);
                fileData.DefinitionType = typeName;
                var type = Type.GetType(typeName);

                drawer.Draw(type);
            });

            var saveButton = new Button(() =>
            {
                if (!drawer.TryGet(out var obj))
                {
                    return;
                }

                var objJson = JsonUtility.ToJson(obj, prettyPrint: true);
                fileData.Data = objJson;
                fileData.ManualData = SerializeManualData(obj);
                json = JsonUtility.ToJson(fileData, prettyPrint: true);
                _fileManager.Save(data: Encoding.UTF8.GetBytes(json), fileEntry.Path);
            })
            {
                text = "Save",
                style =
                {
                    width = new StyleLength(50f),
                    marginTop = 20f
                }
            };

            var scrollView = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto,
            };

            scrollView.Add(drawer);
            root.Add(new Label("DefinitionType"));
            root.Add(field);
            root.Add(new VisualElement
            {
                name = "Line",
                style =
                {
                    width = Length.Percent(100f),
                    height = 1f,
                    backgroundColor = new Color(0.39f, 0.39f, 0.39f, 1),
                    marginTop = 10,
                    marginBottom = 20,
                }
            });
            root.Add(scrollView);
            root.Add(saveButton);

            return root;
        }

        private static string SerializeManualData(object instance)
        {
            var section = new StringBuilder();

            foreach (var field in instance.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!IsCurveField(field) || field.GetValue(instance) is not AnimationCurve curve)
                {
                    continue;
                }

                section.Append(nameof(AnimationCurve))
                    .Append('\t')
                    .Append(field.Name)
                    .Append('\n');
                section.Append
                (
                    Convert.ToBase64String
                    (
                        inArray: AnimationCurveUtility.Serialize(curve)
                    )
                ).Append('\n');
            }

            return section.ToString();
        }

        private static object DeserializeManualData(string section, object instance)
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            if (string.IsNullOrEmpty(section))
            {
                return instance;
            }

            using var reader = new StringReader(section);
            var type = instance.GetType();

            while (reader.ReadLine() is { } header)
            {
                var separator = header.IndexOf('\t');
                var body = reader.ReadLine();

                if (separator < 1 || separator == header.Length - 1 || string.IsNullOrEmpty(body))
                {
                    throw new InvalidDataException("Incomplete manual definition segment.");
                }

                var fieldType = header[..separator];
                var fieldName = header[(separator + 1)..];

                switch (fieldType)
                {
                    case nameof(AnimationCurve):
                    {
                        var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);

                        if (field != null && IsCurveField(field))
                        {
                            var bytes = Convert.FromBase64String(body);
                            field.SetValue(instance, AnimationCurveUtility.Deserialize(bytes));
                        }

                        break;
                    }
                }
            }

            return instance;
        }

        private static bool IsCurveField(FieldInfo field)
        {
            return field.FieldType == typeof(AnimationCurve) && !field.IsInitOnly && !field.IsNotSerialized;
        }
    }
}