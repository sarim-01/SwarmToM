using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SwarmToM
{
    public class SectorVisualiser : MonoBehaviour
    {
        [Header("Ring geometry")]
        [SerializeField] int segments = 72;
        [Tooltip("Height above the plane. Just enough to avoid z-fighting with it.")]
        [SerializeField] float ringHeight = 0.05f;
        [SerializeField] float lineWidth = 0.35f;

        [Header("Ring colour")]
        [Tooltip("Alpha applied to the owning drone's hue.")]
        [SerializeField, Range(0f, 1f)] float ringAlpha = 0.3f;
        [Tooltip("Unlit transparent material, e.g. Assets/Materials/SectorRingMat. " +
                 "Falls back to Sprites/Default if left empty.")]
        [SerializeField] Material ringMaterial;

        [Header("Startup")]
        [Tooltip("How long to wait for SwarmManager to finish spawning before giving up.")]
        [SerializeField] float spawnWaitTimeout = 5f;

        readonly List<LineRenderer> _rings = new();
        Vector3[] _points;

        void Start() => StartCoroutine(BuildWhenSwarmReady());

        IEnumerator BuildWhenSwarmReady()
        {
            float deadline = Time.time + spawnWaitTimeout;

            while (SwarmManager.Instance == null || SwarmManager.Instance.Drones.Count == 0)
            {
                if (Time.time > deadline)
                {
                    Debug.LogWarning("[SectorVisualiser] No swarm appeared before the " +
                                     "timeout; no sector rings drawn.", this);
                    yield break;
                }
                yield return null;
            }

            BuildRings();
        }

        void BuildRings()
        {
            var manager = SwarmManager.Instance;

            if (ringMaterial == null)
            {
                var fallback = Shader.Find("Sprites/Default");
                if (fallback == null)
                {
                    Debug.LogError("[SectorVisualiser] No ring material and no " +
                                   "Sprites/Default shader to fall back on.", this);
                    return;
                }
                ringMaterial = new Material(fallback) { name = "SectorRingMat (runtime)" };
            }

            int count = Mathf.Max(3, segments);
            if (_points == null || _points.Length != count) _points = new Vector3[count];

            foreach (var kvp in manager.Drones)
            {
                var agent = kvp.Value;
                if (agent == null) continue;

                SubGoal claimed = manager.ResolveSubGoal(agent.ClaimedSubGoalLabel);
                if (claimed.SectorRadius <= 0f) continue;

                _rings.Add(BuildRing(kvp.Key, claimed, agent.Hue, count));
            }

            Debug.Log($"[SectorVisualiser] Drew {_rings.Count} sector rings.");
        }

        LineRenderer BuildRing(int droneId, SubGoal goal, Color hue, int count)
        {
            var go = new GameObject($"Sector_{droneId}");
            go.transform.SetParent(transform, false);

            go.transform.SetPositionAndRotation(
                new Vector3(goal.SectorCenter.x, ringHeight, goal.SectorCenter.z),
                Quaternion.Euler(-90f, 0f, 0f));

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.alignment = LineAlignment.TransformZ;
            line.positionCount = count;
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = ringMaterial;

            Color tinted = new Color(hue.r, hue.g, hue.b, ringAlpha);
            line.startColor = tinted;
            line.endColor = tinted;

            for (int i = 0; i < count; i++)
            {
                float theta = (i / (float)count) * Mathf.PI * 2f;
                _points[i] = new Vector3(
                    Mathf.Cos(theta) * goal.SectorRadius,
                    Mathf.Sin(theta) * goal.SectorRadius,
                    0f);
            }
            line.SetPositions(_points);

            return line;
        }
    }
}
