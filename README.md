# 绿筑构件库 (FamilyViewer) - Revit 2018 插件

绿筑构件库是一个专为 Revit 2018 设计的企业级构件管理插件，提供完整的族文件(.rfa)和项目文件(.rvt)浏览、管理和插入功能。支持高质量缩略图生成、参数查看和版本管理。

## ✨ 核心功能

### 🎯 构件库管理
- **智能文件浏览**: 树形文件夹视图和缩略图网格展示
- **高质量缩略图**: 自动生成 RFA/RVT 文件的 3D 缩略图
- **参数查看**: 显示构件参数信息和版本号
- **快速插入**: 
  - RVT 文件：创建 Revit 链接并支持位置调整
  - RFA 文件：直接加载到当前项目

### 🔐 用户管理
- **安全登录**: 用户名密码验证系统
- **配置管理**: 支持 .ini 配置文件
- **记住凭据**: 支持密码记住和自动登录

### 🎨 界面特性
- **现代化 UI**: 采用 WPF 设计的友好界面
- **独立标签页**: 在 Revit 功能区创建专属"绿筑构件库"标签
- **智能过滤**: 自动过滤系统文件夹（Thumbnails、图片等）

## 📋 系统要求

- **Revit 版本**: Autodesk Revit 2018
- **操作系统**: Windows x64
- **.NET Framework**: 4.5.2 或更高版本
- **权限**: 对构件库文件夹需要读写权限

## 🚀 安装部署

### 1. 编译项目
```bash
"C:\Program Files (x86)\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe" FamilyViewer.csproj
```

### 2. 部署文件
将以下文件复制到 `C:\ProgramData\Autodesk\Revit\Addins\2018\`:

```
FamilyViewer.addin          # 插件清单文件
FamilyViewer.dll            # 主程序
FamilyViewer.pdb            # 调试符号文件(可选)
FamilyViewer_Config.ini     # 配置文件
```

### 3. 配置设置
编辑 `FamilyViewer_Config.ini`:

```ini
[Authentication]
Username=GBS_CXYJY
Password=600496

[Paths]
LibraryFolderPath=D:\绿筑构件库

[UI]
WindowWidth=1200
WindowHeight=1000
ThumbnailSize=200

[System]
Version=1.0
Language=zh-CN
AutoLogin=false
```

## 📖 使用指南

### 基本操作流程

1. **启动 Revit 2018**
2. **找到"绿筑构件库"标签页** - 在功能区中
3. **点击"绿筑构件库"按钮**
4. **登录验证** - 输入用户名和密码
5. **浏览构件库** - 在文件夹树中选择分类
6. **查看缩略图** - 点击文件查看详细信息和参数
7. **插入构件** - 选择文件并插入到当前项目

### 高级功能

#### 🖼️ 缩略图生成
- **自动生成**: 首次访问文件夹时自动生成缩略图
- **高质量渲染**: 使用 MODEL_GRAPHICS_STYLE=4 参数
- **智能隐藏**: 自动隐藏注释、尺寸标注等干扰元素
- **版本管理**: 在 .dat 文件中存储版本信息

#### 📊 参数管理
- **参数读取**: 从 .dat 文件读取构件参数
- **版本显示**: 显示构件版本号(默认 Ver1.0)
- **更新时间**: 显示最后修改时间
- **参数刷新**: 支持手动刷新参数信息

#### 🔍 智能过滤
- **系统文件夹**: 自动过滤 "Thumbnails"、"图片" 等文件夹
- **备份文件**: 跳过包含 "~" 的 Revit 备份文件
- **版本文件**: 过滤数字后缀文件(.0001, .0002 等)

## 🏗️ 技术架构

### 核心组件

#### 应用程序层
- **FamilyViewerApp.cs** - 插件应用程序入口，创建功能区界面
- **FamilyViewerCommand.cs** - 主要命令执行逻辑

#### 用户界面层
- **LoginWindow.xaml** - 登录窗口界面
- **MainWindow.xaml** - 主浏览界面  
- **ThumbnailViewerWindow.xaml** - 缩略图查看器
- **TestWindow.xaml** - 测试窗口

#### 业务逻辑层
- **ThumbnailGenerator.cs** - 缩略图生成引擎
- **ConfigManager.cs** - 配置文件管理
- **ParameterDataHelper.cs** - 参数数据处理
- **RevitFileHelper.cs** - Revit 文件操作

#### 数据模型层
- **FileItem.cs** - 文件项数据模型
- **FolderItem.cs** - 文件夹项数据模型

### 关键技术实现

#### 插件注册 (FamilyViewer.addin)
```xml
<RevitAddIns>
  <AddIn Type="Application">
    <Name>绿筑构件库</Name>
    <Assembly>FamilyViewer.dll</Assembly>
    <ClientId>A7B8C9D0-1E2F-3A4B-5C6D-7E8F9A0B1C2D</ClientId>
    <FullClassName>FamilyViewer.FamilyViewerApp</FullClassName>
  </AddIn>
  <AddIn Type="Command">
    <Assembly>FamilyViewer.dll</Assembly>
    <ClientId>B8C9D0E1-2F3A-4B5C-6D7E-8F9A0B1C2D3E</ClientId>
    <FullClassName>FamilyViewer.FamilyViewerCommand</FullClassName>
    <Text>绿筑构件库</Text>
    <VisibilityMode>AlwaysVisible</VisibilityMode>
  </AddIn>
