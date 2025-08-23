using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace FamilyViewer.Utils
{
    public static class ThumbnailGenerator
    {
        private const int THUMBNAIL_WIDTH = 512;
        private const int THUMBNAIL_HEIGHT = 512;
        
        private static UIApplication _uiApp;
        
        public static event EventHandler<string> ThumbnailGenerated;
        public static event EventHandler<string> GenerationProgress;
        
        public static void SetUIApplication(UIApplication uiApp)
        {
            _uiApp = uiApp;
        }

        public static void GenerateThumbnailsForFolderSync(string folderPath)
        {
            try
            {
                GenerateThumbnailsForFolderRecursive(folderPath);
                GenerationProgress?.Invoke(null, "缩略图生成完成");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"生成失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 强制重新生成文件夹中的所有缩略图，无论是否已存在
        /// </summary>
        /// <param name="folderPath">文件夹路径</param>
        public static void ForceRegenerateThumbnailsForFolder(string folderPath)
        {
            try
            {
                GenerationProgress?.Invoke(null, "开始强制重新生成缩略图...");
                ForceRegenerateThumbnailsRecursive(folderPath);
                GenerationProgress?.Invoke(null, "高清缩略图重新生成完成");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"重新生成失败: {ex.Message}");
            }
        }

        private static string _rootThumbnailFolder;
        
        public static void SetRootFolder(string rootFolder)
        {
            _rootThumbnailFolder = Path.Combine(rootFolder, "Thumbnails");
            if (!Directory.Exists(_rootThumbnailFolder))
            {
                Directory.CreateDirectory(_rootThumbnailFolder);
            }
        }

        private static void GenerateThumbnailsForFolderRecursive(string folderPath)
        {
            try
            {
                // 处理当前文件夹
                ProcessFolderFiles(folderPath);
                
                // 递归处理子文件夹
                var subDirectories = Directory.GetDirectories(folderPath);
                foreach (var subDir in subDirectories)
                {
                    try
                    {
                        GenerationProgress?.Invoke(null, $"处理子文件夹: {Path.GetFileName(subDir)}");
                        GenerateThumbnailsForFolderRecursive(subDir);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // 跳过无权限访问的文件夹
                        GenerationProgress?.Invoke(null, $"跳过无权限文件夹: {Path.GetFileName(subDir)}");
                    }
                    catch (Exception)
                    {
                        // 跳过处理失败的文件夹，继续处理其他文件夹
                        GenerationProgress?.Invoke(null, $"跳过处理失败的文件夹: {Path.GetFileName(subDir)}");
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"文件夹处理失败: {ex.Message}");
            }
        }

        private static void ProcessFolderFiles(string folderPath)
        {
            try
            {
                var revitFiles = Directory.GetFiles(folderPath, "*.rvt")
                    .Concat(Directory.GetFiles(folderPath, "*.rfa"))
                    .Where(file => !Path.GetFileName(file).Contains("~"))
                    .Where(file => !IsNumericSuffixFile(file))
                    .ToList();

                foreach (var filePath in revitFiles)
                {
                    try
                    {
                        GenerationProgress?.Invoke(null, $"处理文件: {Path.GetFileName(filePath)}");
                        
                        // 检查并创建.dat参数文件
                        try
                        {
                            ParameterDataHelper.EnsureDatFileExists(filePath, _uiApp);
                        }
                        catch (Exception datEx)
                        {
                            GenerationProgress?.Invoke(null, $"创建参数文件失败: {datEx.Message}");
                        }
                        
                        // 生成缩略图到统一的Thumbnails文件夹
                        GenerateThumbnailForFileToRoot(filePath);
                        
                        ThumbnailGenerated?.Invoke(null, filePath);
                        
                        // 添加小延迟，避免Revit API过载
                        System.Threading.Thread.Sleep(500);
                    }
                    catch (Exception)
                    {
                        // 失败时创建默认缩略图
                        GenerationProgress?.Invoke(null, $"创建默认缩略图: {Path.GetFileName(filePath)}");
                        string fileName = Path.GetFileNameWithoutExtension(filePath);
                        string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");
                        CreateDefaultThumbnail(filePath, thumbnailPath);
                        ThumbnailGenerated?.Invoke(null, filePath);
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"文件处理失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 强制重新生成文件夹中的所有缩略图（递归处理子文件夹）
        /// </summary>
        /// <param name="folderPath">文件夹路径</param>
        private static void ForceRegenerateThumbnailsRecursive(string folderPath)
        {
            try
            {
                // 处理当前文件夹
                ForceProcessFolderFiles(folderPath);
                
                // 递归处理子文件夹（跳过Thumbnails文件夹）
                var subDirectories = Directory.GetDirectories(folderPath);
                foreach (var subDir in subDirectories)
                {
                    string folderName = Path.GetFileName(subDir);
                    if (string.Equals(folderName, "Thumbnails", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(folderName, "图片", StringComparison.OrdinalIgnoreCase))
                        continue;
                        
                    try
                    {
                        GenerationProgress?.Invoke(null, $"重新生成子文件夹: {Path.GetFileName(subDir)}");
                        ForceRegenerateThumbnailsRecursive(subDir);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        GenerationProgress?.Invoke(null, $"跳过无权限文件夹: {Path.GetFileName(subDir)}");
                    }
                    catch (Exception)
                    {
                        GenerationProgress?.Invoke(null, $"跳过处理失败的文件夹: {Path.GetFileName(subDir)}");
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"文件夹处理失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 强制重新生成文件夹中的所有缩略图文件
        /// </summary>
        /// <param name="folderPath">文件夹路径</param>
        private static void ForceProcessFolderFiles(string folderPath)
        {
            try
            {
                var revitFiles = Directory.GetFiles(folderPath, "*.rvt")
                    .Concat(Directory.GetFiles(folderPath, "*.rfa"))
                    .Where(file => !Path.GetFileName(file).Contains("~"))
                    .Where(file => !IsNumericSuffixFile(file))
                    .ToList();

                foreach (var filePath in revitFiles)
                {
                    try
                    {
                        GenerationProgress?.Invoke(null, $"重新生成缩略图: {Path.GetFileName(filePath)}");
                        
                        // 检查并创建.dat参数文件
                        try
                        {
                            ParameterDataHelper.EnsureDatFileExists(filePath, _uiApp);
                        }
                        catch (Exception datEx)
                        {
                            GenerationProgress?.Invoke(null, $"创建参数文件失败: {datEx.Message}");
                        }
                        
                        // 强制重新生成缩略图
                        ForceGenerateThumbnailForFileToRoot(filePath);
                        ThumbnailGenerated?.Invoke(null, filePath);
                    }
                    catch (Exception fileEx)
                    {
                        GenerationProgress?.Invoke(null, $"文件处理失败 {Path.GetFileName(filePath)}: {fileEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"文件处理失败: {ex.Message}");
            }
        }

        private static void GenerateThumbnailForFileToRoot(string filePath)
        {
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");

                // Check if thumbnail already exists and is newer
                if (File.Exists(thumbnailPath))
                {
                    FileInfo originalFile = new FileInfo(filePath);
                    FileInfo thumbnailFile = new FileInfo(thumbnailPath);
                    
                    if (thumbnailFile.LastWriteTime >= originalFile.LastWriteTime)
                    {
                        return; // Skip if thumbnail is up to date
                    }
                }

                if (_uiApp != null)
                {
                    // 直接调用相应的导出方法
                    string extension = Path.GetExtension(filePath).ToLower();
                    if (extension == ".rfa")
                    {
                        ExportFamily3DThumbnailFromRfa(_uiApp, filePath, thumbnailPath);
                    }
                    else if (extension == ".rvt")
                    {
                        ExportProject3DThumbnailFromRvt(_uiApp, filePath, thumbnailPath);
                    }
                    else
                    {
                        CreateDefaultThumbnail(filePath, thumbnailPath);
                    }
                }
                else
                {
                    // Fallback to default thumbnail
                    CreateDefaultThumbnail(filePath, thumbnailPath);
                }
            }
            catch (Exception)
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");
                CreateDefaultThumbnail(filePath, thumbnailPath);
            }
        }

        /// <summary>
        /// 强制重新生成单个文件的缩略图，忽略现有缩略图
        /// </summary>
        /// <param name="filePath">文件路径</param>
        private static void ForceGenerateThumbnailForFileToRoot(string filePath)
        {
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");

                // 删除现有的缩略图文件（如果存在）
                if (File.Exists(thumbnailPath))
                {
                    File.Delete(thumbnailPath);
                    GenerationProgress?.Invoke(null, $"删除旧缩略图: {Path.GetFileName(thumbnailPath)}");
                }

                if (_uiApp != null)
                {
                    // 直接调用相应的导出方法
                    string extension = Path.GetExtension(filePath).ToLower();
                    if (extension == ".rfa")
                    {
                        ExportFamily3DThumbnailFromRfa(_uiApp, filePath, thumbnailPath);
                    }
                    else if (extension == ".rvt")
                    {
                        ExportProject3DThumbnailFromRvt(_uiApp, filePath, thumbnailPath);
                    }
                }
                else
                {
                    // Fallback to default thumbnail
                    CreateDefaultThumbnail(filePath, thumbnailPath);
                }
            }
            catch (Exception ex)
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");
                GenerationProgress?.Invoke(null, $"强制生成失败，创建默认缩略图: {ex.Message}");
                CreateDefaultThumbnail(filePath, thumbnailPath);
            }
        }

        public static void ExportFamily3DThumbnailFromRfa(UIApplication uiapp, string rfaPath, string thumbnailPath)
        {
            var app = uiapp.Application;
            Document currentDoc = uiapp.ActiveUIDocument.Document;
            Family family = null;
            Document familyDoc = null;
            View3D v3d = null;
            
            try
            {
                GenerationProgress?.Invoke(null, $"加载族文件: {Path.GetFileName(rfaPath)}");
                
                // 使用参考项目的方法：先加载族到当前文档，然后编辑族
                using (var trans = new Transaction(currentDoc, "Load Family for Thumbnail"))
                {
                    trans.Start();
                    
                    // 设置故障处理器
                    var failureProcessor = new FamilyViewerFailuresPreProcessor();
                    var options = trans.GetFailureHandlingOptions();
                    options.SetFailuresPreprocessor(failureProcessor);
                    trans.SetFailureHandlingOptions(options);
                    
                    var familyLoadOptions = new FamilyViewerLoadOptions();
                    bool loaded = currentDoc.LoadFamily(rfaPath, familyLoadOptions, out family);
                    
                    // 如果加载失败，尝试查找已存在的族
                    if (family == null)
                    {
                        string familyName = Path.GetFileNameWithoutExtension(rfaPath);
                        family = new FilteredElementCollector(currentDoc)
                            .OfClass(typeof(Family))
                            .Cast<Family>()
                            .FirstOrDefault(f => f.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase));
                        
                        if (family != null)
                        {
                            GenerationProgress?.Invoke(null, $"找到已存在的族: {family.Name}");
                        }
                    }
                    
                    trans.Commit();
                }
                
                if (family != null)
                {
                    familyDoc = currentDoc.EditFamily(family);
                    
                    if (familyDoc != null)
                    {
                        using (var t = new Transaction(familyDoc, "Create 3D Thumbnail"))
                        {
                            t.Start();
                            
                            // 查找或创建3D视图
                            v3d = GetOrCreate3DViewForThumbnail(familyDoc, "预览图");
                            if (v3d == null)
                                throw new Exception("无法创建3D视图");
                            
                            // 使用参考项目的图形样式设置（MODEL_GRAPHICS_STYLE = 4）
                            v3d.get_Parameter(BuiltInParameter.MODEL_GRAPHICS_STYLE).Set(4);
                            
                            t.Commit();
                        }
                        
                        // 导出图像
                        ExportFamilyImageWithZoom(familyDoc, v3d, thumbnailPath);
                        
                        // 立即检查是否成功生成PNG，如果成功则关闭文档并返回
                        if (File.Exists(thumbnailPath) && new FileInfo(thumbnailPath).Length > 1000)
                        {
                            GenerationProgress?.Invoke(null, $"PNG生成成功，关闭模型: {Path.GetFileName(thumbnailPath)}");
                            familyDoc.Close(false);
                            familyDoc = null; // 防止finally块再次尝试关闭
                            return; // 成功生成后立即返回，避免进入catch块
                        }
                        else
                        {
                            // 如果没有成功生成，再关闭文档
                            familyDoc.Close(false);
                            familyDoc = null; // 防止finally块再次尝试关闭
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"RFA导出失败: {ex.Message}");
                
                // 只有在没有现有缩略图时才创建默认缩略图
                if (!File.Exists(thumbnailPath))
                {
                    CreateDefaultThumbnail(rfaPath, thumbnailPath);
                }
                else
                {
                    GenerationProgress?.Invoke(null, $"保留现有缩略图: {Path.GetFileName(thumbnailPath)}");
                }
            }
            finally
            {
                if (familyDoc != null)
                {
                    try 
                    { 
                        // 尝试关闭文档，如果已经关闭会自动忽略
                        familyDoc.Close(false);
                    } 
                    catch { 
                        // 文档可能已经关闭，忽略错误
                    }
                }
            }
        }

        public static void ExportProject3DThumbnailFromRvt(UIApplication uiapp, string rvtPath, string thumbnailPath)
        {
            var app = uiapp.Application;
            Document projDoc = null;
            View3D v3d = null;
            
            try
            {
                GenerationProgress?.Invoke(null, $"打开项目文档: {Path.GetFileName(rvtPath)}");
                
                projDoc = app.OpenDocumentFile(rvtPath);

                using (var t = new Transaction(projDoc, "Create 3D Thumbnail"))
                {
                    t.Start();
                    
                    // 设置故障处理器
                    var failureProcessor = new FamilyViewerFailuresPreProcessor();
                    var options = t.GetFailureHandlingOptions();
                    options.SetFailuresPreprocessor(failureProcessor);
                    t.SetFailureHandlingOptions(options);
                    
                    // 查找或创建3D视图
                    v3d = GetOrCreate3DViewForThumbnail(projDoc, "预览图");
                    if (v3d == null)
                        throw new Exception("无法创建3D视图");

                    // 使用参考项目的图形样式设置（MODEL_GRAPHICS_STYLE = 4）
                    v3d.get_Parameter(BuiltInParameter.MODEL_GRAPHICS_STYLE).Set(4);

                    HideAnnotationCategories(v3d);

                    t.Commit();
                }

                // 导出图像
                ExportProjectImageWithZoom(projDoc, v3d, thumbnailPath);
                
                // 立即检查是否成功生成PNG，如果成功则关闭文档并返回
                if (File.Exists(thumbnailPath) && new FileInfo(thumbnailPath).Length > 1000)
                {
                    GenerationProgress?.Invoke(null, $"PNG生成成功，关闭模型: {Path.GetFileName(thumbnailPath)}");
                    projDoc.Close(false);
                    projDoc = null; // 防止finally块再次尝试关闭
                    return; // 成功生成后立即返回，避免进入catch块
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"RVT导出失败: {ex.Message}");
                
                // 只有在没有现有缩略图时才创建默认缩略图
                if (!File.Exists(thumbnailPath))
                {
                    CreateDefaultThumbnail(rvtPath, thumbnailPath);
                }
                else
                {
                    GenerationProgress?.Invoke(null, $"保留现有缩略图: {Path.GetFileName(thumbnailPath)}");
                }
            }
            finally
            {
                if (projDoc != null)
                {
                    try 
                    { 
                        // 尝试关闭文档，如果已经关闭会自动忽略
                        projDoc.Close(false);
                    } 
                    catch { 
                        // 文档可能已经关闭，忽略错误
                    }
                }
            }
        }

        private static View3D GetOrCreate3DViewForThumbnail(Document doc, string viewName)
        {
            try
            {
                // 查找现有的预览图
                var existingView = new FilteredElementCollector(doc)
                    .OfClass(typeof(View3D))
                    .Cast<View3D>()
                    .FirstOrDefault(v => !v.IsTemplate && v.Name == viewName);
                    
                if (existingView != null)
                    return existingView;
                    
                // 创建新3D视图
                var viewType = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewFamilyType))
                    .Cast<ViewFamilyType>()
                    .FirstOrDefault(vft => vft.ViewFamily == ViewFamily.ThreeDimensional);
                    
                if (viewType == null)
                    return null;
                    
                var newView = View3D.CreateIsometric(doc, viewType.Id);
                newView.ViewName = viewName;
                
                return newView;
            }
            catch
            {
                return null;
            }
        }
        private static BoundingBoxXYZ GetWholeModelBoundingBox(Document doc)
        {
            try
            {
                var elements = new FilteredElementCollector(doc)
                    .WhereElementIsNotElementType()
                    .Where(e => e.Category != null && e.ViewSpecific == false)
                    .ToList();

                var bb = new BoundingBoxXYZ 
                { 
                    Min = new XYZ(double.MaxValue, double.MaxValue, double.MaxValue),
                    Max = new XYZ(double.MinValue, double.MinValue, double.MinValue) 
                };

                int validElementCount = 0;
                foreach (var e in elements)
                {
                    var ebb = e.get_BoundingBox(null);
                    if (ebb == null) continue;
                    
                    bb.Min = new XYZ(Math.Min(bb.Min.X, ebb.Min.X), Math.Min(bb.Min.Y, ebb.Min.Y), Math.Min(bb.Min.Z, ebb.Min.Z));
                    bb.Max = new XYZ(Math.Max(bb.Max.X, ebb.Max.X), Math.Max(bb.Max.Y, ebb.Max.Y), Math.Max(bb.Max.Z, ebb.Max.Z));
                    validElementCount++;
                }

                GenerationProgress?.Invoke(null, $"处理了 {validElementCount} 个有效元素的包围盒");
                
                return bb;
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"计算包围盒失败: {ex.Message}");
                return new BoundingBoxXYZ { Min = new XYZ(-10, -10, -10), Max = new XYZ(10, 10, 10) };
            }
        }

        private static bool IsValidBoundingBox(BoundingBoxXYZ bb)
        {
            if (bb == null) return false;
            if (bb.Min.X >= bb.Max.X || bb.Min.Y >= bb.Max.Y || bb.Min.Z >= bb.Max.Z) return false;
            
            // 检查是否为无穷值
            if (double.IsInfinity(bb.Min.X) || double.IsInfinity(bb.Min.Y) || double.IsInfinity(bb.Min.Z)) return false;
            if (double.IsInfinity(bb.Max.X) || double.IsInfinity(bb.Max.Y) || double.IsInfinity(bb.Max.Z)) return false;
            
            return true;
        }

        private static void EnableSectionBox(View3D v3d, BoundingBoxXYZ bb, double scale = 1.0)
        {
            try
            {
                var center = (bb.Min + bb.Max) / 2.0;
                var half = (bb.Max - bb.Min) / 2.0;
                half = new XYZ(half.X * scale, half.Y * scale, half.Z * scale);

                var nbb = new BoundingBoxXYZ
                {
                    Min = center - half,
                    Max = center + half,
                    Enabled = true
                };
                
                // Revit 2018 兼容性修复
                try
                {
                    v3d.SetSectionBox(nbb);
                    v3d.IsSectionBoxActive = true;
                }
                catch
                {
                    // 如果 SetSectionBox 失败，尝试直接设置 SectionBox 属性
                    try
                    {
                        v3d.get_Parameter(BuiltInParameter.VIEWER_BOUND_ACTIVE_FAR).Set(1);
                    }
                    catch
                    {
                        // 忽略任何设置失败
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"设置剖切框失败: {ex.Message}");
            }
        }

        private static void SetIsometricOrientation(View3D v3d, BoundingBoxXYZ bb)
        {
            try
            {
                var center = (bb.Min + bb.Max) / 2.0;

                // 典型等轴测基向量
                var forward = new XYZ(-1, -1, -1).Normalize();
                var up = XYZ.BasisZ;
                var right = up.CrossProduct(forward).Normalize();

                var vo = new ViewOrientation3D(center, up, right);
                v3d.SetOrientation(vo);
                
                GenerationProgress?.Invoke(null, $"设置等轴测视角");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"设置视角失败: {ex.Message}");
            }
        }

        private static void ExportFamilyImageWithZoom(Document doc, View3D view, string thumbnailPath)
        {
            try
            {
                string dir = Path.GetDirectoryName(thumbnailPath);
                string baseName = Path.GetFileNameWithoutExtension(thumbnailPath);
                
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                
                var options = new ImageExportOptions
                {
                    ExportRange = ExportRange.SetOfViews,
                    FitDirection = FitDirectionType.Horizontal,
                    ImageResolution = ImageResolution.DPI_600,
                    HLRandWFViewsFileType = ImageFileType.PNG,
                    ShadowViewsFileType = ImageFileType.PNG,
                    ZoomType = ZoomFitType.Zoom,
                    Zoom = 20,
                    FilePath = dir + "\\" + baseName
                };
                
                var viewList = new List<ElementId> { view.Id };
                options.SetViewsAndSheets(viewList);
                
                doc.ExportImage(options);
                
                // 等待文件生成
                System.Threading.Thread.Sleep(2000);
                
                // 查找生成的文件
                var pngFiles = Directory.GetFiles(dir, "*.png")
                    .Where(f => Path.GetFileNameWithoutExtension(f).Contains(baseName))
                    .OrderByDescending(f => new FileInfo(f).CreationTime)
                    .ToArray();
                    
                if (pngFiles.Length > 0)
                {
                    var sourceFile = pngFiles[0];
                    if (!sourceFile.Equals(thumbnailPath, StringComparison.OrdinalIgnoreCase))
                    {
                        if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath);
                        File.Move(sourceFile, thumbnailPath);
                    }
                    
                    // 检查成功生成的文件
                    if (File.Exists(thumbnailPath) && new FileInfo(thumbnailPath).Length > 1000)
                    {
                        GenerationProgress?.Invoke(null, $"图像导出成功: {Path.GetFileName(thumbnailPath)}");
                        return; // 成功后立即返回，防止进入catch块
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出图像失败: {ex.Message}");
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
        }
        
        private static void ExportProjectImageWithZoom(Document doc, View3D view, string thumbnailPath)
        {
            try
            {
                string dir = Path.GetDirectoryName(thumbnailPath);
                string baseName = Path.GetFileNameWithoutExtension(thumbnailPath);
                
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                
                var options = new ImageExportOptions
                {
                    ExportRange = ExportRange.SetOfViews,
                    FitDirection = FitDirectionType.Horizontal,
                    ImageResolution = ImageResolution.DPI_600,
                    HLRandWFViewsFileType = ImageFileType.PNG,
                    ShadowViewsFileType = ImageFileType.PNG,
                    ZoomType = ZoomFitType.Zoom,
                    Zoom = 20,
                    FilePath = dir + "\\" + baseName
                };
                
                var viewList = new List<ElementId> { view.Id };
                options.SetViewsAndSheets(viewList);
                
                doc.ExportImage(options);
                
                // 等待文件生成
                System.Threading.Thread.Sleep(2000);
                
                // 查找生成的文件
                var pngFiles = Directory.GetFiles(dir, "*.png")
                    .Where(f => Path.GetFileNameWithoutExtension(f).Contains(baseName))
                    .OrderByDescending(f => new FileInfo(f).CreationTime)
                    .ToArray();
                    
                if (pngFiles.Length > 0)
                {
                    var sourceFile = pngFiles[0];
                    if (!sourceFile.Equals(thumbnailPath, StringComparison.OrdinalIgnoreCase))
                    {
                        if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath);
                        File.Move(sourceFile, thumbnailPath);
                    }
                    
                    // 检查成功生成的文件
                    if (File.Exists(thumbnailPath) && new FileInfo(thumbnailPath).Length > 1000)
                    {
                        GenerationProgress?.Invoke(null, $"图像导出成功: {Path.GetFileName(thumbnailPath)}");
                        return; // 成功后立即返回，防止进入catch块
                    }
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出图像失败: {ex.Message}");
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
        }

        // 5) 在项目/族视图里隐藏注释类
        private static void HideAnnotationCategories(View3D v3d)
        {
            try
            {
                var toHide = new[]
                {
                    BuiltInCategory.OST_Cameras,
                    BuiltInCategory.OST_ReferencePoints,
                    BuiltInCategory.OST_Lines,
                    BuiltInCategory.OST_Dimensions,
                    BuiltInCategory.OST_TextNotes,
                    BuiltInCategory.OST_Tags,
                    BuiltInCategory.OST_Grids,
                    BuiltInCategory.OST_Levels,
                    BuiltInCategory.OST_ElevationMarks,
                    BuiltInCategory.OST_DetailComponents,
                    BuiltInCategory.OST_DetailComponentTags,
                    BuiltInCategory.OST_GenericAnnotation,
                    BuiltInCategory.OST_Constraints,
                    BuiltInCategory.OST_AreaTags,
                    BuiltInCategory.OST_AreaSchemes,
                    BuiltInCategory.OST_RoomTags,
                    BuiltInCategory.OST_RevisionClouds,
                    BuiltInCategory.OST_RevisionCloudTags,
                    BuiltInCategory.OST_Matchline,
                    BuiltInCategory.OST_ViewportLabel,
                    BuiltInCategory.OST_Viewports,
                    BuiltInCategory.OST_SketchLines,
                    BuiltInCategory.OST_CLines
                };
                
                int hiddenCount = 0;
                foreach (var bic in toHide)
                {
                    try
                    {
                        var id = new ElementId(bic);
                        if (v3d.CanCategoryBeHidden(id))
                        {
                            v3d.SetCategoryHidden(id, true);
                            hiddenCount++;
                        }
                    }
                    catch
                    {
                        // 忽略不支持的分类
                    }
                }
                
                GenerationProgress?.Invoke(null, $"隐藏了 {hiddenCount} 个注释分类");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"隐藏注释分类失败: {ex.Message}");
            }
        }

        private static void GenerateFamilyThumbnail(Application app, string filePath, string thumbnailPath)
        {
            try
            {
                GenerationProgress?.Invoke(null, $"在当前Revit会话中处理: {Path.GetFileName(filePath)}");
                
                // 检查文件是否存在
                if (!File.Exists(filePath))
                {
                    GenerationProgress?.Invoke(null, $"文件不存在");
                    CreateDefaultThumbnail(filePath, thumbnailPath);
                    return;
                }
                
                // 检查当前是否有活动文档
                if (_uiApp == null || _uiApp.ActiveUIDocument == null)
                {
                    GenerationProgress?.Invoke(null, $"没有活动的Revit文档，创建默认缩略图");
                    CreateDefaultThumbnail(filePath, thumbnailPath);
                    return;
                }
                
                UIDocument uidoc = _uiApp.ActiveUIDocument;
                Document currentDoc = uidoc.Document;
                
                GenerationProgress?.Invoke(null, $"使用当前文档: {currentDoc.Title}");
                
                // 在当前文档中加载族文件并生成缩略图
                GenerateThumbnailInCurrentDocument(currentDoc, filePath, thumbnailPath);
                
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"处理族文件异常: {ex.GetType().Name} - {ex.Message}");
                CreateDefaultThumbnail(filePath, thumbnailPath);
            }
        }

        private static void GenerateThumbnailInCurrentDocument(Document currentDoc, string filePath, string thumbnailPath)
        {
            Family loadedFamily = null;
            FamilySymbol familySymbol = null;
            FamilyInstance familyInstance = null;
            
            try
            {
                GenerationProgress?.Invoke(null, $"在当前文档中加载族: {Path.GetFileName(filePath)}");
                
                using (Transaction trans = new Transaction(currentDoc, "Load Family for Thumbnail"))
                {
                    trans.Start();
                    
                    // 加载族到当前文档
                    bool loaded = currentDoc.LoadFamily(filePath, out loadedFamily);
                    
                    if (!loaded || loadedFamily == null)
                    {
                        // 可能族已经存在，尝试查找
                        string familyName = Path.GetFileNameWithoutExtension(filePath);
                        FilteredElementCollector collector = new FilteredElementCollector(currentDoc);
                        loadedFamily = collector.OfClass(typeof(Family))
                            .Cast<Family>()
                            .FirstOrDefault(f => f.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase));
                        
                        if (loadedFamily == null)
                        {
                            GenerationProgress?.Invoke(null, $"无法加载族文件");
                            CreateDefaultThumbnail(filePath, thumbnailPath);
                            trans.RollBack();
                            return;
                        }
                        else
                        {
                            GenerationProgress?.Invoke(null, $"找到已存在的族: {loadedFamily.Name}");
                        }
                    }
                    else
                    {
                        GenerationProgress?.Invoke(null, $"成功加载族: {loadedFamily.Name}");
                    }
                    
                    // 获取族符号
                    var symbolIds = loadedFamily.GetFamilySymbolIds();
                    if (symbolIds.Count > 0)
                    {
                        familySymbol = currentDoc.GetElement(symbolIds.First()) as FamilySymbol;
                        if (familySymbol != null && !familySymbol.IsActive)
                        {
                            familySymbol.Activate();
                            GenerationProgress?.Invoke(null, $"激活族符号: {familySymbol.Name}");
                        }
                    }
                    
                    if (familySymbol == null)
                    {
                        GenerationProgress?.Invoke(null, $"无法找到族符号");
                        CreateDefaultThumbnail(filePath, thumbnailPath);
                        trans.RollBack();
                        return;
                    }
                    
                    // 在文档中放置一个族实例（用于生成3D视图）
                    XYZ insertionPoint = XYZ.Zero;
                    
                    try
                    {
                        familyInstance = currentDoc.Create.NewFamilyInstance(
                            insertionPoint, 
                            familySymbol, 
                            Autodesk.Revit.DB.Structure.StructuralType.NonStructural);
                        
                        GenerationProgress?.Invoke(null, $"创建族实例用于缩略图生成");
                    }
                    catch (Exception ex)
                    {
                        GenerationProgress?.Invoke(null, $"创建族实例失败: {ex.Message}");
                        CreateDefaultThumbnail(filePath, thumbnailPath);
                        trans.RollBack();
                        return;
                    }
                    
                    trans.Commit();
                }
                
                // 强制刷新文档
                currentDoc.Regenerate();
                System.Threading.Thread.Sleep(500);
                
                // 创建3D视图并导出缩略图
                Export3DThumbnailFromInstance(currentDoc, familyInstance, thumbnailPath);
                
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"生成缩略图过程异常: {ex.GetType().Name} - {ex.Message}");
                CreateDefaultThumbnail(filePath, thumbnailPath);
            }
            finally
            {
                // 清理：删除临时创建的族实例
                if (familyInstance != null)
                {
                    try
                    {
                        using (Transaction cleanupTrans = new Transaction(currentDoc, "Cleanup Thumbnail Generation"))
                        {
                            cleanupTrans.Start();
                            currentDoc.Delete(familyInstance.Id);
                            cleanupTrans.Commit();
                            GenerationProgress?.Invoke(null, $"清理临时族实例");
                        }
                    }
                    catch (Exception ex)
                    {
                        GenerationProgress?.Invoke(null, $"清理临时实例失败: {ex.Message}");
                    }
                }
            }
        }

        private static void Export3DThumbnailFromInstance(Document doc, FamilyInstance familyInstance, string thumbnailPath)
        {
            View3D thumbnail3DView = null;
            
            try
            {
                GenerationProgress?.Invoke(null, $"为族实例创建专用3D视图");
                
                // 创建专用的3D视图用于缩略图
                using (Transaction trans = new Transaction(doc, "Create Thumbnail 3D View"))
                {
                    trans.Start();
                    
                    // 获取3D视图族类型
                    ViewFamilyType viewFamilyType = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewFamilyType))
                        .Cast<ViewFamilyType>()
                        .FirstOrDefault(vft => vft.ViewFamily == ViewFamily.ThreeDimensional);
                    
                    if (viewFamilyType == null)
                    {
                        GenerationProgress?.Invoke(null, $"找不到3D视图族类型");
                        CreateDefaultThumbnail(doc.PathName, thumbnailPath);
                        trans.RollBack();
                        return;
                    }
                    
                    // 创建等轴测3D视图
                    thumbnail3DView = View3D.CreateIsometric(doc, viewFamilyType.Id);
                    thumbnail3DView.Name = "Thumbnail_" + DateTime.Now.Ticks;
                    
                    // 设置视图显示样式
                    thumbnail3DView.DisplayStyle = DisplayStyle.Realistic;
                    
                    // 设置视图只显示我们感兴趣的族实例
                    SetupThumbnailView(doc, thumbnail3DView, familyInstance);
                    
                    trans.Commit();
                }
                
                // 强制刷新视图
                doc.Regenerate();
                System.Threading.Thread.Sleep(1000);
                
                GenerationProgress?.Invoke(null, $"导出3D缩略图");
                
                // 导出缩略图
                ExportViewThumbnail(doc, thumbnail3DView, thumbnailPath);
                
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出3D缩略图失败: {ex.GetType().Name} - {ex.Message}");
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
            finally
            {
                // 清理：删除临时3D视图
                if (thumbnail3DView != null)
                {
                    try
                    {
                        using (Transaction cleanupTrans = new Transaction(doc, "Cleanup Thumbnail 3D View"))
                        {
                            cleanupTrans.Start();
                            doc.Delete(thumbnail3DView.Id);
                            cleanupTrans.Commit();
                            GenerationProgress?.Invoke(null, $"清理临时3D视图");
                        }
                    }
                    catch (Exception ex)
                    {
                        GenerationProgress?.Invoke(null, $"清理临时3D视图失败: {ex.Message}");
                    }
                }
            }
        }

        private static void SetupThumbnailView(Document doc, View3D view3D, FamilyInstance familyInstance)
        {
            try
            {
                GenerationProgress?.Invoke(null, $"设置缩略图视图参数");
                
                // 设置所有分类可见
                var categories = new[]
                {
                    BuiltInCategory.OST_GenericModel,
                    BuiltInCategory.OST_Mass,
                    BuiltInCategory.OST_Furniture,
                    BuiltInCategory.OST_FurnitureSystems,
                    BuiltInCategory.OST_Doors,
                    BuiltInCategory.OST_Windows,
                    BuiltInCategory.OST_MechanicalEquipment,
                    BuiltInCategory.OST_ElectricalEquipment,
                    BuiltInCategory.OST_PlumbingFixtures,
                    BuiltInCategory.OST_LightingFixtures,
                    BuiltInCategory.OST_SpecialityEquipment,
                    BuiltInCategory.OST_Parts
                };
                
                foreach (var category in categories)
                {
                    try
                    {
                        view3D.SetCategoryHidden(new ElementId(category), false);
                    }
                    catch
                    {
                        // 忽略不支持的分类
                    }
                }
                
                // 隐藏不需要的分类
                var hideCategories = new[]
                {
                    BuiltInCategory.OST_Cameras,
                    BuiltInCategory.OST_ReferencePoints,
                    BuiltInCategory.OST_Lines,
                    BuiltInCategory.OST_Dimensions,
                    BuiltInCategory.OST_TextNotes,
                    BuiltInCategory.OST_Tags,
                    BuiltInCategory.OST_Grids,
                    BuiltInCategory.OST_Levels,
                    BuiltInCategory.OST_ElevationMarks,
                    BuiltInCategory.OST_DetailComponents,
                    BuiltInCategory.OST_DetailComponentTags,
                    BuiltInCategory.OST_GenericAnnotation,
                    BuiltInCategory.OST_Constraints,
                    BuiltInCategory.OST_AreaTags,
                    BuiltInCategory.OST_AreaSchemes,
                    BuiltInCategory.OST_RoomTags,
                    BuiltInCategory.OST_RevisionClouds,
                    BuiltInCategory.OST_RevisionCloudTags,
                    BuiltInCategory.OST_Matchline,
                    BuiltInCategory.OST_ViewportLabel,
                    BuiltInCategory.OST_Viewports,
                    BuiltInCategory.OST_SketchLines,
                    BuiltInCategory.OST_CLines
                };
                
                foreach (var category in hideCategories)
                {
                    try
                    {
                        view3D.SetCategoryHidden(new ElementId(category), true);
                    }
                    catch
                    {
                        // 忽略不存在的分类
                    }
                }
                
                GenerationProgress?.Invoke(null, $"缩略图视图设置完成");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"设置缩略图视图失败: {ex.Message}");
            }
        }

        private static void ExportViewThumbnail(Document doc, View3D view3D, string thumbnailPath)
        {
            try
            {
                string thumbnailDir = Path.GetDirectoryName(thumbnailPath);
                string fileName = Path.GetFileNameWithoutExtension(thumbnailPath);
                
                GenerationProgress?.Invoke(null, $"准备导出缩略图图像");
                
                // 确保目录存在
                if (!Directory.Exists(thumbnailDir))
                {
                    Directory.CreateDirectory(thumbnailDir);
                }
                
                // 记录导出前的PNG文件
                var existingPngs = Directory.GetFiles(thumbnailDir, "*.png");
                GenerationProgress?.Invoke(null, $"导出前PNG文件数: {existingPngs.Length}");
                
                // 配置导出选项
                var exportOptions = new ImageExportOptions();
                exportOptions.ZoomType = ZoomFitType.FitToPage;
                exportOptions.PixelSize = THUMBNAIL_WIDTH;
                exportOptions.ImageResolution = ImageResolution.DPI_300;
                exportOptions.FitDirection = FitDirectionType.Horizontal;
                exportOptions.ExportRange = ExportRange.SetOfViews;
                exportOptions.FilePath = thumbnailDir;
                exportOptions.HLRandWFViewsFileType = ImageFileType.PNG;
                
                exportOptions.SetViewsAndSheets(new List<ElementId> { view3D.Id });
                
                GenerationProgress?.Invoke(null, $"执行图像导出");
                GenerationProgress?.Invoke(null, $"视图: {view3D.Name}, 样式: {view3D.DisplayStyle}");
                
                // 执行导出
                doc.ExportImage(exportOptions);
                
                // 等待文件生成
                GenerationProgress?.Invoke(null, $"等待文件生成...");
                System.Threading.Thread.Sleep(2000);
                
                // 查找新生成的PNG文件
                var allPngs = Directory.GetFiles(thumbnailDir, "*.png");
                var newPngs = allPngs.Where(f => !existingPngs.Contains(f))
                    .OrderByDescending(f => new FileInfo(f).CreationTime)
                    .ToArray();
                
                GenerationProgress?.Invoke(null, $"找到 {newPngs.Length} 个新PNG文件");
                
                if (newPngs.Length > 0)
                {
                    string sourceFile = newPngs[0];
                    FileInfo fileInfo = new FileInfo(sourceFile);
                    GenerationProgress?.Invoke(null, $"使用文件: {Path.GetFileName(sourceFile)} ({fileInfo.Length} 字节)");
                    
                    // 移动文件到目标位置
                    if (File.Exists(thumbnailPath))
                    {
                        File.Delete(thumbnailPath);
                    }
                    
                    File.Move(sourceFile, thumbnailPath);
                    GenerationProgress?.Invoke(null, $"缩略图导出成功: {Path.GetFileName(thumbnailPath)}");
                }
                else
                {
                    GenerationProgress?.Invoke(null, $"未找到导出的图像文件，创建默认缩略图");
                    CreateDefaultThumbnail(doc.PathName, thumbnailPath);
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出缩略图失败: {ex.GetType().Name} - {ex.Message}");
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
        }

        private static void ExportFamilyThumbnailSimple(Document doc, string thumbnailPath)
        {
            try
            {
                GenerationProgress?.Invoke(null, $"开始全新的3D导出流程");
                
                // 检查文档状态
                if (doc == null || !doc.IsFamilyDocument)
                {
                    GenerationProgress?.Invoke(null, $"文档无效，创建默认缩略图");
                    CreateDefaultThumbnail(doc?.PathName ?? "unknown", thumbnailPath);
                    return;
                }
                
                // 强制重新生成文档以确保所有几何都已计算
                GenerationProgress?.Invoke(null, $"重新生成文档几何");
                doc.Regenerate();
                
                // 等待重新生成完成
                System.Threading.Thread.Sleep(500);
                
                // 检查文档中是否有几何元素
                var geometryElements = GetDocumentGeometry(doc);
                GenerationProgress?.Invoke(null, $"文档中找到 {geometryElements.Count} 个几何元素");
                
                if (geometryElements.Count == 0)
                {
                    GenerationProgress?.Invoke(null, $"文档中没有可见几何，创建默认缩略图");
                    CreateDefaultThumbnail(doc.PathName, thumbnailPath);
                    return;
                }
                
                // 列出几何元素信息
                for (int i = 0; i < Math.Min(3, geometryElements.Count); i++)
                {
                    var elem = geometryElements[i];
                    GenerationProgress?.Invoke(null, $"几何元素 {i+1}: {elem.Name} (类别: {elem.Category?.Name})");
                }
                
                // 创建或获取3D视图
                View3D view3D = CreateProper3DView(doc);
                if (view3D == null)
                {
                    GenerationProgress?.Invoke(null, $"无法创建3D视图，创建默认缩略图");
                    CreateDefaultThumbnail(doc.PathName, thumbnailPath);
                    return;
                }
                
                GenerationProgress?.Invoke(null, $"成功获得3D视图: {view3D.Name}");
                
                // 设置3D视图以正确显示几何
                SetupProper3DView(doc, view3D);
                
                // 导出真正的3D图片
                ExportReal3DImage(doc, view3D, thumbnailPath);
                
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"3D导出过程异常: {ex.GetType().Name} - {ex.Message}，创建默认缩略图");
                CreateDefaultThumbnail(doc?.PathName ?? "unknown", thumbnailPath);
            }
        }

        private static List<Element> GetDocumentGeometry(Document doc)
        {
            try
            {
                FilteredElementCollector collector = new FilteredElementCollector(doc);
                var elements = collector
                    .WhereElementIsNotElementType()
                    .Where(e => 
                    {
                        try
                        {
                            var geometry = e.get_Geometry(new Options() { ComputeReferences = true, DetailLevel = ViewDetailLevel.Fine });
                            return geometry != null && geometry.Any();
                        }
                        catch
                        {
                            return false;
                        }
                    })
                    .ToList();
                
                return elements;
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"获取几何元素失败: {ex.Message}");
                return new List<Element>();
            }
        }

        private static View3D CreateProper3DView(Document doc)
        {
            try
            {
                GenerationProgress?.Invoke(null, $"创建专用3D视图");
                
                using (Transaction trans = new Transaction(doc, "Create Proper 3D View"))
                {
                    trans.Start();
                    
                    // 获取3D视图族类型
                    ViewFamilyType viewFamilyType = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewFamilyType))
                        .Cast<ViewFamilyType>()
                        .FirstOrDefault(vft => vft.ViewFamily == ViewFamily.ThreeDimensional);
                    
                    if (viewFamilyType == null)
                    {
                        GenerationProgress?.Invoke(null, $"找不到3D视图族类型");
                        trans.RollBack();
                        return null;
                    }
                    
                    // 创建等轴测3D视图
                    View3D view3D = View3D.CreateIsometric(doc, viewFamilyType.Id);
                    
                    if (view3D != null)
                    {
                        GenerationProgress?.Invoke(null, $"成功创建3D视图: {view3D.Name}");
                        
                        // 立即设置基本属性
                        view3D.DisplayStyle = DisplayStyle.Realistic;
                        view3D.Name = "ThumbnailView_" + DateTime.Now.Ticks;
                    }
                    
                    trans.Commit();
                    return view3D;
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"创建3D视图失败: {ex.GetType().Name} - {ex.Message}");
                return null;
            }
        }

        private static void SetupProper3DView(Document doc, View3D view3D)
        {
            try
            {
                GenerationProgress?.Invoke(null, $"配置3D视图以正确显示几何");
                
                using (Transaction trans = new Transaction(doc, "Setup Proper 3D View"))
                {
                    trans.Start();
                    
                    // 设置为真实显示模式
                    view3D.DisplayStyle = DisplayStyle.Realistic;
                    GenerationProgress?.Invoke(null, $"设置显示样式为真实模式");
                    
                    // 确保所有几何分类可见
                    var categories = new[]
                    {
                        BuiltInCategory.OST_GenericModel,
                        BuiltInCategory.OST_Mass,
                        BuiltInCategory.OST_Furniture,
                        BuiltInCategory.OST_FurnitureSystems,
                        BuiltInCategory.OST_Walls,
                        BuiltInCategory.OST_Floors,
                        BuiltInCategory.OST_Roofs,
                        BuiltInCategory.OST_Doors,
                        BuiltInCategory.OST_Windows,
                        BuiltInCategory.OST_Columns,
                        BuiltInCategory.OST_StructuralFraming,
                        BuiltInCategory.OST_MechanicalEquipment,
                        BuiltInCategory.OST_ElectricalEquipment,
                        BuiltInCategory.OST_PlumbingFixtures,
                        BuiltInCategory.OST_LightingFixtures,
                        BuiltInCategory.OST_SpecialityEquipment,
                        BuiltInCategory.OST_Parts,
                        BuiltInCategory.OST_DetailComponents
                    };
                    
                    int visibleCount = 0;
                    foreach (var category in categories)
                    {
                        try
                        {
                            view3D.SetCategoryHidden(new ElementId(category), false);
                            visibleCount++;
                        }
                        catch
                        {
                            // 某些分类可能不适用于当前文档
                        }
                    }
                    
                    GenerationProgress?.Invoke(null, $"设置了 {visibleCount} 个分类为可见");
                    
                    // 隐藏不需要的分类
                    var hideCategories = new[]
                    {
                        BuiltInCategory.OST_Cameras,
                        BuiltInCategory.OST_ReferencePoints,
                        BuiltInCategory.OST_Lines,
                        BuiltInCategory.OST_Dimensions,
                        BuiltInCategory.OST_TextNotes,
                        BuiltInCategory.OST_Tags,
                        BuiltInCategory.OST_Grids,
                        BuiltInCategory.OST_Levels,
                        BuiltInCategory.OST_ElevationMarks,
                        BuiltInCategory.OST_DetailComponents,
                        BuiltInCategory.OST_DetailComponentTags,
                        BuiltInCategory.OST_GenericAnnotation,
                        BuiltInCategory.OST_Constraints,
                        BuiltInCategory.OST_AreaTags,
                        BuiltInCategory.OST_AreaSchemes,
                        BuiltInCategory.OST_RoomTags,
                        BuiltInCategory.OST_RevisionClouds,
                        BuiltInCategory.OST_RevisionCloudTags,
                        BuiltInCategory.OST_Matchline,
                        BuiltInCategory.OST_ViewportLabel,
                        BuiltInCategory.OST_Viewports,
                        BuiltInCategory.OST_SketchLines,
                        BuiltInCategory.OST_CLines
                    };
                    
                    foreach (var category in hideCategories)
                    {
                        try
                        {
                            view3D.SetCategoryHidden(new ElementId(category), true);
                        }
                        catch
                        {
                            // 忽略不存在的分类
                        }
                    }
                    
                    trans.Commit();
                }
                
                // 强制刷新视图
                GenerationProgress?.Invoke(null, $"刷新3D视图");
                doc.Regenerate();
                
                // 等待视图更新
                System.Threading.Thread.Sleep(1000);
                
                GenerationProgress?.Invoke(null, $"3D视图配置完成");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"配置3D视图失败: {ex.GetType().Name} - {ex.Message}");
            }
        }

        private static void ExportReal3DImage(Document doc, View3D view3D, string thumbnailPath)
        {
            try
            {
                string thumbnailDir = Path.GetDirectoryName(thumbnailPath);
                string fileName = Path.GetFileNameWithoutExtension(thumbnailPath);
                
                GenerationProgress?.Invoke(null, $"准备导出真实3D图像");
                
                // 确保目录存在
                if (!Directory.Exists(thumbnailDir))
                {
                    Directory.CreateDirectory(thumbnailDir);
                }
                
                // 清理目标目录中的临时PNG文件
                var existingPngs = Directory.GetFiles(thumbnailDir, "*.png");
                GenerationProgress?.Invoke(null, $"清理前发现 {existingPngs.Length} 个PNG文件");
                
                // 配置高质量导出选项
                var exportOptions = new ImageExportOptions();
                exportOptions.ZoomType = ZoomFitType.FitToPage;  // 缩放以适合页面
                exportOptions.PixelSize = THUMBNAIL_WIDTH;
                exportOptions.ImageResolution = ImageResolution.DPI_300;  // 提高分辨率
                exportOptions.FitDirection = FitDirectionType.Horizontal;
                exportOptions.ExportRange = ExportRange.SetOfViews;
                exportOptions.FilePath = thumbnailDir;
                exportOptions.HLRandWFViewsFileType = ImageFileType.PNG;
                
                // 设置要导出的视图
                var viewIds = new List<ElementId> { view3D.Id };
                exportOptions.SetViewsAndSheets(viewIds);
                
                GenerationProgress?.Invoke(null, $"开始导出3D图像");
                GenerationProgress?.Invoke(null, $"视图ID: {view3D.Id}, 名称: {view3D.Name}");
                GenerationProgress?.Invoke(null, $"显示样式: {view3D.DisplayStyle}");
                
                // 执行导出
                doc.ExportImage(exportOptions);
                
                GenerationProgress?.Invoke(null, $"导出命令已执行，等待文件生成...");
                
                // 等待文件生成
                System.Threading.Thread.Sleep(3000);  // 增加等待时间
                
                // 查找新生成的PNG文件
                var newPngs = Directory.GetFiles(thumbnailDir, "*.png")
                    .Where(f => !existingPngs.Contains(f))
                    .OrderByDescending(f => new FileInfo(f).CreationTime)
                    .ToArray();
                
                GenerationProgress?.Invoke(null, $"找到 {newPngs.Length} 个新的PNG文件");
                
                if (newPngs.Length > 0)
                {
                    string sourceFile = newPngs[0];
                    GenerationProgress?.Invoke(null, $"使用文件: {Path.GetFileName(sourceFile)}");
                    
                    FileInfo fileInfo = new FileInfo(sourceFile);
                    GenerationProgress?.Invoke(null, $"文件大小: {fileInfo.Length} 字节");
                    
                    // 移动并重命名文件
                    if (File.Exists(thumbnailPath))
                    {
                        File.Delete(thumbnailPath);
                    }
                    
                    File.Move(sourceFile, thumbnailPath);
                    GenerationProgress?.Invoke(null, $"成功生成3D缩略图: {Path.GetFileName(thumbnailPath)}");
                }
                else
                {
                    GenerationProgress?.Invoke(null, $"未找到导出的图像文件，创建默认缩略图");
                    CreateDefaultThumbnail(doc.PathName, thumbnailPath);
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出3D图像失败: {ex.GetType().Name} - {ex.Message}");
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
        }

        private static View3D GetOrCreate3DView(Document doc)
        {
            try
            {
                // 首先尝试获取现有的3D视图
                FilteredElementCollector collector = new FilteredElementCollector(doc);
                View3D view3D = collector.OfClass(typeof(View3D)).Cast<View3D>()
                    .FirstOrDefault(v => !v.IsTemplate && v.ViewType == ViewType.ThreeD);

                if (view3D != null)
                {
                    GenerationProgress?.Invoke(null, $"使用现有3D视图: {view3D.Name}");
                    return view3D;
                }

                // 如果没有3D视图，尝试创建一个
                using (Transaction trans = new Transaction(doc, "Create 3D View"))
                {
                    trans.Start();

                    ViewFamilyType viewFamilyType = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewFamilyType))
                        .Cast<ViewFamilyType>()
                        .FirstOrDefault(vft => vft.ViewFamily == ViewFamily.ThreeDimensional);

                    if (viewFamilyType != null)
                    {
                        view3D = View3D.CreateIsometric(doc, viewFamilyType.Id);
                        GenerationProgress?.Invoke(null, $"创建新3D视图: {view3D.Name}");
                    }
                    else
                    {
                        GenerationProgress?.Invoke(null, "无法找到3D视图族类型");
                    }

                    trans.Commit();
                    return view3D;
                }
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"获取3D视图失败: {ex.Message}");
                return null;
            }
        }

        private static void SetupView3D(Document doc, View3D view3D)
        {
            try
            {
                using (Transaction trans = new Transaction(doc, "Setup 3D View"))
                {
                    trans.Start();

                    GenerationProgress?.Invoke(null, $"设置显示样式为真实模式");
                    // 设置视图属性为真实显示样式
                    view3D.DisplayStyle = DisplayStyle.Realistic;
                    
                    // 确保视图显示所有分类
                    GenerationProgress?.Invoke(null, $"设置分类可见性");
                    
                    try
                    {
                        // 显示主要的建筑分类
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_GenericModel), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Furniture), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_FurnitureSystems), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Walls), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Floors), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Roofs), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Doors), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Windows), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Columns), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_StructuralFraming), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_MechanicalEquipment), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_ElectricalEquipment), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_PlumbingFixtures), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_LightingFixtures), false);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_SpecialityEquipment), false);
                        
                        // 隐藏不需要的分类
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Cameras), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_ReferencePoints), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Lines), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Dimensions), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_TextNotes), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Tags), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Grids), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Levels), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_ElevationMarks), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_DetailComponents), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_DetailComponentTags), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_GenericAnnotation), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Constraints), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_AreaTags), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_AreaSchemes), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_RoomTags), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_RevisionClouds), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_RevisionCloudTags), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Matchline), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_ViewportLabel), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_Viewports), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_SketchLines), true);
                        view3D.SetCategoryHidden(new ElementId(BuiltInCategory.OST_CLines), true);
                        
                        GenerationProgress?.Invoke(null, $"分类可见性设置完成");
                    }
                    catch (Exception ex)
                    {
                        GenerationProgress?.Invoke(null, $"设置分类可见性时出错: {ex.Message}");
                    }

                    // 获取文档中的所有几何元素进行验证
                    FilteredElementCollector geometryCollector = new FilteredElementCollector(doc);
                    var geometryElements = geometryCollector.WhereElementIsNotElementType()
                        .Where(e => {
                            try 
                            { 
                                return e.get_Geometry(new Options()) != null; 
                            } 
                            catch 
                            { 
                                return false; 
                            }
                        })
                        .ToList();
                    
                    int geometryCount = geometryElements.Count;
                    GenerationProgress?.Invoke(null, $"文档中几何元素数量: {geometryCount}");
                    
                    if (geometryCount == 0)
                    {
                        GenerationProgress?.Invoke(null, "警告: 文档中没有几何元素，可能导致空白图片");
                    }
                    else
                    {
                        GenerationProgress?.Invoke(null, $"找到 {geometryCount} 个几何元素");
                        
                        // 列出前几个元素的信息
                        for (int i = 0; i < Math.Min(5, geometryCount); i++)
                        {
                            Element elem = geometryElements[i];
                            GenerationProgress?.Invoke(null, $"元素 {i+1}: {elem.Name} ({elem.Category?.Name})");
                        }
                    }
                    
                    // 设置3D视图的视觉样式参数
                    try
                    {
                        // 确保视图的方向是等轴测
                        ViewOrientation3D orientation = view3D.GetOrientation();
                        GenerationProgress?.Invoke(null, $"当前视图方向: Eye({orientation.EyePosition.X:F2},{orientation.EyePosition.Y:F2},{orientation.EyePosition.Z:F2})");
                    }
                    catch (Exception ex)
                    {
                        GenerationProgress?.Invoke(null, $"获取视图方向信息失败: {ex.Message}");
                    }

                    trans.Commit();
                }
                
                GenerationProgress?.Invoke(null, $"3D视图设置完成");
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"设置3D视图失败: {ex.Message}");
            }
        }

        private static void ExportViewToImage(Document doc, View3D view3D, string thumbnailPath)
        {
            try
            {
                string thumbnailDir = Path.GetDirectoryName(thumbnailPath);
                string fileName = Path.GetFileNameWithoutExtension(thumbnailPath);
                
                GenerationProgress?.Invoke(null, $"准备导出目录: {thumbnailDir}");
                
                // 确保Thumbnails目录存在
                if (!Directory.Exists(thumbnailDir))
                {
                    Directory.CreateDirectory(thumbnailDir);
                }

                // 强制文档和视图刷新
                GenerationProgress?.Invoke(null, $"刷新文档和视图");
                doc.Regenerate();
                
                // 等待刷新完成
                System.Threading.Thread.Sleep(1000);
                
                // 设置导出选项 - 针对Revit 2018和3D视图优化
                GenerationProgress?.Invoke(null, $"配置图像导出选项");
                var exportOptions = new ImageExportOptions();
                
                // 基本导出设置
                exportOptions.ZoomType = ZoomFitType.FitToPage;
                exportOptions.PixelSize = THUMBNAIL_WIDTH;
                exportOptions.ImageResolution = ImageResolution.DPI_300;
                exportOptions.FitDirection = FitDirectionType.Horizontal;
                exportOptions.ExportRange = ExportRange.SetOfViews;
                exportOptions.FilePath = thumbnailDir;
                exportOptions.HLRandWFViewsFileType = ImageFileType.PNG;
                
                // 针对真实视图的特殊设置
                try
                {
                    exportOptions.ShouldCreateWebSite = false;
                    GenerationProgress?.Invoke(null, $"禁用网站创建选项");
                }
                catch
                {
                    // Revit 2018可能不支持此属性
                    GenerationProgress?.Invoke(null, $"跳过网站创建选项设置");
                }

                // 设置要导出的视图
                List<ElementId> viewIds = new List<ElementId> { view3D.Id };
                exportOptions.SetViewsAndSheets(viewIds);

                GenerationProgress?.Invoke(null, $"开始执行图像导出");
                GenerationProgress?.Invoke(null, $"导出视图: {view3D.Name} (ID: {view3D.Id})");
                GenerationProgress?.Invoke(null, $"显示样式: {view3D.DisplayStyle}");
                GenerationProgress?.Invoke(null, $"目标目录: {thumbnailDir}");
                
                // 执行导出
                doc.ExportImage(exportOptions);

                // 延长等待时间以确保文件写入完成
                GenerationProgress?.Invoke(null, $"等待文件写入完成...");
                System.Threading.Thread.Sleep(2000);
                
                GenerationProgress?.Invoke(null, $"导出完成，开始查找生成的文件");
                
                // 查找并重命名生成的文件
                RenameExportedImage(thumbnailDir, view3D.Name, thumbnailPath, fileName);
            }
            catch (Exception ex)
            {
                GenerationProgress?.Invoke(null, $"导出过程异常: {ex.GetType().Name} - {ex.Message}");
                if (ex.InnerException != null)
                {
                    GenerationProgress?.Invoke(null, $"内部异常: {ex.InnerException.Message}");
                }
                CreateDefaultThumbnail(doc.PathName, thumbnailPath);
            }
        }

        private static void RenameExportedImage(string directory, string viewName, string targetPath, string targetFileName)
        {
            try
            {
                // 等待文件生成
                System.Threading.Thread.Sleep(2000);
                
                GenerationProgress?.Invoke(null, $"搜索导出文件，视图名: {viewName}");
                
                // 列出当前目录所有PNG文件进行调试
                var allPngFiles = Directory.GetFiles(directory, "*.png");
                GenerationProgress?.Invoke(null, $"目录中PNG文件数: {allPngFiles.Length}");
                
                // Revit可能生成的文件名模式
                string[] possibleNames = {
                    Path.Combine(directory, $"{viewName}.png"),
                    Path.Combine(directory, "3D View - 3D.png"),
                    Path.Combine(directory, "{3D}.png"),
                    Path.Combine(directory, "Isometric.png"),
                    Path.Combine(directory, "View 1.png"),
                    Path.Combine(directory, "View1.png"),
                    Path.Combine(directory, "3D.png"),
                    Path.Combine(directory, "Default 3D View.png")
                };

                bool renamed = false;
                
                // 尝试找到并重命名已知名称的文件
                foreach (string possiblePath in possibleNames)
                {
                    if (File.Exists(possiblePath))
                    {
                        GenerationProgress?.Invoke(null, $"找到文件: {Path.GetFileName(possiblePath)}");
                        
                        // 删除目标文件（如果存在）
                        if (File.Exists(targetPath))
                        {
                            File.Delete(targetPath);
                        }
                        
                        // 移动并重命名
                        File.Move(possiblePath, targetPath);
                        renamed = true;
                        GenerationProgress?.Invoke(null, $"重命名成功: {Path.GetFileName(targetPath)}");
                        break;
                    }
                }

                // 如果没找到已知名称，搜索最近生成的PNG文件
                if (!renamed)
                {
                    GenerationProgress?.Invoke(null, $"未找到已知文件名，搜索最新PNG文件");
                    
                    var recentPngFiles = Directory.GetFiles(directory, "*.png")
                        .Where(f => {
                            var fileInfo = new FileInfo(f);
                            return fileInfo.CreationTime > DateTime.Now.AddMinutes(-3) && 
                                   !Path.GetFileName(f).Equals(Path.GetFileName(targetPath), StringComparison.OrdinalIgnoreCase);
                        })
                        .OrderByDescending(f => new FileInfo(f).CreationTime)
                        .ToArray();

                    GenerationProgress?.Invoke(null, $"找到最近PNG文件数: {recentPngFiles.Length}");
                    
                    if (recentPngFiles.Length > 0)
                    {
                        GenerationProgress?.Invoke(null, $"使用最新文件: {Path.GetFileName(recentPngFiles[0])}");
                        
                        // 删除目标文件（如果存在）
                        if (File.Exists(targetPath))
                        {
                            File.Delete(targetPath);
                        }
                        
                        // 移动最新的PNG文件
                        File.Move(recentPngFiles[0], targetPath);
                        renamed = true;
                        GenerationProgress?.Invoke(null, $"重命名成功: {Path.GetFileName(targetPath)}");
                    }
                }
                
                // 如果仍然没有找到文件，创建默认缩略图
                if (!renamed || !File.Exists(targetPath))
                {
                    GenerationProgress?.Invoke(null, $"未找到导出文件，创建默认缩略图");
                    CreateDefaultThumbnail($"{targetFileName}.rfa", targetPath);
                }
            }
            catch (Exception ex)
            {
                // 重命名失败时创建默认缩略图
                GenerationProgress?.Invoke(null, $"重命名失败: {ex.Message}，创建默认缩略图");
                CreateDefaultThumbnail($"{Path.GetFileNameWithoutExtension(targetPath)}.rfa", targetPath);
            }
        }

        private static bool ExtractRevitPreview(string rvtFilePath, string thumbnailPath)
        {
            try
            {
                // For Revit 2018, BasicFileInfo.ExtractThumbnail is not available
                // We'll create a default thumbnail instead
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to extract Revit preview: {ex.Message}");
            }
            return false;
        }

        private static void CreateDefaultThumbnail(string filePath, string thumbnailPath)
        {
            using (var bitmap = new Bitmap(THUMBNAIL_WIDTH, THUMBNAIL_HEIGHT))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(System.Drawing.Color.White);
                
                string extension = Path.GetExtension(filePath).ToUpper();
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                
                using (var font = new Font("Arial", 12, FontStyle.Bold))
                using (var brush = new SolidBrush(System.Drawing.Color.Black))
                {
                    var rect = new RectangleF(10, 10, THUMBNAIL_WIDTH - 20, THUMBNAIL_HEIGHT - 20);
                    var format = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    
                    graphics.DrawString($"{extension}\n\n{fileName}", font, brush, rect, format);
                }
                
                using (var pen = new Pen(System.Drawing.Color.Gray, 2))
                {
                    graphics.DrawRectangle(pen, 0, 0, THUMBNAIL_WIDTH - 1, THUMBNAIL_HEIGHT - 1);
                }
                
                bitmap.Save(thumbnailPath, ImageFormat.Png);
            }
        }

        private static Image ResizeImage(Image image, int width, int height)
        {
            var destRect = new System.Drawing.Rectangle(0, 0, width, height);
            var destImage = new Bitmap(width, height);

            destImage.SetResolution(image.HorizontalResolution, image.VerticalResolution);

            using (var graphics = Graphics.FromImage(destImage))
            {
                graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

                using (var wrapMode = new ImageAttributes())
                {
                    wrapMode.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                    graphics.DrawImage(image, destRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);
                }
            }

            return destImage;
        }

        public static string GetThumbnailPath(string filePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            
            // 从根Thumbnails文件夹查找
            if (!string.IsNullOrEmpty(_rootThumbnailFolder))
            {
                string thumbnailPath = Path.Combine(_rootThumbnailFolder, fileName + ".png");
                if (File.Exists(thumbnailPath))
                {
                    return thumbnailPath;
                }
            }
            
            // 备用：从文件所在目录查找
            string directory = Path.GetDirectoryName(filePath);
            string localThumbnailPath = Path.Combine(directory, "Thumbnails", fileName + ".png");
            if (File.Exists(localThumbnailPath))
            {
                return localThumbnailPath;
            }
            
            // 最后尝试同目录下的PNG文件
            string sameFolderPath = Path.Combine(directory, fileName + ".png");
            if (File.Exists(sameFolderPath))
            {
                return sameFolderPath;
            }
            
            // Return null if no thumbnail found
            return null;
        }

        public static bool HasExistingThumbnails(string folderPath)
        {
            // 检查根目录的Thumbnails文件夹
            if (!string.IsNullOrEmpty(_rootThumbnailFolder) && Directory.Exists(_rootThumbnailFolder))
            {
                return Directory.GetFiles(_rootThumbnailFolder, "*.png").Any();
            }
            
            // 备用：检查本地Thumbnails文件夹
            string thumbnailsFolder = Path.Combine(folderPath, "Thumbnails");
            if (!Directory.Exists(thumbnailsFolder))
                return false;
                
            return Directory.GetFiles(thumbnailsFolder, "*.png").Any();
        }

        private static bool IsNumericSuffixFile(string filePath)
        {
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                
                // 检查文件名是否以数字后缀结尾，如 .0001, .0002, .001, .002 等
                // 模式: 文件名.数字（可能有前导零）
                var parts = fileName.Split('.');
                if (parts.Length > 1)
                {
                    string lastPart = parts[parts.Length - 1];
                    // 检查最后一部分是否为纯数字（可能有前导零）
                    if (System.Text.RegularExpressions.Regex.IsMatch(lastPart, @"^\d+$"))
                    {
                        GenerationProgress?.Invoke(null, $"跳过数字后缀文件: {Path.GetFileName(filePath)}");
                        return true;
                    }
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}