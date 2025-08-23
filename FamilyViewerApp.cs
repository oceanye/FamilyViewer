using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Media.Imaging;

namespace FamilyViewer
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    [Journaling(JournalingMode.UsingCommandData)]
    public class FamilyViewerApp : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string TitleName = "绿筑构件库";
                
                // 创建独立的 Ribbon Tab
                application.CreateRibbonTab(TitleName);
                
                // 创建 RibbonPanel
                RibbonPanel panel = application.CreateRibbonPanel(TitleName, "构件管理");
                
                // 创建按钮数据
                PushButtonData buttonData = new PushButtonData(
                    "FamilyViewerButton", 
                    "绿筑构件库", 
                    dllPath, 
                    "FamilyViewer.FamilyViewerCommand");
                
                // 设置按钮属性
                buttonData.ToolTip = "打开绿筑构件库浏览器";
                buttonData.LongDescription = "浏览和插入绿筑构件库中的Revit族文件和项目文件，支持高清缩略图预览和参数查看。";
                
                // 添加按钮到面板
                PushButton pushButton = panel.AddItem(buttonData) as PushButton;
                
                // 设置图标
                try
                {
                    string iconPath = CreateFolderIcon();
                    if (!string.IsNullOrEmpty(iconPath))
                    {
                        pushButton.LargeImage = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath));
                        pushButton.Image = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath));
                    }
                }
                catch (Exception iconEx)
                {
                    System.Diagnostics.Debug.WriteLine($"图标创建失败: {iconEx.Message}");
                }
                
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("绿筑构件库启动错误", ex.Message);
                return Result.Failed;
            }
        }

        /// <summary>
        /// 创建文件夹样式图标
        /// </summary>
        /// <returns>图标文件路径</returns>
        private string CreateFolderIcon()
        {
            try
            {
                string assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string iconPath = Path.Combine(assemblyDir, "FolderIcon.png");
                
                // 如果图标已存在，直接返回
                if (File.Exists(iconPath))
                {
                    return iconPath;
                }
                
                // 创建32x32像素的文件夹图标
                using (Bitmap bitmap = new Bitmap(32, 32))
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    // 设置高质量渲染
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    
                    // 背景透明
                    graphics.Clear(Color.Transparent);
                    
                    // 绘制文件夹主体（浅蓝色）
                    using (SolidBrush folderBrush = new SolidBrush(Color.FromArgb(100, 150, 200)))
                    {
                        // 文件夹底部
                        Rectangle folderRect = new Rectangle(4, 10, 24, 18);
                        graphics.FillRectangle(folderBrush, folderRect);
                        
                        // 文件夹标签
                        Rectangle tabRect = new Rectangle(4, 6, 12, 6);
                        graphics.FillRectangle(folderBrush, tabRect);
                    }
                    
                    // 绘制文件夹边框（深蓝色）
                    using (Pen folderPen = new Pen(Color.FromArgb(50, 100, 150), 1.5f))
                    {
                        // 主体边框
                        Rectangle folderRect = new Rectangle(4, 10, 24, 18);
                        graphics.DrawRectangle(folderPen, folderRect);
                        
                        // 标签边框
                        Rectangle tabRect = new Rectangle(4, 6, 12, 6);
                        graphics.DrawRectangle(folderPen, tabRect);
                    }
                    
                    // 添加一个小的"绿"字标识（绿色）
                    using (SolidBrush textBrush = new SolidBrush(Color.Green))
                    using (Font font = new Font("微软雅黑", 8, FontStyle.Bold))
                    {
                        graphics.DrawString("绿", font, textBrush, new PointF(20, 12));
                    }
                    
                    // 保存图标
                    bitmap.Save(iconPath, ImageFormat.Png);
                    return iconPath;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"创建图标失败: {ex.Message}");
                return null;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}