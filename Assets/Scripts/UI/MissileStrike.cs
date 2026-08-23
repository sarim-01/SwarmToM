using System.Collections;
using UnityEngine;

namespace SwarmToM
{
    public class MissileStrike : MonoBehaviour
    {
        public static MissileStrike Instance { get; private set; }

        [Header("Launch")]
        [Tooltip("Fixed launch point in world space. High, and on the CAMERA side of the " +
                 "survey area rather than directly overhead: a missile dropped straight " +
                 "down from above the target is foreshortened to an almost stationary " +
                 "dot from this camera angle, whereas an offset launch reads as a clear " +
                 "diagonal streak across the board. Kept outside the city ring so it " +
                 "never spawns inside a building.")]
        [SerializeField] Vector3 launchPoint = new Vector3(0f, 42f, -72f);

        [Tooltip("Flight time. Long enough to see, short enough that the demo does not " +
                 "stall waiting for it.")]
        [SerializeField, Range(0.2f, 1f)] float travelSeconds = 0.45f;

        [Header("Projectile")]
        [SerializeField] float projectileLength = 2.2f;
        [SerializeField] float projectileRadius = 0.42f;
        [SerializeField] Color projectileColor = new Color(1f, 0.86f, 0.45f, 1f);

        [Header("Impact burst")]
        [SerializeField] float burstSeconds = 0.45f;
        [SerializeField] float burstRadius = 7f;
        [SerializeField] Color burstColor = new Color(1f, 0.55f, 0.15f, 1f);
        [SerializeField, Min(1)] int burstParticles = 36;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Launch(DroneAgent target, System.Action onImpact)
        {
            if (target == null) { onImpact?.Invoke(); return; }

            if (AlertPanel.Instance != null)
                AlertPanel.Instance.LogCommander($"COMMANDER: Missile strike ordered on Drone {target.Id}.");

            Debug.LogWarning($"[Strike] t={Time.time:F2}s -- missile away at Drone {target.Id} " +
                             $"from {launchPoint}. Impact in {travelSeconds:F2}s; removal follows.", this);

            StartCoroutine(Fly(target, onImpact));
        }

        IEnumerator Fly(DroneAgent target, System.Action onImpact)
        {
            GameObject projectile = null;
            Vector3 impactPoint = target != null ? target.transform.position : launchPoint;

            try
            {
                projectile = BuildProjectile();
                projectile.transform.position = launchPoint;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Strike] Could not build the projectile ({e.Message}); " +
                               $"skipping straight to removal.", this);
            }

            float elapsed = 0f;

            while (elapsed < travelSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / travelSeconds);

                if (target != null) impactPoint = target.transform.position;

                if (projectile != null)
                {
                    Vector3 p = Vector3.Lerp(launchPoint, impactPoint, t);
                    projectile.transform.position = p;

                    Vector3 heading = impactPoint - launchPoint;
                    if (heading.sqrMagnitude > 0.0001f)
                        projectile.transform.rotation =
                            Quaternion.FromToRotation(Vector3.up, heading.normalized);
                }

                yield return null;
            }

            if (projectile != null) Destroy(projectile);

            try { SpawnBurst(impactPoint); }
            catch (System.Exception e) { Debug.LogError($"[Strike] Burst failed: {e.Message}", this); }

            Debug.LogWarning($"[Strike] t={Time.time:F2}s -- IMPACT. Handing over to the " +
                             $"existing removal now.", this);

            onImpact?.Invoke();
        }

        GameObject BuildProjectile()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "MissileProjectile";

            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            go.transform.localScale =
                new Vector3(projectileRadius, projectileLength * 0.5f, projectileRadius);

            Tint(go.GetComponent<Renderer>(), projectileColor, 2.2f);
            return go;
        }

        void SpawnBurst(Vector3 at)
        {
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "MissileBurst";
            var col = shell.GetComponent<Collider>();
            if (col != null) Destroy(col);
            shell.transform.position = at;
            shell.transform.localScale = Vector3.one * 0.5f;

            var shellRenderer = shell.GetComponent<Renderer>();
            Tint(shellRenderer, burstColor, 3f);
            StartCoroutine(ExpandAndFade(shell, shellRenderer));

            var psGo = new GameObject("MissileBurstParticles");
            psGo.transform.position = at;

            var ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop();

            var main = ps.main;
            main.duration = burstSeconds;
            main.loop = false;
            main.startLifetime = burstSeconds * 0.8f;
            main.startSpeed = burstRadius * 2.2f;
            main.startSize = 0.9f;
            main.startColor = burstColor;
            main.maxParticles = burstParticles;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstParticles) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.material = MakeMaterial(burstColor, 3f);

            ps.Play();
        }

        IEnumerator ExpandAndFade(GameObject shell, Renderer r)
        {
            float elapsed = 0f;
            var block = new MaterialPropertyBlock();

            while (elapsed < burstSeconds && shell != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / burstSeconds);

                shell.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, burstRadius, t);

                if (r != null)
                {
                    var c = burstColor;
                    c.a = 1f - t;
                    r.GetPropertyBlock(block);
                    block.SetColor("_Color", c);
                    block.SetColor("_EmissionColor", new Color(c.r, c.g, c.b, 1f) * (3f * (1f - t)));
                    r.SetPropertyBlock(block);
                }

                yield return null;
            }

            if (shell != null) Destroy(shell);
        }

        static void Tint(Renderer r, Color c, float emission)
        {
            if (r == null) return;
            r.material = MakeMaterial(c, emission);
        }

        static Material MakeMaterial(Color c, float emission)
        {
            var shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { color = c };

            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", new Color(c.r, c.g, c.b, 1f) * emission);

            return mat;
        }
    }
}
