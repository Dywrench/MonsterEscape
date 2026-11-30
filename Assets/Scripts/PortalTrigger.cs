using System.Collections.Generic;
using Ilumisoft.HealthSystem;
using UnityEngine;
using UnityEngine.AI;

public class PortalTrigger : MonoBehaviour
{
    private const int Level2DragonCount = 10;
    private const int CatIslandDragonCount = 5;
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
        var statue = GameObject.Find("/SM_St2");
        var islands = Level2Challenge.FindIslands(level2Platforms.transform);
        Collider catIsland = statue != null
            ? Level2Challenge.FindNearestIsland(islands, statue.transform.position)
            : null;
        if (catIsland == null)
        {
            Debug.LogError("No se encontró la plataforma de la estatua.");
            return false;
        }

        // Keep the same dragons on each side of the level.
        dragons = dragons.FindAll(d => !IsAboveIsland(d.transform.position, catIsland));
        var catDragons = new List<EnemyFollow>(foundDragons).FindAll(d => IsAboveIsland(d.transform.position, catIsland));
        int startingCount = Level2DragonCount - CatIslandDragonCount;
        if (dragons.Count < startingCount || catDragons.Count < CatIslandDragonCount)
        {
            Debug.LogError($"Se esperaban cinco dragones por sector: inicio {dragons.Count}, estatua {catDragons.Count}.");
            return false;
        }
        Shuffle(catDragons);
        var reserves = dragons.GetRange(startingCount, dragons.Count - startingCount);
        reserves.AddRange(catDragons.GetRange(CatIslandDragonCount, catDragons.Count - CatIslandDragonCount));
        dragons.RemoveRange(startingCount, dragons.Count - startingCount);
        dragons.AddRange(catDragons.GetRange(0, CatIslandDragonCount));
        dragons.AddRange(reserves);

        Collider[] platforms = level2Platforms.GetComponentsInChildren<Collider>();
        List<Vector3> spawnPoints = BuildSpawnPoints(dragons, platforms, level2Platforms.transform.parent, catIsland, statue);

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

    private static List<Vector3> BuildSpawnPoints(List<EnemyFollow> dragons, Collider[] platforms, Transform level, Collider catIsland, GameObject statue)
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

        Physics.SyncTransforms();
        var obstacles = level.GetComponentsInChildren<NavMeshObstacle>();
        Renderer[] statueMeshes = statue != null ? statue.GetComponentsInChildren<Renderer>() : System.Array.Empty<Renderer>();

        var zones = candidates.FindAll(point => IsClear(point));
        foreach (Vector3 anchor in candidates)
        {
            for (int attempt = 0; attempt < 32; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * SpawnVariationRadius;
                Vector3 nearby = anchor + new Vector3(offset.x, 0f, offset.y);
                if (NavMesh.SamplePosition(nearby, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                    IsOnLevel2Platform(hit.position, platforms) &&
                    IsClear(hit.position))
                    zones.Add(hit.position);
            }
        }

        var catZones = zones.FindAll(point => IsAboveIsland(point, catIsland, 1f) && IsClear(point, 4f));
        // Sample the whole walkable island so seeds next to rocks cannot starve the available points.
        Bounds bounds = catIsland.bounds;
        for (int attempt = 0; attempt < 384; attempt++)
        {
            var hint = new Vector3(Random.Range(bounds.min.x, bounds.max.x), bounds.center.y,
                Random.Range(bounds.min.z, bounds.max.z));
            if (!catIsland.Raycast(new Ray(hint + Vector3.up * (bounds.extents.y + 2f), Vector3.down),
                    out var floor, bounds.size.y + 4f) ||
                !NavMesh.SamplePosition(floor.point, out var hit, 1.5f, NavMesh.AllAreas) ||
                !IsAboveIsland(hit.position, catIsland, 1f) ||
                !IsClear(hit.position, 4f))
                continue;

            catZones.Add(hit.position);
        }

        zones.RemoveAll(point => IsAboveIsland(point, catIsland));
        var points = PickSpreadPoints(zones, Level2DragonCount - CatIslandDragonCount);
        var catPoints = PickSpreadPoints(catZones, CatIslandDragonCount);
        if (points.Count != Level2DragonCount - CatIslandDragonCount || catPoints.Count != CatIslandDragonCount)
        {
            Debug.LogError($"Puntos libres por sector: inicio {points.Count}, estatua {catPoints.Count}.");
            return new List<Vector3>();
        }
        points.AddRange(catPoints);
        return points;

        bool IsClear(Vector3 point, float clearance = 1.5f)
        {
            if (NavMesh.FindClosestEdge(point, out var edge, NavMesh.AllAreas) && edge.distance < clearance)
                return false;

            foreach (var obstacle in obstacles)
            {
                if (!obstacle.enabled)
                    continue;

                var local = obstacle.transform.InverseTransformPoint(point + Vector3.up) - obstacle.center;
                Vector3 half = obstacle.shape == NavMeshObstacleShape.Box
                    ? obstacle.size * 0.5f
                    : new Vector3(obstacle.radius, obstacle.height * 0.5f, obstacle.radius);
                var scale = obstacle.transform.lossyScale;
                if (Mathf.Abs(local.x) <= half.x + clearance / Mathf.Abs(scale.x) &&
                    Mathf.Abs(local.y) <= half.y + clearance / Mathf.Abs(scale.y) &&
                    Mathf.Abs(local.z) <= half.z + clearance / Mathf.Abs(scale.z))
                    return false;
            }

            foreach (var mesh in statueMeshes)
            {
                Bounds bounds = mesh.bounds;
                bounds.Expand(clearance * 2f);
                if (bounds.Contains(point + Vector3.up))
                    return false;
            }

            foreach (var collider in Physics.OverlapCapsule(point + Vector3.up * (clearance + 0.5f),
                point + Vector3.up * (clearance + 1.5f), clearance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (collider.GetComponentInParent<EnemyFollow>() != null)
                    continue;
                return false;
            }

            return true;
        }
    }

    private static bool IsAboveIsland(Vector3 point, Collider island, float heightTolerance = float.PositiveInfinity)
    {
        Bounds bounds = island.bounds;
        Vector3 origin = new Vector3(point.x, bounds.max.y + 2f, point.z);
        return island.Raycast(new Ray(origin, Vector3.down), out var ground, bounds.size.y + 4f) &&
            Mathf.Abs(point.y - ground.point.y) <= heightTolerance;
    }

    private static List<Vector3> PickSpreadPoints(List<Vector3> zones, int count)
    {
        Shuffle(zones);
        var points = new List<Vector3>(count);
        while (points.Count < count && zones.Count > 0)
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
