using System;
using UnityEngine;

namespace SRMultiplayer
{
    public static class Utils
    {
        /// <summary>
        /// Sets what layer the given item is at
        /// </summary>
        public static void SetLayer(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayer(child.gameObject, layer);
            }
        }
        /// <summary>
        /// Check to see if the provided values are close enough to be the same
        /// </summary>
        public static bool CloseEnoughForMe(float value1, float value2, float acceptableDifference)
        {
            return Mathf.Abs(value1 - value2) <= acceptableDifference;
        }

        private static System.Random m_Random = new System.Random();

        /// <summary>
        /// Gets a new random actor id for netowork actors
        /// </summary>
        /// <returns>Random integer between in Min and int max that is not in the current sessions of NetworkActors</returns>
        public static int GetRandomActorID()
        {
            int id = m_Random.Next(int.MinValue, int.MaxValue);
            while (Globals.Actors.ContainsKey(id))
            {
                id = m_Random.Next(int.MinValue, int.MaxValue);
            }
            return id;
        }

        static readonly string[] SizeSuffixes = { "bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB" };
        const long byteConversion = 1000;
        /// <summary>
        /// Takes a count of bytes and turns it into a human readable version
        /// </summary>
        /// <param name="value">Count of Bytes as a long</param>
        /// <returns>String statement of the bytes </returns>
        public static string GetHumanReadableFileSize(long value)
        {
            if (value < 0) { return "-" + GetHumanReadableFileSize(-value); }
            if (value == 0) { return "0.0 bytes"; }

            int mag = (int)Math.Log(value, byteConversion);
            double adjustedSize = (value / Math.Pow(1000, mag));

            return string.Format("{0:n2} {1}", adjustedSize, SizeSuffixes[mag]);
        }
    }
}
