using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Client
{
    public class ListItem
    {

        public string Key { get; set; }
        public string Value { get; set; }


        public ListItem(string pKey, string pValue)
        {
            this.Key = pKey;
            this.Value = pValue;
        }
        public override string ToString()
        {
            return this.Key;
        }
    }


    public class api_node_info_para
    {
        public string node_sn { get; set; }
       

    }
    //控制modbus write 
    public class api_modbus_write_para_list
    {
        public string deviceCode { get; set; }
        public List<api_modbus_write_info> mb_cmd_cfg = new List<api_modbus_write_info>();

    }
    public class api_modbus_write_content
    {
        public string cmd_k { get; set; }
        public string cmd_v { get; set; }


    }
    public class api_modbus_write_info
    {
        public string formwork { get; set; }
        public string cmd { get; set; }
        public string controlType { get; set; }

    }
    //控制 relay -控制有源节点继电器 
    public class api_node_relay_para
    {
        public string node_sn { get; set; }
        public api_relay_content content = new api_relay_content();


    }
    public class api_relay_content
    {
        public int relay_1 { get; set; }
        public int relay_2 { get; set; }
        public int relay_3 { get; set; }
        public int relay_4 { get; set; }



    }
    //控制modbus write 
    public class api_modbus_write_para
    {
        public string node_sn { get; set; }
        public List<api_modbus_write_content> mb_cmd { get; set; }
    }
    public class api_modbus_json
    {
        public int status = 0;
        public string msg = "";
        public string data = "";
        public string error_msg = "";
        public string error_code = "";
    }
    public class api_nodeinfo_json
    {
        public int status = 0;
       
        public api_nodeinfo info = new api_nodeinfo();
    }
    public class api_nodeinfo
    {

        public api_nodeinfo_note note = new api_nodeinfo_note();

    }
    public class api_nodeinfo_note
    {
        public int relay1  { get; set; }
        public int relay2 { get; set; }
        public int relay3 { get; set; }
        public int relay4 { get; set; }


    }
    public class api_info_json
    {

        public string code = "200";
        public string message = "";


    }
    public static class RequestBiz
    {
        //public static HttpResponseMessage toJson(Object obj)
        //{
        //    String str;
        //    if (obj is String || obj is Char)
        //    {
        //        str = obj.ToString();
        //    }
        //    else
        //    {
        //        JavaScriptSerializer serializer = new JavaScriptSerializer();
        //        str = serializer.Serialize(obj);
        //    }
        //    HttpResponseMessage result = new HttpResponseMessage { Content = new StringContent(str, Encoding.GetEncoding("UTF-8"), "application/json") };
        //    return result;
        //}

        public static String RealHexToStr(String str)
        {
            String hText = "0123456789ABCDEF";
            StringBuilder bin = new StringBuilder();
            for (int i = 0; i < str.Length; i++)
            {
                bin.Append(hText[str[i] / 16]).Append(hText[str[i] % 16]).Append(' ');
            }
            return bin.ToString();
        }

        private static byte[] strToToHexByte(string hexString)
        {
            hexString = hexString.Replace(" ", "");
            if ((hexString.Length % 2) != 0)
                hexString += " ";
            byte[] returnBytes = new byte[hexString.Length / 2];
            for (int i = 0; i < returnBytes.Length; i++)
                returnBytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            return returnBytes;
        }

        public static byte[] CRC16(string sInputString)
        {

            byte[] data = strToToHexByte(sInputString);// System.Text.ASCIIEncoding.ASCII.GetBytes(sInputString);
            int len = data.Length;
            if (len > 0)
            {
                ushort crc = 0xFFFF;

                for (int i = 0; i < len; i++)
                {
                    crc = (ushort)(crc ^ (data[i]));
                    for (int j = 0; j < 8; j++)
                    {
                        crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
                    }
                }
                byte hi = (byte)((crc & 0xFF00) >> 8);  //高位置
                byte lo = (byte)(crc & 0x00FF);         //低位置

                return new byte[] { hi, lo };
            }
            return new byte[] { 0, 0 };
        }

        // ASCII码转为字符串
        public static string ByteToString(byte[] arr, bool isReverse)
        {
            try
            {
                byte hi = arr[0], lo = arr[1];
                return Convert.ToString(isReverse ? hi + lo * 0x100 : hi * 0x100 + lo, 16).ToUpper().PadLeft(4, '0');
            }
            catch (Exception ex) { throw (ex); }
        }
    }
}
