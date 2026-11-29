using UnityEngine;
using TMPro;
using System.Collections;

public class PortalManager : MonoBehaviour
{
    public GemPillar[] pillars;
    public GameObject portal;
    public Transform spawnNivel2;
    public TextMeshProUGUI levelMessage;

    private bool portalActivated = false;
    private bool teleporting = false;

    private void Start()
    {
        if (levelMessage != null)
            levelMessage.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (portalActivated)
            return;

        foreach (GemPillar pillar in pillars)
        {
            if (pillar == null || !pillar.IsActivated())
                return;
        }

        ActivatePortal();
    }

    private void ActivatePortal()
    {
        portalActivated = true;
        portal.SetActive(true);

        Debug.Log("¡Todos los pilares están activados! ¡Portal abierto!");
    }

    public void TeleportPlayer(GameObject player)
    {
        if (!portalActivated || teleporting)
            return;

        StartCoroutine(TeleportCoroutine(player));
    }

    private IEnumerator TeleportCoroutine(GameObject player)
    {
        teleporting = true;

        if (levelMessage != null)
        {
            levelMessage.gameObject.SetActive(true);
            levelMessage.text = "Nivel 2";
        }

        yield return new WaitForSeconds(2f);

        player.transform.position = spawnNivel2.position;
        player.transform.rotation = spawnNivel2.rotation;

        if (levelMessage != null)
            levelMessage.gameObject.SetActive(false);

        teleporting = false;
    }
}