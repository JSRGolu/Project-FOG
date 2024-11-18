using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class Player : MonoBehaviour
{
    public int trickNumber;
    public int bidAmount;
    public int amountLeft = 1800;
    public TextMeshProUGUI coinsCount;
    public TextMeshProUGUI playerBidAmount;
    public TextMeshProUGUI playerTrickNumber;

    public bool isHuman;

    public List<Card> hand = new List<Card>();

    private Vector3 shiftValue = new Vector3(0.01f, 0.01f, -0.01f);

    public void AddCardToHand(Card card)
    {
        hand.Add(card);
        card.transform.SetParent(this.transform);
        card.transform.position = transform.position + (shiftValue * (hand.Count-1));
        Vector3 playerRotation = new Vector3(0, transform.rotation.eulerAngles.y, 0);
        Quaternion playerYRotation = Quaternion.Euler(playerRotation);
        card.transform.rotation = playerYRotation;
    }
    
    public void ShowCards()
    {
        Vector3 startingPosition = new Vector3(3, 0, 0);
        for(int i = 0; i < hand.Count; i++)
        {
            string suit = hand[i].suit;
            int rank = hand[i].rank;
            hand[i].SetRenderer(true, suit, rank);
            hand[i].transform.position = transform.position - startingPosition;
            startingPosition.x -= 0.5f;
            startingPosition.z += 0.01f;
        }
    }
}
