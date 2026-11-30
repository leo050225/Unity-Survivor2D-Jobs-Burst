using System;
using System.Collections.Generic;
using Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PureMVC_APP.View
{
    [Serializable]
    public struct OptionSlot
    {
        public Button button;
        public TMP_Text txtTitle;
        public TMP_Text txtDesc;
    }

    /// <summary>
    /// 局内升级属性选择面板纯视图组件
    /// </summary>
    public class LevelUp_UI : MonoBehaviour
    {
        [Header("四个升级选项槽位（攻击 / 攻速 / 生命上限 / 移速）")]
        [SerializeField] private OptionSlot[] optionSlots;

        [Header("标题与剩余选择次数")]
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text remainingCountText;
        [Tooltip("勾选：仅在连续跨级（>1）时显示；取消勾选：每次升级均显示")]
        [SerializeField] private bool hideWhenSingle = false;

        // 缓存各槽位当前绑定的选项类型，点击时 O(1) 取出免查表
        private LevelUpOptionType[] _boundTypes;

        public  event Action<LevelUpOptionType> OnOptionSelected;

        private void Awake()
        {
            int count = optionSlots != null ? optionSlots.Length : 0;
            _boundTypes = new LevelUpOptionType[count];

            for(int i = 0; i<count; i++)
            {
                // 复制循环变量，避免 Lambda 闭包捕获最终的 count 值
                int slotIndex = i;
                if(optionSlots[i].button != null)
                {
                    optionSlots[i].button.onClick.AddListener(() => HandleSlotClicked(slotIndex));
                }
            }
        }

        private void OnDestroy()
        {
            if(optionSlots == null) return;

            for(int i = 0; i<optionSlots.Length; i++) 
            {
                if(optionSlots[i].button != null)
                {
                    optionSlots[i].button.onClick.RemoveAllListeners();
                }
            }
        }

        /// <summary>
        /// 按静态配置表与当前升级状态刷新面板内容
        /// </summary>
        public void RefreshUI(IReadOnlyList<LevelUpOptionConfig> options, int currentLevel, int pendingCount)
        {
            if(optionSlots == null || options == null) return;

            if (headerText != null)
            {
                headerText.SetText("升级至 Lv.{0}", currentLevel);
            }

            if (remainingCountText != null)
            {
                bool shouldShow = !hideWhenSingle || pendingCount > 1;
                remainingCountText.gameObject.SetActive(shouldShow);

                if (shouldShow)
                {
                    remainingCountText.SetText("剩余选择次数：{0}", pendingCount);
                }
            }

            for(int i = 0; i<optionSlots.Length; i++)
            {
                bool hasOption = i < options.Count;
                if(optionSlots[i].button != null)
                {
                    optionSlots[i].button.gameObject.SetActive(hasOption);
                }

                if(!hasOption) continue;

                LevelUpOptionConfig cfg = options[i];
                _boundTypes[i] = cfg.Type;

                if(optionSlots[i].txtTitle != null)
                {
                    optionSlots[i].txtTitle.SetText(cfg.Title);
                }

                if(optionSlots[i].txtDesc != null)
                {
                    optionSlots[i].txtDesc.SetText(cfg.Description);
                }
            }
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        private void HandleSlotClicked(int slotIndex)
        {
            if(_boundTypes == null || slotIndex < 0 || slotIndex >= _boundTypes.Length) return;
            OnOptionSelected?.Invoke(_boundTypes[slotIndex]);
        }
    }
}