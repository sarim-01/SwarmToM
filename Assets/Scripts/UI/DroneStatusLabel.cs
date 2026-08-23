using System.Collections;
using UnityEngine;

namespace SwarmToM
{
    public class DroneStatusLabel : MonoBehaviour
    {
        enum LabelState { Offline, Deploying, Surveying, DualCoverage, Hijacked }

        [Header("Placement")]
        [Tooltip("Height of the label above the drone.")]
        [SerializeField] float height = 4.1f;

        [Tooltip("Vertical gap between the id line and the state line, in local units.")]
        [SerializeField] float lineSpacing = 1.1f;

        [Header("Type")]
        [Tooltip("Rasterisation size. Large with a small characterSize is what keeps " +
                 "legacy TextMesh crisp instead of blocky at this camera distance.")]
        [SerializeField] int fontSize = 72;

        [Tooltip("World size per character. THIS is the knob to turn if labels are too " +
                 "big or too small on screen, not fontSize.")]
        [SerializeField] float characterSize = 0.2f;

        [Header("Colours")]
        [Tooltip("The 'Drone N' line. Deliberately neutral at all times, so colour on " +
                 "this label only ever means something has happened.")]
        [SerializeField] Color idColor = new Color(0.88f, 0.91f, 0.97f, 1f);

        [Tooltip("Normal state word.")]
        [SerializeField] Color surveyingColor = new Color(0.82f, 0.86f, 0.92f, 1f);

        [Tooltip("Strong red for danger. Note this is NOT the drone's flagged body " +
                 "colour, which is white by design -- see DroneAgent.flaggedColor.")]
        [SerializeField] Color hijackedColor = new Color(1f, 0.17f, 0.17f, 1f);

        [Tooltip("Amber for a drone carrying extra load. Must not be red and must not " +
                 "be the flagged white, or a viewer reads two drones as compromised.")]
        [SerializeField] Color dualCoverageColor = new Color(1f, 0.65f, 0.05f, 1f);

        [Tooltip("Parked in the hangar. Deliberately dim and desaturated -- an offline " +
                 "drone is the one state on this label that means 'nothing is happening " +
                 "here', and it must not draw the eye the way the alert states do.")]
        [SerializeField] Color offlineColor = new Color(0.48f, 0.53f, 0.60f, 1f);

        [Tooltip("In transit from the hangar to its sector. Brighter than parked " +
                 "because something IS happening, but pointedly not an alert colour -- " +
                 "a launch is routine.")]
        [SerializeField] Color deployingColor = new Color(0.42f, 0.95f, 0.60f, 1f);

        [Header("Wording")]
        [SerializeField] string offlineText = "In Hangar";
        [SerializeField] string deployingText = "Deploying";
        [SerializeField] string surveyingText = "Surveying";
        [SerializeField] string hijackedText = "HIJACKED";
        [SerializeField] string dualCoverageText = "Covering 2 Sectors";

        [Header("Startup")]
        [Tooltip("How long to wait for the router and responder to appear before " +
                 "giving up on live updates.")]
        [SerializeField] float wireUpTimeout = 5f;

        DroneAgent _agent;
        Transform _holder;
        TextMesh _idText;
        TextMesh _stateText;
        Camera _camera;

        LabelState _state = LabelState.Offline;

        SwarmFlagRouter _router;
        SwarmResponseController _responder;
        System.Action<int, int, float> _flagHandler;
        System.Action<int, int, string, string> _responseHandler;

        System.Action<DroneLifecycle> _lifecycleHandler;

        void Awake()
        {
            _agent = GetComponent<DroneAgent>();
            BuildLabel();

            if (_agent != null)
            {
                _lifecycleHandler = state =>
                {
                    if (state == DroneLifecycle.Deploying) Promote(LabelState.Deploying);
                    else if (state == DroneLifecycle.Online) Promote(LabelState.Surveying);
                };
                _agent.LifecycleChanged += _lifecycleHandler;
            }
        }

