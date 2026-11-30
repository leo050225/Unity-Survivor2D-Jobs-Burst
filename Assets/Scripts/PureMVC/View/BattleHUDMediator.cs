using PureMVC.Patterns.Mediator;
using Player;
using PureMVC_APP.Constsnts;
using PureMVC.Interfaces;
using Core;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 战斗 HUD 视图中介 高频数值直连 C# Action 低频状态转交 PureMVC
    /// </summary>
    public class BattleHUDMediator : Mediator
    {
        public new const string NAME = "BattleHUDMediator";
        
        private BattleHUD_UI _hud_View;
        private PlayerStats _boundStats;
        private PlayerProgressionMgr _boundProGression;
        private TimeCombatDirector _boundTimeDirector;

        public BattleHUDMediator(string mediatorName, object viewComponent = null)
            : base(mediatorName, viewComponent)
        {
            _hud_View = viewComponent as BattleHUD_UI;
        }
    
        public override string[] ListNotificationInterests()
        {
            return new string[]
            {
                BattleNotification.PLAYER_DIE,
            };
        }

        public override void HandleNotification(INotification notification)
        {
            switch (notification.Name)
            {
                case BattleNotification.PLAYER_DIE:
                    // 预留：玩家死亡时的 HUD 状态切换表现
                    break;
            }
        }

        /// <summary>
        /// 绑定战斗实体事件并立即同步一次初始 HUD 显示
        /// </summary>
        public void BindEntity(PlayerStats stats, PlayerProgressionMgr progressionMgr,
                                TimeCombatDirector timeCombat)
        {
            UnbindEntity();

            _boundStats = stats;
            if(_boundStats != null)
            {
                _boundStats.OnHpChange += OnHpChanged;
                _boundStats.OnPlayerDied += OnPlayerDied;
                OnHpChanged(_boundStats.CurrHp, _boundStats.MaxHp);
            }

            _boundProGression = progressionMgr;
            if(_boundProGression != null)
            {
                _boundProGression.OnExpChanged += OnExpChanged;
                _boundProGression.OnKillCountChanged += OnKillCountChanged;
                _boundProGression.OnLevelUp += OnLevelUp;
                
                if(_hud_View != null)
                {
                    _hud_View.UpdateExp(_boundProGression.CurrentExp, _boundProGression.MaxExp);
                    _hud_View.UpdateKillCount(_boundProGression.KillCount);
                    _hud_View.UpdateLevel(_boundProGression.CurrentLevel);                    
                }
            }

            _boundTimeDirector = timeCombat;
            if(_boundTimeDirector != null)
            {
                _boundTimeDirector.OnTimeSecondChanged += OnTimeSecondChanged;
            }
        }

        private void UnbindEntity()
        {
            if(_boundStats != null)
            {
                _boundStats.OnHpChange -= OnHpChanged;
                _boundStats.OnPlayerDied -= OnPlayerDied;
                _boundStats = null;
            }

            if(_boundProGression != null)
            {
                _boundProGression.OnExpChanged -= OnExpChanged;
                _boundProGression.OnKillCountChanged -= OnKillCountChanged;
                _boundProGression.OnLevelUp -= OnLevelUp;
                _boundProGression = null;
            }

            if(_boundTimeDirector != null)
            {
                _boundTimeDirector.OnTimeSecondChanged -= OnTimeSecondChanged;
                _boundTimeDirector = null;
            }
        }

        // 高频数值事件：直接驱动 View 刷新
        private void OnExpChanged(float current, float max) => _hud_View.UpdateExp(current, max);
        private void OnKillCountChanged(int kills) => _hud_View.UpdateKillCount(kills);
        private void OnHpChanged(float current, float max) => _hud_View.UpdateHp(current, max);
        private void OnTimeSecondChanged(int totalSeconds) => _hud_View?.UpdateTimer(totalSeconds);

        // 低频流程事件：派发至 PureMVC
        private void OnLevelUp(int newLevel)
        {
            _hud_View.UpdateLevel(newLevel);

            SendNotification(BattleNotification.PLAYER_LEVEL_UP, newLevel);
        }

        private void OnPlayerDied()
        {
            float survivalTime = _boundTimeDirector != null ? _boundTimeDirector.GameTimer : 0f;
            SendNotification(BattleNotification.PLAYER_DIE, survivalTime);
        }

        public override void OnRemove()
        {
            UnbindEntity();
            _hud_View = null;
            base.OnRemove();
        }
    }
}