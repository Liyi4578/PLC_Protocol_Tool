using log4net.Layout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Profile;
using System.Web.UI.WebControls.WebParts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ProtocolsTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region field
        private static readonly log4net.ILog _logger = log4net.LogManager.GetLogger(typeof(MainWindow));
        private TcpSender _sender;
        public MainViewModel CurMainViewModel { get; set; }

        private Protocol.EnumProtocolType _selectedProtocol = Protocol.EnumProtocolType.MC;
        public Protocol.EnumProtocolType SelectedProtocol
        {
            get => _selectedProtocol;
            set { _selectedProtocol = value; /*OnPropertyChanged();*/ } // 若使用 INotifyPropertyChanged
        }

        private Protocol.EnumDataType _selectedReadDataType = Protocol.EnumDataType.uShort;
        public Protocol.EnumDataType SelectedReadDataType
        {
            get => _selectedReadDataType;
            set { _selectedReadDataType = value; /*OnPropertyChanged();*/ } // 若使用 INotifyPropertyChanged
        }
        private Protocol.EnumDataType _selectedWriteDataType = Protocol.EnumDataType.uShort;
        public Protocol.EnumDataType SelectedWriteDataType
        {
            get => _selectedWriteDataType;
            set { _selectedWriteDataType = value; /*OnPropertyChanged();*/ } // 若使用 INotifyPropertyChanged
        }

        #endregion

        public MainWindow()
        {
            InitializeComponent();

            //设置textbox打印日志
            var logPattern = "%d{yyyy-MM-dd HH:mm:ss} <%-5level>:%m%n";
            var textBox_logAppender = new LogToGUI(textBox_log)
            {
                Layout = new PatternLayout(logPattern)
            };
            //相当于root标签下的   <appender-ref ref="LogFile" />  
            log4net.Config.BasicConfigurator.Configure(textBox_logAppender);

            DataContext = this;
            CurMainViewModel = new MainViewModel(this);
        }

        public void LogInfo(string msg)
        {
            _logger.Info(msg);
        }

        public void LogError(string msg)
        {
            _logger.Error(msg);
        }

        public bool IsConnected()
        {
            return _sender?.IsConnected ?? false;
        }

        public (Protocol protocol, string ip, ushort port) GetSenderInfo()
        {
            return (_sender.UsingProtocol,_sender.IP.ToString(),_sender.Port);
        }

        private async Task<bool> DoConnect()
        {
            if (!ushort.TryParse(textBox_port.Text, out ushort nPort))
            {
                MessageBox.Show($"输入的端口[{textBox_port.Text}]无法被解析为整数！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            string newIp = textBox_ip.Text;
            if (!(_sender is null) && _sender.IsConnected && _sender.Port == nPort &&
                _sender.IP.ToString() == newIp &&
                SelectedProtocol == _sender.UsingProtocol.ProtocolType)
            {
                _logger.Info($"Connection to {newIp}:{nPort} has been built.");
                MessageBox.Show($"连接已经建立 ");
                return true;
            }
            else
            {
                _sender?.DisConnect();
            }
            _sender = new TcpSender(Protocol.GetProtocol(SelectedProtocol), newIp, nPort);
            if (!await _sender.Connect())
            {
                _logger.Error($"Connection to {newIp}:{nPort} failed.");
                MessageBox.Show($"连接失败 [{_sender.UsingProtocol}]", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            _logger.Info($"Connection to {newIp}:{nPort} has been built.");
            MessageBox.Show($"连接成功 [{_sender.UsingProtocol}]");
            return true;
        }

        private bool DisConnect()
        {
            if ( (_sender is null) || (!_sender.IsConnected))
            {
                MessageBox.Show($"连接已经断开");
                return true;
            }
            
            return _sender?.DisConnect() ?? false;
        }

        private async void ConnBtn_Click(object sender, RoutedEventArgs e)
        {
            if ( _sender?.IsConnected ?? false)
            {
                if (DisConnect())
                {
                    textBox_port.IsEnabled = true;
                    textBox_ip.IsEnabled = true;
                    comboBox_protocol.IsEnabled = true;
                    ((Button)sender).Content = "连接";
                }
            }
            else
            {
               if (await DoConnect())
               {
                    textBox_port.IsEnabled = false;
                    textBox_ip.IsEnabled = false;
                    comboBox_protocol.IsEnabled = false;
                    ((Button)sender).Content = "断开连接";
               }
            }

        }


        private async void ReadBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_sender is null)
            {
                MessageBox.Show($"未建立连接！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!int.TryParse(textBox_readNum.Text,out int nReadNum))
            {
                MessageBox.Show($"输入的读-数量[{textBox_readNum.Text}]无法被解析为整数！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                string readRes = await _sender.ReadAsync(new RegInfo(textBox_readAddress.Text, null, nReadNum, SelectedReadDataType));
                textBox_readValue.Text = readRes;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取失败: {ex.Source}:{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task PutWriteStatus(string strMsg)
        {
            textBox_writeStatus.Text = strMsg;
            await Task.Delay(1000);
            textBox_writeStatus.Text = "...";
        }

        private async void WriteBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_sender is null)
            {
                MessageBox.Show($"未建立连接！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                bool bWriteStatus = await _sender.WriteAsync(
                    new RegInfo(textBox_writeAddress.Text, textBox_writeValue.Text, 1, SelectedWriteDataType));
                await PutWriteStatus(bWriteStatus ? "写入成功" : "写入失败");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"写入失败: {ex.Source}:{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogClear_Click(object sender, RoutedEventArgs e)
        {
            textBox_log.Clear();
        }
    }
}
