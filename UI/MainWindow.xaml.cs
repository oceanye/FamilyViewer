using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;
using Autodesk.Revit.UI;
using FamilyViewer.Models;
using FamilyViewer.Utils;

namespace FamilyViewer.UI
{
    public partial class MainWindow : Window
    {
        private UIApplication _uiApp;
        private string _currentFolderPath;
        private ObservableCollection<FolderItem> _folderTree;
        private ObservableCollection<FileItem> _thumbnailItems;

        public MainWindow(UIApplication uiApp)
        {
            InitializeComponent();
            _uiApp = uiApp;
            _folderTree = new ObservableCollection<FolderItem>();
            _thumbnailItems = new ObservableCollection<FileItem>();
            
            tvFolderTree.ItemsSource = _folderTree;
            lbThumbnails.ItemsSource = _thumbnailItems;
            
            // Set UIApplication for thumbnail generator
            ThumbnailGenerator.SetUIApplication(uiApp);
            
            // Subscribe to thumbnail generation events
            ThumbnailGenerator.ThumbnailGenerated += OnThumbnailGenerated;
            ThumbnailGenerator.GenerationProgress += OnGenerationProgress;
        }

        private void OnThumbnailGenerated(object sender, string filePath)
        {
            // Update UI on main thread
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // Find and update the corresponding FileItem
                var fileItem = _thumbnailItems.FirstOrDefault(f => f.FilePath == filePath);
                if (fileItem != null)
                {
                    fileItem.ThumbnailPath = ThumbnailGenerator.GetThumbnailPath(filePath);
                }
            }));
        }

        private void OnGenerationProgress(object sender, string message)
        {
            // Show progress on main thread
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // You can update a status bar or show progress here
                // For now, just update window title temporarily
                Title = $"Family Viewer - {message}";
                
                // Reset title after a delay
                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(2);
                timer.Tick += (s, e) =>
                {
                    Title = "Family Viewer";
                    timer.Stop();
                };
                timer.Start();
            }));
        }

        private void BtnSelectFolder_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "选择包含Revit文件的文件夹";
                dialog.ShowNewFolderButton = false;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _currentFolderPath = dialog.SelectedPath;
                    
                    // 设置根Thumbnails文件夹
                    ThumbnailGenerator.SetRootFolder(_currentFolderPath);
                    
                    LoadFolderTree();
                }
            }
        }

        private void BtnRefreshFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentFolderPath))
            {
                TaskDialog.Show("警告", "请先选择一个文件夹");
                return;
            }

            RefreshCurrentFolder();
        }

        private void BtnInsert_Click(object sender, RoutedEventArgs e)
        {
            if (lbThumbnails.SelectedItem is FileItem selectedFile)
            {
                try
                {
                    if (selectedFile.FileExtension.ToLower() == ".rvt")
                    {
                        RevitFileHelper.LinkRevitFile(_uiApp, selectedFile.FilePath);
                        Title = $"Family Viewer - 已链接: {selectedFile.FileName}";
                    }
                    else if (selectedFile.FileExtension.ToLower() == ".rfa")
                    {
                        RevitFileHelper.LoadFamily(_uiApp, selectedFile.FilePath);
                        Title = $"Family Viewer - 已加载: {selectedFile.FileName}";
                    }
                    
                    // 2秒后恢复原标题
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(2);
                    timer.Tick += (s, args) =>
                    {
                        Title = "Family Viewer";
                        timer.Stop();
                    };
                    timer.Start();
                }
                catch (Exception)
                {
                    Title = "Family Viewer - 插入失败";
                }
            }
        }

        private void TvFolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is FolderItem selectedFolder)
            {
                LoadThumbnailsForFolder(selectedFolder.FullPath);
            }
        }

        private void LbThumbnails_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Right-click handling is managed by ContextMenu in XAML
        }

        private void MenuItem_ViewThumbnail_Click(object sender, RoutedEventArgs e)
        {
            if (lbThumbnails.SelectedItem is FileItem selectedFile)
            {
                var viewerWindow = new ThumbnailViewerWindow(selectedFile);
                viewerWindow.Owner = this;
                viewerWindow.ShowDialog();
            }
        }

        private void LoadFolderTree()
        {
            try
            {
                _folderTree.Clear();
                var rootFolder = new FolderItem
                {
                    Name = Path.GetFileName(_currentFolderPath),
                    FullPath = _currentFolderPath,
                    IsExpanded = true
                };

                LoadSubFolders(rootFolder);
                _folderTree.Add(rootFolder);
            }
            catch (Exception)
            {
                // 静默处理错误
                Title = "Family Viewer - 文件夹加载失败";
            }
        }

        private void LoadSubFolders(FolderItem parentFolder)
        {
            try
            {
                var directories = Directory.GetDirectories(parentFolder.FullPath);
                foreach (var dir in directories)
                {
                    var folderItem = new FolderItem
                    {
                        Name = Path.GetFileName(dir),
                        FullPath = dir
                    };

                    LoadSubFolders(folderItem);
                    parentFolder.SubFolders.Add(folderItem);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Skip folders we can't access
            }
        }

        private void LoadThumbnailsForFolder(string folderPath)
        {
            try
            {
                _thumbnailItems.Clear();
                
                // Check if Thumbnails folder exists and has content
                bool hasExistingThumbnails = ThumbnailGenerator.HasExistingThumbnails(folderPath);
                if (hasExistingThumbnails)
                {
                    Title = "Family Viewer - 正在加载现有缩略图...";
                }
                
                var revitFiles = Directory.GetFiles(folderPath, "*.rvt")
                    .Concat(Directory.GetFiles(folderPath, "*.rfa"))
                    .Where(file => !Path.GetFileName(file).Contains("~")) // Skip backup files
                    .ToList();

                foreach (var filePath in revitFiles)
                {
                    var fileItem = new FileItem
                    {
                        FileName = Path.GetFileNameWithoutExtension(filePath),
                        FilePath = filePath,
                        FileExtension = Path.GetExtension(filePath),
                        ThumbnailPath = ThumbnailGenerator.GetThumbnailPath(filePath)
                    };

                    _thumbnailItems.Add(fileItem);
                }
                
                // Reset title
                Title = "Family Viewer";
            }
            catch (Exception)
            {
                // 静默处理错误
                Title = "Family Viewer - 加载失败";
            }
        }

        private void RefreshCurrentFolder()
        {
            try
            {
                // Get selected folder path
                var selectedFolder = tvFolderTree.SelectedItem as FolderItem;
                string targetPath = null;
                
                if (selectedFolder != null)
                {
                    targetPath = selectedFolder.FullPath;
                }
                else if (!string.IsNullOrEmpty(_currentFolderPath))
                {
                    targetPath = _currentFolderPath;
                }
                
                if (string.IsNullOrEmpty(targetPath))
                {
                    return; // 静默返回，不显示警告
                }

                // Start synchronous thumbnail generation (主线程执行)
                ThumbnailGenerator.GenerateThumbnailsForFolderSync(targetPath);
                
                // 不显示弹窗，只更新标题
                Title = "Family Viewer - 缩略图生成已开始...";
            }
            catch (Exception)
            {
                // 静默处理错误，不显示弹窗
                Title = "Family Viewer - 生成失败";
            }
        }
    }
}