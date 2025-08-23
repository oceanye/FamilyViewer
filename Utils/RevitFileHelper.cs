using System;
using System.Collections.Generic;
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
                UIDocument uidoc = uiApp.ActiveUIDocument;
                Document doc = uidoc.Document;

                if (!File.Exists(rvtFilePath))
                {
                    throw new FileNotFoundException($"File not found: {rvtFilePath}");
                }

                // 检查文件是否正在被其他进程使用
                if (IsFileLocked(rvtFilePath))
                {
                    throw new Exception("文件正在被其他进程使用，请稍后再试");
                }

                // 验证文件是否为有效的RVT文件
                try
                {
                    var basicInfo = BasicFileInfo.Extract(rvtFilePath);
                    if (basicInfo == null)
                    {
                        throw new Exception("无法读取文件信息，文件可能损坏");
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"文件验证失败: {ex.Message}");
                }

                // 提示用户在模型中选择插入点
                TaskDialog.Show("插入RVT文件", "请在模型中点选一个位置来插入链接的RVT文件。");

                // 让用户选择插入点
                try
                {
                    var selection = uidoc.Selection;
                    var reference = selection.PickPoint("选择插入点");
                    
                    using (Transaction trans = new Transaction(doc, "Link Revit File"))
                    {
                        trans.Start();

                        // 创建Revit链接 - Revit 2018 API
                        string fileName = Path.GetFileName(rvtFilePath);
                        ModelPath modelPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(rvtFilePath);
                        LinkLoadResult linkLoadResult = RevitLinkType.Create(doc, modelPath, new RevitLinkOptions(false));
                        
                        if (linkLoadResult != null && linkLoadResult.ElementId != ElementId.InvalidElementId)
                        {
                            // 创建Revit链接实例并设置位置
                            RevitLinkInstance linkInstance = RevitLinkInstance.Create(doc, linkLoadResult.ElementId);
                            
                            if (linkInstance != null)
                            {
                                // 移动链接实例到用户选择的位置
                                XYZ currentLocation = XYZ.Zero;
                                if (linkInstance.Location is LocationPoint locationPoint)
                                {
                                    currentLocation = locationPoint.Point;
                                }
                                XYZ moveVector = reference.Subtract(currentLocation);
                                linkInstance.Location.Move(moveVector);
                                
                                // 链接创建成功
                                string linkFileName = Path.GetFileNameWithoutExtension(rvtFilePath);
                                TaskDialog.Show("链接成功", $"RVT文件 '{linkFileName}' 已成功链接到当前项目。");
                            }
                            else
                            {
                                throw new Exception("无法创建Revit链接实例");
                            }
                        }
                        else
                        {
                            throw new Exception("无法创建Revit链接类型");
                        }

                        trans.Commit();
                    }
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    throw new Exception("用户取消了插入操作");
                }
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
                    FamilyViewerLoadOptions loadOptions = new FamilyViewerLoadOptions();
                    bool loaded = doc.LoadFamily(rfaFilePath, loadOptions, out family);

                    if (!loaded && family == null)
                    {
                        // 尝试查找是否已存在同名族
                        string familyName = Path.GetFileNameWithoutExtension(rfaFilePath);
                        var existingFamilies = new FilteredElementCollector(doc)
                            .OfClass(typeof(Family))
                            .Cast<Family>()
                            .Where(f => f.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        
                        if (existingFamilies.Any())
                        {
                            family = existingFamilies.First();
                        }
                        else
                        {
                            throw new Exception("族加载失败：文件可能损坏或不兼容当前Revit版本");
                        }
                    }

                    trans.Commit();
                    
                    // 显示成功消息
                    string familyDisplayName = family?.Name ?? Path.GetFileNameWithoutExtension(rfaFilePath);
                    TaskDialog.Show("族加载成功", $"族 '{familyDisplayName}' 已成功加载到当前模型中。");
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