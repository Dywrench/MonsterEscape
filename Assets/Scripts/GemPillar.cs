using UnityEngine;
using UnityEngine.InputSystem;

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

        PlayerController playerController = player.GetComponentInParent<PlayerController>();

        if (playerController == null)
            return;

        if (Keyboard.current?.qKey.wasPressedThisFrame == true)
            TryPlaceGem(playerController);
    }

    private void TryPlaceGem(PlayerController playerController)
    {
        if (activated || !playerController.ConsumePillarGem())
            return;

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
        if (other.GetComponentInParent<PlayerController>() != null)
        {
            player = other.gameObject;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == player)
        {
            player = null;
        }
    }
}
