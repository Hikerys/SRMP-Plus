using System;
using System.Collections.Generic;
using UnityEngine;

namespace SRMultiplayer.Networking
{
    public class NetworkAmmo : Ammo
    {
        public static Dictionary<string, NetworkAmmo> All = new Dictionary<string, NetworkAmmo>();

        public string ID;
        public SiloStorage Silo;

        public NetworkAmmo(SiloStorage silo, HashSet<Identifiable.Id> potentialAmmo, int numSlots, int usableSlots, Predicate<Identifiable.Id>[] slotPreds, Func<Identifiable.Id, int, int> slotMaxCountFunction) : base(potentialAmmo, numSlots, usableSlots, slotPreds, slotMaxCountFunction)
        {
            Silo = silo;
            var landplotLocation = GetInParent<LandPlotLocation>(silo.gameObject);
            if (landplotLocation != null)
            {
                ID = landplotLocation.id;
            }
            else
            {
                ID = GetInParent<GadgetSite>(silo.gameObject).id;
            }
            ID += "-" + silo.name;

            All[ID] = this;
        }

        // A second collector can drain the slot before a queued removal arrives.
        // Never call Ammo.Decrement with an empty slot or relay an unapplied amount.
        internal static int RemoveStored(string id, int index, int requested)
        {
            if (string.IsNullOrEmpty(id) || requested <= 0 ||
                !All.TryGetValue(id, out var ammo) || ammo == null) return 0;
            var slots = ammo.ammoModel?.slots;
            if (slots == null || index < 0 || index >= slots.Length || slots[index] == null) return 0;
            int taken = Math.Min(requested, slots[index].count);
            if (taken <= 0) return 0;
            ammo.Decrement(index, taken);
            return taken;
        }

        private T GetInParent<T>(GameObject obj)
        {
            var cmp = obj.GetComponent<T>();
            if (cmp != null)
            {
                return cmp;
            }
            if (obj.transform.parent != null)
            {
                return GetInParent<T>(obj.transform.parent.gameObject);
            }
            return default(T);
        }
    }
}
