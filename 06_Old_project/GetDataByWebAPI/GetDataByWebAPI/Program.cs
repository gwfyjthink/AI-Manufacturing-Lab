using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace GetDataByWebAPI
{
    class Program
    {
        public static string locationURL = ConfigurationManager.AppSettings["locationURL"].ToString();
        public static string apiKey = ConfigurationManager.AppSettings["apiKey"].ToString();
        public static string deviceURL = ConfigurationManager.AppSettings["deviceURL"].ToString();

        public static string Doversion = ConfigurationManager.AppSettings["version"].ToString();
        static void Main(string[] args)
        {

            if (Doversion=="4")
            {
                GetDataV4();
            }
            else
            {
                GetData();
            }
        }


        public static void GetDataV4()
        {
            try
            {
                Logger.Instance.WriteLog("Start" + Doversion);
                DbHelperSQL.ExecuteSql("UPDATE [dbo].[SHILIAN_LOCATION_V4] SET STATUS =1,UDT=GETDATE()");
                DataTable Location = DbHelperSQL.Query("Select * from SHILIAN_LOCATION_V4").Tables[0];

                String APILocation = HttpGetLocation(locationURL, apiKey);


                JObject jo1 = (JObject)JsonConvert.DeserializeObject(APILocation);
                DataTable dtAPILocation = JsonConvert.DeserializeObject<DataTable>(jo1["data"].ToString());

                for (int i = 0; i < dtAPILocation.Rows.Count; i++)
                {

                    var isExist = Location.Select("APIid=" + dtAPILocation.Rows[i]["id"].ToString());
                    if (isExist.Length > 0)
                    {
                        DbHelperSQL.ExecuteSql("UPDATE [dbo].[SHILIAN_LOCATION_V4] SET STATUS =0,UDT=GETDATE() where apiid=" + dtAPILocation.Rows[i]["id"].ToString());
                    }
                    else
                    {
                        String iSql = "INSERT INTO [dbo].[SHILIAN_LOCATION_V4]([APIid],[adcode],[address],[area],[createdBy],[createdTime],[customerId],[deletedBy],[deletedTime],[latitude],[locationType],[longitude],[mainEngineType],[name],[note],[room],[systemType],[Status],[Udt])";
                        iSql = iSql + " Select '" +
                            dtAPILocation.Rows[i]["id"].ToString() + "','" +
                            dtAPILocation.Rows[i]["adcode"].ToString() + "','" +
                            dtAPILocation.Rows[i]["address"].ToString() + "','" +
                            dtAPILocation.Rows[i]["area"].ToString() + "','" +
                            dtAPILocation.Rows[i]["createdBy"].ToString() + "','" +
                            dtAPILocation.Rows[i]["createdTime"].ToString() + "','" +
                            dtAPILocation.Rows[i]["customerId"].ToString() + "','" +
                            dtAPILocation.Rows[i]["deletedBy"].ToString() + "','" +
                            dtAPILocation.Rows[i]["deletedTime"].ToString() + "','" +

                            dtAPILocation.Rows[i]["latitude"].ToString() + "','" +
                            dtAPILocation.Rows[i]["locationType"].ToString() + "','" +
                            dtAPILocation.Rows[i]["longitude"].ToString() + "','" +
                            dtAPILocation.Rows[i]["mainEngineType"].ToString() + "','" +
                            dtAPILocation.Rows[i]["name"].ToString() + "','" +
                            dtAPILocation.Rows[i]["note"].ToString() + "','" +
                            dtAPILocation.Rows[i]["room"].ToString() + "','" +
                            dtAPILocation.Rows[i]["systemType"].ToString() + "',0,getdate()";
                        DbHelperSQL.ExecuteSql(iSql);
                    }
                };

                Location = DbHelperSQL.Query("Select * from SHILIAN_LOCATION_V4 where status=0").Tables[0];

                for (int i = 0; i < Location.Rows.Count; i++)
                {

                    String APIDevice = HttpGetDevice(deviceURL, apiKey, Location.Rows[i]["APIid"].ToString());


                    JObject JoAPIDevice = (JObject)JsonConvert.DeserializeObject(APIDevice);

                    //DataTable dtAPIDevice = JsonConvert.DeserializeObject<DataTable>(JoAPIDevice["data"].ToString());

                    InsertAPIDevice(JoAPIDevice, Location.Rows[i]["APIid"].ToString());

                }

                DbHelperSQL.ExecuteSql("exec dbo.[uspShiLianTranDataV4]");

                Logger.Instance.WriteLog("End");
            }
            catch (Exception ex)
            {
                Logger.Instance.WriteException(ex);
            }
        }

        public static void GetData()
        {
            try
            {
                Logger.Instance.WriteLog("Start" + Doversion);
                //do something




                DbHelperSQL.ExecuteSql("UPDATE [dbo].[SHILIAN_LOCATION] SET STATUS =1,UDT=GETDATE()");
                DataTable Location = DbHelperSQL.Query("Select * from SHILIAN_LOCATION").Tables[0];

                String APILocation = HttpGetLocation(locationURL, apiKey);


                JObject jo1 = (JObject)JsonConvert.DeserializeObject(APILocation);
                DataTable dtAPILocation = JsonConvert.DeserializeObject<DataTable>(jo1["data"].ToString());

                for (int i = 0; i < dtAPILocation.Rows.Count; i++)
                {

                    var isExist = Location.Select("APIid=" + dtAPILocation.Rows[i]["id"].ToString());
                    if (isExist.Length > 0)
                    {
                        DbHelperSQL.ExecuteSql("UPDATE [dbo].[SHILIAN_LOCATION] SET STATUS =0,UDT=GETDATE() where apiid=" + dtAPILocation.Rows[i]["id"].ToString());
                    }
                    else
                    {
                        String iSql = "INSERT INTO [dbo].[SHILIAN_LOCATION]([APIid],[address],[area],[city],[district],[fullAddress],[latitude],[locationType],[longitude],[mainEngineType],[name],[province],[room],[systemType],[Status],[Udt])";
                        iSql = iSql + "Select '" +
                            dtAPILocation.Rows[i]["id"].ToString() + "','" +
                            dtAPILocation.Rows[i]["address"].ToString() + "','" +
                            dtAPILocation.Rows[i]["area"].ToString() + "','" +
                            dtAPILocation.Rows[i]["city"].ToString() + "','" +
                            dtAPILocation.Rows[i]["district"].ToString() + "','" +
                            dtAPILocation.Rows[i]["fullAddress"].ToString() + "','" +
                            dtAPILocation.Rows[i]["latitude"].ToString() + "','" +
                            dtAPILocation.Rows[i]["locationType"].ToString() + "','" +
                            dtAPILocation.Rows[i]["longitude"].ToString() + "','" +
                            dtAPILocation.Rows[i]["mainEngineType"].ToString() + "','" +
                            dtAPILocation.Rows[i]["name"].ToString() + "','" +
                            dtAPILocation.Rows[i]["province"].ToString() + "','" +
                            dtAPILocation.Rows[i]["room"].ToString() + "','" +
                            dtAPILocation.Rows[i]["systemType"].ToString() + "',0,getdate()";
                        DbHelperSQL.ExecuteSql(iSql);
                    }
                };

                Location = DbHelperSQL.Query("Select * from SHILIAN_LOCATION where status=0").Tables[0];

                for (int i = 0; i < Location.Rows.Count; i++)
                {

                    String APIDevice = HttpGetDevice(deviceURL, apiKey, Location.Rows[i]["APIid"].ToString());


                    JObject JoAPIDevice = (JObject)JsonConvert.DeserializeObject(APIDevice);
                    DataTable dtAPIDevice = JsonConvert.DeserializeObject<DataTable>(JoAPIDevice["data"].ToString());

                    InsertAPIDevice(dtAPIDevice, Location.Rows[i]["APIid"].ToString());

                }

                DbHelperSQL.ExecuteSql("exec dbo.uspShiLianTranData");

                Logger.Instance.WriteLog("End");
            }
            catch (Exception ex)
            {
                Logger.Instance.WriteException(ex);
            }
        }

        public static void InsertAPIDevice(DataTable dtDevice,string locationid)
        {


            for (int i = 0; i < dtDevice.Rows.Count; i++)
            {
                string iSql = "INSERT INTO [dbo].[TEMP_SHILIAN_DEVICE]([locationId],[deviceId],[deviceTypeId],[grssi],[msg],[name],[nrssi],[statusUpdateTime],[tableName],[timeout],[value12],[value11],[value10],[value9],[value8],[value7],[value6],[value5],[value4],[value3],[value2],[value1],[value0])";
                iSql = iSql + "Select '" + locationid + "','" +
                        dtDevice.Rows[i]["id"].ToString() + "','" +
                        dtDevice.Rows[i]["deviceTypeId"].ToString() + "','" +
                        dtDevice.Rows[i]["grssi"].ToString() + "','" +
                        dtDevice.Rows[i]["msg"].ToString() + "','" +
                        dtDevice.Rows[i]["name"].ToString() + "','" +
                        dtDevice.Rows[i]["nrssi"].ToString() + "','" +
                        dtDevice.Rows[i]["statusUpdateTime"].ToString() + "','" +
                        dtDevice.Rows[i]["tableName"].ToString() + "','" +
                        dtDevice.Rows[i]["timeout"].ToString() + "','" +
                        dtDevice.Rows[i]["value12"].ToString() + "','" +
                        dtDevice.Rows[i]["value11"].ToString() + "','" +
                        dtDevice.Rows[i]["value10"].ToString() + "','" +
                        dtDevice.Rows[i]["value9"].ToString() + "','" +

                        dtDevice.Rows[i]["value8"].ToString() + "','" +
                        dtDevice.Rows[i]["value7"].ToString() + "','" +
                        dtDevice.Rows[i]["value6"].ToString() + "','" +
                        dtDevice.Rows[i]["value5"].ToString() + "','" +
                        dtDevice.Rows[i]["value4"].ToString() + "','" +
                        dtDevice.Rows[i]["value3"].ToString() + "','" +
                        dtDevice.Rows[i]["value2"].ToString() + "','" +
                        dtDevice.Rows[i]["value1"].ToString() + "','" +
                        dtDevice.Rows[i]["value0"].ToString() + "'";
                 DbHelperSQL.ExecuteSql(iSql);

            }
        }

        public static void InsertAPIDevice(JObject strDevice, string locationid)
        {


            JArray jaAPIDevice = (JArray)strDevice["data"];

            for (int i = 0; i < jaAPIDevice.Count; i++)
            {
                JObject jadeviceData = (JObject)jaAPIDevice[i]["deviceData"];
                string iSql = "INSERT INTO [dbo].[TEMP_SHILIAN_DEVICE_V4]([locationId],[deviceId],[deviceTypeName],[alertCode],[deviceStatus],[grssi],[name],[nrssi],[utime],[value12],[value11],[value10],[value9],[value8],[value7],[value6],[value5],[value4],[value3],[value2],[value1],[value0],[allValues],[valueMap])";
                iSql = iSql + "Select '" + locationid + "','" +
                        jadeviceData["id"].ToString() + "','" +
                        jaAPIDevice[i]["deviceTypeName"].ToString() + "','" +
                        jadeviceData["alertCode"].ToString() + "','" +
                        jadeviceData["deviceStatus"].ToString() + "','" +

                        jadeviceData["grssi"].ToString() + "','" +
                        jaAPIDevice[i]["name"].ToString() + "','" +
                        jadeviceData["nrssi"].ToString() + "','" +
                        jadeviceData["utime"].ToString() + "','" +
                        jadeviceData["value12"].ToString() + "','" +
                        jadeviceData["value11"].ToString() + "','" +
                        jadeviceData["value10"].ToString() + "','" +
                        jadeviceData["value9"].ToString() + "','" +

                        jadeviceData["value8"].ToString() + "','" +
                        jadeviceData["value7"].ToString() + "','" +
                        jadeviceData["value6"].ToString() + "','" +
                        jadeviceData["value5"].ToString() + "','" +
                        jadeviceData["value4"].ToString() + "','" +
                        jadeviceData["value3"].ToString() + "','" +
                        jadeviceData["value2"].ToString() + "','" +
                        jadeviceData["value1"].ToString() + "','"+
                        jadeviceData["value0"].ToString() + "','" +
                        jadeviceData["values"].ToString() + "','" +
                        jadeviceData["valueMap"].ToString() + "'" ;

                DbHelperSQL.ExecuteSql(iSql);

            }
        }

        public static string HttpGetLocation(string url,string apiKey)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.Headers.Add("apiKey", apiKey);
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                retStr= reader.ReadToEnd();
            }

            DBLog("location", retStr);
            return retStr;
        }

        public static void DBLog(String type, String content)
        {
            string sql = "INSERT INTO [dbo].[CALLWEBAPI_LOG]([Type],[ResponseString],[Cdt])";
            sql = sql + " Select '" + type + "','" + content + "', getdate()";
            DbHelperSQL.ExecuteSql(sql);

        }

        public static string HttpGetDevice(string url, string apiKey,string id)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url+id);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.Headers.Add("apiKey", apiKey);
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                retStr = reader.ReadToEnd();
            }

            DBLog("device", retStr);
            return retStr;
        }


        public static string HttpGet(string url)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.Headers.Add("apiKey", "d43f6836645244448d469f06cad358e5");
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
