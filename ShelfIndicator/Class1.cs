using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using ScheduleOne.ItemFramework;
using ScheduleOne.ObjectScripts;
using ScheduleOne.Storage;
using TMPro;
using UnityEngine;

[assembly: MelonInfo(typeof(ShelfIndicator.ShelfIndicatorMod), "Shelf Indicator", "0.2.0", "Delgal")]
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

    // Після кожного оновлення вмісту полиці оновлюємо напис
    [HarmonyPatch(typeof(StorageVisualizer), "RefreshVisuals")]
    public static class RefreshVisualsPatch
    {
        static void Postfix(StorageVisualizer __instance, List<ItemSlot> ___itemSlots)
        {
            if (___itemSlots == null || ___itemSlots.Count == 0)
                return;

            // Тільки полиці та сховища, не станції
            var rack = __instance.GetComponentInParent<PlaceableStorageEntity>();
            if (rack == null)
                return;

            float fillSum = 0f;
            var totals = new Dictionary<string, int>();

            foreach (var slot in ___itemSlots)
            {
                if (slot == null || slot.ItemInstance == null)
                    continue;

                int qty = slot.Quantity;
                int limit = slot.ItemInstance.StackLimit;
                if (limit > 0)
                    fillSum += (float)qty / limit;

                string name = slot.ItemInstance.Name;
                totals[name] = totals.TryGetValue(name, out int t) ? t + qty : qty;
            }

            float fill = fillSum / ___itemSlots.Count;
            ShelfLabel.Refresh(rack, fill, totals);
        }
    }

    public static class ShelfLabel
    {
        const string LabelName = "ShelfIndicatorLabel";

        public static void Refresh(PlaceableStorageEntity rack, float fill, Dictionary<string, int> totals)
        {
            TextMeshPro tmp;
            Transform existing = rack.transform.Find(LabelName);

            if (existing == null)
            {
                var go = new GameObject(LabelName);
                go.transform.SetParent(rack.transform, false);
                go.transform.position = GetTopPosition(rack);

                tmp = go.AddComponent<TextMeshPro>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 3f;

                go.AddComponent<LabelBillboard>();
            }
            else
            {
                tmp = existing.GetComponent<TextMeshPro>();
            }

            if (tmp == null)
                return;

            if (totals.Count == 0)
            {
                tmp.color = Color.gray;
                tmp.text = "Empty";
                return;
            }

            tmp.color = fill >= 0.66f ? Color.green : fill >= 0.33f ? Color.yellow : Color.red;

            string top = string.Join("\n", totals
                .OrderByDescending(kv => kv.Value)
                .Take(2)
                .Select(kv => kv.Key + ": " + kv.Value));

            tmp.text = (fill * 100f).ToString("0") + "%\n<size=60%>" + top + "</size>";
        }

        // Точка трохи вище за верх полиці
        static Vector3 GetTopPosition(PlaceableStorageEntity rack)
        {
            var renderers = rack.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return rack.transform.position + Vector3.up * 2f;

            Bounds b = renderers[0].bounds;
            foreach (var r in renderers)
                b.Encapsulate(r.bounds);

            return new Vector3(b.center.x, b.max.y + 0.3f, b.center.z);
        }
    }

    // Повертає напис до камери і ховає його здалеку
    public class LabelBillboard : MonoBehaviour
    {
        const float MaxDistance = 10f;
        TextMeshPro tmp;

        void Awake()
        {
            tmp = GetComponent<TextMeshPro>();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || tmp == null)
                return;

            Vector3 dir = transform.position - cam.transform.position;
            tmp.enabled = dir.magnitude < MaxDistance;
            if (tmp.enabled)
                transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}