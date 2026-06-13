using UnityEngine;

namespace TopDownRPG.Items
{
    public enum ItemType { Heal, Coin, BossKey }

    [CreateAssetMenu(menuName = "TopDownRPG/Item", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        public ItemType type = ItemType.Coin;
        public int amount = 1;
    }
}
