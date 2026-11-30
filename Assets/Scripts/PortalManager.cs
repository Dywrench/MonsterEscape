using UnityEngine;
using TMPro;
using Ilumisoft.HealthSystem;
using System.Collections;

public class PortalManager : MonoBehaviour
{
    public GemPillar[] pillars;
    public GameObject portal;
    public Transform spawnNivel2;
    public TextMeshProUGUI levelMessage;
    [SerializeField] private AudioClip teleportSound;
    [SerializeField] private GameObject level2Chest;
    [SerializeField] private GameObject level2RewardPortal;
    public GameObject Level2RewardPortal => level2RewardPortal;
    [SerializeField] private GameObject level2Coin;

    public bool TryStartLevel2Challenge(EnemyFollow[] dragons, Transform platforms, GameObject player)
    {
        var challenge = platforms.gameObject.AddComponent<Level2Challenge>();
        if (challenge.Initialize(dragons, player, level2Chest, level2Coin, this))
            return true;

        Destroy(challenge);
        return false;
    }

    public bool CanEnterLevel2 => portalActivated && !teleporting && spawnNivel2 != null;

    private bool portalActivated = false;
    private bool teleporting = false;
    private AudioSource teleportAudio;

    private void Awake()
    {
        if (teleportSound == null)
            return;

        teleportAudio = gameObject.AddComponent<AudioSource>();
        teleportAudio.playOnAwake = false;
        teleportAudio.spatialBlend = 0f;
    }

    private void Start()
    {
        if (levelMessage != null)
            levelMessage.gameObject.SetActive(false);

    }

    private void Update()
    {
        if (portalActivated || portal == null || pillars == null || pillars.Length == 0)
            return;

        foreach (GemPillar pillar in pillars)
        {
            if (pillar == null || !pillar.IsActivated())
                return;
        }

        ActivatePortal();
    }

    private void ActivatePortal()
    {
        portalActivated = true;
        portal.SetActive(true);

        Debug.Log("¡Todos los pilares están activados! ¡Portal abierto!");
    }

    public void TeleportPlayer(GameObject player)
    {
        if (!CanEnterLevel2 || player == null)
            return;

        StartCoroutine(TeleportCoroutine(player));
    }

    private IEnumerator TeleportCoroutine(GameObject player)
    {
        teleporting = true;

        if (levelMessage != null)
        {
            levelMessage.gameObject.SetActive(true);
            levelMessage.text = "Nivel 2";
        }

        yield return new WaitForSeconds(2f);

        if (player != null && spawnNivel2 != null &&
            (!player.TryGetComponent(out Health health) || health.IsAlive))
        {
            MoveToLevel2Spawn(player);
            PlayTeleportSound();
            player.GetComponent<PlayerDeathAndContactDamage>()?.SetLevel2Checkpoint(this);
            Debug.Log($"Jugador trasladado al nivel 2: {player.transform.position}", player);
        }

        if (levelMessage != null)
            levelMessage.gameObject.SetActive(false);

        teleporting = false;
    }

    public void MoveToLevel2Spawn(GameObject player)
    {
        MovePlayer(player, spawnNivel2.position, spawnNivel2.rotation);
    }

    public void PlayTeleportSound()
    {
        if (teleportAudio != null)
            teleportAudio.PlayOneShot(teleportSound);
    }

    public static void MovePlayer(GameObject player, Vector3 position, Quaternion rotation)
    {
        player.GetComponent<StarterAssets.ThirdPersonController>()?.SetMovingPlatform(null);
        CharacterController controller = player.GetComponent<CharacterController>();
        bool restoreController = controller != null && controller.enabled;
        if (restoreController)
            controller.enabled = false;

        player.transform.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();

        if (restoreController)
            controller.enabled = true;

    }
}
