using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FH
{
    [CreateAssetMenu(fileName = "FreePlayConfigData", menuName = "FH/FreePlay Config", order = 1)]
    public class FreePlayConfigData : ScriptableObject
    {
        [System.Serializable]
        public class FreePlayTier
        {
            [Tooltip("Multiplier value (e.g. 20 means x20)")]
            public int multiplier;

            [Tooltip("Number of free plays awarded for this multiplier")]
            public int freePlays;

            // Helper property for editor display (not serialized)
            public string MultiplierLabel => $"x{multiplier}";
        }

        [Header("Free Play Tiers (highest multiplier first)")]
        [SerializeField]
        private List<FreePlayTier> tiers = new List<FreePlayTier>
        {
            new FreePlayTier { multiplier = 20, freePlays = 100 },
            new FreePlayTier { multiplier = 15, freePlays = 50 },
            new FreePlayTier { multiplier = 10, freePlays = 25 },
            new FreePlayTier { multiplier = 7,  freePlays = 10 },
            new FreePlayTier { multiplier = 5,  freePlays = 7 },
            new FreePlayTier { multiplier = 3,  freePlays = 5 },
            new FreePlayTier { multiplier = 2,  freePlays = 3 }
        };

        // Read-only view for runtime
        public IReadOnlyList<FreePlayTier> Tiers => tiers;

        // Lookup helpers
        public int GetFreePlaysByIndex(int index) =>
      index >= 0 && index < tiers.Count
          ? tiers[index].freePlays
          : 0;

        public int GetMultiplierByIndex(int index) =>
            index >= 0 && index < tiers.Count
                ? tiers[index].multiplier
                : 1;


        // Keep list sorted and remove exact duplicate multipliers in inspector changes
        private void OnValidate()
        {
            if (tiers == null) return;

            // Remove exact duplicate multiplier entries, keep first occurrence
            var seen = new HashSet<int>();
            tiers = tiers.Where(t =>
            {
                if (t == null) return false;
                if (seen.Contains(t.multiplier)) return false;
                seen.Add(t.multiplier);
                return true;
            }).ToList();

            // Sort descending by multiplier (matches the UI image)
            tiers = tiers.OrderBy(t => t.multiplier).ToList();
        }
    }
}

