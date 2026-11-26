using System.Collections.Generic;
using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>A light source that shows up in the fake wet-asphalt reflections.</summary>
    public class NeonLight
    {
        public Vector3 Position;
        public Color Color;
        public float Intensity;
        public float Width;
        public bool Active = true;
        /// <summary>Optional moving anchor (cop sirens); Position is then a local offset.</summary>
        public Transform Follow;

        public bool TryGetWorldPosition(out Vector3 world)
        {
            if (Follow == null)
            {
                world = Position;
                return true;
            }
            world = Follow.TransformPoint(Position);
            return Follow.gameObject.activeInHierarchy;
        }
    }

    /// <summary>Registry of all reflection lights in the current world.</summary>
    public static class NeonLights
    {
        static readonly List<NeonLight> _all = new List<NeonLight>(256);

        public static List<NeonLight> All { get { return _all; } }

        public static NeonLight Add(Vector3 position, Color color, float intensity, float width)
        {
            NeonLight l = new NeonLight { Position = position, Color = color, Intensity = intensity, Width = width };
            _all.Add(l);
            return l;
        }

        public static NeonLight AddFollow(Transform follow, Vector3 localOffset, Color color, float intensity, float width)
        {
            NeonLight l = Add(localOffset, color, intensity, width);
            l.Follow = follow;
            return l;
        }

        public static void Remove(NeonLight light)
        {
            _all.Remove(light);
        }

        public static void Clear()
        {
            _all.Clear();
        }
    }
}
