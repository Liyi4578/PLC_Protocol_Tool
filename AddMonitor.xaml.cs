using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ProtocolsTool
{
    /// <summary>
    /// AddMonitor.xaml 的交互逻辑
    /// </summary>
    public partial class AddMonitorDialog : Window
    {
        private Protocol.EnumDataType _selectedReadDataType = Protocol.EnumDataType.uShort;
        public Protocol.EnumDataType SelectedReadDataType
        {
            get => _selectedReadDataType;
            set { _selectedReadDataType = value; /*OnPropertyChanged();*/ } // 若使用 INotifyPropertyChanged
        }

        public MonitorItem NewMonitorItem { get; private set; }

        public AddMonitorDialog()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(textBox_regNum.Text, out int nReadNum))
            {
                MessageBox.Show($"输入的读-数量[{textBox_regNum.Text}]无法被解析为整数！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
                return;
            }

            NewMonitorItem = new MonitorItem()
            {
                Alias = textBox_alias.Text,
                Address = textBox_regAddress.Text,
                DataType = SelectedReadDataType,
                RegNum = nReadNum
            };

            DialogResult = true;
        }
    }
}
