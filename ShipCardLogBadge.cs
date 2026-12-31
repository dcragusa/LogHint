using BBI.Unity.Game;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LogHint
{
    public class ShipCardLogBadge : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<ShipCardController, GameObject> sDefaultContentRef =
            Plugin.FieldRef<ShipCardController, GameObject>("m_DefaultContent");

        private static readonly AccessTools.FieldRef<ShipCardController, TextMeshProUGUI> sShipNameFieldRef =
            Plugin.FieldRef<ShipCardController, TextMeshProUGUI>("m_ShipNameField");

        private static readonly Vector3[] sWorldCorners = new Vector3[4];

        private GameObject _badgeGo;
        private RectTransform _badgeRect;
        private RectTransform _parentRect;
        private TextMeshProUGUI _shipNameField;
        private string _tooltipText;
        private float _lastRightX;
        private float _lastCenterY;
        private bool _hasAlignedOnce;
        private bool _isHovered;

        public static void AttachAndRefresh(ShipCardController card)
        {
            if (card == null)
            {
                return;
            }

            var badge = card.GetComponent<ShipCardLogBadge>() ?? card.gameObject.AddComponent<ShipCardLogBadge>();
            badge.Refresh(card);
        }

        private void LateUpdate()
        {
            if (_badgeGo != null && _badgeGo.activeInHierarchy)
            {
                AlignWithShipName();
            }
        }

        private void OnDisable()
        {
            if (_isHovered)
            {
                SetHovered(false);
            }
        }

        private void SetHovered(bool hovered)
        {
            _isHovered = hovered;
            if (hovered && !string.IsNullOrEmpty(_tooltipText) && _badgeRect != null && _badgeGo != null && _badgeGo.activeInHierarchy)
            {
                LogHintTooltip.Show(this, _badgeRect, _shipNameField != null ? _shipNameField.font : null, _tooltipText);
            }
            else if (!hovered)
            {
                LogHintTooltip.Hide(this);
            }
        }

        private void EnsureBadgeCreated(ShipCardController card)
        {
            if (_badgeGo != null)
            {
                return;
            }

            var defaultContent = sDefaultContentRef?.Invoke(card);
            Transform parent = defaultContent != null ? defaultContent.transform : card.transform;
            _parentRect = parent as RectTransform;
            _shipNameField = sShipNameFieldRef?.Invoke(card);

            _badgeGo = new GameObject("LYNX_LogHintBadge", typeof(RectTransform));
            _badgeGo.transform.SetParent(parent, false);
            _badgeGo.transform.SetAsLastSibling();
            _badgeGo.layer = parent.gameObject.layer;

            _badgeRect = _badgeGo.GetComponent<RectTransform>();
            _badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            _badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            _badgeRect.pivot = new Vector2(1f, 0.5f);
            _badgeRect.sizeDelta = new Vector2(24f, 24f);
            _badgeRect.localScale = Vector3.one;
            _badgeRect.localRotation = Quaternion.identity;

            _badgeGo.AddComponent<LayoutElement>().ignoreLayout = true;

            var image = _badgeGo.AddComponent<Image>();
            image.sprite = LogHintIconBuilder.GetDataDriveSprite();
            image.preserveAspect = true;
            image.raycastTarget = true;

            _badgeGo.AddComponent<BadgePointerRelay>().Initialize(this, card);
        }

        private void Refresh(ShipCardController card)
        {
            EnsureBadgeCreated(card);
            _shipNameField ??= sShipNameFieldRef?.Invoke(card);

            int count = 0;
            bool uncollected = false;
            ShipPreview preview = card.ShipPreview;
            if (preview != null)
            {
                switch (card.CardType)
                {
                    case ShipCardController.ShipCardType.CurrentShip:
                        count = LogHintEvaluator.CountUncollectedLogsOnCurrentShip(preview, out uncollected);
                        break;
                    case ShipCardController.ShipCardType.AvailableShip:
                    case ShipCardController.ShipCardType.NewShip:
                        count = LogHintEvaluator.CountAvailableLogsForShipType(preview);
                        break;
                }
            }

            _tooltipText = count > 0 ? FormatTooltip(count, uncollected) : null;
            bool show = count > 0;
            _badgeGo.SetActive(show);
            if (show)
            {
                _badgeGo.transform.SetAsLastSibling();
                _hasAlignedOnce = false;
                if (_isHovered)
                {
                    SetHovered(true);
                }
            }
            else if (_isHovered)
            {
                SetHovered(false);
            }
        }

        private static string FormatTooltip(int count, bool uncollected)
        {
            string suffix = count == 1 ? "" : "s";
            return uncollected
                ? $"{count} uncollected log{suffix} on this ship"
                : $"{count} log{suffix} can spawn on this ship";
        }

        private void AlignWithShipName()
        {
            if (_badgeRect == null || _parentRect == null || _shipNameField == null)
            {
                return;
            }

            if (!_hasAlignedOnce)
            {
                _shipNameField.ForceMeshUpdate(false, false);
            }

            Vector3 worldCenter;
            if (_shipNameField.textBounds.size.y > 1f)
            {
                worldCenter = _shipNameField.transform.TransformPoint(_shipNameField.textBounds.center);
            }
            else
            {
                var nameRect = _shipNameField.rectTransform;
                if (nameRect == null || nameRect.rect.height <= 0.5f)
                {
                    return;
                }

                nameRect.GetWorldCorners(sWorldCorners);
                worldCenter = (sWorldCorners[0] + sWorldCorners[1] + sWorldCorners[2] + sWorldCorners[3]) * 0.25f;
            }

            float rightX = _parentRect.rect.xMax - 12f;
            float centerY = _parentRect.InverseTransformPoint(worldCenter).y;
            if (!_hasAlignedOnce || Mathf.Abs(rightX - _lastRightX) > 0.1f || Mathf.Abs(centerY - _lastCenterY) > 0.1f)
            {
                _badgeRect.localPosition = new Vector3(rightX, centerY, 0f);
                _lastRightX = rightX;
                _lastCenterY = centerY;
                _hasAlignedOnce = true;
            }
        }

        private sealed class BadgePointerRelay :
            MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerClickHandler,
            IPointerDownHandler,
            IPointerUpHandler,
            IScrollHandler
        {
            private ShipCardLogBadge _owner;
            private ShipCardController _card;

            public void Initialize(ShipCardLogBadge owner, ShipCardController card)
            {
                _owner = owner;
                _card = card;
            }

            private void Forward<T>(PointerEventData eventData, ExecuteEvents.EventFunction<T> handler)
                where T : IEventSystemHandler
            {
                if (_card != null)
                {
                    ExecuteEvents.ExecuteHierarchy(_card.gameObject, eventData, handler);
                }
            }

            public void OnPointerEnter(PointerEventData e) { _owner?.SetHovered(true); Forward(e, ExecuteEvents.pointerEnterHandler); }
            public void OnPointerExit(PointerEventData e) { _owner?.SetHovered(false); Forward(e, ExecuteEvents.pointerExitHandler); }
            public void OnPointerClick(PointerEventData e) => Forward(e, ExecuteEvents.pointerClickHandler);
            public void OnPointerDown(PointerEventData e) => Forward(e, ExecuteEvents.pointerDownHandler);
            public void OnPointerUp(PointerEventData e) => Forward(e, ExecuteEvents.pointerUpHandler);
            public void OnScroll(PointerEventData e) => Forward(e, ExecuteEvents.scrollHandler);
        }
    }
}
