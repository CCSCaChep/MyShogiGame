/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

namespace Shogi.Core
{
    /// <summary>
    /// Hợp đồng dịch vụ âm thanh cho phép thay thế hoặc tắt tiếng trong kiểm thử.
    /// </summary>
    public interface IAudioService
    {
        float MasterVolume { get; set; }
        bool IsMuted { get; }
        void ToggleMute();
        void PlayMove();
        void PlayCapture();
        void PlayPromote();
        void PlayCheck();
        void PlayWin();
        void PlayLose();
        void PlayButton();
    }
}