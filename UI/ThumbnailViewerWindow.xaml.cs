using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using FamilyViewer.Models;
using FamilyViewer.Utils;

namespace FamilyViewer.UI
{
    public partial class ThumbnailViewerWindow : Window
    {
        private FileItem _fileItem;

        public ThumbnailViewerWindow(FileItem fileItem)
        {
            InitializeComponent();
            _fileItem = fileItem;
            LoadThumbnail();
            LoadFileInfo();
        }

        private void LoadThumbnail()
        {
            try
            {
                if (!string.IsNullOrEmpty(_fileItem.ThumbnailPath) && File.Exists(_fileItem.ThumbnailPath))
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(_fileItem.ThumbnailPath);
                    bitmap.EndInit();
                    imgThumbnail.Source = bitmap;
                }
                else
                {
                    // Create a placeholder if no thumbnail exists
                    BitmapImage placeholder = CreatePlaceholderImage();
                    imgThumbnail.Source = placeholder;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load thumbnail: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFileInfo()
        {
            try
            {
                txtFileName.Text = _fileItem.FileName + _fileItem.FileExtension;
                
                string fileInfo = $"文件路径: {_fileItem.FilePath}";
                
                if (File.Exists(_fileItem.FilePath))
                {
                    FileInfo fi = new FileInfo(_fileItem.FilePath);
                    fileInfo += $" | 文件大小: {FormatFileSize(fi.Length)}";
                    fileInfo += $" | 修改时间: {fi.LastWriteTime:yyyy-MM-dd HH:mm:ss}";
                    
                    if (RevitFileHelper.IsValidRevitFile(_fileItem.FilePath))
                    {
                        string version = RevitFileHelper.GetRevitVersion(_fileItem.FilePath);
                        string format = RevitFileHelper.GetRevitFormat(_fileItem.FilePath);
                        fileInfo += $" | Revit版本: {version} | 格式: {format}";
                    }
                }
                
                txtFileInfo.Text = fileInfo;
            }
            catch (Exception ex)
            {
                txtFileInfo.Text = $"无法获取文件信息: {ex.Message}";
            }
        }

        private BitmapImage CreatePlaceholderImage()
        {
            // Create a simple placeholder bitmap
            var bitmap = new System.Drawing.Bitmap(300, 300);
            using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
            {
                graphics.Clear(System.Drawing.Color.LightGray);
                using (var font = new System.Drawing.Font("Arial", 16))
                using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.Black))
                {
                    string text = "无缩略图\n" + _fileItem.FileExtension.ToUpper();
                    var rect = new System.Drawing.RectangleF(0, 0, 300, 300);
                    var format = new System.Drawing.StringFormat
                    {
                        Alignment = System.Drawing.StringAlignment.Center,
                        LineAlignment = System.Drawing.StringAlignment.Center
                    };
                    graphics.DrawString(text, font, brush, rect, format);
                }
            }

            using (var memory = new MemoryStream())
            {
                bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png);
                memory.Position = 0;
                
                BitmapImage bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze();
                
                return bitmapImage;
            }
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}