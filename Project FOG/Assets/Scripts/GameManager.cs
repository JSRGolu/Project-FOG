using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.XR;

public class GameManager : MonoBehaviour
{
    public List<Card> deck;
    public List<Player> players;

    public Transform deckPosition;
    public GameObject cardPrefab;

    public int currentPlayerIndex;

    public TMP_InputField trickNumber;
    public TextMeshProUGUI bidAmount;

    private void Start()
    {
        InitializeCards();
        ShuffleDeck();
    }

    private void InitializeCards()
    {
        string[] suits = { "Spade", "Club", "Heart", "Daimond" };
        int value = 1;
        Vector3 position = deckPosition.position;
        foreach (string suit in suits)
        {
            for (int rank = 2; rank <= 14; rank++)
            {
                Card newCard = Instantiate(cardPrefab).GetComponent<Card>();
                newCard.SetCard(suit, rank, value, position);
                newCard.SetRenderer(false, suit, rank);
                deck.Add(newCard);
                position.z -= 0.01f;
                position.x += 0.01f;
                position.y += 0.01f;
            }
            value++;
        }
    }

    public void ShuffleDeck()
    {
        for(int i = 0; i < deck.Count; i++)
        {
            Card temp = deck[i];
            int randomIndex = Random.Range(i, deck.Count);
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }

    public void DealDeck()
    {
        for (int i = 0; i < deck.Count; i++)
        {
            players[i%players.Count].AddCardToHand(deck[i]);
        }
    }

    public void OnSubmit()
    {
        int value;
        for( int i = 0; i < players.Count; i++)
        {
            if (players[i].isHuman)
            {
                if(int.TryParse(trickNumber.text, out value)) players[i].trickNumber = value;
                players[i].bidAmount = int.Parse(bidAmount.text);
                players[i].amountLeft -= players[i].bidAmount;
                players[i].coinsCount.text = players[i].amountLeft.ToString();
            }
            else
            {
                AiController(players[i]);
            }
        }
    }

    public void UpdatePlayerBidding()
    {
        for (int i = 0; i < players.Count; i++)
        {
            players[i].playerBidAmount.text = "Bid Amount: " + players[i].bidAmount.ToString();
            players[i].playerTrickNumber.text = "Trick Number: " + players[i].trickNumber.ToString();
        }
    }

    public void AiController(Player player)
    {
        int valueFaceCard = 0;
        for (int i = 0; i < player.hand.Count; i++)
        {
            if (player.hand[i].rank > 10) valueFaceCard++;
        }
        player.trickNumber = Random.Range(1, valueFaceCard);
        player.bidAmount = Random.Range(0, player.amountLeft);
        player.amountLeft -= player.bidAmount;
        player.coinsCount.text = player.amountLeft.ToString();
    }
}
