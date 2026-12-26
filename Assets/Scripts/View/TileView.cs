using UnityEngine;
using UnityEngine.EventSystems;
using Shogi.Core;

namespace Shogi.View
{
    public class TileView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private SpriteRenderer overlayRenderer;

        public BoardPos GridPos { get; private set; }
        private System.Action<BoardPos> onClickedCallback;

        public void Init(BoardPos pos, System.Action<BoardPos> onClicked)
        {
            GridPos = pos;
            onClickedCallback = onClicked;
            if (overlayRenderer == null) overlayRenderer = GetComponent<SpriteRenderer>();
            ClearOverlay();
        }

        // Tự động chạy khi người chơi click vào BoxCollider2D của ô này
        public void OnPointerClick(PointerEventData eventData)
        {
            onClickedCallback?.Invoke(GridPos);
        }

        public void SetOverlay(Sprite overlaySprite)
        {
            overlayRenderer.sprite = overlaySprite;
            overlayRenderer.enabled = overlaySprite != null;
        }

        public void ClearOverlay()
        {
            overlayRenderer.sprite = null;
            overlayRenderer.enabled = false;
        }
    }
}