/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;

namespace Shogi.UI
{
    /// <summary>
    /// Chạy hoạt ảnh lặp từng frame từ mảng Sprite cho UI Image (dùng cho icon đồng hồ cát).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 6f;
        [SerializeField] private bool playOnEnable = true;

        private Image targetImage;
        private int currentFrame;
        private float timer;
        private bool isPlaying;

        private void Awake()
        {
            targetImage = GetComponent<Image>();
        }

        private void OnEnable()
        {
            isPlaying = playOnEnable;
            ApplyFrame(currentFrame);
        }

        private void Update()
        {
            if (!isPlaying || frames == null || frames.Length <= 1 || fps <= 0f)
                return;

            timer += Time.unscaledDeltaTime;
            float frameDuration = 1f / fps;
            if (timer >= frameDuration)
            {
                timer -= frameDuration;
                currentFrame = (currentFrame + 1) % frames.Length;
                ApplyFrame(currentFrame);
            }
        }

        public void SetPlaying(bool playing)
        {
            isPlaying = playing;
            if (!playing)
            {
                timer = 0f;
            }
        }

        public void ResetToFirstFrame()
        {
            currentFrame = 0;
            timer = 0f;
            ApplyFrame(0);
        }

        private void ApplyFrame(int index)
        {
            if (targetImage == null || frames == null || frames.Length == 0) return;
            targetImage.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }
    }
}