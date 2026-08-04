using Microsoft.Ajax.Utilities;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http;
using System.Web.Razor.Parser.SyntaxTree;

namespace YuanYiDataAPI.Controllers
{
    public class LocationController : ApiController
    {

        private string testAPIKey = ConfigurationManager.AppSettings["TestAPIKey"].ToString();

        ///public YuanYiDataDB yuanYiDataDB;


      
        // GET: api/Location
        public HttpResponseMessage Get()
        {
            YuanYiDataDB yuanYiDataDB = new YuanYiDataDB();

            HttpRequest httpRequest = HttpContext.Current.Request;
            String APIKey = httpRequest.Headers["apikey"];
            List<SHILIAN_LOCATION> listLocations = new List<SHILIAN_LOCATION>();
            List<data> retrunData = new List<data>();

            try
            {

           
                if (APIKey is null || APIKey =="")
                {
                    return FunctionHelp.ReturnData(1, "需要APIKey", retrunData);
                }

                if (APIKey== testAPIKey)
                {
                    listLocations = yuanYiDataDB.SHILIAN_LOCATION.Where(u => u.APIid == 81).ToList();
                    toReturnDate(listLocations, retrunData);
                    return FunctionHelp.ReturnData(0, "测试API", retrunData);
                }

                int id = yuanYiDataDB.APIKEY_POOL.Where(u => u.APIKey == APIKey).Select(g=>g.id).First();

                var locationIDS = yuanYiDataDB.APIKEY_POOL_LOCATION.Where(u => u.APIKeyPoolID == id).Select(g => g.locationID).ToList();

                listLocations =yuanYiDataDB.SHILIAN_LOCATION.Where(u => locationIDS.Contains(u.APIid)).ToList();

                toReturnDate(listLocations, retrunData);
                return FunctionHelp.ReturnData(0, "操作成功", retrunData);

            }
            catch (Exception ex)
            {

                return FunctionHelp.ReturnData(1, "操作失败"+ ex.Message, retrunData);
            }

        }

        //// GET: api/Location/5
        //public string Get(int id)
        //{
        //    return "value";
        //}

        //// POST: api/Location
        //public void Post([FromBody]string value)
        //{
        //}

        //// PUT: api/Location/5
        //public void Put(int id, [FromBody]string value)
        //{
        //}

        //// DELETE: api/Location/5
        //public void Delete(int id)
        //{
        //}

        private void toReturnDate(List<SHILIAN_LOCATION> ls,List<data> datas)
        {
            foreach (var item in ls)
            {
                var idata = new data();
                idata.address = item.address;
                idata.area = item.area;
                idata.city = item.city;
                idata.district = item.district;
                idata.fullAddress = item.fullAddress;
                idata.id = item.APIid;
                idata.latitude = item.latitude;
                idata.locationType = item.locationType;
                idata.longitude = item.longitude;
                idata.mainEngineType = item.mainEngineType;
                idata.name = item.name;
                idata.province = item.province;
                idata.room = item.room;
                idata.Status = item.Status;
                idata.systemType = item.systemType;

                datas.Add(idata);
            }
        }
        public class data
        {
            public int id { get; set; }


            public string address { get; set; }

            public double area { get; set; }

            public int city { get; set; }

            public int district { get; set; }

            public string fullAddress { get; set; }

            public double? latitude { get; set; }

            public string locationType { get; set; }

            public double longitude { get; set; }

            public string mainEngineType { get; set; }

            public string name { get; set; }

            public int province { get; set; }

            public int room { get; set; }

            public string systemType { get; set; }

            public int Status { get; set; }

        }


    }
}
