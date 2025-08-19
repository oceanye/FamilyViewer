using System;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace FamilyViewer.Utils
{
    public static class RevitFileHelper
    {
        public static void LinkRevitFile(UIApplication uiApp, string rvtFilePath)
        {
            try
            {
                // Placeholder implementation - Revit 2018 linking API needs more specific handling
                // This method needs to be implemented based on specific Revit 2018 requirements
                throw new NotImplementedException("Revit file linking requires specific implementation for Revit 2018");
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to link Revit file: {ex.Message}");
            }
        }

        public static void LoadFamily(UIApplication uiApp, string rfaFilePath)
        {
            try
            {
                UIDocument uidoc = uiApp.ActiveUIDocument;
                Document doc = uidoc.Document;

                if (!File.Exists(rfaFilePath))
                {
                    throw new FileNotFoundException($"File not found: {rfaFilePath}");
                }

                // 检查文件是否正在被其他进程使用
                if (IsFileLocked(rfaFilePath))
                {
                    throw new Exception("文件正在被其他进程使用，请稍后再试");
                }

                // 验证文件是否为有效的族文件
                try
                {
                    var basicInfo = BasicFileInfo.Extract(rfaFilePath);
                    if (basicInfo == null)
                    {
                        throw new Exception("无法读取文件信息，文件可能损坏");
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"文件验证失败: {ex.Message}");
                }

                using (Transaction trans = new Transaction(doc, "Load Family"))
                {
                    trans.Start();

                    Family family;
                    bool loaded = doc.LoadFamily(rfaFilePath, out family);

                    if (!loaded)
                    {
                        // 对于Revit 2018，直接处理族已存在的情况
                        throw new Exception("族加载失败。可能族已存在或文件无效。");
                    }

                    if (!loaded && family == null)
                    {
                        throw new Exception("加载族失败：文件可能损坏或不兼容当前Revit版本");
                    }

                    trans.Commit();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load family: {ex.Message}");
            }
        }

        // 检查文件是否被锁定
        private static bool IsFileLocked(string filePath)
        {
            try
            {
                using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
        }

        public static void InsertFamilyInstance(UIApplication uiApp, Family family, XYZ location)
        {
            try
            {
                UIDocument uidoc = uiApp.ActiveUIDocument;
                Document doc = uidoc.Document;

                using (Transaction trans = new Transaction(doc, "Insert Family Instance"))
                {
                    trans.Start();

                    FamilySymbol symbol = null;
                    foreach (ElementId symbolId in family.GetFamilySymbolIds())
                    {
                        symbol = doc.GetElement(symbolId) as FamilySymbol;
                        break;
                    }

                    if (symbol != null)
                    {
                        if (!symbol.IsActive)
                        {
                            symbol.Activate();
                        }

                        FamilyInstance instance = doc.Create.NewFamilyInstance(location, symbol, Autodesk.Revit.DB.Structure.StructuralType.NonStructural);
                    }

                    trans.Commit();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to insert family instance: {ex.Message}");
            }
        }

        public static bool IsValidRevitFile(string filePath)
        {
            try
            {
                string extension = Path.GetExtension(filePath).ToLower();
                if (extension != ".rvt" && extension != ".rfa")
                {
                    return false;
                }

                var basicFileInfo = BasicFileInfo.Extract(filePath);
                return basicFileInfo != null;
            }
            catch
            {
                return false;
            }
        }

        public static string GetRevitVersion(string filePath)
        {
            try
            {
                var basicFileInfo = BasicFileInfo.Extract(filePath);
                return basicFileInfo?.SavedInVersion ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        public static string GetRevitFormat(string filePath)
        {
            try
            {
                var basicFileInfo = BasicFileInfo.Extract(filePath);
                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}