using System.Collections.ObjectModel;
using System.ComponentModel;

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

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}