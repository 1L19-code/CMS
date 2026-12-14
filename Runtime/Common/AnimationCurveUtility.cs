using System;
using System.IO;
using UnityEngine;

namespace CMS
{
    public static class AnimationCurveUtility
    {
        private const int HeaderSize = 3 * sizeof(int);
        private const int KeySize = 6 * sizeof(float) + sizeof(int);

        public static byte[] Serialize(AnimationCurve curve)
        {
            if (curve == null)
            {
                throw new ArgumentNullException(nameof(curve));
            }

            var keys = curve.keys;
            
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            writer.Write(keys.Length);
            writer.Write((int)curve.preWrapMode);
            writer.Write((int)curve.postWrapMode);

            foreach (var key in keys)
            {
                writer.Write(key.time);
                writer.Write(key.value);
                writer.Write(key.inTangent);
                writer.Write(key.outTangent);
                writer.Write(key.inWeight);
                writer.Write(key.outWeight);
                writer.Write((int)key.weightedMode);
            }

            return stream.ToArray();
        }
        
        public static AnimationCurve Deserialize(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (bytes.Length < HeaderSize)
            {
                throw new InvalidDataException("The animation curve header is incomplete.");
            }

            using var stream = new MemoryStream(bytes, false);
            using var reader = new BinaryReader(stream);

            var keyCount = reader.ReadInt32();
            
            if (keyCount < 0 || bytes.Length != HeaderSize + (long)keyCount * KeySize)
            {
                throw new InvalidDataException("The animation curve data length does not match its key count.");
            }

            var preWrapMode = (WrapMode)reader.ReadInt32();
            var postWrapMode = (WrapMode)reader.ReadInt32();
            var keys = new Keyframe[keyCount];

            for (var i = 0; i < keys.Length; i++)
            {
                var time = reader.ReadSingle();
                var value = reader.ReadSingle();
                var inTangent = reader.ReadSingle();
                var outTangent = reader.ReadSingle();
                var inWeight = reader.ReadSingle();
                var outWeight = reader.ReadSingle();
                keys[i] = new Keyframe(time, value, inTangent, outTangent, inWeight, outWeight)
                {
                    weightedMode = (WeightedMode)reader.ReadInt32()
                };
            }

            return new AnimationCurve(keys)
            {
                preWrapMode = preWrapMode,
                postWrapMode = postWrapMode
            };
        }
    }
}
