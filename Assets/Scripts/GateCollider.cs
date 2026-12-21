using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GateCollider : MonoBehaviour
{
    [SerializeField] private Transform teleportTarget;
    [SerializeField] private TMP_Text interactionText;
    [SerializeField] private string interactionString;
    [SerializeField] private Image panel;
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private GameObject player;

    private bool isPlayerNearby;
    private bool isTransitioning;

    private Rigidbody playerRb;

    private void Awake()
    {
        if (player != null)
            playerRb = player.GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (isPlayerNearby && !isTransitioning &&
            Input.GetKeyDown(KeyCode.E))
        {
            StartCoroutine(OpenPanelAndTeleport());
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        isPlayerNearby = true;

        if (interactionText != null)
        {
            interactionText.gameObject.SetActive(true);
            interactionText.text = interactionString;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        isPlayerNearby = false;

        if (interactionText != null)
        {
            interactionText.gameObject.SetActive(false);
            interactionText.text = "";
        }
    }

    private IEnumerator OpenPanelAndTeleport()
    {
        if (teleportTarget == null || player == null || panel == null)
            yield break;

        isTransitioning = true;

        if (interactionText != null)
            interactionText.gameObject.SetActive(false);

        panel.gameObject.SetActive(true);
        SetPanelAlpha(0f);

        yield return FadePanel(1f);

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        player.transform.position = teleportTarget.position;

        if(player.transform.position != teleportTarget.position)
        {
            interactionText.text = "Player position did not update correctly. Please try again.";
        }

        yield return new WaitForFixedUpdate();

        yield return FadePanel(0f);

        panel.gameObject.SetActive(false);

        isTransitioning = false;
    }

    private IEnumerator FadePanel(float targetAlpha)
    {
        Color color = panel.color;
        float startAlpha = color.a;

        if (fadeDuration <= 0f)
        {
            SetPanelAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            SetPanelAlpha(
                Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration)
            );

            yield return null;
        }

        SetPanelAlpha(targetAlpha);
    }

    private void SetPanelAlpha(float alpha)
    {
        Color color = panel.color;
        color.a = alpha;
        panel.color = color;
    }
}
