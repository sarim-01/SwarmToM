using System.Collections.Generic;
using UnityEngine;

namespace SwarmToM
{
    public class CityDressing : MonoBehaviour
    {
        enum Side { North, East, South, West }

        [Header("Road prefabs")]
        [Tooltip("A straight road segment -- Road_1 or Road_2. Pick ONE and use it for " +
                 "the whole ring; mixing segment types makes the kerb line jump.")]
        [SerializeField] GameObject roadStraightPrefab;

        [Tooltip("A Road_Crossroads_* prefab, placed at each of the four corners where " +
                 "the ring turns.")]
        [SerializeField] GameObject roadCrossroadsPrefab;

        [Header("Building prefabs")]
        [Tooltip("Building prefabs, cycled in list order so no two neighbours along the " +
                 "street are the same model. Assign from " +
                 "Assets/Low Poly Simple Urban City 3D Asset Pack/Prefabs/Buildings.")]
        [SerializeField] List<GameObject> buildingPrefabs = new();

        [Header("Placement")]
        [Tooltip("MUST match SwarmManager.areaSize. Everything here is kept strictly " +
                 "outside this square -- if the two drift apart, dressing starts landing " +
                 "inside the surveyed sectors.")]
        [SerializeField] float areaSize = 100f;

        [Tooltip("Clearance from the survey area edge to the NEAR kerb of the road ring. " +
                 "The ring is then pushed further out as needed so that a whole number " +
                 "of road segments fits between corners -- it is never pulled in.")]
        [SerializeField] float roadRingOffset = 5f;

        [Tooltip("Gap from the far kerb of the road to the front face of the buildings. " +
                 "Buildings are aligned by their FRONT face, not their centre, so a " +
                 "shallow building and a deep one still share one street frontage.")]
        [SerializeField] float buildingSetback = 4f;

        [Tooltip("Target centre-to-centre spacing of buildings along a side. The actual " +
                 "pitch is rounded to divide the side exactly, so gaps stay uniform.")]
        [SerializeField] float buildingSpacing = 14f;

        [Tooltip("Ground height everything is seated at. Matches the scene Plane.")]
        [SerializeField] float groundY = 0f;

        [Header("Building orientation")]
        [Tooltip("Yaw added to every building so its front face looks inward at the " +
                 "street. Set to 180 if the prefabs turn out to front along -Z.")]
        [SerializeField] float buildingYawOffset = 0f;

        [Tooltip("Maximum random yaw wobble, in degrees, applied on top of the inward " +
                 "facing. Kept small on purpose: enough that the row is not robotically " +
                 "identical, not enough to break the street line.")]
        [SerializeField] float buildingYawJitter = 5f;

        [Tooltip("Uniform scale multiplier on top of each prefab's authored scale. " +
                 "Deliberately NOT randomised -- random scale destroys the rhythm of an " +
                 "evenly spaced row.")]
        [SerializeField] float buildingScale = 1f;

        [Header("Determinism")]
        [Tooltip("Same seed = same skyline. A demo you cannot reproduce is one you " +
                 "cannot show twice.")]
        [SerializeField] int randomSeed = 90210;

        readonly List<GameObject> _spawned = new();

        readonly Dictionary<GameObject, Bounds> _footprints = new();

        void Start() => Build();

