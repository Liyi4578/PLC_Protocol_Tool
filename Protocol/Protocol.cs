using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.RightsManagement;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;
using System.Windows.Documents;
using System.Windows.Media.Converters;

namespace ProtocolsTool
{

    public abstract class Protocol
    {
        public enum EnumProtocolType
        {
            MC,
            FinsTCP,
            ModbusTCP
        }

        public static IEnumerable<EnumDataType> DataTypeOptions =>
            Enum.GetValues(typeof(EnumDataType)).Cast<EnumDataType>();

        public enum EnumDataType
        {
            Byte,
            sByte,
            uShort,
            Short,
            Hex,
            WordSwap,
            //uInt,
            //Int,
            String,
            //Bool
        }

        public static IEnumerable<EnumProtocolType> ProtocolOptions =>
            Enum.GetValues(typeof(EnumProtocolType)).Cast<EnumProtocolType>();

        public EnumProtocolType ProtocolType { get; }

        public Protocol(EnumProtocolType protocolType) => ProtocolType = protocolType;

        abstract public string GetReadMessage(in RegInfo regInfo);

        abstract public string GetWriteMessage(in RegInfo regInfo);

        abstract public bool CheckWriteResponse(string response);

        abstract public string ParseReadResponse(in string response, in RegInfo regInfo);

        public override string ToString()
        {
            return ProtocolType.ToString();
        }

        static public Protocol GetProtocol(EnumProtocolType protocolType)
        {
            switch (protocolType)
            {
                case EnumProtocolType.MC:
                    return new McProtocol();
                case EnumProtocolType.FinsTCP:
                    throw new NotImplementedException();
                    //return new FinsTCPProtocol();
                case EnumProtocolType.ModbusTCP:
                    throw new NotImplementedException();
                //return new ModbusTCPProtocol();
                default:
                    throw new ArgumentOutOfRangeException(nameof(protocolType), protocolType, "Unsupported protocol type.");
            }
        }


        #region 静态成员
        static public string HexAsciiToString(string hex)
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length % 2 != 0) throw new ArgumentException("长度必须是偶数");

