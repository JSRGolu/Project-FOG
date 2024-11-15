using UnityEngine;

[CreateAssetMenu(fileName = "New Card", menuName = "Scriptable Objects/Card")]
public class Card : ScriptableObject
{
    public string suit;
    public int rank;
    public int value;
    public Sprite image;
}
