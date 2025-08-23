using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FamilyViewer.UI;

namespace FamilyViewer
{
    [Transaction(TransactionMode.Manual)]
    public class FamilyViewerCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                UIApplication uiapp = commandData.Application;
                UIDocument uidoc = uiapp.ActiveUIDocument;
                Document doc = uidoc.Document;

                // 首先显示登录窗口
                LoginWindow loginWindow = new LoginWindow();
                bool? loginResult = loginWindow.ShowDialog();
                
                // 检查登录结果
                if (loginResult != true || !loginWindow.IsLoginSuccessful)
                {
                    // 用户取消登录或登录失败
                    return Result.Cancelled;
                }
                
                // 登录成功，显示主窗口
                MainWindow mainWindow = new MainWindow(uiapp);
                mainWindow.ShowDialog();

                return Result.Succeeded;
            }
            catch (System.Exception ex)
            {
                message = ex.Message;
                TaskDialog.Show("绿筑构件库错误", $"启动失败: {ex.Message}\n\n详细信息:\n{ex.ToString()}");
                return Result.Failed;
            }
        }
    }
}