        void Build()
        {
            if (roadStraightPrefab == null || roadCrossroadsPrefab == null)
            {
                Debug.LogWarning("[CityDressing] Road prefabs are not both assigned; " +
                                 "no street to build.", this);
                return;
            }

            var buildings = new List<GameObject>(buildingPrefabs.Count);
            foreach (var prefab in buildingPrefabs)
                if (prefab != null) buildings.Add(prefab);

            if (!TryGetFootprint(roadStraightPrefab, out var straightBox) ||
                !TryGetFootprint(roadCrossroadsPrefab, out var crossBox))
                return;

            bool straightRunsAlongZ = straightBox.size.z > straightBox.size.x;
            float segmentLength = Mathf.Max(straightBox.size.x, straightBox.size.z);
            float roadWidth = Mathf.Min(straightBox.size.x, straightBox.size.z);
            float straightBaseYaw = straightRunsAlongZ ? 90f : 0f;

            float crossSize = Mathf.Max(crossBox.size.x, crossBox.size.z);

            if (segmentLength <= 0.001f || crossSize <= 0.001f)
            {
                Debug.LogError("[CityDressing] Road prefab bounds came back empty " +
                               $"(segment {segmentLength:F3}, crossroads {crossSize:F3}). " +
                               "Refusing to guess a spacing.", this);
                return;
            }

            float minRadius = areaSize * 0.5f + roadRingOffset + roadWidth * 0.5f;
            float minRun = 2f * minRadius - crossSize;
            int segmentsPerSide = Mathf.Max(1, Mathf.CeilToInt(minRun / segmentLength));
            float straightRun = segmentsPerSide * segmentLength;
            float ringRadius = (straightRun + crossSize) * 0.5f;

            var rng = new System.Random(randomSeed);

            PlaceCorners(crossBox, ringRadius);
            PlaceStraights(straightBox, straightBaseYaw, ringRadius,
                           segmentsPerSide, segmentLength, straightRun);

            int buildingCount = buildings.Count == 0
                ? 0
                : PlaceBuildings(buildings, rng, ringRadius, roadWidth, straightRun);

            if (buildings.Count == 0)
            {
                Debug.LogWarning("[CityDressing] No building prefabs assigned; built the " +
                                 "road ring only.", this);
            }

            Debug.Log($"[CityDressing] Street ring built at radius {ringRadius:F2} " +
                      $"(survey half-extent {areaSize * 0.5f:F1}). " +
                      $"Segment length {segmentLength:F3}, road width {roadWidth:F3}, " +
                      $"crossroads {crossSize:F3} -- all read from prefab bounds. " +
                      $"{segmentsPerSide} segments per side, 4 crossroads, " +
                      $"{buildingCount} buildings (seed {randomSeed}).");
        }

        void PlaceCorners(Bounds crossBox, float ringRadius)
        {
            var corners = new[]
            {
                (pos: new Vector2(ringRadius, ringRadius),   yaw: 0f,   name: "NE"),
                (pos: new Vector2(ringRadius, -ringRadius),  yaw: 90f,  name: "SE"),
                (pos: new Vector2(-ringRadius, -ringRadius), yaw: 180f, name: "SW"),
                (pos: new Vector2(-ringRadius, ringRadius),  yaw: 270f, name: "NW"),
            };

            foreach (var corner in corners)
            {
                Spawn(roadCrossroadsPrefab, crossBox,
                      new Vector3(corner.pos.x, 0f, corner.pos.y), corner.yaw, 1f,
                      $"Road_Crossroads_{corner.name}");
            }
        }

        void PlaceStraights(Bounds straightBox, float baseYaw, float ringRadius,
                            int segmentsPerSide, float segmentLength, float straightRun)
        {
            foreach (Side side in new[] { Side.North, Side.East, Side.South, Side.West })
            {
                Vector3 outward = OutwardNormal(side);
                Vector3 along = AlongAxis(side);

                float sideYaw = baseYaw + (side == Side.East || side == Side.West ? 90f : 0f);

                for (int i = 0; i < segmentsPerSide; i++)
                {
                    float t = -straightRun * 0.5f + (i + 0.5f) * segmentLength;
                    Vector3 centre = outward * ringRadius + along * t;

                    Spawn(roadStraightPrefab, straightBox, centre, sideYaw, 1f,
                          $"Road_{side}_{i}");
                }
            }
        }

        int PlaceBuildings(List<GameObject> buildings, System.Random rng,
                           float ringRadius, float roadWidth, float straightRun)
        {
            float frontage = ringRadius + roadWidth * 0.5f + buildingSetback;

            int perSide = Mathf.Max(1,
                Mathf.RoundToInt(straightRun / Mathf.Max(0.01f, buildingSpacing)));
            float pitch = straightRun / perSide;

            int placed = 0;
            int cycle = 0;

            foreach (Side side in new[] { Side.North, Side.East, Side.South, Side.West })
            {
                Vector3 outward = OutwardNormal(side);
                Vector3 along = AlongAxis(side);

                float facingYaw = InwardFacingYaw(side) + buildingYawOffset;

                for (int i = 0; i < perSide; i++)
                {
                    var prefab = buildings[cycle % buildings.Count];
                    cycle++;

                    if (!TryGetFootprint(prefab, out var box)) continue;

                    float depth = RotatedExtentAlong(box.size, facingYaw, outward) * buildingScale;

                    float t = -straightRun * 0.5f + (i + 0.5f) * pitch;
                    Vector3 centre = outward * (frontage + depth * 0.5f) + along * t;

                    float yaw = facingYaw + NextFloat(rng, -buildingYawJitter, buildingYawJitter);

                    if (Mathf.Max(Mathf.Abs(centre.x), Mathf.Abs(centre.z)) < areaSize * 0.5f)
                    {
                        Debug.LogError($"[CityDressing] Rejected a building that landed " +
                                       $"inside the survey area at {centre}. This is a " +
                                       $"bug in the frontage maths.", this);
                        continue;
                    }

                    Spawn(prefab, box, centre, yaw, buildingScale,
                          $"{prefab.name}_{side}_{i}");
                    placed++;
                }
            }

            return placed;
        }

