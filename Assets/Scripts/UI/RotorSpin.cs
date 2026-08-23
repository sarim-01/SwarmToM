using UnityEngine;

namespace SwarmToM
{
    public class RotorSpin : MonoBehaviour
    {
        [Tooltip("The rotor pivots, each positioned at its disc's geometric centre. " +
                 "Left empty, Awake falls back to discovering them by name.")]
        [SerializeField] Transform[] rotors;

        [Tooltip("Fast enough to read as spinning, slow enough not to strobe into a " +
                 "standstill against the frame rate at normal speed.")]
        [SerializeField] float degreesPerSecond = 900f;

        [Tooltip("Alternate rotors counter-rotate, as they do on a real quadcopter.")]
        [SerializeField] bool alternateDirection = true;

        [Tooltip("Rotor speed-up once the swarm has flagged this drone. Cosmetic " +
                 "emphasis only -- it changes nothing the detectors can see.")]
        [SerializeField] float flaggedSpeedMultiplier = 1.7f;

        DroneAgent _agent;
        SwarmFlagRouter _router;

        void Awake()
        {
            _agent = GetComponent<DroneAgent>();

            if (rotors == null || rotors.Length == 0) rotors = DiscoverRotors();
        }

        Transform[] DiscoverRotors()
        {
            var found = new System.Collections.Generic.List<Transform>();

            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("RotorPivot")) found.Add(t);

            if (found.Count == 0)
                Debug.LogWarning($"[RotorSpin] Drone {name}: no rotor pivots assigned or " +
                                 $"found. Rotors will stay static.", this);

            return found.ToArray();
        }

        void Update()
        {
            if (rotors == null || rotors.Length == 0) return;

            if (_agent != null &&
                (_agent.IsRemoved || _agent.Lifecycle == DroneLifecycle.Offline)) return;

            float speed = degreesPerSecond;

            if (_agent != null && flaggedSpeedMultiplier != 1f)
            {
                if (_router == null) _router = FindObjectOfType<SwarmFlagRouter>();
                if (_router != null && _router.ReportCount(_agent.Id) > 0)
                    speed *= flaggedSpeedMultiplier;
            }

            float step = speed * Time.deltaTime;

            for (int i = 0; i < rotors.Length; i++)
            {
                if (rotors[i] == null) continue;

                float dir = (alternateDirection && (i % 2 == 1)) ? -1f : 1f;
                rotors[i].Rotate(0f, step * dir, 0f, Space.Self);
            }
        }
    }
}
