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
    private ShootController shooting;
    private PlayerController scoring;
    private Health playerHealth;
    private PlayerDeathAndContactDamage checkpoint;
    private bool finished;
    private float previousTimeScale;

    public bool Initialize(EnemyFollow[] spawnedDragons, GameObject target, GameObject chestPrefab,
        GameObject torch, GameObject ruins, GameObject gold,
        GameObject coin, GameObject bones)
    {
        dragons = spawnedDragons;
        player = target;
        scoring = player.GetComponent<PlayerController>();
        playerHealth = player.GetComponent<Health>();
        checkpoint = player.GetComponent<PlayerDeathAndContactDamage>();
        shooting = player.GetComponentInChildren<ShootController>();
        if (shooting == null)
            shooting = FindFirstObjectByType<ShootController>();

        var islands = new List<Collider>();
        foreach (Transform island in transform)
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

        for (int i = 0; i < islands.Count; i++)
        {
            Collider island = islands[i];
            DecorateIsland(island, torch, ruins, gold, coin);
            DecorateLandmarks(island, torch, ruins, gold, bones, i == 1);
        }
        return true;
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

    private void DecorateIsland(Collider island, GameObject torch, GameObject ruins, GameObject gold, GameObject coin)
    {
        Bounds bounds = island.bounds;
        for (int side = -1; side <= 1; side += 2)
        {
            var sideOffset = Vector3.right * (bounds.extents.x * 0.52f * side);
            PlaceProp(torch, island, bounds.center + sideOffset, 3f, side * 90f);
            PlaceProp(ruins, island, bounds.center + sideOffset + Vector3.forward * (bounds.extents.z * 0.35f), 2f, side * 25f);
            PlaceProp(gold, island, bounds.center + sideOffset - Vector3.forward * (bounds.extents.z * 0.28f), 2f, side * 35f);

            for (int step = -1; step <= 1; step++)
            {
                Vector3 hint = bounds.center + sideOffset * 0.65f + Vector3.forward * (step * bounds.extents.z * 0.25f);
                Transform pickup = PlaceProp(coin, island, hint, 2.5f, 0f);
                if (pickup == null)
                    continue;
                pickup.position += Vector3.up * 1.25f;
                coins.Add(pickup);
            }
        }
    }

    private Transform PlaceProp(GameObject prefab, Collider island, Vector3 hint, float scale, float yaw)
    {
        if (prefab == null || !TryGround(island, hint, out Vector3 position))
            return null;

        GameObject prop = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), transform);
        prop.transform.localScale *= scale;
        foreach (Collider collider in prop.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        return prop.transform;
    }

    private void DecorateLandmarks(Collider island, GameObject torch, GameObject ruins,
        GameObject gold, GameObject bones, bool central)
    {
        Bounds bounds = island.bounds;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 flank = Vector3.right * (side * bounds.extents.x * 0.4f);
            Vector3 forward = Vector3.forward * (bounds.extents.z * 0.38f);
            Vector3 landmark = bounds.center + flank - forward;
            if (!central)
                PlaceProp(ruins, island, landmark, 2.3f, side * 35f);
            PlaceProp(torch, island, landmark + forward * 0.35f, 3.5f, side * 90f);
            PlaceProp(central ? gold : bones, island, bounds.center + flank + forward * 0.5f, 3f, side * 55f);
            PlaceProp(bones, island, bounds.center + flank * 1.35f - forward * 0.5f, 2f, side * 110f);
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
            chest.SetActive(true);

        if (chest.activeSelf && (player.transform.position - chest.transform.position).sqrMagnitude <= 16f)
        {
            chest.SetActive(false);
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

        var panel = new Rect((Screen.width - 360f) / 2f, (Screen.height - 180f) / 2f, 360f, 180f);
        GUI.Box(panel, "¡Completaste MonsterEscape!");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 46f, 300f, 28f), $"Puntuación final: {scoring?.TotalScore ?? 0}");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 82f, 300f, 28f), $"Dragones eliminados: {shooting?.DragonsDestroyed ?? 0}");
        GUI.Label(new Rect(panel.x + 30f, panel.y + 118f, 300f, 28f), $"Obstáculos destruidos: {shooting?.ObstaclesDestroyed ?? 0}");
    }

    private void OnDestroy()
    {
        if (finished)
            Time.timeScale = previousTimeScale;
    }
}
