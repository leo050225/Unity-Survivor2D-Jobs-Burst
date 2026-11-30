using PureMVC.Interfaces;
using PureMVC.Patterns.Mediator;
using PureMVC_APP.Constsnts;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 玩家死亡面板视图中介
    /// </summary>
    public class DeathMediator : Mediator
    {
        public new const string NAME = "DeathMediator";

        private Death_UI _deathView;

        public DeathMediator(string mediatorName, object viewComponent = null)
            : base(mediatorName, viewComponent)
        {
            _deathView = viewComponent as Death_UI;
        }

        public override string[] ListNotificationInterests()
        {
            return new[]
            {
                BattleNotification.OPEN_DEATH_UI,
            };
        }

        public override void HandleNotification(INotification notification)
        {
            if (_deathView == null) return;

            switch (notification.Name)
            {
                case BattleNotification.OPEN_DEATH_UI:
                    _deathView.Show();
                    if (notification.Body is float survivalTime)
                    {
                        _deathView.UpdateSurvivalTime(survivalTime);
                    }
                    break;
            }
        }

        public override void OnRegister()
        {
            base.OnRegister();
            if (_deathView == null) return;

            _deathView.OnRestartButton += HandleRestartClicked;
            _deathView.OnReturnHomeButton += HandleReturnHomeClicked;
        }

        public override void OnRemove()
        {
            if (_deathView != null)
            {
                _deathView.OnRestartButton -= HandleRestartClicked;
                _deathView.OnReturnHomeButton -= HandleReturnHomeClicked;
                _deathView = null;
            }

            base.OnRemove();
        }

        private void HandleRestartClicked() => SendNotification(BattleNotification.RESTART_BATTLE);
        private void HandleReturnHomeClicked() => SendNotification(BattleNotification.RETURN_TO_HOME);
    }
}