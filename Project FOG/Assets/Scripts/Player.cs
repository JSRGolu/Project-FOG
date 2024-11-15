using UnityEngine;
using System.Collections.Generic;

public class Player : MonoBehaviour
{
    public bool isHuman;

    public List<Card> hand = new List<Card>();

    public CardSpriteData cardSpriteData;
    private Dictionary<string, List<Sprite>> cardSprites;

    public void AddCardToHand(Card card)
    {
        hand.Add(card);
        card.transform.SetParent(this.transform);
        card.transform.position = transform.position;
        Vector3 playerRotation = new Vector3(90, transform.rotation.eulerAngles.y, 0);
        Quaternion playerYRotation = Quaternion.Euler(playerRotation);
        card.transform.rotation = playerYRotation;
    }
    
    public void ShowCards()
    {
        cardSprites = cardSpriteData.GetCardSprites();
        Vector3 startingPosition = new Vector3(3, 0, 0);
        for(int i = 0; i < hand.Count; i++)
        {
            string suit = hand[i].suit;
            int rank = hand[i].rank;
            hand[i].SetRenderer(true, suit, rank);
            hand[i].transform.position = transform.position - startingPosition;
            startingPosition.x -= 0.5f;
            startingPosition.y -= 0.01f;
        }
    }
}
