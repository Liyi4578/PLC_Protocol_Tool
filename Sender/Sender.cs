using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Web.UI.WebControls.WebParts;
using log4net.Repository.Hierarchy;

namespace ProtocolsTool
{
    internal abstract class Sender : IDisposable
    {
        protected  log4net.ILog _logger = log4net.LogManager.GetLogger(typeof(Sender));

        public enum SenderType
        {
            TCP
        }

        protected Protocol _protocol;
        public Protocol UsingProtocol => _protocol;

        public Sender(Protocol protocol) => _protocol = protocol;

        public void SetLogLevel(string instanceIdx, log4net.Core.Level logLevel)
        {
            _logger = log4net.LogManager.GetLogger(nameof(Sender) + instanceIdx);
            ((Logger)_logger.Logger).Level = logLevel;
        }

        public Sender GetSender(Protocol protocol,  params object[] arg)
        {
            switch (protocol.ProtocolType)
            {
                case Protocol.EnumProtocolType.MC:
                    return new TcpSender(protocol, (string)arg[0], (ushort)arg[1]);
                default:
                    throw new InvalidOperationException("No such protocol.");
            }
        }

        public abstract Sender CopyOne();

        public virtual bool IsConnected { get { return false; } }

        public virtual void Dispose() { }
    }

    internal class TcpSender : Sender
    {
        #region fields

        private IPAddress _ip;
        public IPAddress IP => _ip;

        private ushort _port;
        public ushort Port => _port;

        private readonly int _bufferSize = 4096;
        private TcpClient _client = new TcpClient();

        #endregion

        #region protected members

        private static byte[] ToByteArrayFromStr(string hexString)
        {
            hexString = hexString.Replace(" ", "");
            if ((hexString.Length % 2) != 0)
            {
                throw new InvalidCastException($"request for tcp sender must be divisible by 2. [{hexString}]");
            }
            byte[] returnBytes = new byte[hexString.Length / 2];
            for (int i = 0; i < returnBytes.Length; i++)
                returnBytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            return returnBytes;
        }

        protected async Task<string> SendAndReceiveAsync(string request, CancellationToken cancellationToken = default)
        {
            string response = String.Empty;

            try
            {
                if (!_client.Connected)
                {
                    _logger.InfoFormat("还未建立连接！");
                    return null;
                }
                _logger.InfoFormat("Try to send to [{0}:{1}] with request [{2}].", _ip, _port, request);

                byte[] requestBytes = ToByteArrayFromStr(request);
                byte[] buffer = new byte[_bufferSize];
                var stream = _client.GetStream();
                await stream?.WriteAsync(requestBytes, 0, requestBytes.Length, cancellationToken);
                using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                {
                    int bytesRead = await stream.ReadAsync(buffer, 0, _bufferSize, cts.Token);
                    response = BitConverter.ToString(buffer.Take(bytesRead).ToArray()).Replace("-", "");
                }
                _logger.InfoFormat("Send to [{0}:{1}] with request [{2}] and get response:[{3}].", _ip, _port, request, response);
            }
            catch (SocketException ex)
            {
                _logger.ErrorFormat("{0}", ex.Message);
            }
            catch (OperationCanceledException)
            {
                _logger.Error("Recv timeout!");
            }
            Task.Delay(50).Wait();
            return response;
        }

        protected async Task<string> ReadAsync(string request)
        {
            return await SendAndReceiveAsync(request);
        }

        protected async Task<bool> WriteAsync(string request)
        {
            string res = await SendAndReceiveAsync(request);
            return !String.IsNullOrEmpty(res);
        }

        #endregion

        public TcpSender(Protocol protocol, string ip, ushort port) : base(protocol) 
        {
            if (!IPAddress.TryParse(ip, out _ip))
            {
                throw new InvalidCastException($"Can not case {ip} to a ip address.");
            }
            _port = port;
        }

        public override Sender CopyOne()
        {
            return new TcpSender(_protocol,_ip.ToString(),_port);
        }

        public override bool IsConnected { get { return _client?.Connected ?? false; } }

        public async Task<bool> Connect(CancellationToken ct = default)
        {
            if (_client.Connected)
            {
                _logger.InfoFormat("Has connected to {0}:{1}...", _ip, _port);
                return true;
            }
            try
            {
                _logger.InfoFormat("Try to connect to {0}:{1}...", _ip, _port);
                await _client.ConnectAsync(_ip, _port);
                _logger.InfoFormat("Connected to {0}:{1}...", _ip, _port);
            }
            catch (SocketException ex)
            {
                _logger.ErrorFormat("{0}", ex.Message);
            }
            return _client.Connected;
        }

        public bool DisConnect()
        {
            if (!IsConnected)
            {
                _logger.InfoFormat("Has not connected to {0}:{1}...", _ip, _port);
                return true;
            }
            try
            {
                _logger.InfoFormat("Try to disconnect to {0}:{1}...", _ip, _port);
                _client.Close();
                _client = null;
                _logger.InfoFormat("Disconnected to {0}:{1}...", _ip, _port);
            }
            catch (SocketException ex)
            {
                _logger.ErrorFormat("{0}", ex.Message);
            }
            return _client is null;
        }

        public async Task<string> ReadAsync(RegInfo requestRegInfo,CancellationToken ct = default)
        {
            string request = _protocol.GetReadMessage(regInfo: requestRegInfo);
            string response = await SendAndReceiveAsync(request, ct);
            return _protocol.ParseReadResponse(response,regInfo: requestRegInfo);
        }
        public async Task<bool> WriteAsync(RegInfo requestRegInfo, CancellationToken cancellationToken = default)
        {
            string request = _protocol.GetWriteMessage(regInfo: requestRegInfo);
            string response = await SendAndReceiveAsync(request);


            return _protocol.CheckWriteResponse(response);
        }

        public override void Dispose()
        {
            if (!(_client is null))
            {
                _client.Close();
                _client = null;
            }
        }
    }
}
