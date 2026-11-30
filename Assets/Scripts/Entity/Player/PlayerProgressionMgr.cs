using System;
using UnityEngine;

namespace Player
{
    /// <summary>
    /// 玩家局内等级、经验与击杀计数管理器 事件单向驱动 HUD 与升级
    /// </summary>
    public class PlayerProgressionMgr : MonoBehaviour
    {
        public static PlayerProgressionMgr Instance;

        [Header("经验成长配置")]
        [SerializeField] private float baseMaxExp = 10f;
        [SerializeField] private float expGrowthMultiplier = 1.2f;
        [SerializeField] private float expGrowthFlat = 5f;

        public int CurrentLevel{get; private set;} = 1;
        public float CurrentExp{get; private set;} = 0f;
        public float MaxExp{get; private set;} = 10f;
        public int KillCount{get; private set;} = 0;

        public event Action<float, float> OnExpChanged; // (currentExp, maxExp)
        public event Action<int> OnKillCountChanged;
        public event Action<int> OnLevelUp;

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResetData();
        }

        /// <summary>
        /// 累加经验值并循环处理连续升级
        /// </summary>
        public void AddExp(float amount)
        {
            if(amount <= 0) return;
        
            CurrentExp += amount;

            while(CurrentExp >= MaxExp)
            {
                CurrentExp -= MaxExp;
                CurrentLevel++;
                MaxExp = Mathf.Round(MaxExp * expGrowthMultiplier + expGrowthFlat);

                OnLevelUp?.Invoke(CurrentLevel);
            }
            
            OnExpChanged?.Invoke(CurrentExp, MaxExp);
        }

        public void AddKill()
        {
            KillCount++;
            OnKillCountChanged?.Invoke(KillCount);
        }

        public void ResetData()
        {
            CurrentLevel = 1;
            CurrentExp = 0f;
            // 保底大于 0，避免 AddExp 中 while (CurrentExp >= MaxExp) 进入死循环
            MaxExp = baseMaxExp > 0f ? baseMaxExp : 0f;
            KillCount = 0;
        }

        /// <summary>
        /// 向外部监听者同步当前全部初始状态
        /// </summary>
        public void NotifyAllCurrentValues()
        {
            OnExpChanged?.Invoke(CurrentExp, MaxExp);
            OnKillCountChanged?.Invoke(KillCount);
            OnLevelUp?.Invoke(CurrentLevel);
        }
    }
}