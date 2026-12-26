/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;

namespace Shogi.Core
{
    /// <summary>
    /// Triển khai IAudioService trên Unity AudioSource, hỗ trợ chỉnh âm lượng qua Slider.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundManager : MonoBehaviour, IAudioService
    {
        [Header("Audio Clips")]
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip captureClip;
        [SerializeField] private AudioClip promoteClip;
        [SerializeField] private AudioClip checkClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip loseClip;
        [SerializeField] private AudioClip buttonClip;

        private AudioSource audioSource;

        public float MasterVolume
        {
            get => GameConfig.MasterVolume;
            set => GameConfig.MasterVolume = value;
        }

        public bool IsMuted => !GameConfig.SoundEnabled;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        public void ToggleMute() => GameConfig.SoundEnabled = !GameConfig.SoundEnabled;
        public void PlayMove()    => PlayClip(moveClip, randomizePitch: true);
        public void PlayCapture() => PlayClip(captureClip != null ? captureClip : moveClip, randomizePitch: true);
        public void PlayPromote() => PlayClip(promoteClip != null ? promoteClip : moveClip, randomizePitch: false);
        public void PlayCheck()   => PlayClip(checkClip, randomizePitch: false);
        public void PlayWin()     => PlayClip(winClip, randomizePitch: false);
        public void PlayLose()    => PlayClip(loseClip, randomizePitch: false);
        public void PlayButton()  => PlayClip(buttonClip, randomizePitch: false);

        private void PlayClip(AudioClip clip, bool randomizePitch)
        {
            if (IsMuted || clip == null || audioSource == null) return;
            audioSource.pitch = randomizePitch ? Random.Range(0.94f, 1.06f) : 1f;
            audioSource.PlayOneShot(clip, MasterVolume * GameConfig.SfxVolume);
        }
    }
}