using PureMVC.Interfaces;
using PureMVC.Patterns.Mediator;
using PureMVC_APP.Constsnts;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 局内暂停菜单视图中介
    /// </summary>
    public class PauseMediator : Mediator
    {
        public new const string NAME = "PauseMediator";

        private Pause_UI _pauseView;

        public PauseMediator(string mediatorName, object viewComponent = null) 
            : base(mediatorName, viewComponent)
        {
            _pauseView = viewComponent as Pause_UI;
        }

        public override string[] ListNotificationInterests()
        {
            return new []
            {
                BattleNotification.OPEN_PAUSE_UI,
                BattleNotification.CLOSE_PAUSE_UI,
            };
        }

        public override void HandleNotification(INotification notification)
        {
            if(_pauseView == null) return;

            switch(notification.Name)
            {
                case BattleNotification.OPEN_PAUSE_UI:
                    _pauseView.Show();
                    break;
                case BattleNotification.CLOSE_PAUSE_UI:
                    _pauseView.Hide();
                    break;
                default:
                    break;
            }
        }

        public override void OnRegister()
        {
            base.OnRegister();
            if(_pauseView == null) return;

            _pauseView.OnResumeButton += HandleResumeClicked;
            _pauseView.returnHomeButton += HandleReturnHomeClicked;
        }

        public override void OnRemove()
        {
            if (_pauseView != null)
            {
                _pauseView.OnResumeButton -= HandleResumeClicked;
                _pauseView.returnHomeButton -= HandleReturnHomeClicked;
                _pauseView = null;
            }
            
            base.OnRemove();
        }

        public void HandleResumeClicked() => SendNotification(BattleNotification.RESUME_GAME);
        public void HandleReturnHomeClicked() => SendNotification(BattleNotification.RETURN_TO_HOME);
    }
}