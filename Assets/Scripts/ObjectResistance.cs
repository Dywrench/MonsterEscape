
using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class ObjectResistance : MonoBehaviour
{
    [Header("Resistance")]
    [SerializeField] private int minResistance = 2;
    [SerializeField] private int maxResistance = 5;

    [Header("Dragon Death")]
    [SerializeField] private string deathTrigger = "Die";
    [SerializeField] private float deathDuration = 2f;

    private int resistance;
    private int currentHits;
    private bool isDestroyed;
    private Renderer[] dragonRenderers;
    private Transform dragonRoot;

    private Animator objectAnimator;
    private NavMeshAgent agent;

    void Awake()
    {
        resistance = Random.Range(
            minResistance,
            maxResistance + 1
        );

        currentHits = 0;

        objectAnimator = GetComponentInChildren<Animator>(true);
        agent = GetComponentInChildren<NavMeshAgent>(true);
    }

    public void ReceiveHit(
        string objectTag,
        ShootController shootController)
    {
        if (isDestroyed)
            return;

        if (currentHits == 0 && objectTag == "vase")
            resistance = Random.Range(2, 4);

        currentHits++;

        if (currentHits >= resistance)
        {
            isDestroyed = true;

            StartCoroutine(
                DestroyObject(objectTag, shootController)
            );
        }
    }

    public void ShowDragonHealth(Transform root)
    {
        dragonRoot = root;
        dragonRenderers = root.GetComponentsInChildren<Renderer>();
    }

    private void OnGUI()
    {
        if (dragonRoot == null || dragonRenderers == null || isDestroyed || Event.current.type != EventType.Repaint ||
            Time.timeScale <= 0f)
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        float top = dragonRoot.position.y;
        foreach (Renderer renderer in dragonRenderers)
        {
            if (renderer != null && renderer.enabled && !(renderer is ParticleSystemRenderer))
                top = Mathf.Max(top, renderer.bounds.max.y);
        }

        Vector3 position = dragonRoot.position;
        position.y = top + 0.35f;
        Vector3 screen = camera.WorldToScreenPoint(position);
        if (screen.z <= 0f || !camera.pixelRect.Contains(new Vector2(screen.x, screen.y)))
            return;

        if (Physics.Linecast(camera.transform.position, position, out RaycastHit cover,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            !cover.transform.IsChildOf(dragonRoot) && !cover.transform.CompareTag("Player"))
            return;

        float width = Mathf.Clamp(46f * Screen.height / 720f, 28f, 62f);
        float x = screen.x - width * 0.5f;
        float y = Screen.height - screen.y;
        float remaining = Mathf.Clamp01((resistance - currentHits) / (float)resistance);
        Color previous = GUI.color;
        GUI.color = new Color32(218, 176, 94, 240);
        GUI.DrawTexture(new Rect(x, y, width, 6f), Texture2D.whiteTexture);
        GUI.color = new Color32(42, 18, 19, 255);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, width - 2f, 4f), Texture2D.whiteTexture);
        GUI.color = new Color32(168, 42, 46, 255);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, (width - 2f) * remaining, 4f), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    IEnumerator DestroyObject(
        string objectTag,
        ShootController shootController)
    {
        // DRAGONES
        if (objectTag == "Enemy")
        {
            // Detener el seguimiento.
            EnemyFollow enemyFollow = GetComponent<EnemyFollow>();

            if (enemyFollow != null)
                enemyFollow.StopFollowing();

            shootController?.PlayDragonDeathSound(transform.position);

            // Comprobar el Animator.
            if (objectAnimator == null)
            {
                Debug.LogError("No se encontró Animator en: " + name);
                Destroy(gameObject);
                yield break;
            }

            if (objectAnimator.runtimeAnimatorController == null)
            {
                Debug.LogError("El Animator no tiene Controller: " + objectAnimator.name);
                Destroy(gameObject);
                yield break;
            }

            // Comprobar que existe el parámetro Die.
            bool hasDeathTrigger = false;

            foreach (AnimatorControllerParameter parameter in objectAnimator.parameters)
            {
                if (parameter.name == deathTrigger &&
                    parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasDeathTrigger = true;
                    break;
                }
            }

            if (!hasDeathTrigger)
            {
                Debug.LogError("No existe el Trigger " + deathTrigger +
                               " en el Animator de " + objectAnimator.name);
                Destroy(gameObject);
                yield break;
            }

            // Detener el agente sin deshabilitarlo.
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.isStopped = true;

            // Activar la animación.
            objectAnimator.enabled = true;
            objectAnimator.ResetTrigger(deathTrigger);
            objectAnimator.SetTrigger(deathTrigger);

            Debug.Log("Trigger Die enviado a: " + objectAnimator.name);

            // Esperar antes de mostrar las partículas.
            yield return new WaitForSeconds(1.3f);

            // Mostrar partículas al final de la muerte.
            if (shootController != null)
            {
                shootController.PlayDestroyParticles(
                    objectTag,
                    transform.position
                );
            }

            // Esperar el resto de la animación.
            yield return new WaitForSeconds(deathDuration - 1.3f);

            if (shootController != null)
                shootController.RegisterDestroyedObject(objectTag);

            Destroy(gameObject);
        }

        // JARRONES Y ROCAS
        else
        {
            if (shootController != null)
            {
                shootController.CompleteObjectHit(
                    gameObject,
                    objectTag
                );
            }
            else if (objectTag == "vase")
            {
                MeshRenderer meshRenderer =
                    GetComponent<MeshRenderer>();

                if (meshRenderer != null)
                    meshRenderer.enabled = false;

                foreach (Collider objectCollider in
                    GetComponents<Collider>())
                {
                    objectCollider.enabled = false;
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
