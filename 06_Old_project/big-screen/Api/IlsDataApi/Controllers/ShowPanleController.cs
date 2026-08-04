
using Model.Entity;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Web.Http;
using System.Web.Script.Serialization;


namespace ShowPanleApi.Controllers
{
    static public class MessageCode
    {
        public static string ReceiveSucc = "0";
        public static string ReceiveFail = "10025";
    }

    public class ShowPanleController : ApiController
    {

        [System.Web.Http.HttpGet]
        //获取设备图表数据
        public HttpResponseMessage GetChartDeviceData(int companyId)
        {
            try
            {
                string strSql = "select id,deviceId,deviceName,value,companyId,companyName from chart_device_data where companyId=" + companyId;
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<chart_device_info> deviceValues = ModelConvertHelper<chart_device_info>.ConvertToModel(dtReturn);

                chart_device_data_json result = new chart_device_data_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = deviceValues.ToList();
                dtReturn.Dispose();
                deviceValues.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

           
        }


        //获取Top10
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetListTop10()
        {
            try
            {
                string strSql = "select id,rank,companyId,companyName from list_top10";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<list_top10> top10Values = ModelConvertHelper<list_top10>.ConvertToModel(dtReturn);

                list_top10_json result = new list_top10_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = top10Values.ToList();
                dtReturn.Dispose();
                top10Values.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

        }

        //获取地图公司信息
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetMapCompany()
        {
            try
            {
                string strSql = "select id,companyId,companyName,power,gas,water,steam,longitude,latitude from map_company";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<map_company> companyValues = ModelConvertHelper<map_company>.ConvertToModel(dtReturn);

                map_company_json result = new map_company_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = companyValues.ToList();
                dtReturn.Dispose();
                companyValues.Clear();
                return toJson(result);
              
            }
            catch 
            {
                return toJson("");
            }   
        }
        //获取地图设备状态信息
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetMapDeviceStatus()
        {
            try
            {
                string strSql = "select id,normal,exception,interrupt from map_device_status";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<map_device_status> statusValues = ModelConvertHelper<map_device_status>.ConvertToModel(dtReturn);

                map_device_status_json result = new map_device_status_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = statusValues.ToList();
                dtReturn.Dispose();
                statusValues.Clear();
                return toJson(result);
            }
            catch
            {
                return toJson("");
            }
        }

        //获取设备报警信息列表
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetListDeviceAlarmInfo()
        {
            try
            {
                string strSql = "select id,startDate,endDate,status,content from list_device_alarm_info";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<list_device_alarm_info> alarmInfoValues = ModelConvertHelper<list_device_alarm_info>.ConvertToModel(dtReturn);
                List<list_device_alarm_customInfo> alarmCustomInfoValues = new List<list_device_alarm_customInfo>();

                for (int i = 0; i < alarmInfoValues.Count(); i++)
                {
                    list_device_alarm_customInfo customInfo = new list_device_alarm_customInfo();
                    customInfo.id = alarmInfoValues[i].id;
                    customInfo.startDate = alarmInfoValues[i].startDate.ToString();
                    customInfo.endDate = alarmInfoValues[i].endDate.ToString();
                    customInfo.status = alarmInfoValues[i].status;
                    customInfo.content = alarmInfoValues[i].content;
                    alarmCustomInfoValues.Add(customInfo);

                }

                list_device_alarm_info_json result = new list_device_alarm_info_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = alarmCustomInfoValues;

                dtReturn.Dispose();
                alarmInfoValues.Clear();             
                return toJson(result);
            }
            catch
            {
                return toJson("");

            }

        }

        //获取弹出信息列表
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetListDeviceInfo(int companyId)
        {
            try
            {
                string strSql = "select id,content from list_device_info where companyId = " + companyId;
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<list_device_info> infoValues = ModelConvertHelper<list_device_info>.ConvertToModel(dtReturn);
                list_device_info_json result = new list_device_info_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = infoValues.ToList();
                dtReturn.Dispose();
                infoValues.Clear();
                return toJson(result);
            }
            catch
            {
                return toJson("");
            }

        }

        //获取弹出元饼图信息列表
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetPieListInfo(int companyId,int type)
        {
            try
            {
                string strSql = "select id,name,value,type from pie_list_info where companyId=" + companyId + " and type=" + type;
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<pie_list_info> infoValues = ModelConvertHelper<pie_list_info>.ConvertToModel(dtReturn);
                pie_list_info_json result = new pie_list_info_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                if (infoValues.Count == 0)
                {
                    result.data = null;
                }
                else
                {
                    result.data = infoValues.ToList();
                }
                dtReturn.Dispose();
                infoValues.Clear();
                return toJson(result);
            }
            catch
            {
                return toJson("");
            }

        }

        //获取弹出柱状图信息列表
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetBarListInfo(int companyId, int type)
        {
            try
            {
                string strSql = "select id,value,timeScale,type from bar_list_info where companyId=" + companyId + " and type=" + type + " order by timeScale";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<bar_list_info> infoValues = ModelConvertHelper<bar_list_info>.ConvertToModel(dtReturn);
                bar_list_info_json result = new bar_list_info_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                if (infoValues.Count == 0)
                {
                    result.data = null;
                }
                else
                {
                    result.data = infoValues.ToList();
                }
                dtReturn.Dispose();
                infoValues.Clear();
                return toJson(result);
            }
            catch
            {
                return toJson("");
            }

        }

        //获取设备总能耗信息（当日 周 月）
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetBlockDeviceEnergy()
        {
            try
            {
                string strSql = "select id,name,day,week,month from block_device_energy";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<block_device_energy> energyValues = ModelConvertHelper<block_device_energy>.ConvertToModel(dtReturn);

                block_device_energy_json result = new block_device_energy_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = energyValues.ToList();
                dtReturn.Dispose();
                energyValues.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

        }

        //获取饼图设备列表
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetPieDeviceList()
        {
            try
            {
                string strSql = "select id,deviceName,value from list_device";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<list_device> deviceValues = ModelConvertHelper<list_device>.ConvertToModel(dtReturn);

                list_device_json result = new list_device_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = deviceValues.ToList();
                dtReturn.Dispose();
                deviceValues.Clear();
                return toJson(result);
            }
            catch
            {
                return toJson("");
            }

        }

        //获取项目清单
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetListCompany()
        {
            try
            {
                string strSql = "select id,companyId,companyName from list_company";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<list_company> companyValues = ModelConvertHelper<list_company>.ConvertToModel(dtReturn);

                list_company_json result = new list_company_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = companyValues.ToList();
                dtReturn.Dispose();
                companyValues.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

        }

        //获取项目及设备数量
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetMapTextLable()
        {
            try
            {
                string strSql = "select id,name,value from map_text_lable";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<map_text_lable> lableValues = ModelConvertHelper<map_text_lable>.ConvertToModel(dtReturn);

                map_text_lable_json result = new map_text_lable_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = lableValues.ToList();
                dtReturn.Dispose();
                lableValues.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

        }
       
        //获取项目及设备数量
        [System.Web.Http.HttpGet]
        public HttpResponseMessage GetBlockContribution()
        {
            try
            {
                string strSql = "select id,name,value from block_contribution";
                DataTable dtReturn = SQLHelper.GetDataSet(null, strSql.ToString(), null).Tables[0];
                IList<block_contribution> contributionValues = ModelConvertHelper<block_contribution>.ConvertToModel(dtReturn);

                block_contribution_json result = new block_contribution_json();
                result.code = "200";
                result.costTime = 0;
                result.requestId = "0";
                result.message = "";
                result.data = contributionValues.ToList();
                dtReturn.Dispose();
                contributionValues.Clear();
                return toJson(result);
            }
            catch
            {

                return toJson("");
            }

        }
        public static HttpResponseMessage toJson(Object obj)
        {
            String str;
            if (obj is String || obj is Char)
            {
                str = obj.ToString();
            }
            else
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                str = serializer.Serialize(obj);
            }
            HttpResponseMessage result = new HttpResponseMessage { Content = new StringContent(str, Encoding.GetEncoding("UTF-8"), "application/json") };
            return result;
        }
        public class ModelConvertHelper<T> where T : new()
        {
            public static IList<T> ConvertToModel(DataTable dt)
            {
                // 定义集合    
                IList<T> ts = new List<T>();

                // 获得此模型的类型   
                Type type = typeof(T);
                string tempName = "";

                foreach (DataRow dr in dt.Rows)
                {
                    T t = new T();
                    // 获得此模型的公共属性      
                    PropertyInfo[] propertys = t.GetType().GetProperties();
                    foreach (PropertyInfo pi in propertys)
                    {
                        tempName = pi.Name;  // 检查DataTable是否包含此列    

                        if (dt.Columns.Contains(tempName))
                        {
                            // 判断此属性是否有Setter      
                            if (!pi.CanWrite) continue;

                            object value = dr[tempName];
                            if (value != DBNull.Value)
                                pi.SetValue(t, value, null);
                        }
                    }
                    ts.Add(t);
                }
                return ts;
            }
        }
    }



}
