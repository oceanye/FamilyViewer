# Family Viewer - Revit 2016 插件

这是一个用于Revit 2016的家族查看器插件，使用.NET 4.6.1开发。

## 功能特性

1. **读取文件夹**: 选择包含Revit文件(.rvt/.rfa)的文件夹
2. **刷新并生成缩略图**: 为文件夹中的所有Revit文件生成缩略图，并保存在"Thumbnails"子文件夹中
3. **插入功能**: 
   - 选中RVT文件时插入链接
   - 选中RFA文件时加载族
4. **树形文件夹浏览**: 左侧显示文件夹的层级结构
5. **缩略图预览**: 右侧显示文件的缩略图网格
6. **缩略图查看器**: 右键点击缩略图可查看放大版本和文件详细信息

## 安装步骤

1. 编译项目生成 `FamilyViewer.dll`
2. 将生成的DLL文件复制到合适的位置
3. 将 `FamilyViewer.addin` 文件复制到以下位置之一：
   - `%APPDATA%\Autodesk\Revit\Addins\2016\`
   - `%PROGRAMDATA%\Autodesk\Revit\Addins\2016\`
4. 更新 `.addin` 文件中的 `&lt;Assembly&gt;` 路径指向实际的DLL位置

## 使用方法

1. 启动Revit 2016
2. 在功能区找到"Family Viewer"面板
3. 点击"Family Viewer"按钮打开插件窗口
4. 使用"读取文件夹"按钮选择包含Revit文件的文件夹
5. 使用"刷新文件夹"按钮生成缩略图
6. 在左侧选择文件夹，右侧查看缩略图
7. 选择文件后点击"插入"按钮将其添加到当前项目中

## 技术要求

- Revit 2016
- .NET Framework 4.6.1
- Windows操作系统

## 文件结构

```
FamilyViewer/
├── FamilyViewer.csproj          # 项目文件
├── FamilyViewer.addin           # 插件清单
├── FamilyViewerApp.cs           # 插件应用程序入口
├── FamilyViewerCommand.cs       # 插件命令
├── Models/
│   └── FileItem.cs              # 数据模型
├── UI/
│   ├── MainWindow.xaml          # 主窗口界面
│   ├── MainWindow.xaml.cs       # 主窗口逻辑
│   ├── ThumbnailViewerWindow.xaml    # 缩略图查看器界面
│   └── ThumbnailViewerWindow.xaml.cs # 缩略图查看器逻辑
├── Utils/
│   ├── ThumbnailGenerator.cs    # 缩略图生成器
│   └── RevitFileHelper.cs       # Revit文件操作助手
└── Properties/
    └── AssemblyInfo.cs          # 程序集信息
```

## 注意事项

- 插件会在选定文件夹下创建"Thumbnails"子文件夹来存储缩略图
- 支持.rvt和.rfa文件格式
- 缩略图会从Revit文件的内置预览中提取，如果没有预览则生成默认缩略图
- 备份文件(文件名包含"~")会被自动忽略