using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public List<Card> deck;

    public CardSpriteData cardSpriteData;
    public GameObject cardPrefab;

    private Dictionary<string, List<Sprite>> cardSprites;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        InitializeCards();
        for (int i = 0; i < deck.Count; i++)
        {
            Debug.Log("Card " + deck[i].rank + " of " + deck[i].suit + " having value, " + deck[i].value);
        }
    }

    private void InitializeCards()
    {
        cardSprites = cardSpriteData.GetCardSprites();
        string[] suits = { "Spade", "Club", "Heart", "Daimond" };
        int value = 1;
        foreach (string suit in suits)
        {
            for (int rank = 2; rank <= 14; rank++)
            {
                Card newCard = Instantiate(cardPrefab).GetComponent<Card>();
                newCard.SetCard(suit, rank, value, cardSprites[suit][rank-2]);
                deck.Add(newCard);
            }
            value++;
        }
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
}
