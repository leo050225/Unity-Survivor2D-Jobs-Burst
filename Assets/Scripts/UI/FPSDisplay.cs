using TMPro;
using UnityEngine;

/// <summary>
/// 帧率统计显示组件 使用非缩放时间统计 暂停状态下仍可准确反映渲染帧率
/// </summary>
public class FPSDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text txtFps;
    [SerializeField] private float updateInterval = 0.25f;

    private int _framCount = 0;
    private float _elapsedTime = 0f;

    private void Update()
    {
        _framCount++;
        _elapsedTime += Time.unscaledDeltaTime;

        if(_elapsedTime >= updateInterval)
        {
            int fps = Mathf.RoundToInt(_framCount / _elapsedTime);

            if(txtFps != null)
            {
                txtFps.SetText("{0}", fps);
            }

            _framCount = 0;
            _elapsedTime = 0f;
        }
    }
}