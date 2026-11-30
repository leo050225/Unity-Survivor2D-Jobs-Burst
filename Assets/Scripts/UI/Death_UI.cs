using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 玩家死亡结算面板纯视图组件
    /// </summary>
    public class Death_UI : MonoBehaviour
    {
        [Header("结算数据显示")]
        [SerializeField] private TMP_Text txtSurvivalTime;

        [Header("死亡面板按钮")]
        [SerializeField] private Button btnRestart;
        [SerializeField] private Button btnReturnHome;

        public event Action OnRestartButton;
        public event Action OnReturnHomeButton;

        private void Awake()
        {
            if (btnRestart != null)
            {
                btnRestart.onClick.AddListener(HandleRestartClick);
            }

            if (btnReturnHome != null)
            {
                btnReturnHome.onClick.AddListener(HandleReturnHomeClick);
            }
        }

        private void OnDestroy()
        {
            if (btnRestart != null)
            {
                btnRestart.onClick.RemoveAllListeners();
            }

            if (btnReturnHome != null)
            {
                btnReturnHome.onClick.RemoveAllListeners();
            }
        }

        public void UpdateSurvivalTime(float timeInSeconds)
        {
            UpdateSurvivalTime(Mathf.FloorToInt(Mathf.Max(0f, timeInSeconds)));
        }

        public void UpdateSurvivalTime(int totalSeconds)
        {
            if (txtSurvivalTime == null) return;

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            txtSurvivalTime.SetText("{0:00}:{1:00}", minutes, seconds);
        }

        public void Show()
        {
            SetButtonInteractable(true);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetButtonInteractable(bool interactable)
        {
            if (btnRestart != null) btnRestart.interactable = interactable;
            if (btnReturnHome != null) btnReturnHome.interactable = interactable;
        }

        private void HandleRestartClick() => OnRestartButton?.Invoke();
        private void HandleReturnHomeClick() => OnReturnHomeButton?.Invoke();
    }
}