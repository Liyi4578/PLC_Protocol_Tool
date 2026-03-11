using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading.Channels;
using System.Diagnostics;

namespace ProtocolsTool
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<MonitorItem> MonitorItems { get; set; }
        public ICommand AddMonitorCommand { get; set; }

        public List<MonitorItem> MonitorItemList { get; private set; }

        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly Channel<(string Key, object Value)> _channel;
        private readonly Task _PollingLoopTask;
        private readonly Dispatcher _uiDispatcher;

        private SenderPool _senderPool;
        private MainWindow _mainWindow;

        public MainViewModel(MainWindow mainWindow)
        {
            _mainWindow = mainWindow;

            MonitorItems = new ObservableCollection<MonitorItem>();
            AddMonitorCommand = new AddMonitorCommand(this);

            _uiDispatcher = App.Current.Dispatcher;
            _channel = Channel.CreateUnbounded<(string Key, object Value)>();

            _PollingLoopTask = Task.Run(async () => { await PollingLoopAsync(_cts.Token); } );
        }

        public void AddMonitorItem(MonitorItem monitorItem)
        {
            if (monitorItem != null)
            {
                MonitorItems.Add(monitorItem);
                MonitorItemList = MonitorItems.ToList();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private async Task PollingLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    // 1. 并发读取所有变量的值
                    var readTasks = new List<Task<(MonitorItem item, string value)>>();
                    var MonitorItemList = MonitorItems.Where(item => item.IsMoniting).ToList();
                    foreach (var item in MonitorItemList)
                    {
                        if (ct.IsCancellationRequested) break;

                        // 启动并发读取（注意：闭包捕获 item）
                        readTasks.Add(ReadValueForItemAsync(item, ct));
                    }

                    // 2. 等待所有读取完成
                    var results = await Task.WhenAll(readTasks);

                    // 3. 在 UI 线程统一更新
                    if (_uiDispatcher.CheckAccess())
                    {
                        foreach (var (item, value) in results)
                        {
                            if (item.Value != value)
                            {
                                item.Value = value;
                            }
                        }
                    }
                    else
                    {
                        await _uiDispatcher.InvokeAsync(() =>
                        {
                            foreach (var (item, value) in results)
                            {
                                if (item.Value != value)
                                {
                                    item.Value = value;
                                }
                            }
                        });
                    }
                    Task.Delay(100).Wait();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _mainWindow.LogError($"PollingLoopAsync: 轮询出错: {ex}");
                }
            }
        }

        // 辅助方法：为单个 MonitorItem 异步读取值
        private async Task<(MonitorItem item, string value)> ReadValueForItemAsync(MonitorItem item, CancellationToken ct)
        {
            TcpSender conn = null;
            try
            {
                if (_senderPool is null)
                {
                    if (_mainWindow.IsConnected())
                    {
                        (Protocol protocol, string ip, ushort port) = _mainWindow.GetSenderInfo();
                        _senderPool = new SenderPool(protocol, ip, port);
                    }
                    else
                    {
                        return (item, "Non Connect!");
                    }
                }
                conn = await _senderPool.AcquireAsync(ct);
                string value = await conn.ReadAsync(new RegInfo(item.Address,null,item.RegNum,item.DataType), ct); // 你的实际读取逻辑
                _senderPool.Release(conn);
                return (item, value);
            }
            catch (Exception ex)
            {
                // 可选：记录错误，返回默认值或保留原值
                _mainWindow.LogError($"ReadValueForItemAsync: 读取 {item.Address} 失败: {ex}");
                return (item, "ERROR");
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            _ = Task.WhenAll(_PollingLoopTask).Wait(2000);
            GC.SuppressFinalize(this);
        }
    }
}
