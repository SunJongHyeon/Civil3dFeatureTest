using Autodesk.AutoCAD.ApplicationServices;
using System.Windows.Input;

namespace Civil3dFeatureTest.Ribbon
{
    public class RibbonCommandExecutor : ICommand
    {
        protected virtual string ProjectName { get; }
        private readonly string _commandName;

        public RibbonCommandExecutor(string commandName, string projectName = "KGProject")
        {
            _commandName = commandName ?? throw new ArgumentNullException(nameof(commandName));
            ProjectName = projectName;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object? parameter) => true;

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Execute(object? parameter)
        {
            try
            {
                var doc = Application.DocumentManager.MdiActiveDocument;
                if (doc == null || doc.Editor == null)
                {
                    Application.ShowAlertDialog($"{ProjectName}: 활성 문서가 없습니다.");
                    return;
                }

                doc.SendStringToExecute(_commandName + "\n", true, false, false);
            }
            catch (Exception e)
            {
                Application.DocumentManager.MdiActiveDocument?.Editor?.WriteMessage(
                    $"\n{ProjectName} 기능을 실행할 수 없습니다.({_commandName})\n예외 메시지: {e.Message}\n");
            }
        }
    }
}