        void Start()
        {
            _camera = Camera.main;

            if (_agent != null && _agent.IsOnline) Promote(LabelState.Surveying);
            if (_agent != null && _agent.HasDualCoverage) Promote(LabelState.DualCoverage);
            if (SwarmResponseController.IsIsolated(DroneId)) Promote(LabelState.Hijacked);

            Refresh();
            StartCoroutine(WireUpWhenReady());
        }

        void OnDisable()
        {
            if (_router != null && _flagHandler != null)
                _router.DroneFlaggedBySwarm -= _flagHandler;

            if (_responder != null && _responseHandler != null)
                _responder.RespondedToFlag -= _responseHandler;

            if (_agent != null && _lifecycleHandler != null)
                _agent.LifecycleChanged -= _lifecycleHandler;

            _flagHandler = null;
            _responseHandler = null;
            _lifecycleHandler = null;
        }

        int DroneId => _agent != null ? _agent.Id : -1;

        void BuildLabel()
        {
            var font = UiFont.Resolve();

            var holder = new GameObject("StatusLabel");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, height, 0f);
            _holder = holder.transform;

            _idText = BuildLine(font, "id", new Vector3(0f, lineSpacing * 0.5f, 0f), idColor);
            _stateText = BuildLine(font, "state", new Vector3(0f, -lineSpacing * 0.5f, 0f), surveyingColor);
        }

        TextMesh BuildLine(Font font, string name, Vector3 localPosition, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_holder, false);
            go.transform.localPosition = localPosition;

            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = fontSize;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && font != null) renderer.sharedMaterial = font.material;

            return text;
        }

        IEnumerator WireUpWhenReady()
        {
            float deadline = Time.time + wireUpTimeout;

            while (_router == null || _responder == null)
            {
                if (_router == null) _router = FindObjectOfType<SwarmFlagRouter>();
                if (_responder == null) _responder = FindObjectOfType<SwarmResponseController>();

                if (_router != null && _responder != null) break;

                if (Time.time > deadline)
                {
                    Debug.LogWarning($"[StatusLabel] Drone {DroneId}: no " +
                                     $"{(_router == null ? "SwarmFlagRouter" : "SwarmResponseController")} " +
                                     $"found before the timeout; this label will not " +
                                     $"react to detections.", this);
                    yield break;
                }
                yield return null;
            }

            _flagHandler = (flaggedId, reporterId, score) =>
            {
                if (flaggedId == DroneId) Promote(LabelState.Hijacked);
            };
            _router.DroneFlaggedBySwarm += _flagHandler;

            _responseHandler = (isolatedId, coveringId, reassignedLabel, ownLabel) =>
            {
                if (coveringId == DroneId) Promote(LabelState.DualCoverage);
            };
            _responder.RespondedToFlag += _responseHandler;
        }

        void Promote(LabelState candidate)
        {
            if (candidate <= _state) return;

            _state = candidate;
            Refresh();
        }

        void Refresh()
        {
            if (_idText == null || _stateText == null) return;

            _idText.text = $"Drone {DroneId}";
            _idText.color = idColor;

            switch (_state)
            {
                case LabelState.Hijacked:
                    _stateText.text = hijackedText;
                    _stateText.color = hijackedColor;
                    break;

                case LabelState.DualCoverage:
                    _stateText.text = dualCoverageText;
                    _stateText.color = dualCoverageColor;
                    break;

                case LabelState.Deploying:
                    _stateText.text = deployingText;
                    _stateText.color = deployingColor;
                    break;

                case LabelState.Offline:
                    _stateText.text = offlineText;
                    _stateText.color = offlineColor;
                    break;

                default:
                    _stateText.text = surveyingText;
                    _stateText.color = surveyingColor;
                    break;
            }
        }

        void LateUpdate()
        {
            if (_holder == null) return;

            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null) return;
            }

            _holder.rotation = _camera.transform.rotation;
        }
    }
}
