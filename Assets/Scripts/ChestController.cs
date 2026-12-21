using TMPro;
using UnityEngine;

public class ChestController : MonoBehaviour
{
    [SerializeField] private StatesController states;
    [SerializeField] private StatesController.StateNames stateName;
    [SerializeField] private Animator chestAnimator;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private string infoMessage;

    private bool playerInTrigger;
    private bool isOpened;

    private void Awake()
    {
        HideInfoText();
    }

    private void Update()
    {
        if (isOpened || !playerInTrigger || !Input.GetKeyDown(KeyCode.E))
        {
            return;
        }

        if (chestAnimator != null)
        {
            chestAnimator.SetTrigger("Open");
        }

        if (states != null)
        {
            states.SetState(stateName, true);
        }

        HideInfoText();
        isOpened = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        playerInTrigger = true;

        if (infoText != null)
        {
            infoText.text = infoMessage;
            infoText.gameObject.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        playerInTrigger = false;
        HideInfoText();
    }

    private void HideInfoText()
    {
        if (infoText == null)
        {
            return;
        }

        infoText.text = string.Empty;
        infoText.gameObject.SetActive(false);
    }
}
