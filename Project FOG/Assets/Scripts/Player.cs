using UnityEngine;
using System.Collections.Generic;

public class Player : MonoBehaviour
{
    public List<Card> hand = new List<Card>();

    public void AddCardToHand(Card card)
    {
        hand.Add(card);
        card.transform.SetParent(this.transform);
        card.transform.position = transform.position;
        Vector3 playerRotation = new Vector3(90, transform.rotation.eulerAngles.y, 0);
        Quaternion playerYRotation = Quaternion.Euler(playerRotation);
        card.transform.rotation = playerYRotation;
    }
}