            var bytes = new byte[hex.Length >> 1];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);

            return Encoding.ASCII.GetString(bytes);
        }
        static public string WordSwap(string hex)
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length % 4 != 0) throw new ArithmeticException("长度必须是偶数");
            StringBuilder strBuilderRes = new StringBuilder();
            for (int i = 0; i + 2 < hex.Length; i += 4)
            {
                strBuilderRes.AppendFormat("{1}{0}", hex.Substring(i, 2), hex.Substring(i + 2, 2));
            }
            return strBuilderRes.ToString();
        }

        static public T[] ParseWordFromHex<T>(string hex) where T: struct
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length % 4 != 0) throw new ArithmeticException("长度必须是4的倍数");
            int wordChars = typeof(T) == typeof(byte) || typeof(T) == typeof(sbyte) ? 2 : 4;

            T[] arrayRes = new T[hex.Length / wordChars];
            for (int i = 0; i < arrayRes.Length; i++)
            {
                string strTemmp = hex.Substring(i * wordChars, wordChars);

                switch (typeof(T))
                {
                    case Type t when t == typeof(int):
                        arrayRes[i] = (T)(object)int.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    case Type t when t == typeof(uint):
                        arrayRes[i] = (T)(object)uint.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    case Type t when t == typeof(short):
                        arrayRes[i] = (T)(object)short.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    case Type t when t == typeof(ushort):
                        arrayRes[i] = (T)(object)ushort.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    case Type t when t == typeof(byte):
                        arrayRes[i] = (T)(object)byte.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    case Type t when t == typeof(sbyte):
                        arrayRes[i] = (T)(object)sbyte.Parse(strTemmp, NumberStyles.HexNumber);
                        break;
                    default:
                        throw new InvalidCastException($"{strTemmp}转换为{nameof(T)}失败");

                }
            }
            return arrayRes;
        }

        static public string PrintTArray<T>(T[] tArray) where T : struct
        {
            if (tArray.Length == 0)
            {
                return string.Empty;
            }
            if (tArray.Length == 1)
            {
                return tArray[0].ToString();
            }
            StringBuilder strBuilder = new StringBuilder();
            strBuilder.Append("[");
            foreach (T value in tArray)
            {
                strBuilder.AppendFormat("{0}, ", value);
            }
            if (strBuilder.Length > 1)
            {
                strBuilder.Remove(strBuilder.Length - 2, 2);
            }
            strBuilder.Append(']');
            return strBuilder.ToString();
        }
        #endregion
    }

    public readonly struct RegInfo
    {
        public string Address { get; }
        public string Value { get; }
        public int RegNum { get; }
        public Protocol.EnumDataType DataType { get; }

        public RegInfo(string address, string value, int regNum, Protocol.EnumDataType dataType)
            => (Address, Value, RegNum, DataType) = (address, value, regNum,dataType);
    }

    public class McProtocol: Protocol
    {
        public McProtocol() : base(EnumProtocolType.MC) { }

        public override string GetReadMessage(in RegInfo regInfo)
        {
            try
            {
                // 解析地址
                (string regType, int regAddress) = ParseAddress(regInfo.Address);

                // 构建读取命令帧
                byte[] frame = BuildReadFrame(regType, regAddress, regInfo.RegNum);

                // 转换为十六进制字符串
                return BitConverter.ToString(frame).Replace("-", "");
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"构建读取报文失败: {ex.Message}");
            }
        }

        public override string GetWriteMessage(in RegInfo regInfo)
        {
            try
            {
                // 解析地址
                var (deviceType, deviceNumber) = ParseAddress(regInfo.Address);

                // 解析要写入的值
                ushort[] values = ParseWriteValues(regInfo.Value, regInfo.RegNum);

                // 构建写入命令帧
                byte[] frame = BuildWriteFrame(deviceType, deviceNumber, values);

                // 转换为十六进制字符串
                return BitConverter.ToString(frame).Replace("-", "");
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"构建写入报文失败: {ex.Message}");
            }
        }

        public override string ParseReadResponse(in string response, in RegInfo regInfo)
        {
            CheckResponseFrame(response);
            if (response.Length < 15)
            {
                throw new ArgumentException("Error: Length of read response is wrong!");
            }

            string finishCode = response.Substring(9 * 2, 4);

            if (finishCode != "0000")
            {
                throw new Exception($"Error: MC rsp get error code {WordSwap(finishCode)}!");
            }

            string strData = response.Substring(11 * 2);

            string strFinalRes = default;
            switch (regInfo.DataType)
            {
                case EnumDataType.String:
                    strFinalRes = Protocol.HexAsciiToString(strData);
                    break;
                case EnumDataType.uShort:
                    strData = WordSwap(strData);
                    strFinalRes = PrintTArray(ParseWordFromHex<ushort>(strData));
                    break;
                case EnumDataType.Short:
                    strData = WordSwap(strData);
                    strFinalRes = PrintTArray(ParseWordFromHex<short>(strData));
                    break;
                case EnumDataType.Byte:
                    strData = WordSwap(strData);
                    strFinalRes = PrintTArray(ParseWordFromHex<byte>(strData));
                    break;
                case EnumDataType.sByte:
                    strData = WordSwap(strData);
                    strFinalRes = PrintTArray(ParseWordFromHex<sbyte>(strData));
                    break;
                case EnumDataType.Hex:
                    strFinalRes = strData;
                    break;
                case EnumDataType.WordSwap:
                    strFinalRes = WordSwap(strData);
                    break;
                default:
                    goto case EnumDataType.uShort;
            }

            return strFinalRes;
        }

        public override bool CheckWriteResponse(string response)
        {
            return CheckResponseFrame(response);
        }

        private (string regType, int regAddress) ParseAddress(string address)
        {
            if (string.IsNullOrEmpty(address) || address.Length < 2)
                throw new ArgumentException("地址格式错误");

            string regType = address.Substring(0, 1).ToUpper();
            string regAddress = address.Substring(1);

            if (!int.TryParse(regAddress, out int nRegAddress))
                throw new ArgumentException("设备编号格式错误");

            // 验证设备类型
            string[] validDevices = { "D", "M", "X", "Y", "R", "Z" };
            if (!validDevices.Contains(regType))
                throw new ArgumentException($"不支持的设备类型: {regType}");

            return (regType, nRegAddress);
        }

        private ushort[] ParseWriteValues(string value, int regNum)
        {
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("写入值不能为空");

            string[] valueParts = value.Split(',');
            if (valueParts.Length != regNum)
                throw new ArgumentException($"值数量({valueParts.Length})与寄存器数量({regNum})不匹配");

            ushort[] values = new ushort[regNum];
            for (int i = 0; i < regNum; i++)
            {
                if (!ushort.TryParse(valueParts[i].Trim(), out values[i]))
                    throw new ArgumentException($"值格式错误: {valueParts[i]}");
            }

            return values;
        }

        private byte[] BuildReadFrame(string regType, int regAddress, int regNum)
        {
            List<byte> frame = new List<byte>();

            //50 00 00 FF FF 03 00 0C 00 0A 00 01 04 00 00 64 00 00 A8 01 00

            // 副头部
            frame.AddRange(new Byte[] { 0x50, 0x00 });

            //Q头部
            frame.Add(0x00); // 网络编号
            frame.Add(0xFF); // 可编程控制器编号
            frame.Add(0xFF); // 请求目标模块IO编号 (默认)
            frame.Add(0x03);
            frame.Add(0x00); // 请求目标模块站号

            // 请求数据长度 (后面会根据实际数据计算)
            int nLengthBytePos = frame.Count;
            frame.Add(0x00);
            frame.Add(0x00);
            int nHeaderLength = frame.Count;

            // CPU监视定时器
            frame.Add(0x10);
            frame.Add(0x00);

            // 指令
            frame.Add(0x01);
            frame.Add(0x04);

            // 子命令
            frame.Add(0x00);
            frame.Add(0x00);

            // 地址信息
            byte[] deviceInfo = GetAddressInfo(regType, regAddress);
            frame.AddRange(deviceInfo);

            // 读取点数
            frame.Add((byte)(regNum & 0xFF));
            frame.Add((byte)((regNum >> 8) & 0xFF));

            // 更新数据长度
            int dataLength = frame.Count - nHeaderLength;
            frame[nLengthBytePos] = (byte)(dataLength & 0xFF);
            frame[nLengthBytePos+1] = (byte)((dataLength >> 8) & 0xFF);

            return frame.ToArray();
        }

        private byte[] BuildWriteFrame(string deviceType, int deviceNumber, ushort[] values)
        {
            List<byte> frame = new List<byte>();

            // 副头部
            frame.AddRange(new Byte[] { 0x50, 0x00 });

            //Q头部
            frame.Add(0x00); // 网络编号
            frame.Add(0xFF); // 可编程控制器编号
            frame.Add(0xFF); // 请求目标模块IO编号 (默认)
            frame.Add(0x03);
            frame.Add(0x00); // 请求目标模块站号

            // 请求数据长度 (后面会根据实际数据计算)
            int nLengthBytePos = frame.Count;
            frame.Add(0x00);
            frame.Add(0x00);
            int nHeaderLength = frame.Count;

            // CPU监视定时器
            frame.Add(0x10);
            frame.Add(0x00);

            // 指令
            frame.Add(0x01);
            frame.Add(0x14);

            // 子命令
            frame.Add(0x00);
            frame.Add(0x00);

            // 设备信息
            byte[] deviceInfo = GetAddressInfo(deviceType, deviceNumber);
            frame.AddRange(deviceInfo);

            // 写入点数
            int regNum = values.Length;
            frame.Add((byte)(regNum & 0xFF));
            frame.Add((byte)((regNum >> 8) & 0xFF));

            // 写入数据
            foreach (ushort value in values)
            {
                frame.Add((byte)(value & 0xFF));      // 低位
                frame.Add((byte)((value >> 8) & 0xFF)); // 高位
            }

            // 更新数据长度
            int dataLength = frame.Count - nHeaderLength;
            frame[nLengthBytePos] = (byte)(dataLength & 0xFF);
            frame[nLengthBytePos + 1] = (byte)((dataLength >> 8) & 0xFF);

            return frame.ToArray();
        }

        private byte[] GetAddressInfo(string regType, int regAddress)
        {
            byte[] addressInfo = new byte[4];

            // 设备代码
            switch (regType)
            {
                case "D": addressInfo[3] = 0xA8; break;  // 数据寄存器
                case "M": addressInfo[3] = 0x90; break;  // 内部继电器
                case "X": addressInfo[3] = 0x9C; break;  // 输入继电器
                case "Y": addressInfo[3] = 0x9D; break;  // 输出继电器
                case "R": addressInfo[3] = 0xAF; break;  // 文件寄存器
                case "Z": addressInfo[3] = 0xCC; break;  // 变址寄存器
                default: addressInfo[3] = 0xA8; break;   // 默认数据寄存器
            }

            addressInfo[2] = 0x00; // 设备代码高位

            // 设备地址 (3字节)
            byte[] addressBytes = BitConverter.GetBytes(regAddress);
            if (BitConverter.IsLittleEndian)
            {
                addressInfo[0] = addressBytes[0]; // 低位
                addressInfo[1] = addressBytes[1]; // 高位
            }
            else
            {
                addressInfo[0] = addressBytes[1]; // 高位  
                addressInfo[1] = addressBytes[0]; // 低位
            }

            return addressInfo;
        }

        private bool CheckResponseFrame(in string response)
        {
            if (response is null) throw new ArgumentNullException("Get null input as response");
            if (response.Length < 11)
            {
                throw new ArgumentException("Error: Length of response is wrong!");
            }
            if (response.Substring(0, 4) != "D000")
            {
                throw new Exception("Error: MC rsp is not start with D0 00!");
            }

            string finishCode = response.Substring(9 * 2, 4);

            if (finishCode != "0000")
            {
                throw new Exception($"Error: MC rsp get error code {WordSwap(finishCode)}!");
            }

            return true;
        }
    }
}
