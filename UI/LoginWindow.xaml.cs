using System;
using System.Windows;
using System.Windows.Input;
using FamilyViewer.Utils;

namespace FamilyViewer.UI
{
    /// <summary>
    /// 登录窗口
    /// </summary>
    public partial class LoginWindow : Window
    {
        public bool IsLoginSuccessful { get; private set; } = false;
        
        public LoginWindow()
        {
            InitializeComponent();
            
            // 加载配置中的用户名密码
            LoadCredentialsFromConfig();
            
            // 设置焦点到密码框
            txtPassword.Focus();
            
            // 加载保存的设置
            LoadSettings();
            
            // 如果启用自动登录且密码已保存，则自动登录
            if (chkAutoLogin.IsChecked == true && !string.IsNullOrEmpty(txtPassword.Password))
            {
                // 延迟自动登录，让用户看到界面
                this.Dispatcher.BeginInvoke(new Action(() =>
                {
                    AttemptLogin();
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
        }
        
        /// <summary>
        /// 从配置文件加载用户名密码
        /// </summary>
        private void LoadCredentialsFromConfig()
        {
            try
            {
                var config = ConfigManager.Current;
                txtUsername.Text = config.Username;
                txtPassword.Password = config.Password;
            }
            catch (Exception ex)
            {
                // 如果配置加载失败，使用默认值
                txtUsername.Text = "GBS_CXYJY";
                txtPassword.Password = "600496";
                System.Diagnostics.Debug.WriteLine($"加载用户凭据失败: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 加载保存的设置
        /// </summary>
        private void LoadSettings()
        {
            try
            {
                // 从配置中读取设置（简化实现，实际可以从注册表或配置文件读取）
                // 这里为了演示，如果记住密码被勾选，就预填充密码
                if (chkRememberPassword.IsChecked == true)
                {
                    var config = ConfigManager.Current;
                    txtPassword.Password = config.Password;
                }
            }
            catch
            {
                // 忽略加载错误
            }
        }
        
        /// <summary>
        /// 保存设置
        /// </summary>
        private void SaveSettings()
        {
            try
            {
                // 这里可以保存设置到配置文件或注册表
                // 为了简化，这里不实际保存
            }
            catch
            {
                // 忽略保存错误
            }
        }
        
        /// <summary>
        /// 登录按钮点击事件
        /// </summary>
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            AttemptLogin();
        }
        
        /// <summary>
        /// 取消按钮点击事件
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            IsLoginSuccessful = false;
            this.DialogResult = false;
            this.Close();
        }
        
        /// <summary>
        /// 尝试登录
        /// </summary>
        private void AttemptLogin()
        {
            try
            {
                string username = txtUsername.Text.Trim();
                string password = txtPassword.Password;
                
                // 清除之前的状态信息
                txtStatus.Text = "";
                
                // 验证输入
                if (string.IsNullOrEmpty(password))
                {
                    txtStatus.Text = "请输入密码";
                    txtPassword.Focus();
                    return;
                }
                
                // 显示登录中状态
                txtStatus.Text = "正在登录...";
                txtStatus.Foreground = System.Windows.Media.Brushes.Blue;
                btnLogin.IsEnabled = false;
                
                // 模拟网络延迟
                System.Threading.Thread.Sleep(500);
                
                // 验证凭据
                var config = ConfigManager.Current;
                if (username == config.Username && password == config.Password)
                {
                    // 登录成功
                    txtStatus.Text = "登录成功！";
                    txtStatus.Foreground = System.Windows.Media.Brushes.Green;
                    
                    // 保存设置
                    if (chkRememberPassword.IsChecked == true)
                    {
                        SaveSettings();
                    }
                    
                    IsLoginSuccessful = true;
                    
                    // 短暂显示成功信息后关闭
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(1);
                    timer.Tick += (s, args) =>
                    {
                        timer.Stop();
                        this.DialogResult = true;
                        this.Close();
                    };
                    timer.Start();
                }
                else
                {
                    // 登录失败
                    txtStatus.Text = "用户名或密码错误";
                    txtStatus.Foreground = System.Windows.Media.Brushes.Red;
                    txtPassword.SelectAll();
                    txtPassword.Focus();
                    btnLogin.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                txtStatus.Text = $"登录失败: {ex.Message}";
                txtStatus.Foreground = System.Windows.Media.Brushes.Red;
                btnLogin.IsEnabled = true;
            }
        }
        
        /// <summary>
        /// 窗口键盘事件处理
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Enter && btnLogin.IsEnabled)
            {
                AttemptLogin();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                BtnCancel_Click(null, null);
                e.Handled = true;
            }
            
            base.OnKeyDown(e);
        }
    }
}