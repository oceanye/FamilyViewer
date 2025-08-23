using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace FamilyViewer.Utils
{
    /// <summary>
    /// .dat参数数据文件处理助手类
    /// 处理Revit文件的参数数据提取和.dat文件的读写操作
    /// </summary>
    public static class ParameterDataHelper
    {
        /// <summary>
        /// 参数数据项
        /// </summary>
        public class ParameterItem
        {
            public string Name { get; set; }
            public string Unit { get; set; }
            public string Value { get; set; }

            public override string ToString()
            {
                return $"{Name} {Unit} {Value}";
            }
        }

        /// <summary>
        /// 检查并创建.dat文件（如果不存在）
        /// </summary>
        /// <param name="filePath">RFA/RVT文件路径</param>
        /// <param name="uiApp">Revit UIApplication</param>
        /// <returns>是否成功创建或已存在</returns>
        public static bool EnsureDatFileExists(string filePath, UIApplication uiApp)
        {
            try
            {
                string datFilePath = GetDatFilePath(filePath);
                
                // 如果.dat文件已存在，不需要创建
                if (File.Exists(datFilePath))
                {
                    return true;
                }

                // 提取参数并创建.dat文件
                var parameters = ExtractParametersFromFile(filePath, uiApp);
                WriteDatFile(datFilePath, parameters);

                return true;
            }
            catch (Exception ex)
            {
                // 静默处理错误，记录日志（如果需要）
                System.Diagnostics.Debug.WriteLine($"创建.dat文件失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 读取.dat文件中的参数数据
        /// </summary>
        /// <param name="filePath">RFA/RVT文件路径</param>
        /// <returns>参数数据列表</returns>
        public static List<ParameterItem> ReadParametersFromDat(string filePath)
        {
            var parameters = new List<ParameterItem>();
            string datFilePath = GetDatFilePath(filePath);

            try
            {
                if (!File.Exists(datFilePath))
                {
                    return parameters; // 返回空列表
                }

                string[] lines = File.ReadAllLines(datFilePath, Encoding.UTF8);
                
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                        continue; // 跳过空行和注释行

                    var parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        parameters.Add(new ParameterItem
                        {
                            Name = parts[0],
                            Unit = parts[1],
                            Value = string.Join(" ", parts.Skip(2))
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取.dat文件失败: {ex.Message}");
            }

            return parameters;
        }

        /// <summary>
        /// 获取对应的.dat文件路径
        /// </summary>
        /// <param name="filePath">RFA/RVT文件路径</param>
        /// <returns>.dat文件路径</returns>
        public static string GetDatFilePath(string filePath)
        {
            return Path.ChangeExtension(filePath, ".dat");
        }

        /// <summary>
        /// 从Revit文件中提取参数
        /// </summary>
        /// <param name="filePath">RFA/RVT文件路径</param>
        /// <param name="uiApp">Revit UIApplication</param>
        /// <returns>参数列表</returns>
        private static List<ParameterItem> ExtractParametersFromFile(string filePath, UIApplication uiApp)
        {
            var parameters = new List<ParameterItem>();
            
            try
            {
                string extension = Path.GetExtension(filePath).ToLower();
                
                // 对于RFA和RVT文件，先创建基本文件信息参数
                AddBasicFileInfo(parameters, filePath);
                
                // 可以在这里添加更多参数提取逻辑，但为了避免复杂的Revit API问题
                // 目前只提供基本文件信息
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"提取参数失败: {ex.Message}");
                
                // 确保至少有基本参数信息
                if (parameters.Count == 0)
                {
                    AddBasicFileInfo(parameters, filePath);
                }
            }

            return parameters;
        }

        /// <summary>
        /// 添加基本文件信息
        /// </summary>
        private static void AddBasicFileInfo(List<ParameterItem> parameters, string filePath)
        {
            parameters.Add(new ParameterItem 
            { 
                Name = "文件名", 
                Unit = "-", 
                Value = Path.GetFileNameWithoutExtension(filePath) 
            });
            
            parameters.Add(new ParameterItem 
            { 
                Name = "文件大小", 
                Unit = "KB", 
                Value = GetFileSizeInKB(filePath).ToString("F1") 
            });
            
            parameters.Add(new ParameterItem 
            { 
                Name = "修改时间", 
                Unit = "-", 
                Value = File.GetLastWriteTime(filePath).ToString("yyyy-MM-dd HH:mm") 
            });
        }

        /// <summary>
        /// 写入.dat文件
        /// </summary>
        private static void WriteDatFile(string datFilePath, List<ParameterItem> parameters)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(datFilePath, false, Encoding.UTF8))
                {
                    writer.WriteLine($"# Revit文件参数数据 - 生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine("# 格式: 参数名 单位 数据");
                    writer.WriteLine();
                    
                    // 首先写入版本信息
                    writer.WriteLine("Version - Ver1.0");
                    
                    foreach (var param in parameters)
                    {
                        writer.WriteLine($"{param.Name} {param.Unit} {param.Value}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"写入.dat文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取文件大小（KB）
        /// </summary>
        private static double GetFileSizeInKB(string filePath)
        {
            try
            {
                FileInfo fileInfo = new FileInfo(filePath);
                return fileInfo.Length / 1024.0;
            }
            catch
            {
                return 0;
            }
        }
    }
}