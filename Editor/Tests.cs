using UnityEngine;
using UnityEngine.UIElements;

namespace CMS.Editor
{
    public class TestDefinition : DefinitionBase
    {
        [Min(0)] public float Speed;
        [Range(32, 128)] public int TickRate;

        [Header("Curve")] [TypeSelector(typeof(VisualElement))]
        public string Type;

        public AnimationCurve AnimationCurve;
    }
}