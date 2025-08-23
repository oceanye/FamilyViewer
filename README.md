# FamilyViewer - Revit 2018 Add-in

FamilyViewer是一个专为Revit 2018设计的插件，用于浏览、管理和插入Revit族文件（.rfa）和项目文件（.rvt）。它提供了缩略图生成、文件浏览和便捷插入功能。

## 功能特性

### 核心功能
- **缩略图生成**：自动为RFA和RVT文件生成高质量3D缩略图
- **文件浏览**：树形文件夹视图和缩略图网格视图
- **文件插入**：
  - RVT文件：通过点选位置创建Revit链接
  - RFA文件：直接加载到当前模型

### 高级功能
- **智能过滤**：自动跳过带数字后缀的文件（如.0001, .0002等）
- **注释隐藏**：在3D视图中隐藏所有注释性内容和文字
- **质量优化**：采用MODEL_GRAPHICS_STYLE参数优化渲染质量
- **错误处理**：完善的错误处理和用户反馈机制

## 系统要求

- **Revit版本**：Autodesk Revit 2018
- **平台**：Windows x64
- **.NET Framework**：4.5.2或更高版本
- **权限**：需要对目标文件夹有读写权限

## 安装与部署

1. **编译项目**：
   ```bash
   MSBuild FamilyViewer.csproj /p:Configuration=Release
   ```

2. **安装插件**：
   - 将生成的`FamilyViewer.dll`复制到Revit插件目录
   - 创建`.addin`配置文件（参考Revit SDK文档）

3. **启动Revit 2018**，插件将自动加载

## 使用指南

### 基础操作

1. **打开插件**：
   - 在Revit中执行FamilyViewer命令
   - 或通过Revit插件面板启动

2. **选择文件夹**：
   - 点击"选择文件夹"按钮
   - 浏览并选择包含RFA/RVT文件的目录

3. **生成缩略图**：
   - 点击"刷新文件夹"按钮
   - 等待缩略图生成完成

4. **插入文件**：
   - 在缩略图网格中选择文件
   - 点击"插入"按钮或右键菜单
   - 对于RVT文件，在模型中点选插入位置

### 高级特性

#### 缩略图优化
- 使用MODEL_GRAPHICS_STYLE=4获得最佳渲染质量
- ZoomType.Zoom值20确保合适的缩放比例
- 自动隐藏注释类别以获得清晰的3D视图

#### 文件过滤
- 自动跳过Revit备份文件（包含~符号）
- 过滤数字后缀文件（.0001, .0002等版本文件）
- 仅处理有效的.rfa和.rvt文件

#### 错误恢复
- 使用IFailuresPreprocessor处理Revit警告和错误
- 支持文件锁定检测和处理
- 完善的事务管理和回滚机制

## 技术架构

### 主要组件

#### UI层
- **MainWindow.xaml.cs** - 主界面逻辑
- **ThumbnailViewerWindow.xaml.cs** - 缩略图查看器
- **FileItem.cs** - 文件项数据模型

#### 核心功能
- **ThumbnailGenerator.cs** - 缩略图生成引擎
- **RevitFileHelper.cs** - Revit文件操作助手
- **FamilyViewerFailuresPreProcessor.cs** - 错误处理器
- **FamilyViewerLoadOptions.cs** - 族加载选项

### 关键技术实现

#### 缩略图生成流程
```csharp
// RFA文件处理
Doc.LoadFamily(filePath, loadOptions, out family);
if (family != null) {
    familyDoc = Doc.EditFamily(family);
    // 配置3D视图和渲染参数
    // 导出PNG缩略图
}

// RVT文件处理
familyDoc = Doc.Application.OpenDocumentFile(filePath);
// 创建或配置3D视图
// 导出PNG缩略图
```

#### 插入功能实现
```csharp
// RVT链接 - 简洁的链接方式
LinkLoadResult linkLoadResult = RevitLinkType.Create(doc, modelPath, new RevitLinkOptions(false));
RevitLinkInstance linkInstance = RevitLinkInstance.Create(doc, linkLoadResult.ElementId);

// 移动到用户选择的位置
XYZ moveVector = reference.Subtract(currentLocation);
linkInstance.Location.Move(moveVector);

// RFA加载
doc.LoadFamily(rfaFilePath, loadOptions, out family);
```

## 配置说明

### 渲染参数
- **MODEL_GRAPHICS_STYLE**: 4 (高质量渲染)
- **ImageResolution**: DPI_600
- **ZoomType**: Zoom = 20
- **ExportRange**: SetOfViews

### 注释类别隐藏
自动隐藏以下类别以获得清晰的3D视图：
- 摄像机、参考点、线条
- 尺寸标注、文字注释、标记
- 轴网、标高、立面标记
- 详图构件、约束等

## 故障排除

### 常见问题

1. **缩略图生成失败**
   - 检查文件权限和路径
   - 确认Revit文件版本兼容性
   - 查看错误日志

2. **插入功能无响应**
   - 确认当前有活动的Revit文档
   - 检查文件是否被其他程序占用
   - 验证用户权限

3. **性能问题**
   - 限制同时处理的文件数量
   - 清理临时缩略图文件
   - 检查系统内存使用

### 调试信息
插件会在以下情况提供用户反馈：
- 缩略图生成进度显示在窗口标题
- 文件过滤信息通过进度事件报告
- 错误和异常通过TaskDialog显示

## 文件结构

```
FamilyViewer/
├── FamilyViewer.csproj                    # 项目文件
├── FamilyViewerApp.cs                     # 插件应用程序入口
├── FamilyViewerCommand.cs                 # 插件命令
├── Models/
│   └── FileItem.cs                        # 数据模型
├── UI/
│   ├── MainWindow.xaml                    # 主窗口界面
│   ├── MainWindow.xaml.cs                 # 主窗口逻辑
│   ├── ThumbnailViewerWindow.xaml         # 缩略图查看器界面
│   └── ThumbnailViewerWindow.xaml.cs      # 缩略图查看器逻辑
├── Utils/
│   ├── ThumbnailGenerator.cs              # 缩略图生成器
│   ├── RevitFileHelper.cs                 # Revit文件操作助手
│   ├── FamilyViewerFailuresPreProcessor.cs # 错误处理器
│   └── FamilyViewerLoadOptions.cs         # 族加载选项
└── Properties/
    └── AssemblyInfo.cs                    # 程序集信息
```

## 版本信息

- **当前版本**：基于Revit 2018 API
- **兼容性**：专为Revit 2018优化
- **架构依赖**：.NET Framework 4.5.2
- **参考项目**：基于CreateFamilyManager项目的缩略图生成技术

## 开发说明

### 代码风格
- 遵循标准C#编码规范
- 使用using语句管理资源
- 完善的异常处理和错误报告
- 主线程执行Revit API调用

### 关键改进
- 移除BackgroundWorker避免线程问题
- 实现了基于参考项目的可靠缩略图生成
- 增强的错误处理和用户反馈
- 智能文件过滤和注释隐藏

## 注意事项

- 插件会在选定文件夹下创建"Thumbnails"子文件夹来存储缩略图
- 支持.rvt和.rfa文件格式
- 自动跳过备份文件(文件名包含"~")和数字后缀版本文件
- 所有Revit API调用都在主线程中执行以确保稳定性

## 许可证

本项目遵循相应的软件许可协议。使用前请确保符合Autodesk Revit API的使用条款。

---

**注意**：本插件专为企业内部使用设计，请确保在生产环境中进行充分测试。