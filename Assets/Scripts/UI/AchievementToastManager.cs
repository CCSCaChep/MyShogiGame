/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Singleton quản lý popup thông báo Achievement ở góc phải màn hình,
    /// lắng nghe sự kiện từ PlayerPrefsSaveRepository (chiều phụ thuộc chuẩn UI -> Core).
    /// </summary>
    public sealed class AchievementToastManager : MonoBehaviour
    {
        public static AchievementToastManager Instance { get; private set; }

        [Header("Toast UI References")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private Button closeButton;
        [SerializeField] private float displaySeconds = 7f;

        private readonly Queue<(string title, string desc)> queue = new Queue<(string, string)>();
        private Coroutine activeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (closeButton != null)
                closeButton.onClick.AddListener(DismissCurrent);

            if (toastRoot != null)
                toastRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (Instance == this)
                PlayerPrefsSaveRepository.OnAchievementUnlocked += Show;
        }

        private void OnDisable()
        {
            if (Instance == this)
                PlayerPrefsSaveRepository.OnAchievementUnlocked -= Show;
        }

        public void Show(string title, string description)
        {
            queue.Enqueue((title, description));
            if (activeRoutine == null)
                activeRoutine = StartCoroutine(ProcessQueue());
        }

        public void DismissCurrent()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            if (toastRoot != null)
                toastRoot.SetActive(false);

            if (queue.Count > 0)
                activeRoutine = StartCoroutine(ProcessQueue());
        }

        private IEnumerator ProcessQueue()
        {
            while (queue.Count > 0)
            {
                var item = queue.Dequeue();
                if (titleText != null) titleText.text = item.title;
                if (descText != null) descText.text = item.desc;
                if (toastRoot != null) toastRoot.SetActive(true);

                float elapsed = 0f;
                while (elapsed < displaySeconds)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (toastRoot != null) toastRoot.SetActive(false);
            }

            activeRoutine = null;
        }
    }
}