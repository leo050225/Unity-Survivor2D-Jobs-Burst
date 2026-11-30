using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 战斗 HUD 纯视图组件
    /// </summary>
    public class BattleHUD_UI : MonoBehaviour
    {
        public static BattleHUD_UI Instance;

        [Header("生命值")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI maxHpText;

        [Header("经验与等级")]
        [SerializeField] private Slider expSlider;
        [SerializeField] private TextMeshProUGUI levelText;

        [Header("击杀统计")]
        [SerializeField] private TextMeshProUGUI killCount;

        [Header("存活时间")]
        [SerializeField] private TextMeshProUGUI timeM;
        [SerializeField] private TextMeshProUGUI timeS;

        public void UpdateHp(float currentHp, float maxHp)
        {
            if(hpSlider != null)
            {
                hpSlider.value = maxHp > 0 ? currentHp / maxHp : 0f;
            }

            if(hpText != null)
            {
                hpText.SetText("{0:0}", currentHp);
            }

            if(maxHpText != null)
            {
                maxHpText.SetText("{0:0}", maxHp);
            }
        }

        public void UpdateExp(float currentExp, float maxExp)
        {
            if(expSlider != null)
            {
                expSlider.value = maxExp > 0 ? currentExp / maxExp : 0;
            }
        }

        public void UpdateLevel(int level)
        {
            if(levelText != null)
            {
                levelText.SetText("{0}", level);
            }
        }

        public void UpdateKillCount(int count)
        {
            if(killCount != null)
            {
                killCount.SetText("{0}", count);
            }
        }

        public void UpdateTimer(int totalSeconds)
        {
            if(timeM == null || timeS == null) return;

            int m = totalSeconds / 60;
            int s = totalSeconds % 60;

            timeM.SetText("{0:00}", m);
            timeS.SetText("{0:00}", s);
        }
    }
}