using UnityEngine;

public enum CardType
{
    Unit,
    Spell
}

[CreateAssetMenu(fileName = "CardData", menuName = "ArcaneTowers/Card Data")]
public class CardData : ScriptableObject
{
    [Header("Basic Info")]
    public string cardId;
    public string displayName;
    public CardType cardType;
    [Range(1, 10)] public int cost = 3;

    [Header("Visuals & Spawn")]
    public Sprite artwork;
    public GameObject prefab;
}