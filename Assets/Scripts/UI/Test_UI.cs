using Core;
using UnityEngine;
using UnityEngine.UI;

namespace DebugTools
{
    /// <summary>
    /// 调试用时间快进按钮 (仅在编辑器与开发包中启用)
    /// </summary>
    public class Test_UI : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] private TimeCombatDirector timeDirector;
        [SerializeField] private float addSeconds = 60f;

        private void Awake()
        {
// #if !UNITY_EDITOR && !DEVELOPMENT_BUILD
//             gameObject.SetActive(false);
//             return;
// #endif

            if (_button != null)
            {
                _button.onClick.AddListener(OnClickAddTime);
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClickAddTime);
            }
        }

        private void OnClickAddTime()
        {
            if (timeDirector == null)
            {
                Debug.LogWarning("[Test_UI] 尚未在 Inspector 中绑定 TimeCombatDirector！");
                return;
            }

            timeDirector.AddGameTime(addSeconds);
        }
    }
}