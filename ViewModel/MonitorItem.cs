using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ProtocolsTool
{
    public class MonitorItem: INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string _alias;
        public string Alias
        {
            get { return _alias; }
            set
            {
                _alias = value;
                OnPropertyChanged(nameof(Alias));
            }
        }

        private int _nRegNum;
        public int RegNum       
        {
            get { return _nRegNum; }
            set
            {
                _nRegNum = value;
                OnPropertyChanged(nameof(RegNum));
            }
        }

        private string _address;
        public string Address
        {
            get { return _address; }
            set
            {
                _address = value;
                OnPropertyChanged(nameof(Address));
            }
        }

        private Protocol.EnumDataType _dataType;
        public Protocol.EnumDataType DataType
        {
            get { return _dataType; }
            set
            {
                _dataType = value;
                OnPropertyChanged(nameof(DataType));
            }
        }

        private bool _isMoniting = false;
        public bool IsMoniting
        {
            get { return _isMoniting; }
            set
            {
                _isMoniting = value;
                OnPropertyChanged(nameof(IsMoniting));
            }
        }

        private string _value = default;
        public string Value {
            get { return _value; }
            set
            {
                _value = value;
                OnPropertyChanged(nameof(Value));
            }
        }
    }


    // 添加项命令
    public class AddMonitorCommand : ICommand
    {
        private readonly MainViewModel _viewModel;

        public AddMonitorCommand(MainViewModel viewModel)
        {
            _viewModel = viewModel;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter)
        {
            return true;
        }

        public void Execute(object parameter)
        {
            var dialog = new AddMonitorDialog();
            dialog.Owner = App.Current.MainWindow; // 设置父窗口
            if (dialog.ShowDialog() == true)
            {
                _viewModel.AddMonitorItem(dialog.NewMonitorItem);
            }
        }
    }
}
