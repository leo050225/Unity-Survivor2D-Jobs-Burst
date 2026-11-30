using System;
using UnityEngine;
using UnityEngine.UI;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 主界面纯视图组件 通过 C# Action 向外抛出按钮点击事件
    /// </summary>
    public class Home_UI : MonoBehaviour
    {
        [Header("主菜单按钮")]
        [SerializeField] private Button btnStart;
        [SerializeField] private Button btnSet;
        [SerializeField] private Button btnExit;

        public event Action OnStartClicked;
        public event Action OnSettingClicked;
        public event Action OnQuitClisked;
        

        private void Start()
        {
            if(btnStart != null)
            {
                btnStart.onClick.AddListener(HandleStartClicked);
            }

            if(btnSet != null)
            {
                btnSet.onClick.AddListener(HandleSettingsClick);
            }

            if(btnExit != null)
            {
                btnExit.onClick.AddListener(HandleQuitClick);
            }
        }

        private void OnDestroy()
        {
            if(btnStart != null)
            {
                btnStart.onClick.RemoveAllListeners();
            }

            if(btnSet != null)
            {
                btnSet.onClick.RemoveAllListeners();
            }

            if(btnExit != null)
            {
                btnExit.onClick.RemoveAllListeners();
            }
        }

        /// <summary>
        /// 统一开关主菜单按钮交互，防止切换场景期间重复点击
        /// </summary>
        public void SetButtonInteractable(bool interactable)
        {
            if(btnStart != null) btnStart.interactable = interactable;
            if(btnSet != null) btnSet.interactable = interactable;
            if(btnExit != null) btnExit.interactable = interactable;
        }

        private void HandleStartClicked() => OnStartClicked?.Invoke();
        private void HandleSettingsClick() => OnSettingClicked?.Invoke();
        private void HandleQuitClick() => OnQuitClisked?.Invoke();
    }
}