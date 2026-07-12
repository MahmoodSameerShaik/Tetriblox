using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Applies Screen.safeArea to this RectTransform's anchors, so UI respects notches/Dynamic
    /// Island/status bars/gesture-navigation insets on phones, tablets, and foldables. Re-checks
    /// on Update() (cheap Rect comparison, only writes the RectTransform when the safe area or
    /// orientation actually changed - e.g. a device rotation).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaController : MonoBehaviour
    {
        private RectTransform? _rectTransform;
        private Rect _lastSafeArea;
        private ScreenOrientation _lastOrientation;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.orientation != _lastOrientation)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_rectTransform == null) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastOrientation = Screen.orientation;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
        }

        /// <summary>
        /// Retrofits safe-area support onto an existing canvas without restructuring every content-
        /// creation call site: creates a full-screen "SafeArea" child, moves every one of
        /// <paramref name="canvasTransform"/>'s existing children under it, and attaches this
        /// component. Call once at the end of a Presenter's CreateUI(), after all content has
        /// already been parented under the canvas.
        /// </summary>
        public static Transform WrapExistingChildren(Transform canvasTransform)
        {
            GameObject safeAreaObj = new GameObject("SafeArea", typeof(RectTransform));
            safeAreaObj.transform.SetParent(canvasTransform, false);
            RectTransform rt = safeAreaObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;

            // Iterate backward so removing a child (which shifts later indices down) never skips
            // an unprocessed one. Each reparented child is then explicitly reinserted at index 0
            // of the new parent - SetParent alone always appends at the end, which combined with
            // backward iteration would fully reverse the original sibling order (and therefore the
            // render order: Unity UI draws later siblings on top, so the background layer built
            // first would end up rendered last, on top of every button/text in the menu).
            int childCount = canvasTransform.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                Transform child = canvasTransform.GetChild(i);
                if (child == safeAreaObj.transform) continue;
                child.SetParent(safeAreaObj.transform, true);
                child.SetSiblingIndex(0);
            }

            safeAreaObj.AddComponent<SafeAreaController>();
            return safeAreaObj.transform;
        }
    }
}
