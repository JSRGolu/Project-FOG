using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class Card : MonoBehaviour
{
    public string suit;
    public int rank;
    public int value;

    public CardSpriteData cardSpriteData;
    private Dictionary<string, List<Sprite>> cardSprites;

    public void SetCard(string suit, int rank, int value, Vector3 position)
    {
        this.suit = suit;
        this.rank = rank;
        this.value = value;
        transform.position = position;
    }

    public void SetRenderer(bool faceUp, string suit, int rank)
    {
        cardSprites = cardSpriteData.GetCardSprites();
        if (faceUp) GetComponent<SpriteRenderer>().sprite = cardSprites[suit][rank - 2];
        else GetComponent<SpriteRenderer>().sprite = cardSprites["Back"][0];
    }

    public void OnMouseDown()
    {
        Debug.Log("This card is selected " + suit + " of " + rank);
    }
}
