using System;
using UnityEngine;
using UnityEngine.UI;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 局内暂停菜单纯视图组件
    /// </summary>
    public class Pause_UI : MonoBehaviour
    {
        [Header("暂停菜单按钮")]
        [SerializeField] private Button btnResume;
        [SerializeField] private Button btnReturnHome;

        public event Action OnResumeButton;
        public event Action returnHomeButton;

        private void Awake()
        {
            if(btnResume != null)
            {
                btnResume.onClick.AddListener(HandleResumeClick);
            }

            if(btnReturnHome != null)
            {
                btnReturnHome.onClick.AddListener(HandleReturnHomeClick);
            }        
        }

        private void OnDestroy()
        {
            if(btnResume != null)
            {
                btnResume.onClick.RemoveAllListeners();
            }

            if(btnReturnHome != null)
            {
                btnReturnHome.onClick.RemoveAllListeners();
            }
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
            if(btnResume != null) btnResume.interactable = interactable;
            if(btnReturnHome != null) btnReturnHome.interactable = interactable;
        }

        private void HandleResumeClick() => OnResumeButton();
        private void HandleReturnHomeClick() => returnHomeButton();
    }
}