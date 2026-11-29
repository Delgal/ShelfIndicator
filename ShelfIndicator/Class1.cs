using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using ScheduleOne.ItemFramework;
using ScheduleOne.ObjectScripts;
using ScheduleOne.Storage;
using TMPro;
using UnityEngine;

[assembly: MelonInfo(typeof(ShelfIndicator.ShelfIndicatorMod), "Shelf Indicator", "0.7.0", "Delgal")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ShelfIndicator
{
    public enum SortMode
    {
        MostFirst,
        LeastFirst,
        Alphabetical
    }
    public enum ColorPreset
    {
        Classic,
        Colorblind,
        Soft,
        Neon,
        Monochrome,
        Custom
    }   

        // Налаштування, які Mod Manager показує в телефоні.
    // Номери в назвах задають порядок у меню (гравець їх не бачить)
    public static class Settings
    {
        public static MelonPreferences_Entry<bool> Enabled;
        public static MelonPreferences_Entry<bool> ShowDetailsOnAim;
        public static MelonPreferences_Entry<ColorPreset> Preset;
        public static MelonPreferences_Entry<float> TextSize;
        public static MelonPreferences_Entry<float> HeightOffset;
        public static MelonPreferences_Entry<float> NearbyDistance;
        public static MelonPreferences_Entry<float> AimDistance;
        public static MelonPreferences_Entry<float> HideAfter;
        public static MelonPreferences_Entry<bool> ShowBackground;
        public static MelonPreferences_Entry<int> BackgroundOpacity;
        public static MelonPreferences_Entry<int> TextOpacity;
        public static MelonPreferences_Entry<SortMode> SortOrder;
        public static MelonPreferences_Entry<int> MaxItems;
        public static MelonPreferences_Entry<int> GreenFrom;
        public static MelonPreferences_Entry<int> YellowFrom;
        public static MelonPreferences_Entry<string> ColorFull;
        public static MelonPreferences_Entry<string> ColorHalf;
        public static MelonPreferences_Entry<string> ColorLow;
        public static MelonPreferences_Entry<string> ColorEmpty;

        public static void Init()
        {
            var cat = MelonPreferences.CreateCategory("ShelfIndicator", "Shelf Indicator");

            Enabled = cat.CreateEntry("01_Enabled", true, "Enabled",
                "Show labels above storage");
            ShowDetailsOnAim = cat.CreateEntry("02_FullMode", true, "Full mode",
                "Show full contents when looking at a shelf (off = percent only)");
            Preset = cat.CreateEntry("03_ColorPreset", ColorPreset.Classic, "Color preset",
                "Ready-made colors. Colorblind = blue/white/orange. Custom = use HEX colors below");
            TextSize = cat.CreateEntry("04_TextSize", 1.5f, "Text size",
                "Size of the label text");
            HeightOffset = cat.CreateEntry("05_Height", 0.15f, "Label height",
                "Height (meters) of the label above the shelf");
            NearbyDistance = cat.CreateEntry("06_LabelDistance", 8f, "Label distance",
                "How far (meters) percent labels are visible");
            AimDistance = cat.CreateEntry("07_AimDistance", 4f, "Aim distance",
                "How far (meters) you can look at a shelf to see details");
            HideAfter = cat.CreateEntry("08_HideAfter", 5f, "Hide after (sec)",
                "Percent labels fade out after this many seconds (0 = never)");
            ShowBackground = cat.CreateEntry("09_ShowBackground", true, "Show background",
                "Dark background behind the text");
            BackgroundOpacity = cat.CreateEntry("10_BackgroundOpacity", 80, "Background opacity %",
                "0 = transparent, 100 = fully black");
            TextOpacity = cat.CreateEntry("11_TextOpacity", 100, "Text opacity %",
                "0 = invisible, 100 = fully visible");
            SortOrder = cat.CreateEntry("12_SortOrder", SortMode.MostFirst, "Sort order",
                "Order of items in the full label");
            MaxItems = cat.CreateEntry("13_MaxItems", 10, "Max items",
                "How many items to list (0 = all)");
            GreenFrom = cat.CreateEntry("14_FullFrom", 66, "Full from %",
                "Fill % at which the 'full' color is used");
            YellowFrom = cat.CreateEntry("15_HalfFrom", 33, "Half from %",
                "Fill % at which the 'half' color is used (below = 'low')");
            ColorFull = cat.CreateEntry("16_ColorFull", "#00FF00", "Custom color: full",
                "HEX color, used only with 'Custom' preset");
            ColorHalf = cat.CreateEntry("17_ColorHalf", "#FFFF00", "Custom color: half",
                "HEX color, used only with 'Custom' preset");
            ColorLow = cat.CreateEntry("18_ColorLow", "#FF0000", "Custom color: low",
                "HEX color, used only with 'Custom' preset");
            ColorEmpty = cat.CreateEntry("19_ColorEmpty", "#808080", "Custom color: empty",
                "HEX color, used only with 'Custom' preset");
        }
    }

    public class ShelfIndicatorMod : MelonMod
    {
        public static PlaceableStorageEntity AimedRack;
        float nextAimCheck;

        public override void OnInitializeMelon()
        {
            Settings.Init();
            LoggerInstance.Msg("Shelf Indicator loaded!");
        }

        // Викликається, коли гравець зберіг налаштування
        public override void OnPreferencesSaved()
        {
            LabelController.RefreshAll();
        }

        public override void OnUpdate()
        {
            if (Time.time < nextAimCheck)
                return;
            nextAimCheck = Time.time + 0.1f;

            try
            {
                AimedRack = null;
                if (!Settings.Enabled.Value)
                    return;

                var cam = Camera.main;
                if (cam == null)
                    return;

                if (Physics.Raycast(cam.transform.position, cam.transform.forward,
                        out RaycastHit hit, Settings.AimDistance.Value))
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
            try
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
            catch (System.Exception e)
            {
                Melon<ShelfIndicatorMod>.Logger.Error("Label refresh failed: " + e);
            }
        }
    }

    public static class ShelfLabel
    {
        const string LabelName = "ShelfIndicatorLabel";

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
                tmp.rectTransform.pivot = new Vector2(0.5f, 0f);
                tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
                tmp.fontSize = Settings.TextSize.Value;

                label = go.AddComponent<LabelController>();
                label.Rack = rack;
                label.BasePosition = GetTopPosition(rack);
            }
            else
            {
                label = existing.GetComponent<LabelController>();
            }

            if (label == null)
                return;

            label.Fill = fill;
            label.Totals = totals;
            label.MarkDirty();
        }

        // Верх полиці (висоту над ним задає налаштування)
        static Vector3 GetTopPosition(PlaceableStorageEntity rack)
        {
            var renderers = rack.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return rack.transform.position + Vector3.up * 2f;

            Bounds b = renderers[0].bounds;
            foreach (var r in renderers)
                b.Encapsulate(r.bounds);

            return new Vector3(b.center.x, b.max.y, b.center.z);
        }
    }

    public class LabelController : MonoBehaviour
    {
        // Усі написи, щоб оновити їх після зміни налаштувань
        static readonly List<LabelController> all = new List<LabelController>();

        public static void RefreshAll()
        {
            foreach (var l in all)
                if (l != null)
                    l.MarkDirty();
        }

        const float FadeTime = 0.5f;

        public PlaceableStorageEntity Rack;
        public Vector3 BasePosition;
        public float Fill;
        public Dictionary<string, int> Totals = new Dictionary<string, int>();

        TextMeshPro tmp;
        bool lastAimed;
        bool dirty = true;
        float shownAt;
        bool wasInRange;

        bool IsEmpty => Totals == null || Totals.Count == 0;

        public void MarkDirty()
        {
            dirty = true;
            shownAt = Time.time; // вміст змінився — показуємо знову
        }

        void Awake()
        {
            tmp = GetComponent<TextMeshPro>();
            all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void LateUpdate()
        {
            if (tmp == null)
                return;

            if (!Settings.Enabled.Value)
            {
                tmp.enabled = false;
                return;
            }

            var cam = Camera.main;
            if (cam == null)
                return;

            Vector3 dir = transform.position - cam.transform.position;
            bool aimed = Settings.ShowDetailsOnAim.Value && ShelfIndicatorMod.AimedRack == Rack;
            bool inRange = dir.magnitude < Settings.NearbyDistance.Value;

            // Зайшли в радіус або відвели погляд — запускаємо таймер заново
            if (inRange && !wasInRange)
                shownAt = Time.time;
            if (lastAimed && !aimed)
                shownAt = Time.time;
            wasInRange = inRange;

            // Плавне зникання після HideAfter секунд
            float fade = 1f;
            float hideAfter = Settings.HideAfter.Value;
            if (!aimed && hideAfter > 0f)
            {
                float over = Time.time - shownAt - hideAfter;
                fade = 1f - Mathf.Clamp01(over / FadeTime);
            }

            tmp.enabled = aimed || (inRange && fade > 0f);
            if (!tmp.enabled)
                return;

            if (dirty || aimed != lastAimed)
            {
                transform.position = BasePosition + Vector3.up * Settings.HeightOffset.Value;
                tmp.text = BackgroundTag() + (aimed ? BuildFullText() : BuildShortText());
                tmp.color = GetColor();
                tmp.fontSize = Settings.TextSize.Value;
                lastAimed = aimed;
                dirty = false;
            }

            float opacity = Mathf.Clamp(Settings.TextOpacity.Value, 0, 100) / 100f;
            tmp.alpha = fade * opacity;

            transform.rotation = Quaternion.LookRotation(dir);
        }

        string Percent()
        {
            return (Fill * 100f).ToString("0") + "%";
        }

        string BuildShortText()
        {
            return IsEmpty ? "0%" : Percent();
        }

        string BuildFullText()
        {
            if (IsEmpty)
                return "Empty";

            IEnumerable<KeyValuePair<string, int>> items;
            switch (Settings.SortOrder.Value)
            {
                case SortMode.LeastFirst:
                    items = Totals.OrderBy(kv => kv.Value);
                    break;
                case SortMode.Alphabetical:
                    items = Totals.OrderBy(kv => kv.Key);
                    break;
                default:
                    items = Totals.OrderByDescending(kv => kv.Value);
                    break;
            }

            var list = items.ToList();
            int max = Settings.MaxItems.Value;
            var shown = max > 0 ? list.Take(max) : list;

            string lines = string.Join("\n", shown.Select(kv => kv.Key + ": " + kv.Value));
            if (max > 0 && list.Count > max)
                lines += "\n<size=80%>+" + (list.Count - max) + " more</size>";

            return "<size=130%>" + Percent() + "</size>\n" + lines;
        }

        // Тег темного фону з потрібною прозорістю, напр. <mark=#000000CC>
        static string BackgroundTag()
        {
            if (!Settings.ShowBackground.Value)
                return "";

            int a = Mathf.Clamp(Settings.BackgroundOpacity.Value, 0, 100) * 255 / 100;
            if (a == 0)
                return "";
            return "<mark=#000000" + a.ToString("X2") + ">";
        }

        Color GetColor()
        {
            GetPalette(out Color full, out Color half, out Color low, out Color empty);

            if (IsEmpty)
                return empty;

            float p = Fill * 100f;
            if (p >= Settings.GreenFrom.Value)
                return full;
            if (p >= Settings.YellowFrom.Value)
                return half;
            return low;
        }

        // Кольори вибраного пресету
        static void GetPalette(out Color full, out Color half, out Color low, out Color empty)
        {
            switch (Settings.Preset.Value)
            {
                case ColorPreset.Colorblind:
                    full = Hex("#3399FF"); half = Hex("#FFFFFF"); low = Hex("#FF9900"); empty = Hex("#808080");
                    break;
                case ColorPreset.Soft:
                    full = Hex("#7CD992"); half = Hex("#F2D16B"); low = Hex("#F28B82"); empty = Hex("#9E9E9E");
                    break;
                case ColorPreset.Neon:
                    full = Hex("#39FF14"); half = Hex("#FFFF33"); low = Hex("#FF073A"); empty = Hex("#B0B0B0");
                    break;
                case ColorPreset.Monochrome:
                    full = Hex("#FFFFFF"); half = Hex("#BBBBBB"); low = Hex("#777777"); empty = Hex("#555555");
                    break;
                case ColorPreset.Custom:
                    full = ParseColor(Settings.ColorFull.Value, Color.green);
                    half = ParseColor(Settings.ColorHalf.Value, Color.yellow);
                    low = ParseColor(Settings.ColorLow.Value, Color.red);
                    empty = ParseColor(Settings.ColorEmpty.Value, Color.gray);
                    break;
                default: // Classic
                    full = Hex("#00FF00"); half = Hex("#FFFF00"); low = Hex("#FF3333"); empty = Hex("#808080");
                    break;
            }
        }

        static Color Hex(string hex)
        {
            return ParseColor(hex, Color.white);
        }

        // Якщо гравець вписав неправильний колір — беремо стандартний
        static Color ParseColor(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }
    }
}