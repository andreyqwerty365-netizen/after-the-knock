using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Small, reusable presentation pieces for the compact shelter HUD and journal.</summary>
    public static class DesignUpdate
    {
        static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();

        public sealed class ResourceValue
        {
            public string Id;
            public string Label;
            public int Amount;
            public ResourceValue(string id, string label, int amount) { Id = id; Label = label; Amount = amount; }
        }

        /// <summary>Creates a compact row of icon/count chips. Keep the returned labels and update their text on refresh.</summary>
        public static Dictionary<string, Text> BuildResourceStrip(Transform parent, IList<ResourceValue> values, Font font, Color paper, Color muted, Color low)
        {
            var row = NewRect("Compact resource HUD", parent);
            row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(0, 1); row.pivot = new Vector2(0, 1);
            row.anchoredPosition = new Vector2(610, -31); row.sizeDelta = new Vector2(Mathf.Max(0, values.Count * 101 - 7), 48);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 7; layout.childAlignment = TextAnchor.MiddleLeft; layout.childControlWidth = false;
            layout.childControlHeight = false; layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
            var result = new Dictionary<string, Text>();
            foreach (var value in values)
            {
                var chip = NewRect("Resource: " + value.Id, row);
                chip.sizeDelta = new Vector2(94, 40);
                var bg = chip.gameObject.AddComponent<Image>(); bg.color = new Color(.035f, .045f, .038f, .74f);
                var le = chip.gameObject.AddComponent<LayoutElement>(); le.minWidth = le.preferredWidth = 94; le.minHeight = le.preferredHeight = 40;
                var icon = new GameObject("Resource icon", typeof(RectTransform), typeof(Image)); icon.transform.SetParent(chip, false);
                var ir = (RectTransform)icon.transform; ir.anchorMin = new Vector2(0, .5f); ir.anchorMax = new Vector2(0, .5f); ir.pivot = new Vector2(0, .5f); ir.anchoredPosition = new Vector2(8, 0); ir.sizeDelta = new Vector2(25, 25);
                var image = icon.GetComponent<Image>(); image.sprite = Icon(value.Id); image.color = paper; image.raycastTarget = false;
                var count = new GameObject("Amount", typeof(RectTransform), typeof(Text)); count.transform.SetParent(chip, false);
                var cr = (RectTransform)count.transform; cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = new Vector2(39, 1); cr.offsetMax = new Vector2(-5, -1);
                var label = count.GetComponent<Text>(); label.font = font; label.fontSize = 19; label.text = value.Amount.ToString(); label.color = value.Amount <= 2 ? low : paper;
                label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false; label.supportRichText = false;
                var tipNode = new GameObject("Resource tooltip", typeof(RectTransform), typeof(Image)); tipNode.transform.SetParent(chip, false);
                var tr = (RectTransform)tipNode.transform; tr.anchorMin = new Vector2(.5f, 0); tr.anchorMax = new Vector2(.5f, 0); tr.pivot = new Vector2(.5f, 1); tr.anchoredPosition = new Vector2(0, -3); tr.sizeDelta = new Vector2(130, 25);
                var tipBg = tipNode.GetComponent<Image>(); tipBg.color = new Color(.035f, .045f, .038f, .97f);
                var tipLabel = new GameObject("Label", typeof(RectTransform), typeof(Text)); tipLabel.transform.SetParent(tipNode.transform, false);
                var tipRect = (RectTransform)tipLabel.transform; tipRect.anchorMin = Vector2.zero; tipRect.anchorMax = Vector2.one; tipRect.offsetMin = new Vector2(4, 0); tipRect.offsetMax = new Vector2(-4, 0);
                var tipText = tipLabel.GetComponent<Text>(); tipText.text = value.Label + "  " + value.Amount; tipText.font = font; tipText.fontSize = 13; tipText.color = muted; tipText.alignment = TextAnchor.MiddleCenter; tipText.raycastTarget = false; tipText.supportRichText = false;
                tipNode.SetActive(false);
                var hover = chip.gameObject.AddComponent<ResourceTooltip>(); hover.Tip = tipNode; hover.TipText = tipText; hover.Label = value.Label; hover.Amount = value.Amount; hover.Count = label;
                result[value.Id] = label;
            }
            return result;
        }

        /// <summary>Updates a count chip and its hover label together.</summary>
        public static void SetResourceAmount(Text amount, int value, Color paper, Color low)
        {
            if (amount == null) return;
            amount.text = value.ToString(); amount.color = value <= 2 ? low : paper;
            var hover = amount.GetComponentInParent<ResourceTooltip>();
            if (hover != null) hover.SetAmount(value);
        }

        /// <summary>Compact selectable journal row with a type mark and clipped summary.</summary>
        public static Button BuildJournalEntry(Transform parent, string type, string title, string summary, bool selected, Font font, Color paper, Color muted, Action onSelect)
        {
            var root = NewRect("Journal entry: " + title, parent);
            var bg = root.gameObject.AddComponent<Image>(); bg.color = selected ? new Color(.30f, .27f, .19f, .86f) : new Color(.06f, .075f, .064f, .72f);
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = bg; button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1, 1, 1, 1); colors.pressedColor = new Color(.72f, .68f, .55f, 1); button.colors = colors;
            button.onClick.AddListener(() => onSelect?.Invoke());
            var mark = NewText("Entry type", root, 18, font, TypeMark(type), TypeColor(type, paper, muted));
            Place(mark.rectTransform, 12, 0, 27, 54); mark.alignment = TextAnchor.MiddleCenter;
            var heading = NewText("Entry title", root, 17, font, title, paper); heading.rectTransform.anchorMin=new Vector2(0,1);heading.rectTransform.anchorMax=Vector2.one;heading.rectTransform.offsetMin=new Vector2(46,-26);heading.rectTransform.offsetMax=new Vector2(-8,-4);heading.alignment=TextAnchor.MiddleLeft;heading.verticalOverflow=VerticalWrapMode.Truncate;
            var detail = NewText("Entry preview", root, 13, font, summary, muted); detail.horizontalOverflow = HorizontalWrapMode.Wrap; detail.verticalOverflow = VerticalWrapMode.Truncate;
            detail.rectTransform.anchorMin = new Vector2(0, 0); detail.rectTransform.anchorMax = new Vector2(1, 1); detail.rectTransform.offsetMin = new Vector2(47, 3); detail.rectTransform.offsetMax = new Vector2(-8, -27);
            var element = root.gameObject.AddComponent<LayoutElement>(); element.minHeight = 54; element.preferredHeight = 54; element.flexibleWidth = 1;
            return button;
        }

        /// <summary>Creates a discreet left-side return control suitable for the lower edge of room art.</summary>
        public static Button BuildReturnControl(Transform parent, string label, Font font, Color paper, Action onClick)
        {
            var root = NewRect("Return control", parent); root.anchorMin = new Vector2(.035f, .012f); root.anchorMax = new Vector2(.29f, .06f); root.offsetMin = root.offsetMax = Vector2.zero;
            var bg = root.gameObject.AddComponent<Image>(); bg.color = new Color(.035f, .043f, .035f, .67f);
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = bg; button.onClick.AddListener(() => onClick?.Invoke());
            var text = NewText("Return label", root, 16, font, "←  " + label, paper); Fill(text.rectTransform); text.alignment = TextAnchor.MiddleLeft; text.rectTransform.offsetMin = new Vector2(14, 0);
            return button;
        }

        static string TypeMark(string type)
        {
            if (type == "contradiction") return "≠";
            if (IsSoundType(type)) return "≋";
            return "◉";
        }
        static bool IsSoundType(string type) => type == "hearsay" || type == "sound" || type == "heard" || type == "rumor" || type == "rumour" || type == "testimony";
        static Color TypeColor(string type, Color paper, Color muted) => type == "contradiction" ? new Color(.78f, .43f, .34f) : IsSoundType(type) ? new Color(.68f, .73f, .59f) : paper;
        static RectTransform NewRect(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
        static Text NewText(string name, Transform parent, int size, Font font, string value, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false); var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.text = value; t.color = color; t.supportRichText = false; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        static void Place(RectTransform r, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = new Vector2(0, .5f); r.pivot = new Vector2(0, .5f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
        static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        static Sprite Icon(string id)
        {
            if (IconCache.TryGetValue(id, out var cached)) return cached;
            const int n = 32; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x - 15.5f) / 15.5f, v = (y - 15.5f) / 15.5f; bool on = false;
                switch (id)
                {
                    case "water": on = (u * u + (v + .2f) * (v + .2f) < .48f) && (v < .58f || u * u + (v + .2f) * (v + .2f) < .23f); break;
                    case "medicine": on = (Math.Abs(u) < .68f && Math.Abs(v) < .22f) || (Math.Abs(v) < .68f && Math.Abs(u) < .22f); break;
                    case "fuel": on = Math.Abs(u) < .52f && Math.Abs(v) < .68f && !(Math.Abs(u) < .2f && Math.Abs(v) < .38f) || (u > .4f && v > .1f && v < .48f); break;
                    case "materials": on = Math.Abs(u) < .65f && Math.Abs(v) < .52f && Math.Abs(v - u * .32f) > .12f; break;
                    case "ammo": on = Math.Abs(u) < .21f && v > -.62f && v < .35f || (u * u + (v - .31f) * (v - .31f) < .045f); break;
                    default: on = v < -.18f && v > -.68f && Math.Abs(u) < .75f || (v > -.2f && v < .56f && Math.Abs(u) < .12f) || (u * u + (v - .5f) * (v - .5f) < .13f); break;
                }
                if (on) pixels[y * n + x] = Color.white;
            }
            tex.SetPixels(pixels); tex.Apply(false, true); var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n); IconCache[id] = sprite; return sprite;
        }

        sealed class ResourceTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public GameObject Tip; public Text TipText; public Text Count; public string Label; public int Amount;
            public void SetAmount(int amount) { Amount = amount; if (TipText != null) TipText.text = Label + "  " + Amount; }
            public void OnPointerEnter(PointerEventData eventData) { if (Tip != null) Tip.SetActive(true); }
            public void OnPointerExit(PointerEventData eventData) { if (Tip != null) Tip.SetActive(false); }
        }
    }
}