        void Spawn(GameObject prefab, Bounds localBox, Vector3 footprintCentre,
                   float yaw, float scale, string name)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            Vector3 pivotOffset = rotation *
                new Vector3(localBox.center.x, 0f, localBox.center.z) * scale;

            Vector3 position = new Vector3(
                footprintCentre.x - pivotOffset.x,
                groundY - localBox.min.y * scale,
                footprintCentre.z - pivotOffset.z);

            var instance = Instantiate(prefab, position, rotation, transform);
            instance.name = name;

            instance.transform.localScale = prefab.transform.localScale * scale;

            _spawned.Add(instance);
        }

        bool TryGetFootprint(GameObject prefab, out Bounds box)
        {
            if (_footprints.TryGetValue(prefab, out box)) return true;

            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            bool any = false;

            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;

                var toRoot = prefab.transform.worldToLocalMatrix *
                             filter.transform.localToWorldMatrix;

                var meshBox = mesh.bounds;
                Vector3 centre = toRoot.MultiplyPoint3x4(meshBox.center);

                Vector3 ex = toRoot.MultiplyVector(new Vector3(meshBox.extents.x, 0f, 0f));
                Vector3 ey = toRoot.MultiplyVector(new Vector3(0f, meshBox.extents.y, 0f));
                Vector3 ez = toRoot.MultiplyVector(new Vector3(0f, 0f, meshBox.extents.z));
                var extents = new Vector3(
                    Mathf.Abs(ex.x) + Mathf.Abs(ey.x) + Mathf.Abs(ez.x),
                    Mathf.Abs(ex.y) + Mathf.Abs(ey.y) + Mathf.Abs(ez.y),
                    Mathf.Abs(ex.z) + Mathf.Abs(ey.z) + Mathf.Abs(ez.z));

                var rootBox = new Bounds(centre, extents * 2f);
                if (!any) { box = rootBox; any = true; }
                else box.Encapsulate(rootBox);
            }

            if (!any)
            {
                Debug.LogError($"[CityDressing] Could not read bounds for prefab " +
                               $"'{prefab.name}' -- it has no MeshFilter with a mesh. " +
                               "Skipping it rather than guessing a size.", this);
                box = default;
                return false;
            }

            _footprints[prefab] = box;
            return true;
        }

        static Vector3 OutwardNormal(Side side) => side switch
        {
            Side.North => Vector3.forward,
            Side.East => Vector3.right,
            Side.South => Vector3.back,
            _ => Vector3.left,
        };

        static Vector3 AlongAxis(Side side) => side switch
        {
            Side.North => Vector3.right,
            Side.East => Vector3.back,
            Side.South => Vector3.left,
            _ => Vector3.forward,
        };

        static float InwardFacingYaw(Side side) => side switch
        {
            Side.North => 180f,
            Side.East => 270f,
            Side.South => 0f,
            _ => 90f,
        };

        static float RotatedExtentAlong(Vector3 size, float yaw, Vector3 axis)
        {
            float radians = yaw * Mathf.Deg2Rad;
            float cos = Mathf.Abs(Mathf.Cos(radians));
            float sin = Mathf.Abs(Mathf.Sin(radians));

            float x = size.x * cos + size.z * sin;   // extent along world X
            float z = size.x * sin + size.z * cos;   // extent along world Z

            return Mathf.Abs(axis.x) * x + Mathf.Abs(axis.z) * z;
        }

        static float NextFloat(System.Random rng, float min, float max)
            => min + (float)rng.NextDouble() * (max - min);
    }
}
