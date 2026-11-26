using UnityEngine;

namespace RiftDefense.AR
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ARSafeArea : MonoBehaviour
    {
        Rect lastArea;
        Vector2Int lastSize;
        RectTransform rectTransform;

        void Awake() => rectTransform = GetComponent<RectTransform>();

        void Update()
        {
            var area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x <= 0 || size.y <= 0 || (area == lastArea && size == lastSize)) return;
            rectTransform.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            rectTransform.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastArea = area;
            lastSize = size;
        }
    }
}
