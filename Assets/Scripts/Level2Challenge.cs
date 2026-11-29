using System.Collections.Generic;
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
    private bool finished;
    private float previousTimeScale;

    public void Initialize(EnemyFollow[] spawnedDragons, GameObject target, GameObject chestPrefab,
        GameObject ferryPrefab, GameObject torch, GameObject ruins, GameObject gold,
        GameObject coin, GameObject bones, GameObject pedestal)
    {
        dragons = spawnedDragons;
        player = target;
        scoring = player.GetComponent<PlayerController>();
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
        islands.Sort((a, b) => a.bounds.center.z.CompareTo(b.bounds.center.z));

        if (islands.Count != 3 || chestPrefab == null || ferryPrefab == null ||
            !TryGround(islands[1], islands[1].bounds.center, out Vector3 rewardPosition))
        {
            Debug.LogError("Nivel 2: faltan las tres islas navegables o el cofre final.", this);
            enabled = false;
            return;
        }

        chest = Instantiate(chestPrefab, rewardPosition, Quaternion.identity, transform);
        chest.name = "Cofre final";
        chest.transform.localScale *= 2.5f;
        chest.SetActive(false);

        for (int i = 0; i < islands.Count; i++)
        {
            Collider island = islands[i];
            DecorateIsland(island, torch, ruins, gold, coin);
            DecorateLandmarks(island, torch, ruins, gold, bones, pedestal, i == 1);
        }

        for (int i = 0; i < islands.Count - 1; i++)
        {
            Vector3 departure = FindDock(islands[i], islands[i + 1].bounds.center);
            Vector3 arrival = FindDock(islands[i + 1], islands[i].bounds.center);
            CreateFerry(ferryPrefab, departure, arrival);
        }

    }


    private void CreateFerry(GameObject prefab, Vector3 departure, Vector3 arrival)
    {
        GameObject deck = Instantiate(prefab, departure, Quaternion.identity, transform);
        deck.name = "Plataforma móvil del nivel 2";
        Collider ground = deck.GetComponentInChildren<MeshCollider>();
        if (ground == null)
        {
            Debug.LogError("El asset de la plataforma móvil no tiene MeshCollider.", deck);
            return;
        }
        Vector3 size = ground.bounds.size;
        deck.transform.localScale = Vector3.Scale(deck.transform.localScale,
            new Vector3(16f / size.x, 1f, 16f / size.z));
        Physics.SyncTransforms();
        Bounds visualBounds = ground.bounds;
        // La malla rocosa se conserva como visual. El jugador pisa una superficie plana.
        ground.enabled = false;
        GameObject walkableDeck = new GameObject("Superficie caminable");
        walkableDeck.transform.SetParent(transform);
        walkableDeck.transform.position = new Vector3(
            visualBounds.center.x, visualBounds.max.y - 0.25f, visualBounds.center.z);
        deck.transform.SetParent(walkableDeck.transform, true);
        var floor = walkableDeck.AddComponent<BoxCollider>();
        floor.size = new Vector3(visualBounds.size.x, 0.5f, visualBounds.size.z);

        Vector3 offset = walkableDeck.transform.position - departure;
        offset.y = -0.1f;
        var movement = walkableDeck.AddComponent<PlatformMovementX>();
        movement.speed = 8f;
        movement.waitTime = 5f;
        movement.ConfigureRoute(departure + offset, arrival + offset);
    }

    private static Vector3 FindDock(Collider ground, Vector3 otherIsland)
    {
        Vector3 center = ground.bounds.center;
        Vector3 direction = Vector3.ProjectOnPlane(otherIsland - center, Vector3.up).normalized;
        TryGround(ground, center, out Vector3 dock);
        for (float distance = 2f; distance <= ground.bounds.extents.magnitude; distance += 2f)
        {
            if (TryGround(ground, center + direction * distance, out Vector3 point))
                dock = point;
        }
        return dock;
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
        GameObject gold, GameObject bones, GameObject pedestal, bool central)
    {
        Bounds bounds = island.bounds;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 flank = Vector3.right * (side * bounds.extents.x * 0.4f);
            Vector3 forward = Vector3.forward * (bounds.extents.z * 0.38f);
            Vector3 landmark = bounds.center + flank - forward;
            PlaceProp(central ? pedestal : ruins, island, landmark, 2.3f, side * 35f);
            PlaceProp(torch, island, landmark + forward * 0.35f, 3.5f, side * 90f);
            PlaceProp(central ? gold : bones, island, bounds.center + flank + forward * 0.5f, 3f, side * 55f);
            PlaceProp(bones, island, bounds.center + flank * 1.35f - forward * 0.5f, 2f, side * 110f);
        }
    }

    private void LateUpdate()
    {
        if (finished || player == null)
            return;

        for (int i = coins.Count - 1; i >= 0; i--)
        {
            Transform coin = coins[i];
            coin.Rotate(0f, 100f * Time.deltaTime, 0f, Space.World);
            Vector3 pickupPosition = player.transform.position + Vector3.up;
            if ((pickupPosition - coin.position).sqrMagnitude <= 4f)
            {
                scoring?.AddPoints(5);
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

    private int RemainingDragons()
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
