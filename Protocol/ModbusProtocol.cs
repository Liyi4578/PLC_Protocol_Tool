using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProtocolsTool
{
    internal class ModbusTCPProtocol : Protocol
    {
        public ModbusTCPProtocol() : base(EnumProtocolType.ModbusTCP) { }

        public override bool CheckWriteResponse(string response)
        {
            throw new NotImplementedException();
        }

        public override string GetReadMessage(in RegInfo regInfo)
        {
            throw new NotImplementedException();
        }

        public override string GetWriteMessage(in RegInfo regInfo)
        {
            throw new NotImplementedException();
        }

        public override string ParseReadResponse(in string response, in RegInfo regInfo)
        {
            throw new NotImplementedException();
        }
    }
}
