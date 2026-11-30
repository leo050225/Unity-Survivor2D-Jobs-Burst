using Config;
using PureMVC.Interfaces;
using PureMVC.Patterns.Mediator;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 升级选卡面板视图中介
    /// </summary>
    public class LevelUpMediator : Mediator
    {
        public new const string NAME = "LevelUpMediator";

        private LevelUp_UI _levelView;
        private PlayerProxy _playerProxy;

        public LevelUpMediator(string mediatorName, object viewComponent = null) 
            : base(mediatorName, viewComponent)
        {
            _levelView = viewComponent as LevelUp_UI;
        }

        public override string[] ListNotificationInterests()
        {
            return new string[]
            {
                BattleNotification.OPEN_LEVEL_UP_UI,
                BattleNotification.CLOSE_LEVEL_UP_UI,
            };
        }

        public override void HandleNotification(INotification notification)
        {
            switch(notification.Name)
            {
                case BattleNotification.OPEN_LEVEL_UP_UI:
                    OpenPanel();
                    break;
                case BattleNotification.CLOSE_LEVEL_UP_UI:
                    _levelView.Hide();
                    break;
                default:
                    break;
            }
        }

        public override void OnRegister()
        {
            base.OnRegister();
            _playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            BindView();
        }

        public override void OnRemove()
        {
            UnbindView();
            _levelView = null;
            _playerProxy = null;
            base.OnRemove();
        }

        private void OpenPanel()
        {
            if(_levelView == null) return;

            _playerProxy ??= Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if (_playerProxy == null) return;

            _levelView.RefreshUI(LevelUpConfigTable.GetAll(), _playerProxy.CurrentLevel, _playerProxy.PendingLevelUps);
            _levelView.Show();
        }

        private void BindView()
        {
            if(_levelView == null) return;
            UnbindView();
            _levelView.OnOptionSelected += HandleOptionSelected;
        }

        private void UnbindView()
        {
            if(_levelView == null) return;
            _levelView.OnOptionSelected -= HandleOptionSelected;
        }

        private void HandleOptionSelected(LevelUpOptionType optionType)
        {
            SendNotification(BattleNotification.SELECT_LEVEL_UP_OPTION, optionType);
        }
    }
}