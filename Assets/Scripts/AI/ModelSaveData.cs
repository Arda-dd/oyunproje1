using System;
using System.Collections.Generic;

namespace Game.AI
{
    /// <summary>
    /// Serializable snapshot of an agent. Plain public fields so that UnityEngine.JsonUtility
    /// can (de)serialize it, while this assembly itself stays free of UnityEngine.
    /// Weights are stored as base64 of the raw float bytes: bit-exact round trip and compact.
    /// </summary>
    [Serializable]
    public sealed class ModelSaveData
    {
        public int formatVersion = 1;
        public string mode = "";
        public int[] layerSizes = new int[0];
        public string weightsBase64 = "";
        public float epsilon;
        public int roundsPlayed;
        public long trainSteps;
        public List<RoundRecord> history = new List<RoundRecord>();
    }

    [Serializable]
    public sealed class RoundRecord
    {
        public int round;
        public bool aiWon;
        public bool draw;
        public int aiScore;
        public int playerScore;
        public float epsilon;
    }

    public static class WeightCodec
    {
        public static string Encode(float[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            var bytes = new byte[values.Length * sizeof(float)];
            Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
            if (!BitConverter.IsLittleEndian) SwapEndianness(bytes);
            return Convert.ToBase64String(bytes);
        }

        public static float[] Decode(string base64)
        {
            if (base64 == null) throw new ArgumentNullException(nameof(base64));
            byte[] bytes = Convert.FromBase64String(base64);
            if (bytes.Length % sizeof(float) != 0) throw new FormatException("Weight data length is not a multiple of 4.");
            if (!BitConverter.IsLittleEndian) SwapEndianness(bytes);
            var values = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
            return values;
        }

        private static void SwapEndianness(byte[] bytes)
        {
            for (int i = 0; i < bytes.Length; i += 4)
            {
                (bytes[i], bytes[i + 3]) = (bytes[i + 3], bytes[i]);
                (bytes[i + 1], bytes[i + 2]) = (bytes[i + 2], bytes[i + 1]);
            }
        }
    }
}
