using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using FamilyViewer.Utils;

namespace FamilyViewer.Models
{
    public class FolderItem : INotifyPropertyChanged
    {
        private string _name;
        private string _fullPath;
        private bool _isExpanded;
        private ObservableCollection<FolderItem> _subFolders;

        public FolderItem()
        {
            _subFolders = new ObservableCollection<FolderItem>();
        }

        public string Name
        {
            get { return _name; }
            set
            {
                _name = value;
                OnPropertyChanged("Name");
            }
        }

        public string FullPath
        {
            get { return _fullPath; }
            set
            {
                _fullPath = value;
                OnPropertyChanged("FullPath");
            }
        }

        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                _isExpanded = value;
                OnPropertyChanged("IsExpanded");
            }
        }

        public ObservableCollection<FolderItem> SubFolders
        {
            get { return _subFolders; }
            set
            {
                _subFolders = value;
                OnPropertyChanged("SubFolders");
            }
        }

        public string IconSource
        {
            get { return "pack://application:,,,/Resources/folder.png"; }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class FileItem : INotifyPropertyChanged
    {
        private string _fileName;
        private string _filePath;
        private string _fileExtension;
        private string _thumbnailPath;
        private List<ParameterDataHelper.ParameterItem> _parameters;

        public string FileName
        {
            get { return _fileName; }
            set
            {
                _fileName = value;
                OnPropertyChanged("FileName");
            }
        }

        public string FilePath
        {
            get { return _filePath; }
            set
            {
                _filePath = value;
                OnPropertyChanged("FilePath");
                
                // 当文件路径变更时，重新加载参数数据
                LoadParameters();
            }
        }

        public string FileExtension
        {
            get { return _fileExtension; }
            set
            {
                _fileExtension = value;
                OnPropertyChanged("FileExtension");
            }
        }

        public string ThumbnailPath
        {
            get { return _thumbnailPath; }
            set
            {
                _thumbnailPath = value;
                OnPropertyChanged("ThumbnailPath");
            }
        }

        /// <summary>
        /// 文件参数列表
        /// </summary>
        public List<ParameterDataHelper.ParameterItem> Parameters
        {
            get 
            { 
                if (_parameters == null)
                {
                    LoadParameters();
                }
                return _parameters ?? new List<ParameterDataHelper.ParameterItem>(); 
            }
            set
            {
                _parameters = value;
                OnPropertyChanged("Parameters");
            }
        }

        /// <summary>
        /// 是否有参数数据
        /// </summary>
        public bool HasParameters
        {
            get { return Parameters.Count > 0; }
        }

        /// <summary>
        /// 参数数量
        /// </summary>
        public int ParameterCount
        {
            get { return Parameters.Count; }
        }

        /// <summary>
        /// 从.dat文件加载参数数据
        /// </summary>
        private void LoadParameters()
        {
            try
            {
                if (!string.IsNullOrEmpty(_filePath))
                {
                    _parameters = ParameterDataHelper.ReadParametersFromDat(_filePath);
                    OnPropertyChanged("Parameters");
                    OnPropertyChanged("HasParameters");
                    OnPropertyChanged("ParameterCount");
                }
            }
            catch
            {
                _parameters = new List<ParameterDataHelper.ParameterItem>();
            }
        }

        /// <summary>
        /// 刷新参数数据
        /// </summary>
        public void RefreshParameters()
        {
            LoadParameters();
        }

        /// <summary>
        /// 获取版本信息
        /// </summary>
        /// <returns>版本信息字符串</returns>
        public string GetVersionInfo()
        {
            try
            {
                // 从参数中查找版本信息
                if (HasParameters)
                {
                    var versionParam = Parameters.Find(p => p.Name.ToLower().Contains("version") || p.Name.ToLower().Contains("版本"));
                    if (versionParam != null)
                    {
                        return versionParam.Value;
                    }
                }

                // 如果没有在参数中找到版本信息，返回默认版本
                return "Ver1.0";
            }
            catch
            {
                return "Ver1.0";
            }
        }

        /// <summary>
        /// 获取最后更新时间
        /// </summary>
        /// <returns>最后更新时间字符串</returns>
        public string GetLastUpdatedTime()
        {
            try
            {
                string datFilePath = ParameterDataHelper.GetDatFilePath(_filePath);
                if (System.IO.File.Exists(datFilePath))
                {
                    var lastWrite = System.IO.File.GetLastWriteTime(datFilePath);
                    return $"最后更新: {lastWrite:yyyy-MM-dd HH:mm:ss}";
                }
                else if (System.IO.File.Exists(_filePath))
                {
                    var lastWrite = System.IO.File.GetLastWriteTime(_filePath);
                    return $"文件时间: {lastWrite:yyyy-MM-dd HH:mm:ss}";
                }
                else
                {
                    return "时间未知";
                }
            }
            catch
            {
                return "时间获取失败";
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}