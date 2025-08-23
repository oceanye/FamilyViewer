using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
            LoadParameters();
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
                // 显示版本信息
                var versionInfo = _fileItem.GetVersionInfo();
                txtVersionInfo.Text = versionInfo;
                
                // 显示最后更新时间
                var lastUpdated = _fileItem.GetLastUpdatedTime();
                txtLastUpdated.Text = lastUpdated;
            }
            catch (Exception ex)
            {
                txtVersionInfo.Text = "版本信息获取失败";
                txtLastUpdated.Text = $"错误: {ex.Message}";
            }
        }

        /// <summary>
        /// 加载并显示参数信息
        /// </summary>
        private void LoadParameters()
        {
            try
            {
                spParameters.Children.Clear();
                
                // 显示所有参数
                if (_fileItem.HasParameters)
                {
                    foreach (var parameter in _fileItem.Parameters)
                    {
                        // 创建参数显示控件
                        CreateParameterControl(parameter);
                    }
                }
                else
                {
                    // 显示无参数信息
                    TextBlock noParamsText = new TextBlock
                    {
                        Text = "未找到参数数据",
                        Foreground = Brushes.LightGray,
                        FontStyle = FontStyles.Italic,
                        Margin = new Thickness(0, 10, 0, 0),
                        TextAlignment = TextAlignment.Center
                    };
                    spParameters.Children.Add(noParamsText);
                }
                
                // 始终显示刷新按钮
                Button refreshButton = new Button
                {
                    Content = "刷新参数",
                    Margin = new Thickness(0, 15, 0, 0),
                    Padding = new Thickness(10, 5, 10, 5),
                    Background = Brushes.DarkBlue,
                    Foreground = Brushes.White,
                    BorderBrush = Brushes.Blue,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                refreshButton.Click += RefreshParameters_Click;
                spParameters.Children.Add(refreshButton);
            }
            catch (Exception ex)
            {
                TextBlock errorText = new TextBlock
                {
                    Text = $"加载参数失败: {ex.Message}",
                    Foreground = Brushes.Red,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 10, 0, 0)
                };
                spParameters.Children.Add(errorText);
                
                // 即使出错也显示刷新按钮
                Button refreshButton = new Button
                {
                    Content = "刷新参数",
                    Margin = new Thickness(0, 10, 0, 0),
                    Padding = new Thickness(10, 5, 10, 5),
                    Background = Brushes.DarkBlue,
                    Foreground = Brushes.White,
                    BorderBrush = Brushes.Blue,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                refreshButton.Click += RefreshParameters_Click;
                spParameters.Children.Add(refreshButton);
            }
        }

        /// <summary>
        /// 创建单个参数的显示控件
        /// </summary>
        private void CreateParameterControl(ParameterDataHelper.ParameterItem parameter)
        {
            Border paramBorder = new Border
            {
                Background = Brushes.DimGray,
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 0, 0, 5),
                Padding = new Thickness(8, 4, 8, 4)
            };

            Grid paramGrid = new Grid();
            paramGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            paramGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            paramGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // 参数名称
            TextBlock nameText = new TextBlock
            {
                Text = parameter.Name,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 12
            };
            Grid.SetRow(nameText, 0);
            paramGrid.Children.Add(nameText);

            // 参数值和单位
            StackPanel valuePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 0)
            };

            TextBlock valueText = new TextBlock
            {
                Text = parameter.Value,
                Foreground = Brushes.LightBlue,
                FontSize = 11
            };
            valuePanel.Children.Add(valueText);

            if (!string.IsNullOrEmpty(parameter.Unit) && parameter.Unit != "-")
            {
                TextBlock unitText = new TextBlock
                {
                    Text = $" {parameter.Unit}",
                    Foreground = Brushes.LightGray,
                    FontSize = 10,
                    FontStyle = FontStyles.Italic
                };
                valuePanel.Children.Add(unitText);
            }

            Grid.SetRow(valuePanel, 1);
            paramGrid.Children.Add(valuePanel);

            paramBorder.Child = paramGrid;
            spParameters.Children.Add(paramBorder);
        }

        /// <summary>
        /// 刷新参数按钮点击事件
        /// </summary>
        private void RefreshParameters_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _fileItem.RefreshParameters();
                LoadParameters();
                // 参数信息已经在LoadParameters中更新
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刷新参数失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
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