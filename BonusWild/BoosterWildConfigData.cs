using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FH
{
    [CreateAssetMenu(fileName = "BoosterWildConfigData", menuName = "FH/Booster Wild Config", order = 1)]
    public class BoosterWildConfigData : ScriptableObject
    {
        public enum BoosterType
        {
            CashBoost,
            Multiplier
        }

        [System.Serializable]
        public class BoosterTier
        {
            public BoosterType type;

            [Tooltip("Cash amount OR multiplier value depending on type")]
            public int value;

            // Editor helper
            public string DisplayLabel =>
                type == BoosterType.Multiplier ? $"x{value}" : $"₹{value}";
        }

        [Header("Booster Tiers (index-driven, UI order)")]
        [SerializeField]
        private List<BoosterTier> tiers = new List<BoosterTier>
        {
            // ---- Cash Boost (green eggs) ----
            new BoosterTier { type = BoosterType.CashBoost, value = 2500 },
            new BoosterTier { type = BoosterType.CashBoost, value = 1000 },
            new BoosterTier { type = BoosterType.CashBoost, value = 700 },
            new BoosterTier { type = BoosterType.CashBoost, value = 10000 },
            new BoosterTier { type = BoosterType.CashBoost, value = 2500 },

            // ---- Multiplier (blue eggs) ----
            new BoosterTier { type = BoosterType.Multiplier, value = 2 },
            new BoosterTier { type = BoosterType.Multiplier, value = 3 },
            new BoosterTier { type = BoosterType.Multiplier, value = 5 },
            new BoosterTier { type = BoosterType.Multiplier, value = 10 },
            new BoosterTier { type = BoosterType.Multiplier, value = 25 },
        };

        public IReadOnlyList<BoosterTier> Tiers => tiers;

        // -------- Index-based getters --------

        public BoosterType GetBoosterTypeByIndex(int index) =>
            index >= 0 && index < tiers.Count ? tiers[index].type : default;

        public int GetBoosterValueByIndex(int index) =>
            index >= 0 && index < tiers.Count ? tiers[index].value : 0;

        public bool IsMultiplier(int index) =>
            index >= 0 && index < tiers.Count &&
            tiers[index].type == BoosterType.Multiplier;

        public bool IsCashBoost(int index) =>
            index >= 0 && index < tiers.Count &&
            tiers[index].type == BoosterType.CashBoost;

        // -------- Safety / Inspector cleanup --------
        private void OnValidate()
        {
            if (tiers == null)
                tiers = new List<BoosterTier>();

            // Remove null entries only (ordering is intentional here)
            tiers = tiers.Where(t => t != null).ToList();
        }
    }
    }

