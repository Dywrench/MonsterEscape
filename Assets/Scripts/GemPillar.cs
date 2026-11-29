using UnityEngine;

public class GemPillar : MonoBehaviour
{
    public Transform gemSlot;
    public Transform interactionPoint;
    public GameObject gemVisual;

    private bool activated = false;
    private GameObject player;

    private void Start()
    {
        if (gemVisual != null)
        {
            gemVisual.SetActive(false);
        }
    }

    private void Update()
    {
        if (activated || player == null)
            return;

        PlayerController playerController = player.GetComponent<PlayerController>();

        if (playerController == null)
            return;

        if (!playerController.HasPillarGems())
            return;

        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (playerController.ConsumePillarGem())
            {
                PlaceGem();
            }
        }
    }

    private void PlaceGem()
    {
        activated = true;

        if (gemVisual != null)
        {
            gemVisual.SetActive(true);
        }

        Debug.Log("¡Pilar activado!");

    }

    public bool IsActivated()
    {
        return activated;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            player = other.gameObject;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            player = null;
        }
    }
}