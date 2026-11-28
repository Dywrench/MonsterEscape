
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

        currentHits++;

        if (currentHits >= resistance)
        {
            isDestroyed = true;

            StartCoroutine(
                DestroyObject(objectTag, shootController)
            );
        }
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
