using UnityEngine;

public class HUD : MonoBehaviour
{
    [SerializeField] private GameObject showCardButton;
    [SerializeField] private GameObject bidButton;
    [SerializeField] private GameObject bidMenu;
    [SerializeField] private GameObject playerBitAmount;
    [SerializeField] private GameObject playerTrickNumber;

    private void Start()
    {
        showCardButton.SetActive(false);
        bidButton.SetActive(false);
        bidMenu.SetActive(false);
        playerBitAmount.SetActive(false);
        playerTrickNumber.SetActive(false);
    }
}
