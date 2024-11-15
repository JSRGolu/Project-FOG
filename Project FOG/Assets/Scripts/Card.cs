using UnityEngine;

public class Card : MonoBehaviour
{
    public string suit;
    public int rank;
    public int value;
    public Sprite image;

    public void SetCard(string suit, int rank, int value, Sprite image)
    {
        this.suit = suit;
        this.rank = rank;
        this.value = value;
        GetComponent<SpriteRenderer>().sprite = image;
    }
}
