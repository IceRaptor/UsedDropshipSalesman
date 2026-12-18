using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UsedDropshipSalesman.Data
{
    public class UDSSaveData
    {
        public Dictionary<String, List<String>> PurchasedUpgrades = [];
        public String CurrentDropshipId = ModConsts.FALLBACK_DROPSHIP_ID;
        public bool prefabDonorIsLeopard = true;
        public List<String> PurchasedPersistentUpgrades = [];

        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"CurrentDropship: {CurrentDropshipId}  prefabDonorIsLeopard: {prefabDonorIsLeopard}");
            sb.Append($"Persistent Upgrades: [{String.Join(",", PurchasedPersistentUpgrades)}] ");
            foreach (KeyValuePair<String, List<String>> kvp in PurchasedUpgrades)
            {
                sb.Append($"Upgrades for dropship: {kvp.Value}: '{String.Join(", ", kvp.Value)}'");
            }
            return sb.ToString();
        }

        public void Reset()
        {
            PurchasedUpgrades = [];
            CurrentDropshipId = ModConsts.FALLBACK_DROPSHIP_ID;
        }
    }
}
