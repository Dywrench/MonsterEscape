using UnityEngine;
using System.Collections;

public class PlatformMovementZ : MonoBehaviour
{
    [Header("Posiciones en Z")]
    public float positionZ1 = -5f;
    public float positionZ2 = 5f;

    [Header("Configuración")]
    public float speed = 2f;
    public float waitTime = 2f;

    private bool movingToPosition2 = true;

    void Start()
    {
        StartCoroutine(MovePlatform());
    }

    IEnumerator MovePlatform()
    {
        while (true)
        {
            // Esperar antes de iniciar el movimiento
            yield return new WaitForSeconds(waitTime);

            float targetZ = movingToPosition2 ? positionZ2 : positionZ1;

            // Mover la plataforma
            while (Mathf.Abs(transform.position.z - targetZ) > 0.01f)
            {
                Vector3 targetPosition = new Vector3(
                    transform.position.x,
                    transform.position.y,
                    targetZ
                );

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPosition,
                    speed * Time.deltaTime
                );

                yield return null;
            }

            // Cambiar la dirección
            movingToPosition2 = !movingToPosition2;
        }
    }
}