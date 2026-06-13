using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Player
{
    public class PlayerInventory : MonoBehaviour
    {
        public int Coins { get; private set; }
        public int Bombs { get; private set; }
        public bool HasBossKey { get; private set; }

        private void Start() => GameEvents.RaiseCoinsChanged(Coins);

        public void AddBombs(int amount)
        {
            Bombs += amount;
            GameEvents.RaiseBombsChanged(Bombs);
        }

        public bool UseBomb()
        {
            if (Bombs <= 0) return false;
            Bombs--;
            GameEvents.RaiseBombsChanged(Bombs);
            return true;
        }

        public void AddCoins(int amount)
        {
            Coins += amount;
            GameEvents.RaiseCoinsChanged(Coins);
        }

        public bool SpendCoins(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            GameEvents.RaiseCoinsChanged(Coins);
            return true;
        }

        public void CollectBossKey()
        {
            HasBossKey = true;
            GameEvents.RaiseBossKeyCollected();
        }

        public void UseBossKey()
        {
            HasBossKey = false;
            GameEvents.RaiseBossKeyUsed();
        }
    }
}
