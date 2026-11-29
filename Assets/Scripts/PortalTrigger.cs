using UnityEngine;

public class PortalTrigger : MonoBehaviour
{
    private PortalManager portalManager;

    private void Start()
    {
        portalManager = FindObjectOfType<PortalManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            portalManager.TeleportPlayer(other.gameObject);
        }
    }
}