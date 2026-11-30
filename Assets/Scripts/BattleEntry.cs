using Core;
using Player;
using PureMVC_APP;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using PureMVC_APP.View;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 战斗场景入口与装配器（显式注入上下文取代全局查找，负责暂停输入监听与切场景状态清理）
/// </summary>
public class BattleEntry : MonoBehaviour
{
    [Header("战斗 UI 引用")]
    [SerializeField] private BattleHUD_UI battle;
    [SerializeField] private LevelUp_UI levelUpUI;
    [SerializeField] private Pause_UI pauseUI;
    [SerializeField] private Death_UI deathUI;

    [Header("核心实体引用")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerAttackController playerAttackController;
    [SerializeField] private PlayerProgressionMgr progressionMgr;
    [SerializeField] private TimeCombatDirector timeCombat;

    [Header("输入配置")]
    [SerializeField] private InputActionReference pauseActionRef;

    private void Awake()
    {
        // 战斗场景关闭垂直同步并放宽帧率上限，便于高并发压测与流畅运行
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
    }

    private void OnEnable()
    {
        if(pauseActionRef != null)
        {
            pauseActionRef.action.Enable();
            pauseActionRef.action.performed += HandlePauseInput;
        }
    }

    private void OnDisable()
    {
        if (pauseActionRef != null)
        {
            pauseActionRef.action.performed -= HandlePauseInput;
            pauseActionRef.action.Disable();
        }
    }

    void Start()
    {
        var context = new BattleInitContext(
            battle,
            levelUpUI,
            pauseUI,
            deathUI,
            playerStats,
            playerAttackController,
            progressionMgr,
            timeCombat);

        AppFacade.Instance.StartBattle(context);
    }

    private void HandlePauseInput(InputAction.CallbackContext ctx)
    {
        AppFacade.Instance.SendNotification(BattleNotification.TOGGLE_PAUSE);
    }

    private void OnDestroy()
    {
        // 切场景前兜底恢复时间流速，防止暂停状态下离开导致后续场景时间锁死
        Time.timeScale = 1f;

        if(AppFacade.Instance.HasMediator(BattleHUDMediator.NAME))
        {
            AppFacade.Instance.RemoveMediator(BattleHUDMediator.NAME);
        }

        if(AppFacade.Instance.HasMediator(LevelUpMediator.NAME))
        {
            AppFacade.Instance.RemoveMediator(LevelUpMediator.NAME);
        }

        if (AppFacade.Instance.HasMediator(PauseMediator.NAME))
        {
            AppFacade.Instance.RemoveMediator(PauseMediator.NAME);
        }
        
        if (AppFacade.Instance.HasMediator(DeathMediator.NAME))
        {
            AppFacade.Instance.RemoveMediator(DeathMediator.NAME);
        }
        
        var playerProxy = AppFacade.Instance.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
        playerProxy?.UnbindCombatEntities();
    }
}