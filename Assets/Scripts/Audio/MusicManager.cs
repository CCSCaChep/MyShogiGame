/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shogi.Core
{
    /// <summary>
    /// Quản lý nhạc nền Menu và danh sách phát nhạc trong trận.
    /// Tự động chuyển bài mỗi 3 phút trong trận hoặc mỗi khi người chơi rời/vào lại trận đấu.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Scene Names")]
        [SerializeField] private string menuSceneName = "MenuScene";
        [SerializeField] private string gameplaySceneName = "SampleScene";

        [Header("Music Clips")]
        [SerializeField] private AudioClip[] menuTracks;
        private int currentMenuTrackIndex;
        [SerializeField] private AudioClip[] gameplayTracks;

        [Header("Rotation & Fade Settings")]
        [SerializeField] private float trackSwitchIntervalSeconds = 180f;
        [SerializeField] private float fadeDuration = 0.6f;
        [SerializeField] private bool shuffleTracks = false;
        [Range(0f, 1f)]
        [SerializeField] private float bgmVolumeScale = 0.45f;

        private AudioSource bgmSource;
        private Coroutine transitionCoroutine;

        private bool inGameplay;
        private float gameplayElapsed;
        private int currentGameplayTrackIndex = -1;
        private int nextGameplayTrackIndex = 0;
        private float fadeFactor = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            bgmSource = GetComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameConfig.OnVolumeChanged += HandleVolumeChanged;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            GameConfig.OnVolumeChanged -= HandleVolumeChanged;
        }

        private void Start()
        {
            if (Instance != this) return;
            ApplyCurrentVolume();
            EnterScene(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            if (Instance != this || !inGameplay) return;
            if (gameplayTracks == null || gameplayTracks.Length <= 1) return;

            gameplayElapsed += Time.unscaledDeltaTime;
            if (gameplayElapsed >= trackSwitchIntervalSeconds)
            {
                gameplayElapsed = 0f;
                PlayNextGameplayTrack();
            }
        }

        /// <summary>
        /// Ép chuyển sang bài nhạc trận tiếp theo (tiện kiểm thử nhanh trong Inspector).
        /// </summary>
        [ContextMenu("Next Gameplay Track")]
        public void PlayNextGameplayTrack()
        {
            if (gameplayTracks == null || gameplayTracks.Length == 0) return;
            gameplayElapsed = 0f;
            currentGameplayTrackIndex = ResolveNextTrackIndex(currentGameplayTrackIndex);
            nextGameplayTrackIndex = ResolveNextTrackIndex(currentGameplayTrackIndex);

            AudioClip clip = gameplayTracks[currentGameplayTrackIndex];
            Debug.Log($"[MusicManager] Gameplay track {currentGameplayTrackIndex + 1}/{gameplayTracks.Length}: {(clip != null ? clip.name : "null")}");
            TransitionToClip(clip);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnterScene(scene.name);
        }

        private void EnterScene(string sceneName)
        {
            if (sceneName == gameplaySceneName)
            {
                inGameplay = true;
                gameplayElapsed = 0f;

                if (gameplayTracks != null && gameplayTracks.Length > 0)
                {
                    int indexToPlay = Mathf.Clamp(nextGameplayTrackIndex, 0, gameplayTracks.Length - 1);
                    currentGameplayTrackIndex = indexToPlay;
                    nextGameplayTrackIndex = ResolveNextTrackIndex(currentGameplayTrackIndex);

                    AudioClip clip = gameplayTracks[currentGameplayTrackIndex];
                    Debug.Log($"[MusicManager] Enter gameplay -> Track {currentGameplayTrackIndex + 1}/{gameplayTracks.Length}: {(clip != null ? clip.name : "null")}");
                    TransitionToClip(clip);
                }
                else
                {
                    TransitionToClip(null);
                }
                return;
            }

            // Chỉ xoay sang bài nhạc Menu / Gameplay tiếp theo khi thực sự từ trong trận thoát ra
            bool wasInGameplay = inGameplay;
            if (wasInGameplay && gameplayTracks != null && gameplayTracks.Length > 1)
            {
                nextGameplayTrackIndex = ResolveNextTrackIndex(currentGameplayTrackIndex);
            }

            inGameplay = false;
            gameplayElapsed = 0f;

            if (sceneName == menuSceneName)
            {
                if (menuTracks != null && menuTracks.Length > 0)
                {
                    if (wasInGameplay && menuTracks.Length > 1)
                        currentMenuTrackIndex = (currentMenuTrackIndex + 1) % menuTracks.Length;

                    currentMenuTrackIndex = Mathf.Clamp(currentMenuTrackIndex, 0, menuTracks.Length - 1);
                    TransitionToClip(menuTracks[currentMenuTrackIndex]);
                }
                else
                {
                    TransitionToClip(null);
                }
            }
            else
            {
                TransitionToClip(null);
            }
        }
        private int ResolveNextTrackIndex(int fromIndex)
        {
            if (gameplayTracks == null || gameplayTracks.Length <= 1) return 0;

            if (!shuffleTracks)
                return (fromIndex + 1 + gameplayTracks.Length) % gameplayTracks.Length;

            int candidate = Random.Range(0, gameplayTracks.Length - 1);
            return candidate >= fromIndex ? candidate + 1 : candidate;
        }

        private void TransitionToClip(AudioClip targetClip)
        {
            if (bgmSource.clip == targetClip && (targetClip == null || bgmSource.isPlaying))
                return;

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(FadeSwitchCoroutine(targetClip));
        }

        private IEnumerator FadeSwitchCoroutine(AudioClip nextClip)
        {
            float halfFade = Mathf.Max(0.05f, fadeDuration * 0.5f);

            if (bgmSource.isPlaying && bgmSource.clip != null)
            {
                float startFactor = fadeFactor;
                float t = 0f;
                while (t < halfFade)
                {
                    t += Time.unscaledDeltaTime;
                    fadeFactor = Mathf.Lerp(startFactor, 0f, t / halfFade);
                    ApplyCurrentVolume();
                    yield return null;
                }
            }

            bgmSource.clip = nextClip;
            bgmSource.loop = true;

            if (nextClip == null)
            {
                bgmSource.Stop();
                fadeFactor = 1f;
                ApplyCurrentVolume();
                transitionCoroutine = null;
                yield break;
            }

            bgmSource.Play();
            float tIn = 0f;
            while (tIn < halfFade)
            {
                tIn += Time.unscaledDeltaTime;
                fadeFactor = Mathf.Lerp(0f, 1f, tIn / halfFade);
                ApplyCurrentVolume();
                yield return null;
            }

            fadeFactor = 1f;
            ApplyCurrentVolume();
            transitionCoroutine = null;
        }

        private void HandleVolumeChanged(float _) => ApplyCurrentVolume();

        private void ApplyCurrentVolume()
        {
            if (bgmSource == null) return;
            bgmSource.volume = Mathf.Clamp01(GameConfig.MasterVolume) * bgmVolumeScale * fadeFactor;
        }
    }
}