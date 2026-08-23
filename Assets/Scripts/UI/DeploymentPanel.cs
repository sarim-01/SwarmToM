using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SwarmToM
{
    public class DeploymentPanel : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] float panelWidth = 400f;
        [SerializeField] Vector2 margin = new Vector2(24f, 24f);
        [SerializeField] int titleFontSize = 22;
        [SerializeField] int fontSize = 18;
        [SerializeField] float rowHeight = 34f;
        [SerializeField] float spacing = 6f;
        [SerializeField] RectOffset padding;

        [Tooltip("Above AlertPanel's 500, so an opened dropdown is never drawn behind " +
                 "the event log.")]
        [SerializeField] int sortingOrder = 600;

        [Header("Colours")]
        [Tooltip("Green, and deliberately neither the commander's blue nor the " +
                 "adversary's violet -- launching the swarm is neither a response to an " +
                 "attack nor part of one, and colouring it as either would misread the " +
                 "timeline.")]
        [SerializeField] Color panelBackground = new Color(0.03f, 0.10f, 0.06f, 0.94f);
        [SerializeField] Color titleColor = new Color(0.42f, 0.95f, 0.60f, 1f);
        [SerializeField] Color bodyColor = new Color(0.83f, 0.93f, 0.86f, 1f);
        [SerializeField] Color controlBackground = new Color(0.09f, 0.19f, 0.13f, 1f);
        [SerializeField] Color itemBackground = new Color(0.06f, 0.14f, 0.09f, 1f);
        [SerializeField] Color launchBackground = new Color(0.14f, 0.48f, 0.28f, 1f);
        [SerializeField] Color launchLabelColor = Color.white;
        [SerializeField] Color refusedColor = new Color(1f, 0.55f, 0.35f, 1f);

        [Header("Wording")]
        [SerializeField] string titleText = "DEPLOYMENT";
        [SerializeField] string launchText = "LAUNCH SWARM";

        [Header("Startup")]
        [SerializeField] float wireUpTimeout = 5f;

        Font _font;
        RectTransform _panel;
        Dropdown _countDropdown;
        Button _launchButton;
        Text _statusText;

        SwarmManager _manager;

        readonly List<int> _counts = new();

        readonly List<int> _onlineScratch = new();

        bool _launched;

        int _lastOnline = -1;
        int _lastCommitted = -1;
        int _lastAvailable = -1;

        public bool CanLaunch => _launchButton != null && _launchButton.interactable;

        public int SelectedCount =>
            _countDropdown != null && _countDropdown.value >= 0 &&
            _countDropdown.value < _counts.Count
                ? _counts[_countDropdown.value]
                : -1;

        void Awake()
        {
            padding ??= new RectOffset(16, 16, 14, 14);
            _font = UiFont.Resolve();

            UiBuilder.EnsureEventSystem();
            Build();
        }

        void Start() => StartCoroutine(PopulateWhenSwarmReady());

        IEnumerator PopulateWhenSwarmReady()
        {
            float deadline = Time.time + wireUpTimeout;

            while (SwarmManager.Instance == null || SwarmManager.Instance.Drones.Count == 0)
            {
                if (Time.time > deadline)
                {
                    Debug.LogWarning("[DeploymentPanel] No swarm appeared before the " +
                                     "timeout; the launch control stays disabled.", this);
                    SetStatus("No swarm found. Launch unavailable.", refusedColor);
                    _launchButton.interactable = false;
                    yield break;
                }
                yield return null;
            }

            _manager = SwarmManager.Instance;
            Populate();
        }

        void Populate()
        {
            _counts.Clear();

            int available = _manager.AvailableToDeploy;
            for (int n = _manager.MinDeployCount; n <= available; n++) _counts.Add(n);

            var options = new List<string>();
            foreach (int n in _counts)
                options.Add(n == available
                    ? $"{n} drones  --  the whole hangar"
                    : $"{n} drones");

            _countDropdown.ClearOptions();
            _countDropdown.AddOptions(options);

            if (_counts.Count > 0)
            {
                _countDropdown.value = _counts.Count - 1;
                _countDropdown.RefreshShownValue();
            }

            ApplyAvailability();
        }

        void ApplyAvailability()
        {
            if (_manager == null) return;

            bool usable = !_launched && _counts.Count > 0 && _manager.CommittedCount == 0;

            _countDropdown.interactable = usable;
            _launchButton.interactable = usable;

            if (_launched || _manager.CommittedCount > 0)
            {
                _manager.CollectOnlineDroneIds(_onlineScratch);

                int online = _onlineScratch.Count;
                int deploying = Mathf.Max(0, _manager.CommittedCount - online);
                int parked = _manager.AvailableToDeploy;

                string headline = online > 0
                    ? $"{online} on station: {DescribeIds(_onlineScratch)}."
                    : "0 on station yet.";

                SetStatus($"{headline}\n{deploying} in transit, {parked} parked in the hangar.",
                    bodyColor);
                return;
            }

            if (_counts.Count == 0)
            {
                SetStatus($"Fewer than {_manager.MinDeployCount} drones in the hangar.\n" +
                          "Not enough for a swarm vote.", refusedColor);
                return;
            }

            SetStatus($"{_manager.AvailableToDeploy} drones parked and offline.\n" +
                      "The survey area splits evenly across\nwhatever count you launch.",
                bodyColor);
        }

        static string DescribeIds(List<int> ids)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(ids[i]);
            }
            return sb.ToString();
        }

        void Launch()
        {
            if (_manager == null) return;

            int count = SelectedCount;
            if (count < 0) return;

            bool launched = _manager.Deploy(count);

            if (!launched)
            {
                string reason = string.IsNullOrEmpty(_manager.LastDeploymentRefusal)
                    ? "the swarm refused it"
                    : _manager.LastDeploymentRefusal;

                SetStatus($"REFUSED: {reason}.", refusedColor);

                if (AlertPanel.Instance != null)
                    AlertPanel.Instance.LogCommander(
                        $"COMMANDER: launch of {count} drones refused -- {reason}.");
                return;
            }

            _launched = true;

            if (AlertPanel.Instance != null)
                AlertPanel.Instance.LogCommander(
                    $"COMMANDER: {count} drones deployed from the hangar. Survey area " +
                    $"split into {count} sectors.");

            ApplyAvailability();
        }

        void Update()
        {
            if (_manager == null) return;

            int online = _manager.OnlineCount;
            int committed = _manager.CommittedCount;
            int available = _manager.AvailableToDeploy;

            if (online == _lastOnline && committed == _lastCommitted &&
                available == _lastAvailable) return;

            _lastOnline = online;
            _lastCommitted = committed;
            _lastAvailable = available;

            ApplyAvailability();
        }

        void SetStatus(string message, Color color)
        {
            if (_statusText == null) return;
            _statusText.text = message;
            _statusText.color = color;
        }


        void Build()
        {
            var canvas = UiBuilder.CreateCanvas(transform, "DeploymentPanelCanvas", sortingOrder);

            _panel = UiBuilder.CreatePanel(
                canvas.transform, "Panel",
                anchorLeft: false, anchorBottom: false,
                panelWidth, margin, panelBackground, padding, spacing);

            UiBuilder.CreateText(_panel, "Title", titleText, _font,
                titleFontSize, titleColor, FontStyle.Bold);

            UiBuilder.CreateText(_panel, "CountLabel", "drones to launch", _font,
                fontSize, bodyColor);

            _countDropdown = UiBuilder.CreateDropdown(
                _panel, "CountDropdown", _font, fontSize,
                controlBackground, bodyColor, itemBackground, rowHeight);

            UiBuilder.CreateSpacer(_panel, 4f);

            _launchButton = UiBuilder.CreateButton(
                _panel, "Launch", launchText, _font, fontSize,
                launchBackground, launchLabelColor, rowHeight);

            _launchButton.onClick.AddListener(Launch);

            _statusText = UiBuilder.CreateText(_panel, "Status", string.Empty, _font,
                fontSize, bodyColor);
        }
    }
}
