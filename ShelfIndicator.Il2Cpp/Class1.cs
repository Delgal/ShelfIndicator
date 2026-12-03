// Версія для звичайної гілки гри (IL2CPP)
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Storage;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ShelfIndicator.ShelfIndicatorMod), "Shelf Indicator", "0.9.0", "Delgal")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ShelfIndicator
{
    public enum SortMode
    {
        MostFirst,
        LeastFirst,
        Alphabetical
    }

    // Групи сховищ, які можна вмикати окремо
    public enum StorageKind
    {
        Placed,
        Surface,
        Other,
        Cash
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
        public static MelonPreferences_Entry<bool> ShowPlaced;
        public static MelonPreferences_Entry<bool> ShowSurface;
        public static MelonPreferences_Entry<bool> ShowOther;
        public static MelonPreferences_Entry<bool> ShowCash;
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
            ShowPlaced = cat.CreateEntry("02b_ShowPlaced", true, "Placed storage",
                "Storage racks, cabinets, safes, briefcases");
            ShowSurface = cat.CreateEntry("02c_ShowSurface", true, "Tables & wall shelves",
                "Storage on tables and wall shelves");
            ShowOther = cat.CreateEntry("02d_ShowOther", true, "Other storage",
                "Dead drops and built-in storage");
            ShowCash = cat.CreateEntry("02e_ShowCash", true, "Cash storage",
                "Briefcases and other storage holding only cash");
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
        // Сховище, на яке зараз дивиться гравець
        public static Transform AimedAnchor;

        // Камера, знайдена раз на кадр (а не окремо для кожного напису)
        public static Camera Cam;

        float nextAimCheck;

        public override void OnInitializeMelon()
        {
            // У IL2CPP свої класи-компоненти треба "зареєструвати" в грі
            ClassInjector.RegisterTypeInIl2Cpp<LabelController>();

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
            Cam = Camera.main;

            // Оновлюємо сховища, які змінилися за цей кадр
            StorageScanner.ProcessQueue();

            // Перевіряємо 10 разів на секунду, а не кожен кадр
            if (Time.time < nextAimCheck)
                return;
            nextAimCheck = Time.time + 0.1f;

            try
            {
                AimedAnchor = null;
                if (!Settings.Enabled.Value)
                    return;

                var cam = Cam;
                if (cam == null)
                    return;

                if (Physics.Raycast(cam.transform.position, cam.transform.forward,
                        out RaycastHit hit, Settings.AimDistance.Value))
                    AimedAnchor = StorageAnchors.Resolve(hit.collider);
            }
            catch (System.Exception e)
            {
                LoggerInstance.Error("Aim check failed: " + e);
            }
        }
    }

    // Визначає, до якого об'єкта "прив'язати" напис і до якої групи він належить
    public static class StorageAnchors
    {
        public static Transform Resolve(Component c)
        {
            StorageKind kind;
            return Resolve(c, out kind);
        }

        public static Transform Resolve(Component c, out StorageKind kind)
        {
            kind = StorageKind.Other;
            if (c == null)
                return null;

            // Стоякові полиці, шафи, сейфи, кейси
            var placeable = c.GetComponentInParent<PlaceableStorageEntity>();
            if (placeable != null)
            {
                kind = StorageKind.Placed;
                return placeable.transform;
            }

            // Столи й настінні полиці
            var surface = c.GetComponentInParent<SurfaceStorageEntity>();
            if (surface != null)
            {
                kind = StorageKind.Surface;
                return surface.transform;
            }

            // Усе інше: нички, вбудовані сховища
            var storage = c.GetComponentInParent<StorageEntity>();
            if (storage != null)
                return storage.transform;

            return null;
        }

        public static bool IsShown(StorageKind kind)
        {
            switch (kind)
            {
                case StorageKind.Placed:
                    return Settings.ShowPlaced.Value;
                case StorageKind.Surface:
                    return Settings.ShowSurface.Value;
                case StorageKind.Cash:
                    return Settings.ShowCash.Value;
                default:
                    return Settings.ShowOther.Value;
            }
        }
    }

    // Вміст сховища змінився — оновлюємо напис
    [HarmonyPatch(typeof(StorageEntity), "ContentsChanged")]
    public static class ContentsChangedPatch
    {
        static void Postfix(StorageEntity __instance)
        {
            // Не рахуємо одразу: при завантаженні сейву це викликається
            // для кожного слота окремо. Збираємо в чергу й рахуємо раз на кадр.
            StorageScanner.Queue(__instance);
        }
    }

    public static class StorageScanner
    {
        // Ключ — адреса об'єкта в грі, щоб одне сховище не потрапило в чергу двічі
        static readonly Dictionary<IntPtr, StorageEntity> pending = new Dictionary<IntPtr, StorageEntity>();
        static readonly List<StorageEntity> buffer = new List<StorageEntity>();

        public static void Queue(StorageEntity storage)
        {
            if (storage != null)
                pending[storage.Pointer] = storage;
        }

        public static void ProcessQueue()
        {
            if (pending.Count == 0)
                return;

            buffer.Clear();
            buffer.AddRange(pending.Values);
            pending.Clear();

            foreach (var storage in buffer)
                Scan(storage);
        }

        public static void Scan(StorageEntity storage)
        {
            try
            {
                if (storage == null || storage.ItemSlots == null || storage.ItemSlots.Count == 0)
                    return;

                // Не показуємо над гравцями (інвентар, рюкзаки з інших модів)
                if (storage.GetComponentInParent<Player>() != null)
                    return;

                StorageKind kind;
                Transform anchor = StorageAnchors.Resolve(storage, out kind);
                if (anchor == null)
                    return;

                float fillSum = 0f;
                float cash = 0f;
                bool hasCash = false;
                var totals = new Dictionary<string, int>();

                var slots = storage.ItemSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    var slot = slots[i];
                    if (slot == null || slot.ItemInstance == null)
                        continue;

                    int qty = slot.Quantity;
                    int limit = slot.ItemInstance.StackLimit;
                    if (limit > 0)
                        fillSum += (float)qty / limit;

                    // Гроші рахуємо сумою в $, а не кількістю пачок
                    var cashInstance = slot.ItemInstance.TryCast<CashInstance>();
                    if (cashInstance != null)
                    {
                        cash += cashInstance.Balance;
                        hasCash = true;
                        continue;
                    }

                    string name = slot.ItemInstance.Name;
                    int t;
                    totals[name] = totals.TryGetValue(name, out t) ? t + qty : qty;
                }

                // Сховища лише з грошима (кейси) — окрема група
                if (hasCash && totals.Count == 0)
                    kind = StorageKind.Cash;

                float fill = fillSum / storage.ItemSlots.Count;
                ShelfLabel.Refresh(anchor, kind, fill, totals, hasCash ? cash : -1f);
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

        public static void Refresh(Transform anchor, StorageKind kind, float fill, Dictionary<string, int> totals, float cash)
        {
            LabelController label;
            Transform existing = anchor.Find(LabelName);

            if (existing == null)
            {
                // Рахуємо верх сховища ДО того, як додати напис
                Vector3 top = GetTopPosition(anchor);

                var go = new GameObject(LabelName);
                go.transform.SetParent(anchor, false);

                var tmp = go.AddComponent<TextMeshPro>();
                tmp.alignment = TextAlignmentOptions.Bottom;
                tmp.rectTransform.pivot = new Vector2(0.5f, 0f);
                tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
                tmp.fontSize = Settings.TextSize.Value;

                label = go.AddComponent<LabelController>();
                label.Anchor = anchor;
                label.LocalTop = anchor.InverseTransformPoint(top);
            }
            else
            {
                label = existing.GetComponent<LabelController>();
            }

            if (label == null)
                return;

            label.Kind = kind;
            label.Fill = fill;
            label.Totals = totals;
            label.Cash = cash;
            label.MarkDirty();
        }

        // Верх сховища (висоту над ним задає налаштування)
        static Vector3 GetTopPosition(Transform anchor)
        {
            var renderers = anchor.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers)
                    b.Encapsulate(r.bounds);
                return new Vector3(b.center.x, b.max.y, b.center.z);
            }

            // Невидимі сховища (вбудовані) — пробуємо колайдери
            var colliders = anchor.GetComponentsInChildren<Collider>();
            if (colliders.Length > 0)
            {
                Bounds b = colliders[0].bounds;
                foreach (var c in colliders)
                    b.Encapsulate(c.bounds);
                return new Vector3(b.center.x, b.max.y, b.center.z);
            }

            return anchor.position + Vector3.up * 0.5f;
        }
    }

    public class LabelController : MonoBehaviour
    {
        // Обов'язковий конструктор для класів, зареєстрованих в IL2CPP
        public LabelController(IntPtr ptr) : base(ptr) { }

        // Усі написи, щоб оновити їх після зміни налаштувань
        static readonly List<LabelController> all = new List<LabelController>();

        public static void RefreshAll()
        {
            foreach (var l in all)
                if (l != null)
                    l.MarkDirty();
        }

        const float FadeTime = 0.5f;

        public Transform Anchor;
        public Vector3 LocalTop;
        public StorageKind Kind;
        public float Fill;
        public float Cash = -1f; // -1 = грошей немає
        public Dictionary<string, int> Totals = new Dictionary<string, int>();

        TextMeshPro tmp;
        bool lastAimed;
        bool dirty = true;
        float shownAt;
        bool wasInRange;
        float nextRangeCheck;

        bool HasCash
        {
            get { return Cash >= 0f; }
        }

        bool IsEmpty
        {
            get { return (Totals == null || Totals.Count == 0) && !HasCash; }
        }

        public void MarkDirty()
        {
            dirty = true;
            shownAt = Time.time; // вміст змінився — показуємо знову
        }

        public void Awake()
        {
            tmp = GetComponent<TextMeshPro>();
            all.Add(this);
        }

        public void OnDestroy()
        {
            all.Remove(this);
        }

        public void LateUpdate()
        {
            if (tmp == null || Anchor == null)
                return;

            if (!Settings.Enabled.Value || !StorageAnchors.IsShown(Kind))
            {
                tmp.enabled = false;
                return;
            }

            var cam = ShelfIndicatorMod.Cam;
            if (cam == null)
                return;

            bool aimed = Settings.ShowDetailsOnAim.Value && ShelfIndicatorMod.AimedAnchor == Anchor;

            // Далекі написи перевіряємо лише 4 рази на секунду
            if (!aimed && !wasInRange && Time.time < nextRangeCheck)
                return;

            // Напис рухається разом зі сховищем (переставили полицю, їде машина)
            transform.position = Anchor.TransformPoint(LocalTop) + Vector3.up * Settings.HeightOffset.Value;

            Vector3 dir = transform.position - cam.transform.position;
            bool inRange = dir.magnitude < Settings.NearbyDistance.Value;
            if (!inRange)
                nextRangeCheck = Time.time + 0.25f;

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

        string Money()
        {
            return "$" + Cash.ToString("N0");
        }

        string BuildShortText()
        {
            if (IsEmpty)
                return "0%";

            // Для сховищ з грошима — відсоток і сума
            if (HasCash)
                return Percent() + "\n<size=70%>" + Money() + "</size>";

            return Percent();
        }

        string BuildFullText()
        {
            if (IsEmpty)
                return "Empty";

            var lines = new List<string>();

            if (HasCash)
                lines.Add("Cash: " + Money());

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

            lines.AddRange(shown.Select(kv => kv.Key + ": " + kv.Value));
            if (max > 0 && list.Count > max)
                lines.Add("<size=80%>+" + (list.Count - max) + " more</size>");

            return "<size=130%>" + Percent() + "</size>\n" + string.Join("\n", lines.ToArray());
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
            Color full, half, low, empty;
            GetPalette(out full, out half, out low, out empty);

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
                    full = Hex("#00FFFF"); half = Hex("#B026FF"); low = Hex("#FF10F0"); empty = Hex("#B0B0B0");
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
        // Свій розбір HEX, бо в IL2CPP-версії гри стандартний може бути вирізаний
        static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex))
                return fallback;

            hex = hex.Trim().TrimStart('#');
            if (hex.Length != 6 && hex.Length != 8)
                return fallback;

            try
            {
                float r = Convert.ToInt32(hex.Substring(0, 2), 16) / 255f;
                float g = Convert.ToInt32(hex.Substring(2, 2), 16) / 255f;
                float b = Convert.ToInt32(hex.Substring(4, 2), 16) / 255f;
                float a = hex.Length == 8 ? Convert.ToInt32(hex.Substring(6, 2), 16) / 255f : 1f;
                return new Color(r, g, b, a);
            }
            catch
            {
                return fallback;
            }
        }
    }
}
