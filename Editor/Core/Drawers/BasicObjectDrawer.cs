#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CMS.Editor
{
    public class BasicObjectDrawer : VisualElement
    {
        private object _instance;
        public event Action Changed;

        public void Draw(Type type, object instance = null)
        {
            style.marginLeft = 20f;
            
            Clear();
            _instance = type == null ? null : instance ?? Activator.CreateInstance(type);
            
            if (_instance != null)
            {
                CreateFields(_instance, this, () => Changed?.Invoke());
            }
        }

        public bool TryGet(out object obj)
        {
            obj = _instance;
            return obj != null;
        }

        private static void CreateFields(object instance, VisualElement root, Action changed)
        {
            foreach (var field in instance.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (field.IsNotSerialized || (field.IsInitOnly && !instance.GetType().IsValueType))
                {
                    continue;
                }

                var type = field.FieldType;
                var value = field.GetValue(instance);

                if (value == null && type != typeof(string))
                {
                    value = Activator.CreateInstance(type);
                    field.SetValue(instance, value);
                }

                var selectedType = field.GetCustomAttribute<TypeSelectorAttribute>()?.RootType;
                var range = field.GetCustomAttribute<RangeAttribute>();
                var min = field.GetCustomAttribute<MinAttribute>();
                var container = new VisualElement();

                foreach (var attribute in field.GetCustomAttributes<PropertyAttribute>().OrderBy(attribute => attribute.order))
                {
                    switch (attribute)
                    {
                        case HeaderAttribute header:
                            container.Add(new Label(header.header) { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                            break;
                        case SpaceAttribute space:
                            container.Add(new VisualElement { style = { height = space.height, flexShrink = 0 } });
                            break;
                    }
                }
                
                container.Add(new Label(field.Name));
                container.Add(CreateValue(type, value, updated =>
                {
                    field.SetValue(instance, updated);
                    changed();
                }, selectedType, range, min));

                root.Add(container);
            }
        }

        internal static VisualElement CreateValue
        (Type type, object value, Action<object> changed, Type selectedType = null,
            RangeAttribute range = null, MinAttribute min = null)
        {
            if (type == typeof(AnimationCurve))
            {
                var field = new CurveField { value = (AnimationCurve)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));

                return field;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                return new ListDrawer(type.GetGenericArguments()[0], (IList)value, selectedType, () => changed(value));
            }

            if (type.IsEnum)
            {
                var field = new EnumField((Enum)value);
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(string) && selectedType != null)
            {
                var field = new TypeSelectorDrawer(selectedType);
                field.SetValueWithoutNotify((string)value ?? string.Empty);
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(string))
            {
                var field = new TextField { value = (string)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(int))
            {
                if (range == null)
                {
                    return CreateNumericField(new IntegerField(), (int)value,
                        min == null ? null : (int?)min.min, changed);
                }

                var slider = new SliderInt((int)range.min, (int)range.max) { value = (int)value, showInputField = true };
                slider.RegisterValueChangedCallback(evt => changed(evt.newValue));
                return slider;

            }

            if (type == typeof(float))
            {
                if (range == null)
                {
                    return CreateNumericField(new FloatField(), (float)value, min?.min, changed);
                }

                var slider = new Slider(range.min, range.max) { value = (float)value, showInputField = true };
                slider.RegisterValueChangedCallback(evt => changed(evt.newValue));
                return slider;

            }

            if (type == typeof(double))
            {
                var field = new DoubleField { value = (double)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(long))
            {
                var field = new LongField { value = (long)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(bool))
            {
                var field = new Toggle { value = (bool)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            if (type == typeof(AnimationCurve))
            {
                var field = new CurveField { value = (AnimationCurve)value };
                field.RegisterValueChangedCallback(evt => changed(evt.newValue));
                
                return field;
            }

            var drawer = new BasicObjectDrawer();
            drawer.Draw(type, value);
            drawer.Changed += () =>
            {
                drawer.TryGet(out var updated);
                changed(updated);
            };
            return drawer;
        }

        private static VisualElement CreateNumericField<T>(BaseField<T> field, T value, T? minimum, Action<object> changed)
            where T : struct, IComparable<T>
        {
            field.value = value;
            field.RegisterValueChangedCallback(evt =>
            {
                if (minimum.HasValue && evt.newValue.CompareTo(minimum.Value) < 0)
                {
                    field.SetValueWithoutNotify(minimum.Value);
                    changed(minimum.Value);
                    return;
                }

                changed(evt.newValue);
            });
            return field;
        }
    }
}
#endif
