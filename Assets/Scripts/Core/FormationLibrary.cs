using System.Collections.Generic;
using UnityEngine;

namespace SwarmToM
{
    public static class FormationLibrary
    {
        public static string NameFor(int count) => count switch
        {
            <= 2 => "pair",
            3 => "triangle",
            4 => "diamond",
            5 => "pentagon",
            6 => "hexagon",
            _ => "grid",
        };

        public static bool IsRing(int count) => count >= 3 && count <= 6;

        public static float Build(int count, float areaSize, float altitude, List<Vector3> into)
        {
            into.Clear();
            count = Mathf.Max(1, count);

            float half = areaSize * 0.5f;

            if (!IsRing(count)) return BuildGrid(count, areaSize, altitude, into);

            float sin = Mathf.Sin(Mathf.PI / count);
            float ringRadius = half * 0.98f / (1f + sin);
            float sectorRadius = ringRadius * sin;

            float startDegrees = count switch
            {
                3 => 90f,    // apex toward +Z
                4 => 90f,    // diamond, not a square standing on its side
                5 => 90f,    // pentagon apex up
                6 => 0f,     // flat-topped hexagon
                _ => 90f,
            };

            for (int i = 0; i < count; i++)
            {
                float theta = Mathf.Deg2Rad * (startDegrees + 360f * i / count);
                into.Add(new Vector3(
                    Mathf.Cos(theta) * ringRadius,
                    altitude,
                    Mathf.Sin(theta) * ringRadius));
            }

            return sectorRadius;
        }

        static float BuildGrid(int count, float areaSize, float altitude, List<Vector3> into)
        {
            int gridSize = Mathf.CeilToInt(Mathf.Sqrt(count));
            float cell = areaSize / gridSize;
            float half = areaSize * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int col = i % gridSize;
                int row = i / gridSize;

                into.Add(new Vector3(
                    -half + cell * (col + 0.5f),
                    altitude,
                    -half + cell * (row + 0.5f)));
            }

            return cell * 0.45f;
        }
    }
}
