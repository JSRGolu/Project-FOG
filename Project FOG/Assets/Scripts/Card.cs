using UnityEngine;

public class Card : MonoBehaviour
{
    public string suit;
    public int rank;
    public int value;

    public void SetCard(string suit, int rank, int value, bool faceUp, Sprite frontImage, Sprite backImage, Vector3 position)
    {
        this.suit = suit;
        this.rank = rank;
        this.value = value;
        if(faceUp) GetComponent<SpriteRenderer>().sprite = frontImage;
        else GetComponent<SpriteRenderer>().sprite = backImage;
        transform.position = position;
    }
}
