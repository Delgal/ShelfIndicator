using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using ScheduleOne.ItemFramework;
using ScheduleOne.ObjectScripts;
using ScheduleOne.Storage;
using TMPro;
using UnityEngine;

[assembly: MelonInfo(typeof(ShelfIndicator.ShelfIndicatorMod), "Shelf Indicator", "0.3.0", "Delgal")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ShelfIndicator
{
    public class ShelfIndicatorMod : MelonMod
    {
        // Полиця, на яку зараз дивиться гравець
        public static PlaceableStorageEntity AimedRack;

        const float AimDistance = 4f;

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Shelf Indicator loaded!");
        }

        float nextAimCheck;

        public override void OnUpdate()
        {
            // Перевіряємо 10 разів на секунду, а не кожен кадр
            if (Time.time < nextAimCheck)
                return;
            nextAimCheck = Time.time + 0.1f;

            try
            {
                AimedRack = null;
                var cam = Camera.main;
                if (cam == null)
                    return;

                if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, AimDistance))
                    AimedRack = hit.collider.GetComponentInParent<PlaceableStorageEntity>();
            }
            catch (System.Exception e)
            {
                LoggerInstance.Error("Aim check failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(StorageVisualizer), "RefreshVisuals")]
    public static class RefreshVisualsPatch
    {
        static void Postfix(StorageVisualizer __instance, List<ItemSlot> ___itemSlots)
        {
            if (___itemSlots == null || ___itemSlots.Count == 0)
                return;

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
        const string Background = "<mark=#000000AA>";

        public static void Refresh(PlaceableStorageEntity rack, float fill, Dictionary<string, int> totals)
        {
            LabelController label;
            Transform existing = rack.transform.Find(LabelName);

            if (existing == null)
            {
                var go = new GameObject(LabelName);
                go.transform.SetParent(rack.transform, false);

                var tmp = go.AddComponent<TextMeshPro>();
                tmp.alignment = TextAlignmentOptions.Bottom;
                tmp.rectTransform.pivot = new Vector2(0.5f, 0f);   // опорна точка знизу
                tmp.rectTransform.sizeDelta = new Vector2(4f, 1f); // маленька рамка замість 20x5
                tmp.fontSize = 1.5f;

                go.transform.position = GetTopPosition(rack);

                label = go.AddComponent<LabelController>();
                label.Rack = rack;
            }
            else
            {
                label = existing.GetComponent<LabelController>();
            }

            if (label == null)
                return;

            string percent = (fill * 100f).ToString("0") + "%";

            if (totals.Count == 0)
            {
                label.Color = Color.gray;
                label.ShortText = Background + "0%";
                label.FullText = Background + "Empty";
            }
            else
            {
                label.Color = fill >= 0.66f ? Color.green : fill >= 0.33f ? Color.yellow : Color.red;
                label.ShortText = Background + percent;

                string lines = string.Join("\n", totals
                    .OrderByDescending(kv => kv.Value)
                    .Select(kv => kv.Key + ": " + kv.Value));

                label.FullText = Background + "<size=130%>" + percent + "</size>\n" + lines;
            }

            label.MarkDirty();
        }

        static Vector3 GetTopPosition(PlaceableStorageEntity rack)
        {
            var renderers = rack.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return rack.transform.position + Vector3.up * 2f;

            Bounds b = renderers[0].bounds;
            foreach (var r in renderers)
                b.Encapsulate(r.bounds);

            return new Vector3(b.center.x, b.max.y + 0.15f, b.center.z);
        }
    }

    // Керує написом: що показувати, коли ховати, куди повертати
    public class LabelController : MonoBehaviour
    {
        const float ShortDistance = 8f;

        public PlaceableStorageEntity Rack;
        public string ShortText = "";
        public string FullText = "";
        public Color Color = Color.white;

        TextMeshPro tmp;
        bool lastAimed;
        bool dirty = true;

        public void MarkDirty()
        {
            dirty = true;
        }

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
            bool aimed = ShelfIndicatorMod.AimedRack == Rack;

            tmp.enabled = aimed || dir.magnitude < ShortDistance;
            if (!tmp.enabled)
                return;

            // Міняємо текст лише коли щось змінилось
            if (dirty || aimed != lastAimed)
            {
                tmp.text = aimed ? FullText : ShortText;
                tmp.color = Color;
                lastAimed = aimed;
                dirty = false;
            }

            transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}