using PureMVC_APP;
using PureMVC_APP.View;
using UnityEngine;

/// <summary>
/// 主界面场景入口
/// </summary>
public class StartGameEntry : MonoBehaviour
{
    [Header("主界面 UI 引用")]
    [SerializeField] private Home_UI home_UI;

    void Awake()
    {
        // 主界面开启垂直同步并锁定 60 FPS，降低待机渲染功耗
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        var context = new HomeInitContext(home_UI);
        AppFacade.Instance.StartGame(context);
    }

    private void OnDestroy()
    {
        if(AppFacade.Instance.HasMediator(HomeUIMediator.NAME))
        {
            AppFacade.Instance.RemoveMediator(HomeUIMediator.NAME);
        }
    }
}