using System.Collections.Generic;
using Ilumisoft.HealthSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Level2Challenge : MonoBehaviour
{
    private EnemyFollow[] dragons;
    private readonly List<Transform> coins = new List<Transform>();
    private GameObject player;
    private GameObject chest;
    private GameObject rewardPortal;
    private PortalManager portalManager;
    private Vector3 rewardArrival;
    private bool usedRewardPortal;

    public bool ShouldVisitRewardPortal => rewardPortal != null && !usedRewardPortal;
    private ShootController shooting;
    private PlayerController scoring;
    private Health playerHealth;
    private PlayerDeathAndContactDamage checkpoint;
    private bool finished;
    private float previousTimeScale;

    public bool Initialize(EnemyFollow[] spawnedDragons, GameObject target, GameObject chestPrefab, GameObject coin, PortalManager manager)
    {
        portalManager = manager;
        dragons = spawnedDragons;
        player = target;
        scoring = player.GetComponent<PlayerController>();
        playerHealth = player.GetComponent<Health>();
        checkpoint = player.GetComponent<PlayerDeathAndContactDamage>();
        shooting = player.GetComponentInChildren<ShootController>();
        if (shooting == null)
            shooting = FindFirstObjectByType<ShootController>();

        var islands = FindIslands(transform);

        if (islands.Count < 3 || chestPrefab == null ||
            !TryRewardPosition(islands[1], out Vector3 rewardPosition))
        {
            Debug.LogError("Nivel 2: faltan las tres islas navegables o el cofre final.", this);
            enabled = false;
            return false;
        }

        chest = Instantiate(chestPrefab, rewardPosition, Quaternion.identity, transform);
        chest.name = "Cofre final";
        chest.transform.localScale *= 2.5f;
        chest.SetActive(false);

        PrepareRewardPortal(islands, rewardPosition);
        foreach (Collider island in islands)
            PlaceCoins(island, coin);
        return true;
    }

    private void PrepareRewardPortal(List<Collider> islands, Vector3 rewardPosition)
    {
        var statue = GameObject.Find("/SM_St2");
        if (statue == null || portalManager.Level2RewardPortal == null)
            return;

        Vector3 statuePosition = statue.transform.position;
        Collider nearest = FindNearestIsland(islands, statuePosition);

        Vector3 inward = Vector3.ProjectOnPlane(nearest.bounds.center - statuePosition, Vector3.up).normalized;
        // Right as seen by the player facing the statue.
        Vector3 lateralOffset = Vector3.Cross(inward, Vector3.up) * 2f;
        Vector3 entrance = default;
        bool foundEntrance = false;
        // Start beyond the full silhouette, including the pedestal.
        float statueFront = 0f;
        foreach (var renderer in statue.GetComponentsInChildren<Renderer>())
        {
            Bounds bounds = renderer.bounds;
            float front = Vector3.Dot(bounds.center - statuePosition, inward) +
                Mathf.Abs(inward.x) * bounds.extents.x + Mathf.Abs(inward.z) * bounds.extents.z;
            statueFront = Mathf.Max(statueFront, front);
        }

        float firstDistance = statueFront + 4f;
        for (float distance = firstDistance; distance <= firstDistance + 20f; distance += 2f)
        {
            if (TryGround(nearest, statuePosition + lateralOffset + inward * distance, out entrance) && HasRoom(entrance))
            {
                foundEntrance = true;
                break;
            }
        }

        if (!foundEntrance || !TryArrival(islands[1], rewardPosition, out rewardArrival))
        {
            Debug.LogWarning("Nivel 2: no se encontró un suelo despejado para el portal del cofre.", this);
            return;
        }

        rewardPortal = Instantiate(portalManager.Level2RewardPortal, entrance + Vector3.up * 1.5f,
            Quaternion.LookRotation(inward), transform);
        rewardPortal.name = "Portal al cofre";
        foreach (var collider in rewardPortal.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        rewardPortal.SetActive(false);
    }

    private static bool TryArrival(Collider island, Vector3 reward, out Vector3 arrival)
    {
        for (float distance = 7f; distance >= 5f; distance--)
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
            if (TryGround(island, reward + offset, out arrival) &&
                Mathf.Abs(arrival.y - reward.y) < 1f && HasRoom(arrival))
                return true;
        }

        arrival = default;
        return false;
    }

    private static bool HasRoom(Vector3 ground)
    {
        return !Physics.CheckCapsule(ground + Vector3.up * 0.9f, ground + Vector3.up * 2f,
            0.65f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }


    internal static Collider FindNearestIsland(List<Collider> islands, Vector3 point)
    {
        Collider nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (var island in islands)
        {
            float distance = (island.bounds.center - point).sqrMagnitude;
            if (distance >= nearestDistance)
                continue;

            nearest = island;
            nearestDistance = distance;
        }
        return nearest;
    }

    internal static List<Collider> FindIslands(Transform platforms)
    {
        var islands = new List<Collider>();
        foreach (Transform island in platforms)
        {
            Collider ground = null;
            float largest = 0f;
            foreach (Collider candidate in island.GetComponentsInChildren<Collider>())
            {
                Vector3 size = candidate.bounds.size;
                float footprint = size.x * size.z;
                if (!candidate.enabled || candidate.isTrigger || footprint <= largest)
                    continue;
                ground = candidate;
                largest = footprint;
            }
            if (ground != null)
                islands.Add(ground);
        }
        // Los puentes también tienen colliders, pero las tres islas son las superficies mayores.
        islands.Sort((a, b) => Footprint(b).CompareTo(Footprint(a)));
        if (islands.Count > 3)
            islands.RemoveRange(3, islands.Count - 3);
        islands.Sort((a, b) => a.bounds.center.z.CompareTo(b.bounds.center.z));

        return islands;
    }

    private static float Footprint(Collider ground)
    {
        Vector3 size = ground.bounds.size;
        return size.x * size.z;
    }

    private static bool TryRewardPosition(Collider island, out Vector3 position)
    {
        Bounds bounds = island.bounds;
        if (TryGround(island, bounds.center, out position))
            return true;

        // El centro del rectángulo de una isla irregular puede quedar fuera de su malla.
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            if (x == 0 && z == 0)
                continue;
            Vector3 offset = new Vector3(bounds.extents.x * x, 0f, bounds.extents.z * z) * 0.4f;
            if (TryGround(island, bounds.center + offset, out position))
                return true;
        }
        return false;
    }

    private static bool TryGround(Collider ground, Vector3 point, out Vector3 position)
    {
        Bounds bounds = ground.bounds;
        point.y = bounds.max.y + 2f;
        if (ground.Raycast(new Ray(point, Vector3.down), out RaycastHit hit, bounds.size.y + 4f))
        {
            position = hit.point;
            return true;
        }
        position = bounds.center;
        return false;
    }

    private void PlaceCoins(Collider island, GameObject coin)
    {
        Bounds bounds = island.bounds;
        for (int side = -1; side <= 1; side += 2)
        {
            var sideOffset = Vector3.right * (bounds.extents.x * 0.52f * side);
            for (int step = -1; step <= 1; step++)
            {
                Vector3 hint = bounds.center + sideOffset * 0.65f + Vector3.forward * (step * bounds.extents.z * 0.25f);
                if (coin == null || !TryGround(island, hint, out Vector3 position))
                    continue;

                GameObject pickup = Instantiate(coin, position + Vector3.up * 1.25f,
                    Quaternion.identity, transform);
                pickup.transform.localScale *= 2.5f;
                foreach (Collider collider in pickup.GetComponentsInChildren<Collider>())
                    collider.enabled = false;
                coins.Add(pickup.transform);
            }
        }
    }

    private void LateUpdate()
    {
        if (finished || player == null ||
            (checkpoint != null && !checkpoint.IsInLevel2) ||
            (playerHealth != null && !playerHealth.IsAlive))
            return;

        for (int i = coins.Count - 1; i >= 0; i--)
        {
            Transform coin = coins[i];
            coin.Rotate(0f, 100f * Time.deltaTime, 0f, Space.World);
            Vector3 pickupPosition = player.transform.position + Vector3.up;
            if ((pickupPosition - coin.position).sqrMagnitude <= 4f)
            {
                scoring?.CollectScoringPickup(coin.position, 10);
                Destroy(coin.gameObject);
                coins.RemoveAt(i);
            }
        }

        if (!chest.activeSelf && RemainingDragons() == 0)
        {
            chest.SetActive(true);
            if (rewardPortal != null)
                rewardPortal.SetActive(true);
        }

        if (rewardPortal != null && rewardPortal.activeSelf &&
            (player.transform.position + Vector3.up - rewardPortal.transform.position).sqrMagnitude <= 6.25f)
        {
            Vector3 facing = Vector3.ProjectOnPlane(chest.transform.position - rewardArrival, Vector3.up);
            PortalManager.MovePlayer(player, rewardArrival + Vector3.up * 0.1f, Quaternion.LookRotation(facing));
            usedRewardPortal = true;
            portalManager.PlayTeleportSound();
        }

        if (chest.activeSelf && (player.transform.position - chest.transform.position).sqrMagnitude <= 16f)
        {
            chest.SetActive(false);
            if (rewardPortal != null)
                rewardPortal.SetActive(false);
            finished = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            StartCoroutine(RestartAfterVictory());
        }
    }

    private System.Collections.IEnumerator RestartAfterVictory()
    {
        yield return new WaitForSecondsRealtime(10f);
        PlayerController.ResetScore();
        Time.timeScale = previousTimeScale;
        Scene scene = SceneManager.GetActiveScene();
        Debug.Log("MonsterEscape: reinicio completo después de la victoria.");
        if (scene.buildIndex >= 0)
            SceneManager.LoadScene(scene.buildIndex);
        else
            SceneManager.LoadScene(scene.name);
    }

    public int RemainingDragons()
    {
        int remaining = 0;
        foreach (EnemyFollow dragon in dragons)
        {
            if (dragon != null)
                remaining++;
        }
        return remaining;
    }

    private void OnGUI()
    {
        if (!finished)
            return;

        var panel = new Rect((Screen.width - 360f) / 2f, (Screen.height - 205f) / 2f, 360f, 205f);
        GUI.Box(panel, "¡Completaste MonsterEscape!");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 46f, 300f, 28f), $"Puntuación final: {scoring?.TotalScore ?? 0}");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 82f, 300f, 28f), $"Dragones eliminados: {shooting?.DragonsDestroyed ?? 0}");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 118f, 300f, 28f), $"Jarrones rotos: {shooting?.VasesDestroyed ?? 0}");
        int otherObstacles = shooting == null ? 0 : shooting.ObstaclesDestroyed - shooting.VasesDestroyed;
        GUI.Label(new Rect(panel.x + 30f, panel.y + 150f, 300f, 28f), $"Otros obstáculos destruidos: {otherObstacles}");
    }

    private void OnDestroy()
    {
        if (finished)
            Time.timeScale = previousTimeScale;
    }
}
