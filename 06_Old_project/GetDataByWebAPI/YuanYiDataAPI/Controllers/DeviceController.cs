using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http;

namespace YuanYiDataAPI.Controllers
{
    public class DeviceController : ApiController
    {
        // GET: api/Device
        //public IEnumerable<string> Get()
        //{
        //    return new string[] { "value1", "value2" };
        //}

        private string testAPIKey = ConfigurationManager.AppSettings["TestAPIKey"].ToString();

        ///public YuanYiDataDB yuanYiDataDB;



        // GET: api/Location
        public HttpResponseMessage Get(int id)
        {

            var locationId = id;
            YuanYiDataDB yuanYiDataDB = new YuanYiDataDB();

            HttpRequest httpRequest = HttpContext.Current.Request;
            String APIKey = httpRequest.Headers["apikey"];
            List<SHILIAN_DEVICE> listDevices = new List<SHILIAN_DEVICE>();
            List<data> retrunData = new List<data>();



            try
            {
                if (APIKey is null || APIKey == "")
                {
                    return FunctionHelp.ReturnData(1, "需要APIKey", retrunData);
                }

                if (APIKey == testAPIKey)
                {
                    var listDeviceTest = yuanYiDataDB.SHILIAN_DEVICE.Where(u => u.locationId == 81).OrderByDescending(o=>o.statusUpdateTime ).First();
                    listDevices.Add(listDeviceTest);
                    toReturnDate(listDevices, retrunData);
                    return FunctionHelp.ReturnData(0, "测试API", retrunData);
                }

                int APIid = yuanYiDataDB.APIKEY_POOL.Where(u => u.APIKey == APIKey).Select(g => g.id).First();

                var locationIDS = yuanYiDataDB.APIKEY_POOL_LOCATION.Where(u => u.APIKeyPoolID == APIid).Select(g => g.locationID).ToList();

                if (!(locationIDS.Contains(locationId)))
                {
                    return FunctionHelp.ReturnData(1, "操作失败id"+ locationId+"Error", retrunData);
                }
                var listDevice =  from p in  yuanYiDataDB.SHILIAN_DEVICE.Where(u => u.locationId == locationId)
                                 group p by p.deviceId  into g
                                 select new
                                 {
                                     g.Key,
                                     statusUpdateTime = g.Max(p => p.statusUpdateTime)
                                 };
                listDevices = (from q in yuanYiDataDB.SHILIAN_DEVICE.Where(u => u.locationId == locationId)
                              join p in listDevice on new { id= q.deviceId, sut =q.statusUpdateTime } equals new { id=p.Key, sut=p.statusUpdateTime }
                              select q).ToList();

                //var listDevice = yuanYiDataDB.SHILIAN_DEVICE.Where(u => u.locationId == locationId).Select(s=>s.locationId,select .OrderByDescending(o => o.statusUpdateTime).First();

                 

                toReturnDate(listDevices, retrunData);
                return FunctionHelp.ReturnData(0, "操作成功", retrunData);

            }
            catch (Exception ex)
            {

                return FunctionHelp.ReturnData(1, "操作失败" + ex.Message, retrunData);
            }

        }

    

        private void toReturnDate(List<SHILIAN_DEVICE> ls, List<data> datas)
        {
            foreach (var item in ls)
            {
                var idata = new data();
                idata.deviceTypeId = item.deviceTypeId;
                idata.grssi = item.grssi;
                idata.id = item.deviceId;
                idata.msg = item.msg;
                idata.name = item.name;
                idata.nrssi = item.nrssi;
                idata.statusUpdateTime = item.statusUpdateTime;
                idata.tableName = item.tableName;
                idata.timeout = item.timeout;
                idata.value1 = item.value1;
                idata.value11 = item.value11;
                idata.value12 = item.value12;
                idata.value2 = item.value2;
                idata.value3 = item.value3;
                idata.value4 = item.value4;
                idata.value5 = item.value5;
                idata.value6 = item.value6;
                idata.value7 = item.value7;
                idata.value8 = item.value8;
                idata.value9 = item.value9;
                idata.value10 = item.value10;
              
                datas.Add(idata);
            }
        }
        public class data
        {
            public int id { get; set; }

        
            public int deviceTypeId { get; set; }

            public int grssi { get; set; }

            public string msg { get; set; }

            public string name { get; set; }

            public int nrssi { get; set; }

            public int statusUpdateTime { get; set; }

            public string tableName { get; set; }

            public int timeout { get; set; }









            

            public double value1 { get; set; }
            public double value2 { get; set; }

            public double value3 { get; set; }
            public double value4 { get; set; }
            public double value5 { get; set; }
            public double value6 { get; set; }

            public double value7 { get; set; }

            public double value8 { get; set; }

            public double value9 { get; set; }

            public double value10 { get; set; }
            public double value11 { get; set; }

            public double value12 { get; set; }


        }
    }
}
