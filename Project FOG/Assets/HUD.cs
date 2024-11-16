using UnityEngine;

public class HUD : MonoBehaviour
{
    [SerializeField] private GameObject showCardButton;
    [SerializeField] private GameObject bidButton;
    [SerializeField] private GameObject bidMenu;

    private void Start()
    {
        showCardButton.SetActive(false);
        bidButton.SetActive(false);
        bidMenu.SetActive(false);
    }
}
