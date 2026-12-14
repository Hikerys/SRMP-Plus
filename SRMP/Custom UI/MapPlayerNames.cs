using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SRMultiplayer
{
    // Follow the markers after movement and scrolling. Keep text outside the zoomed content.
    [DefaultExecutionOrder(100)]
    internal sealed class MapPlayerNames : MonoBehaviour
    {
        private sealed class Label
        {
            public RectTransform Panel;
            public TextMeshProUGUI Name;
            public Rect Avatar;
            public Rect Bounds;
        }

        private readonly List<Label> labels = new List<Label>();
        private RectTransform viewport;
        private TMP_FontAsset font;

        private void Awake()
        {
            viewport = GetComponentInChildren<MapScrollRect>().viewport;
            font = GetComponent<MapUI>().currentLocationNameText.font;
        }

        private Label CreateLabel()
        {
            var panel = new GameObject("SRMP Map Name", typeof(RectTransform), typeof(Image));
            var background = panel.GetComponent<Image>();
            background.transform.SetParent(viewport, false);
            background.color = new Color32(20, 33, 54, 245);
            background.raycastTarget = false;

            var text = new GameObject("Nickname", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(panel.transform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.font = font;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.richText = false;
            text.raycastTarget = false;
            return new Label { Panel = background.rectTransform, Name = text };
        }

        private void LateUpdate()
        {
            int count = 0;
            var area = viewport.rect;
            float scale = viewport.lossyScale.x;
            int size = Mathf.CeilToInt(Mathf.Max(24f, 15f / scale));
            if (Globals.IsMultiplayer)
            {
                foreach (var player in Globals.Players.Values)
                {
                    if (!player || !player.MapDisplay || !player.HasLoaded) continue;
                    var marker = player.MapDisplay.GetMarker();
                    if (!marker || !marker.gameObject.activeInHierarchy) continue;
                    Vector2 center = viewport.InverseTransformPoint(marker.transform.position);
                    if (!area.Contains(center)) continue;

                    if (count == labels.Count) labels.Add(CreateLabel());
                    var label = labels[count++];
                    float width = marker.GetSize().x * marker.transform.lossyScale.x / scale;
                    label.Avatar = new Rect(Vector2.zero, Vector2.one * width) { center = center };
                    label.Name.fontSize = size;
                    label.Name.text = player.Username;
                    label.Name.color = player.IsLocal ? new Color32(255, 227, 139, 255) : Color.white;
                    label.Panel.gameObject.SetActive(true);
                }
            }

            for (int i = count; i < labels.Count; ++i) labels[i].Panel.gameObject.SetActive(false);
            for (int i = 0; i < count; ++i) Place(i, count, area, size);
        }

        // Try below, then above, then successive rows when players share a location.
        private void Place(int index, int count, Rect area, int size)
        {
            var label = labels[index];
            float width = Mathf.Ceil(label.Name.preferredWidth) + size;
            float height = Mathf.Ceil(size * 1.4f);
            float gap = size * 0.2f;
            float x = Mathf.Clamp(label.Avatar.center.x - width / 2, area.xMin + gap, area.xMax - width - gap);
            var box = new Rect(x, 0, width, height);
            for (int row = 0; row <= count * 2; ++row)
            {
                float offset = gap + row * (height + gap);
                box.y = label.Avatar.yMin - height - offset;
                if (Fits(box, area, index, count, gap)) break;
                box.y = label.Avatar.yMax + offset;
                if (Fits(box, area, index, count, gap)) break;
            }
            box.y = Mathf.Clamp(box.y, area.yMin + gap, area.yMax - height - gap);
            label.Bounds = box;
            label.Panel.sizeDelta = box.size;
            label.Panel.localPosition = box.center;
        }

        private bool Fits(Rect box, Rect area, int index, int count, float gap)
        {
            box.yMin -= gap * 0.5f;
            box.yMax += gap * 0.5f;
            if (box.yMin < area.yMin || box.yMax > area.yMax) return false;
            for (int i = 0; i < count; ++i)
            {
                if (box.Overlaps(labels[i].Avatar) || (i < index && box.Overlaps(labels[i].Bounds)))
                    return false;
            }
            return true;
        }
    }
}
