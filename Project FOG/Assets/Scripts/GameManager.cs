using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public List<Card> deck;
    public List<Player> players;

    public Transform deckPosition;

    public CardSpriteData cardSpriteData;
    public GameObject cardPrefab;

    private Dictionary<string, List<Sprite>> cardSprites;
    
    private void Start()
    {
        InitializeCards();
        ShuffleDeck();
    }

    private void InitializeCards()
    {
        cardSprites = cardSpriteData.GetCardSprites();
        string[] suits = { "Spade", "Club", "Heart", "Daimond" };
        int value = 1;
        Vector3 position = deckPosition.position;
        foreach (string suit in suits)
        {
            for (int rank = 2; rank <= 14; rank++)
            {
                Card newCard = Instantiate(cardPrefab).GetComponent<Card>();
                newCard.SetCard(suit, rank, value, false, cardSprites[suit][rank-2], cardSprites["Back"][0], position);
                deck.Add(newCard);
                position.y += 0.01f;
            }
            value++;
        }
    }

    private void ShuffleDeck()
    {
        for(int i = 0; i < deck.Count; i++)
        {
            Card temp = deck[i];
            int randomIndex = Random.Range(i, deck.Count);
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }

    private void DealDeck()
    {
        for (int i = 0; i < deck.Count; i++)
        {
            players[i%players.Count].AddCardToHand(deck[i]);
        }
    }
}
