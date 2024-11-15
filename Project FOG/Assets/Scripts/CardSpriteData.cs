using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "CardSpriteData", menuName = "Scriptable Objects/CardSpriteData")]
public class CardSpriteData : ScriptableObject
{
    public List<Sprite> spadeSprites;
    public List<Sprite> clubSprites;
    public List<Sprite> heartSprites;
    public List<Sprite> daimondSprites;
    public List<Sprite> backSprite;

    public Dictionary<string, List<Sprite>> GetCardSprites()
    {
        return new Dictionary<string, List<Sprite>>
        {
            {"Spade", spadeSprites },
            {"Club", clubSprites },
            {"Heart", heartSprites },
            {"Daimond", daimondSprites },
            {"Back", backSprite }
        };
    }
}
