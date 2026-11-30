using System.Collections.Generic;
using Ilumisoft.HealthSystem;
using UnityEngine;
using UnityEngine.AI;

public class PortalTrigger : MonoBehaviour
{
    private const int Level2DragonCount = 10;
    private const float DragonScale = 0.85f;
    private const float SpawnVariationRadius = 12f;

    private PortalManager portalManager;
    private bool level2DragonsSpawned;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            EnterPortal(other.gameObject);
    }

    public void EnterPortal(GameObject player)
    {
        if (player == null ||
            (player.TryGetComponent(out Health health) && !health.IsAlive) ||
            (player.TryGetComponent(out PlayerDeathAndContactDamage checkpoint) && checkpoint.IsInLevel2))
            return;

        if (portalManager == null)
            portalManager = FindFirstObjectByType<PortalManager>();
        if (portalManager == null || !portalManager.CanEnterLevel2)
            return;

        if (TrySpawnLevel2Dragons(player))
            portalManager.TeleportPlayer(player);
    }

    private bool TrySpawnLevel2Dragons(GameObject player)
    {
        if (level2DragonsSpawned)
            return true;

        GameObject level2Monsters = GameObject.Find("/Level2/Monstersl2");
        GameObject level2Platforms = GameObject.Find("/Level2/Platform2");

        if (level2Monsters == null || level2Platforms == null)
        {
            Debug.LogError("No se encontraron Monstersl2 y Platform2 dentro de Level2.");
            return false;
        }

        EnemyFollow[] foundDragons =
            level2Monsters.GetComponentsInChildren<EnemyFollow>(true);

        if (foundDragons.Length < Level2DragonCount)
        {
            Debug.LogError(
                $"Monstersl2 solo contiene {foundDragons.Length} dragones; " +
                $"se necesitan {Level2DragonCount}.");
            return false;
        }

        List<EnemyFollow> dragons = new List<EnemyFollow>(foundDragons);
        Shuffle(dragons);

        Collider[] platforms = level2Platforms.GetComponentsInChildren<Collider>();
        List<Vector3> spawnPoints = BuildSpawnPoints(dragons, platforms);

        if (spawnPoints.Count < Level2DragonCount)
        {
            Debug.LogError(
                $"Solo se encontraron {spawnPoints.Count} puntos validos en el NavMesh.");
            return false;
        }

        var originalPositions = new Vector3[Level2DragonCount];
        var originalActive = new bool[Level2DragonCount];
        for (int i = 0; i < Level2DragonCount; i++)
        {
            EnemyFollow dragon = dragons[i];
            originalPositions[i] = dragon.transform.position;
            originalActive[i] = dragon.gameObject.activeSelf;
            dragon.gameObject.SetActive(true);
            NavMeshAgent agent = dragon.GetComponent<NavMeshAgent>();
            Vector3 point = spawnPoints[i];

            if (agent != null && agent.enabled)
            {
                if (!agent.Warp(point) || !agent.isOnNavMesh)
                {
                    Debug.LogError($"No se pudo colocar {dragon.name} sobre el NavMesh.", dragon);
                    RestoreDragons(dragons, originalPositions, originalActive, i + 1);
                    return false;
                }
            }
            else
            {
                dragon.transform.position = point;
            }

        }

        if (!portalManager.TryStartLevel2Challenge(
                dragons.GetRange(0, Level2DragonCount).ToArray(), level2Platforms.transform, player))
        {
            RestoreDragons(dragons, originalPositions, originalActive, Level2DragonCount);
            return false;
        }

        for (int i = 0; i < dragons.Count; i++)
        {
            EnemyFollow dragon = dragons[i];
            if (i >= Level2DragonCount)
            {
                dragon.gameObject.SetActive(false);
                continue;
            }
            dragon.transform.localScale *= DragonScale;
            dragon.transform.rotation =
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            if (!dragon.CompareTag("Enemy"))
                Debug.LogWarning($"{dragon.name} no conserva el tag Enemy.");
        }

        level2DragonsSpawned = true;
        Debug.Log("10 dragones del nivel 2 asignados a 10 puntos separados de Platform2.");
        return true;
    }

    private static void RestoreDragons(List<EnemyFollow> dragons, Vector3[] positions, bool[] active, int count)
    {
        for (int i = 0; i < count; i++)
        {
            EnemyFollow dragon = dragons[i];
            NavMeshAgent agent = dragon.GetComponent<NavMeshAgent>();
            if (agent == null || !agent.enabled || !agent.Warp(positions[i]))
                dragon.transform.position = positions[i];
            dragon.gameObject.SetActive(active[i]);
        }
    }

    private static List<Vector3> BuildSpawnPoints(List<EnemyFollow> dragons, Collider[] platforms)
    {
        List<Vector3> candidates = new List<Vector3>();

        foreach (EnemyFollow dragon in dragons)
        {
            if (NavMesh.SamplePosition(
                    dragon.transform.position,
                    out NavMeshHit hit,
                    5f,
                    NavMesh.AllAreas) && IsOnLevel2Platform(hit.position, platforms))
            {
                candidates.Add(hit.position);
            }
        }

        List<Vector3> zones = new List<Vector3>(candidates);
        foreach (Vector3 anchor in candidates)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * SpawnVariationRadius;
                Vector3 nearby = anchor + new Vector3(offset.x, 0f, offset.y);
                if (NavMesh.SamplePosition(nearby, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                    IsOnLevel2Platform(hit.position, platforms) &&
                    !NavMesh.Raycast(anchor, hit.position, out _, NavMesh.AllAreas))
                    zones.Add(hit.position);
            }
        }

        Shuffle(zones);
        List<Vector3> points = new List<Vector3>();
        while (points.Count < Level2DragonCount && zones.Count > 0)
        {
            int bestIndex = 0;
            float bestDistance = 0f;
            for (int i = 0; i < zones.Count; i++)
            {
                float nearest = float.PositiveInfinity;
                foreach (Vector3 point in points)
                    nearest = Mathf.Min(nearest, (zones[i] - point).sqrMagnitude);

                if (nearest > bestDistance)
                {
                    bestDistance = nearest;
                    bestIndex = i;
                }
            }

            if (bestDistance < 0.25f)
                break;
            points.Add(zones[bestIndex]);
            zones.RemoveAt(bestIndex);
        }

        return points;
    }

    private static bool IsOnLevel2Platform(Vector3 point, Collider[] platforms)
    {
        Ray ray = new Ray(point + Vector3.up * 2f, Vector3.down);
        foreach (Collider platform in platforms)
        {
            if (platform.enabled && !platform.isTrigger && platform.Raycast(ray, out _, 4f))
                return true;
        }

        return false;
    }

    private static void Shuffle<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (items[i], items[randomIndex]) = (items[randomIndex], items[i]);
        }
    }
}
