using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using ScheduleOne.ItemFramework;
using ScheduleOne.Storage;

[assembly: MelonInfo(typeof(ShelfIndicator.ShelfIndicatorMod), "Shelf Indicator", "0.1.0", "Delgal")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ShelfIndicator
{
    public class ShelfIndicatorMod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Shelf Indicator loaded!");
        }
    }

    // Після кожного RefreshVisuals() у грі виконується наш Postfix
    [HarmonyPatch(typeof(StorageVisualizer), "RefreshVisuals")]
    public static class RefreshVisualsPatch
    {
        static void Postfix(StorageVisualizer __instance, List<ItemSlot> ___itemSlots)
        {
            if (___itemSlots == null || ___itemSlots.Count == 0)
                return;

            float fillSum = 0f;
            var totals = new Dictionary<string, int>();

            foreach (var slot in ___itemSlots)
            {
                if (slot == null || slot.ItemInstance == null)
                    continue; // порожній слот = 0%

                int qty = slot.Quantity;
                int limit = slot.ItemInstance.StackLimit;
                if (limit > 0)
                    fillSum += (float)qty / limit;

                string name = slot.ItemInstance.Name;
                totals[name] = totals.TryGetValue(name, out int t) ? t + qty : qty;
            }

            float fill = fillSum / ___itemSlots.Count;
            string contents = totals.Count == 0
                ? "empty"
                : string.Join(", ", totals.Select(kv => kv.Key + ": " + kv.Value));

            Melon<ShelfIndicatorMod>.Logger.Msg(
                "[" + __instance.gameObject.name + "] " + (fill * 100f).ToString("0") + "% | " + contents);
        }
    }
}