</RevitAddIns>
```

#### 功能区创建
```csharp
// 创建独立的 Ribbon Tab
application.CreateRibbonTab("绿筑构件库");

// 创建 RibbonPanel
RibbonPanel panel = application.CreateRibbonPanel("绿筑构件库", "构件管理");

// 添加按钮
PushButton pushButton = panel.AddItem(buttonData) as PushButton;
```

#### 缩略图生成流程
```csharp
// RFA 文件处理
Doc.LoadFamily(filePath, loadOptions, out family);
if (family != null) {
    familyDoc = Doc.EditFamily(family);
    // 配置 3D 视图和渲染参数
    // 导出 PNG 缩略图
}

// RVT 文件处理  
familyDoc = Doc.Application.OpenDocumentFile(filePath);
// 创建或配置 3D 视图
// 导出 PNG 缩略图
```

## ⚙️ 配置说明

### 渲染参数优化
- **MODEL_GRAPHICS_STYLE**: 4 (最高质量渲染)
- **ImageResolution**: DPI_600 (高分辨率)
- **ZoomType**: Zoom = 20 (合适的缩放比例)
- **ExportRange**: SetOfViews (导出指定视图)

### 智能过滤规则
```csharp
// 文件夹过滤
if (string.Equals(folderName, "Thumbnails", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(folderName, "图片", StringComparison.OrdinalIgnoreCase))
    continue;

// 文件过滤
var revitFiles = Directory.GetFiles(folderPath, "*.rvt")
    .Concat(Directory.GetFiles(folderPath, "*.rfa"))
    .Where(file => !Path.GetFileName(file).Contains("~"))
    .Where(file => !IsNumericSuffixFile(file))
    .ToList();
```

## 🔧 故障排除

### 常见问题解决

#### 1. 插件不显示在功能区
**症状**: Revit 启动后看不到"绿筑构件库"标签
**解决方案**:
- 检查 .addin 文件格式是否正确
- 确认 FamilyViewer.dll 文件已正确复制
- 验证 GUID 是否唯一
- 重启 Revit

#### 2. XAML 解析错误
**症状**: System.Windows.Markup.XamlParseException
**解决方案**:
- 确认已添加 AdWindows.dll 依赖项
- 检查 RevitAddInUtility.dll 引用
- 验证 UIAutomationProvider 和 WindowsFormsIntegration 引用

#### 3. 构件库路径错误
**症状**: "构件库路径未配置或路径不存在"
**解决方案**:
- 检查 FamilyViewer_Config.ini 中的 LibraryFolderPath 设置
- 确认目标文件夹存在
- 验证用户对该路径有读写权限

#### 4. 登录失败
**症状**: 用户名或密码验证失败
**解决方案**:
- 检查配置文件中的用户名和密码设置
- 确认配置文件编码为 UTF-8
- 验证文件权限

## 📁 项目结构

```
FamilyViewer/
├── FamilyViewer.csproj                 # 项目文件
├── FamilyViewer.addin                  # 插件清单
├── FamilyViewerApp.cs                  # 应用程序入口
├── FamilyViewerCommand.cs              # 命令实现
├── Models/
│   └── FileItem.cs                     # 数据模型
├── UI/
│   ├── LoginWindow.xaml                # 登录界面
│   ├── MainWindow.xaml                 # 主界面
│   ├── ThumbnailViewerWindow.xaml      # 缩略图查看器
│   └── TestWindow.xaml                 # 测试窗口
├── Utils/
│   ├── ConfigManager.cs                # 配置管理
│   ├── ThumbnailGenerator.cs           # 缩略图生成
│   ├── ParameterDataHelper.cs          # 参数数据处理
│   ├── RevitFileHelper.cs              # Revit文件操作
│   ├── FamilyViewerFailuresPreProcessor.cs  # 错误处理
│   └── FamilyViewerLoadOptions.cs      # 加载选项
└── Properties/
    └── AssemblyInfo.cs                 # 程序集信息
```

## 📊 版本历史

### v1.0 (当前版本)
- ✅ 完整的用户登录验证系统
- ✅ 独立功能区标签页创建
- ✅ 高质量缩略图生成引擎
- ✅ 参数管理和版本显示
- ✅ 智能文件夹和文件过滤
- ✅ XAML 解析错误修复
- ✅ 配置文件管理系统
- ✅ 现代化 WPF 用户界面

### 技术特性
- **API 兼容**: 基于 Revit 2018 API
- **架构支持**: .NET Framework 4.5.2
- **UI 技术**: WPF + XAML
- **配置格式**: INI 文件格式

## 🏢 关于 GBS 创新研究院

本插件由 **GBS 创新研究院** 开发，专注于建筑信息化技术创新和 BIM 技术应用。

### 联系信息
- 开发团队: GBS 创新研究院
- 技术支持: 企业内部技术支持
- 版权所有: © GBS-创新研究院

## 📄 许可证

本项目为企业内部使用软件，请遵循相关软件许可协议。使用前请确保符合 Autodesk Revit API 的使用条款和企业内部软件使用规范。

---

**⚠️ 重要提示**: 
- 本插件专为 GBS 创新研究院内部使用设计
- 请在生产环境中进行充分测试
- 建议定期备份构件库数据
- 如遇问题请联系内部技术支持团队