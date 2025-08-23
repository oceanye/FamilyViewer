using System;
using System.IO;
using System.Text;

namespace FamilyViewer.Utils
{
    /// <summary>
    /// 配置文件管理器
    /// </summary>
    public static class ConfigManager
    {
        private static string _configFilePath;
        private static Config _config;

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string ConfigFilePath
        {
            get
            {
                if (string.IsNullOrEmpty(_configFilePath))
                {
                    // 获取Revit 2018 Addin文件夹路径
                    string programDataPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                    string addinPath = Path.Combine(programDataPath, "Autodesk", "Revit", "Addins", "2018");
                    
                    // 确保目录存在
                    if (!Directory.Exists(addinPath))
                    {
                        Directory.CreateDirectory(addinPath);
                    }
                    
                    _configFilePath = Path.Combine(addinPath, "FamilyViewer_Config.ini");
                }
                return _configFilePath;
            }
        }

        /// <summary>
        /// 获取当前配置
        /// </summary>
        public static Config Current
        {
            get
            {
                if (_config == null)
                {
                    LoadConfig();
                }
                return _config;
            }
        }

        /// <summary>
        /// 加载配置文件
        /// </summary>
        public static void LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    string[] lines = File.ReadAllLines(ConfigFilePath, Encoding.UTF8);
                    _config = new Config();
                    
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                            continue;
                            
                        var parts = line.Split('=');
                        if (parts.Length == 2)
                        {
                            string key = parts[0].Trim();
                            string value = parts[1].Trim();
                            
                            switch (key)
                            {
                                case "LibraryFolderPath":
                                    _config.LibraryFolderPath = value;
                                    break;
                                case "Username":
                                    _config.Username = value;
                                    break;
                                case "Password":
                                    _config.Password = value;
                                    break;
                                case "LastUpdated":
                                    if (DateTime.TryParse(value, out DateTime lastUpdated))
                                        _config.LastUpdated = lastUpdated;
                                    break;
                                case "AppVersion":
                                    _config.AppVersion = value;
                                    break;
                                case "AutoGenerateThumbnails":
                                    if (bool.TryParse(value, out bool autoGen))
                                        _config.UserSettings.AutoGenerateThumbnails = autoGen;
                                    break;
                                case "ThumbnailQuality":
                                    _config.UserSettings.ThumbnailQuality = value;
                                    break;
                            }
                        }
                    }
                }
                else
                {
                    _config = new Config();
                    SaveConfig(); // 创建默认配置文件
                }
            }
            catch (Exception ex)
            {
                // 如果配置文件损坏，使用默认配置
                _config = new Config();
                System.Diagnostics.Debug.WriteLine($"加载配置文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 保存配置文件
        /// </summary>
        public static void SaveConfig()
        {
            try
            {
                if (_config != null)
                {
                    var lines = new string[]
                    {
                        "# FamilyViewer配置文件",
                        $"# 最后更新: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                        "",
                        "# 构件库路径",
                        $"LibraryFolderPath={_config.LibraryFolderPath}",
                        "",
                        "# 登录信息",
                        $"Username={_config.Username}",
                        $"Password={_config.Password}",
                        "",
                        "# 系统信息",
                        $"LastUpdated={_config.LastUpdated:yyyy-MM-dd HH:mm:ss}",
                        $"AppVersion={_config.AppVersion}",
                        $"AutoGenerateThumbnails={_config.UserSettings.AutoGenerateThumbnails}",
                        $"ThumbnailQuality={_config.UserSettings.ThumbnailQuality}"
                    };
                    
                    File.WriteAllLines(ConfigFilePath, lines, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存配置文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置库文件夹路径
        /// </summary>
        /// <param name="folderPath">文件夹路径</param>
        public static void SetLibraryFolder(string folderPath)
        {
            if (_config == null)
            {
                LoadConfig();
            }
            
            _config.LibraryFolderPath = folderPath;
            _config.LastUpdated = DateTime.Now;
            SaveConfig();
        }
    }

    /// <summary>
    /// 配置信息类
    /// </summary>
    public class Config
    {
        /// <summary>
        /// 用户名
        /// </summary>
        public string Username { get; set; } = "GBS_CXYJY";

        /// <summary>
        /// 密码
        /// </summary>
        public string Password { get; set; } = "600496";

        /// <summary>
        /// 构件库文件夹路径
        /// </summary>
        public string LibraryFolderPath { get; set; } = "";

        /// <summary>
        /// 最后更新时间
        /// </summary>
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        /// <summary>
        /// 应用版本
        /// </summary>
        public string AppVersion { get; set; } = "1.0.0";

        /// <summary>
        /// 用户设置
        /// </summary>
        public UserSettings UserSettings { get; set; } = new UserSettings();
    }

    /// <summary>
    /// 用户设置
    /// </summary>
    public class UserSettings
    {
        /// <summary>
        /// 是否自动生成缩略图
        /// </summary>
        public bool AutoGenerateThumbnails { get; set; } = true;

        /// <summary>
        /// 缩略图质量（高/中/低）
        /// </summary>
        public string ThumbnailQuality { get; set; } = "高";
    }
}