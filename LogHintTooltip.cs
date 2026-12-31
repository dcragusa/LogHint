using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LogHint
{
    public class LogHintTooltip : MonoBehaviour
    {
        private static readonly Color ColBorder = new Color(0.22f, 0.88f, 0.94f, 0.98f);
        private static readonly Color ColBg = new Color(0.05f, 0.09f, 0.14f, 0.96f);
        private static readonly Vector3[] sCorners = new Vector3[4];

        private static LogHintTooltip sInstance;

        private RectTransform _hostRect;
        private RectTransform _rootRect;
        private TextMeshProUGUI _text;
        private MonoBehaviour _owner;

        public static void Show(MonoBehaviour owner, RectTransform anchorRect, TMP_FontAsset font, string text)
        {
            if (owner == null || anchorRect == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            Canvas hostCanvas = anchorRect.GetComponentInParent<Canvas>();
            RectTransform hostRect = hostCanvas != null ? (hostCanvas.rootCanvas ?? hostCanvas).GetComponent<RectTransform>() : null;
            if (hostRect == null)
            {
                return;
            }

            if (sInstance == null || sInstance._hostRect != hostRect)
            {
                HideAll();
                var hostGo = new GameObject("LYNX_LogHintTooltip", typeof(RectTransform));
                hostGo.transform.SetParent(hostRect, false);
                sInstance = hostGo.AddComponent<LogHintTooltip>();
                sInstance.Build(hostRect);
            }

            sInstance.Display(owner, anchorRect, font, text);
        }

        public static void Hide(MonoBehaviour owner)
        {
            if (sInstance == null || sInstance._owner != owner)
            {
                return;
            }

            sInstance._owner = null;
            sInstance.gameObject.SetActive(false);
        }

        public static void HideAll()
        {
            if (sInstance == null)
            {
                return;
            }

            var inst = sInstance;
            sInstance = null;
            inst._owner = null;
            Destroy(inst.gameObject);
        }

        private void Build(RectTransform hostRect)
        {
            _hostRect = hostRect;
            _rootRect = GetComponent<RectTransform>();
            _rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            _rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            _rootRect.pivot = new Vector2(0f, 0.5f);
            _rootRect.localScale = Vector3.one;
            _rootRect.localRotation = Quaternion.identity;

            int layer = hostRect.gameObject.layer;
            gameObject.layer = layer;
            gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var borderImg = gameObject.AddComponent<Image>();
            borderImg.color = ColBorder;
            borderImg.raycastTarget = false;

            var borderLayout = gameObject.AddComponent<HorizontalLayoutGroup>();
            borderLayout.padding = new RectOffset(2, 2, 2, 2);
            borderLayout.childControlWidth = true;
            borderLayout.childControlHeight = true;
            borderLayout.childForceExpandWidth = true;
            borderLayout.childForceExpandHeight = true;

            var fitter = gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.layer = layer;
            fillGo.transform.SetParent(transform, false);

            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = ColBg;
            fillImg.raycastTarget = false;

            var fillLayout = fillGo.AddComponent<HorizontalLayoutGroup>();
            fillLayout.padding = new RectOffset(10, 10, 5, 5);
            fillLayout.childControlWidth = true;
            fillLayout.childControlHeight = true;
            fillLayout.childForceExpandWidth = false;
            fillLayout.childForceExpandHeight = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.layer = layer;
            textGo.transform.SetParent(fillGo.transform, false);

            _text = textGo.AddComponent<TextMeshProUGUI>();
            _text.fontSize = 15f;
            _text.color = Color.white;
            _text.enableWordWrapping = false;
            _text.alignment = TextAlignmentOptions.MidlineLeft;
            _text.raycastTarget = false;

            gameObject.SetActive(false);
        }

        private void Display(MonoBehaviour owner, RectTransform anchorRect, TMP_FontAsset font, string text)
        {
            _owner = owner;
            if (font != null && _text.font != font)
            {
                _text.font = font;
            }
            _text.text = text;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rootRect);

            anchorRect.GetWorldCorners(sCorners);
            Vector3 topLeft = _hostRect.InverseTransformPoint(sCorners[1]);
            Vector3 topRight = _hostRect.InverseTransformPoint(sCorners[2]);
            Vector3 botRight = _hostRect.InverseTransformPoint(sCorners[3]);

            float centerY = (topRight.y + botRight.y) * 0.5f;
            float tipWidth = _rootRect.rect.width;
            float halfHeight = _rootRect.rect.height * 0.5f;
            Rect bounds = _hostRect.rect;
            const float gap = 10f;
            const float margin = 8f;

            float x = topRight.x + gap;
            if (x + tipWidth > bounds.xMax - margin)
            {
                x = topLeft.x - gap - tipWidth;
            }
            x = Mathf.Clamp(x, bounds.xMin + margin, Mathf.Max(bounds.xMin + margin, bounds.xMax - margin - tipWidth));
            float y = Mathf.Clamp(centerY, bounds.yMin + margin + halfHeight, Mathf.Max(bounds.yMin + margin + halfHeight, bounds.yMax - margin - halfHeight));

            _rootRect.localPosition = new Vector3(x, y, 0f);
        }

        private void OnDestroy()
        {
            if (sInstance == this)
            {
                sInstance = null;
            }
        }
    }
}
