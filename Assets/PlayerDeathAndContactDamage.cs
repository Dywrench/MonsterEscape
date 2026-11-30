using System.Collections;
using Ilumisoft.HealthSystem;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class PlayerDeathAndContactDamage : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Health health;
    [SerializeField] private TextMeshProUGUI healthText;

    [Header("Contact Damage")]
    [SerializeField, Min(0f)] private float damagePerHit = 10f;
    [SerializeField, Min(0.1f)] private float damageInterval = 1f;

    [Header("Death and Revive")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private string deathTrigger = "Die";
    [SerializeField] private string reviveTrigger = "Revive";
    [SerializeField, Min(0f)] private float restartDelay = 2f;

    private AudioSource audioCollected;
    private CharacterController characterController;
    private StarterAssets.ThirdPersonController thirdPersonController;

    private readonly Collider[] nearbyColliders = new Collider[16];

    private float nextDamageTime;
    private bool isEliminated;
    private PortalManager level2Checkpoint;
    public bool IsInLevel2 => level2Checkpoint != null;

    public void SetLevel2Checkpoint(PortalManager checkpoint) => level2Checkpoint = checkpoint;

    // Conserva la señal mientras se recarga la escena.
    private static bool playReviveAfterReload;

    private void Awake()
    {
        audioCollected = GetComponent<AudioSource>();
        characterController = GetComponent<CharacterController>();
        thirdPersonController =
            GetComponent<StarterAssets.ThirdPersonController>();

        if (health == null)
            health = GetComponent<Health>();

        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<Animator>(true);

        UpdateHealthText();
    }

    private void Start()
    {
        if (health != null && healthText != null && TryGetComponent(out PlayerController playerController))
        {
            Canvas canvas = healthText.GetComponentInParent<Canvas>();
            ShootController shooting = GetComponentInChildren<ShootController>();
            if (shooting == null)
                shooting = FindFirstObjectByType<ShootController>();
            if (canvas != null && shooting != null)
            {
                if (!canvas.TryGetComponent(out MedievalHud hud))
                    hud = canvas.gameObject.AddComponent<MedievalHud>();
                hud.Initialize(health, playerController, shooting, healthText);
            }
        }

        // Solo reproducir Revive después de morir y reiniciar.
        if (playReviveAfterReload)
        {
            playReviveAfterReload = false;
            StartCoroutine(PlayReviveAnimation());
        }
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (health != null)
            health.OnHealthEmpty += HandleHealthEmpty;
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnHealthEmpty -= HandleHealthEmpty;
    }

    private void Update()
    {
        UpdateHealthText();
        DamageOverlappingEnemy();
    }

    private void UpdateHealthText()
    {
        if (health != null && healthText != null)
            healthText.text =
                $"Vida: {Mathf.CeilToInt(health.CurrentHealth)}";
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        TrackMovingPlatform(hit);
        TryApplyContactDamage(hit.collider.transform);
    }

    private void DamageOverlappingEnemy()
    {
        if (isEliminated || health == null ||
            characterController == null ||
            Time.time < nextDamageTime)
            return;

        Bounds bounds = characterController.bounds;

        float radius =
            Mathf.Min(bounds.extents.x, bounds.extents.z) +
            characterController.skinWidth;

        float halfSegment =
            Mathf.Max(0f, bounds.extents.y - radius);

        Vector3 segmentOffset = Vector3.up * halfSegment;

        int colliderCount = Physics.OverlapCapsuleNonAlloc(
            bounds.center - segmentOffset,
            bounds.center + segmentOffset,
            radius,
            nearbyColliders,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        for (int i = 0; i < colliderCount; i++)
        {
            if (nearbyColliders[i] != null)
                TryApplyContactDamage(nearbyColliders[i].transform);

            if (Time.time < nextDamageTime)
                return;
        }
    }

    private void TryApplyContactDamage(Transform candidate)
    {
        if (isEliminated || health == null ||
            Time.time < nextDamageTime)
            return;

        if (!HasEnemyTag(candidate))
            return;

        health.ApplyDamage(damagePerHit);
        nextDamageTime = Time.time + damageInterval;

        if (audioCollected != null)
            audioCollected.Play();
    }

    private void TrackMovingPlatform(ControllerColliderHit hit)
    {
        if (thirdPersonController == null || hit.normal.y < 0.5f)
            return;

        // Las rocas del cruce usan componentes distintos según el eje.
        Behaviour movement = hit.collider.GetComponentInParent<PlatformMovementX>();
        if (movement == null)
            movement = hit.collider.GetComponentInParent<PlatformMovementZ>();
        if (movement == null)
            movement = hit.collider.GetComponentInParent<PlatformMovement>();

        Transform platform = movement != null && movement.isActiveAndEnabled
            ? movement.transform
            : null;
        thirdPersonController.SetMovingPlatform(platform, platform != null);
    }

    private static bool HasEnemyTag(Transform candidate)
    {
        while (candidate != null)
        {
            if (candidate.CompareTag("Enemy"))
                return true;

            candidate = candidate.parent;
        }

        return false;
    }

    private void HandleHealthEmpty()
    {
        if (isEliminated)
            return;

        isEliminated = true;

        // Activar animación de muerte.
        if (playerAnimator != null)
        {
            playerAnimator.enabled = true;
            playerAnimator.ResetTrigger(deathTrigger);
            playerAnimator.SetTrigger(deathTrigger);
        }
        else
        {
            Debug.LogError("No se encontró el Animator del jugador.");
        }

        // Desactivar movimiento.
        if (thirdPersonController != null)
            thirdPersonController.enabled = false;

        PlayerController playerController =
            GetComponent<PlayerController>();

        if (playerController != null)
            playerController.enabled = false;

        StartCoroutine(RestartScene());
    }

    private IEnumerator RestartScene()
    {
        // Esperar a que termine la animación de muerte.
        yield return new WaitForSecondsRealtime(restartDelay);

        if (level2Checkpoint != null)
        {
            level2Checkpoint.MoveToLevel2Spawn(gameObject);
            health.SetHealth(health.MaxHealth);
            nextDamageTime = Time.time + damageInterval;
            isEliminated = false;
            UpdateHealthText();
            if (thirdPersonController != null)
                thirdPersonController.enabled = true;
            if (TryGetComponent(out PlayerController playerController))
                playerController.enabled = true;
            yield return PlayReviveAnimation();
            Debug.Log("Jugador reaparecido en el nivel 2.", this);
            yield break;
        }

        PlayerController.ResetScore();
        playReviveAfterReload = true;
        int sceneIndex =
            SceneManager.GetActiveScene().buildIndex;

        if (sceneIndex >= 0)
            SceneManager.LoadScene(sceneIndex);
        else
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().name
            );
    }

    private IEnumerator PlayReviveAnimation()
    {
        // Esperar un frame para que el Animator se inicialice.
        yield return null;

        if (playerAnimator != null)
        {
            playerAnimator.enabled = true;
            playerAnimator.ResetTrigger(reviveTrigger);
            playerAnimator.SetTrigger(reviveTrigger);

            Debug.Log("Animación Revive activada.");
        }
        else
        {
            Debug.LogError("No se encontró el Animator para Revive.");
        }
    }

    private void OnGUI()
    {
        if (!isEliminated)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label);

        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = Mathf.Clamp(Screen.height / 18, 30, 64);
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        GUI.Label(
            new Rect(0f, 0f, Screen.width, Screen.height),
            "Fuiste eliminado",
            style
        );
    }
}
