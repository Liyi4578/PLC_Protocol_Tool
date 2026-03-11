using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Security.Authentication.ExtendedProtection;
using System.Threading;
using System.Collections.Concurrent;

namespace ProtocolsTool
{
    internal class SenderPool
    {
        #region fields

        private IPAddress _ip;
        public IPAddress IP => _ip;

        private ushort _port;
        public ushort Port => _port;

        private Protocol _protocol;
        public Protocol ProtocolType => _protocol;


        private int _maxConnections;
        public int MaxConnections => _maxConnections;

        private readonly int _bufferSize = 4096;


        private readonly ConcurrentBag<TcpSender> _availableConnections = new ConcurrentBag<TcpSender>();
        private readonly SemaphoreSlim _semaphore;
        private bool _disposed = false;
        #endregion


        public SenderPool(Protocol protocol, string ip, ushort port, int nMaxConnections = 10) 
        {
            if (!IPAddress.TryParse(ip, out _ip))
            {
                throw new InvalidCastException($"Can not case {ip} to a ip address.");
            }
            _port = port;
            _protocol = protocol;
            _maxConnections = nMaxConnections;
            _semaphore = new SemaphoreSlim(nMaxConnections, nMaxConnections);
        }

        public async Task<TcpSender> AcquireAsync(CancellationToken ct = default)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SenderPool));

            await _semaphore.WaitAsync(ct).ConfigureAwait(false);

            try
            {
                // 尝试复用已有连接
                if (_availableConnections.TryTake(out var connection))
                {
                    if (connection.IsConnected)
                    {
                        return connection;
                    }
                    // 连接已断开，丢弃并创建新连接
                    connection.Dispose();
                }

                // 创建新连接
                connection = new TcpSender(_protocol,_ip.ToString(), _port);
                connection.SetLogLevel("SenderPool",log4net.Core.Level.Error);
                await connection.Connect(ct);
                return connection;
            }
            catch
            {
                // 获取失败，释放信号量
                _semaphore.Release();
                throw;
            }
        }

        public void Release(TcpSender connection)
        {
            if (_disposed || connection is null) return;

            if (connection.IsConnected)
            {
                // 有效连接放回池中
                _availableConnections.Add(connection);
            }
            else
            {
                // 无效连接直接释放
                connection.Dispose();
            }

            _semaphore.Release(); // 释放槽位
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _semaphore?.Dispose();

            while (_availableConnections.TryTake(out var conn))
            {
                conn.Dispose();
            }
        }
    }
}
