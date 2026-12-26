/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;

namespace Shogi.UI
{
    /// <summary>
    /// Đồng bộ độ mờ (Brightness Dim) xuyên suốt mọi Scene từ PlayerPrefs.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class BrightnessOverlaySync : MonoBehaviour
    {
        public const string PrefKey = "SHOGI_BRIGHTNESS_DIM";
        private Image overlay;

        private void Awake()
        {
            overlay = GetComponent<Image>();
            overlay.raycastTarget = false;
            ApplyFromPrefs();
        }

        private void OnEnable() => ApplyFromPrefs();

        public void ApplyFromPrefs()
        {
            float dim = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey, 0f));
            Apply(dim);
        }

        public void Apply(float dimValue)
        {
            if (overlay == null) overlay = GetComponent<Image>();
            overlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(dimValue) * 0.6f);
        }
    }
}