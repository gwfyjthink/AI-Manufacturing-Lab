using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;

using System.Data.SqlClient;
using System.Diagnostics;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Client
{
    public partial class C_资料处理 : Form
    {
        public C_资料处理()
        {
            InitializeComponent();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            timer1.Enabled = true;
            button1.Enabled = false;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            try
            {


                SQLHelper.ExecuteSql("exec uspDealNoSource ");
                String sql;
                DataTable dtNodes = SQLHelper.Query("select * from nodes where len(code)=11 and source='有源'   ").Tables[0];
                for (int i = 0; i < dtNodes.Rows.Count; i++)
                {
                    DataTable dtHeartBeat = SQLHelper.Query("select * from [dbo].[Api_Heartbeat] where ndsn ='" + dtNodes.Rows[i]["Code"].ToString() + "' and dealed=0").Tables[0];




                    if (dtNodes.Rows[i]["Source"].ToString() == "有源")
                    {

                        for (int k = 0; k < dtHeartBeat.Rows.Count; k++)
                        {
                            try
                            {
                                DataTable dtDevice = SQLHelper.Query("select * from devices where nodeid=" + dtNodes.Rows[i]["id"].ToString()).Tables[0];
                                for (int j = 0; j < dtDevice.Rows.Count; j++)
                                {
                                    //电流
                                    if (dtDevice.Rows[j]["typeid"].ToString() == "3")
                                    {
                                        String code = dtDevice.Rows[j]["Code"].ToString().Trim();
                                        DataTable dtNodeItemValues = SQLHelper.Query("select* from[dbo].[NodeItemValues] where nodeid =" + dtNodes.Rows[i]["id"].ToString() + " and Name='模拟量" + code.Substring(code.Length - 1, 1) + "'").Tables[0];
                                        if (dtNodeItemValues.Rows.Count > 0)
                                        {
                                            double an = double.Parse(dtHeartBeat.Rows[k]["An" + code.Substring(code.Length - 1, 1)].ToString());
                                            double E5 = double.Parse(dtNodeItemValues.Rows[0]["upper"].ToString());
                                            double D5 = double.Parse(dtNodeItemValues.Rows[0]["Lower"].ToString());
                                            double B5 = double.Parse(dtNodeItemValues.Rows[0]["RangeMin"].ToString());
                                            double C5 = double.Parse(dtNodeItemValues.Rows[0]["RangeMax"].ToString());
                                            double G5 = double.Parse(dtNodeItemValues.Rows[0]["MC"].ToString());
                                            double F5 = an / 1000;
                                            double H5 = ((C5 - B5) * (F5 - D5) / (E5 - D5) + B5) * G5;
                                            double J5 = 0.85;
                                            double K5 = H5 * G5 * 1.732 * 380 * J5 / 1000;

                                            sql = "INSERT INTO [dbo].[KUAIGE_3_DIANLIU]([deviceId],[CreateDate],[electricity],[power],[ShowData],originalValue)";
                                            sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            sql = sql + ", '" + H5.ToString() + "'";
                                            sql = sql + ", '" + K5.ToString() + "'";

                                            sql = sql + ", '电流:" + H5.ToString("0.##") + "A;功率:" + K5.ToString("0.##") + "KW'";
                                            sql = sql + ", '" + an.ToString() + "'; ";

                                            sql = sql + " INSERT INTO [dbo].[KUAIGE_3_DIANLIU_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                            sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            sql = sql + ", '电流'";
                                            sql = sql + ", '" + H5.ToString("0.##") + "A'";
                                            sql = sql + ", '电流:" + H5.ToString("0.##") + "A'";
                                            sql = sql + ", '" + an.ToString() + "'";
                                            sql = sql + ", '" + dtHeartBeat.Rows[k]["id"].ToString() + "';";


                                            sql = sql + " INSERT INTO [dbo].[KUAIGE_3_DIANLIU_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                            sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            sql = sql + ", '功率'";
                                            sql = sql + ", '" + K5.ToString("0.##") + "KW'";
                                            sql = sql + ", '功率:" + K5.ToString("0.##") + "KW'";
                                            sql = sql + ", '" + an.ToString() + "'";
                                            sql = sql + ", '" + dtHeartBeat.Rows[k]["id"].ToString() + "';";


                                            sql = sql + " Update devices set LastDataDate='" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "',LastData= '电流:" + H5.ToString("0.##") + "A;功率:" + K5.ToString("0.##") + "KW' WHERE ID=" + dtDevice.Rows[j]["id"].ToString();
                                            SQLHelper.ExecuteSql(sql);
                                        }
                                    }

                                    //电表
                                    if (dtDevice.Rows[j]["typeid"].ToString() == "4")
                                    {

                                        DataTable dtNodeModbus = SQLHelper.Query("select * from [dbo].[NodeModbus] where nodeid=" + dtNodes.Rows[i]["id"].ToString()).Tables[0];
                                        DataTable dtDMMapping = SQLHelper.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + dtDevice.Rows[j]["Modelid"].ToString()).Tables[0];

                                        String code = dtDevice.Rows[j]["Code"].ToString().Trim();
                                        int codeNumber = int.Parse(code.Substring(code.Length - 1, 1));
                                        Dictionary<String, String> formworkShow = new Dictionary<string, string>();

                                        int jumpcount = 0;

                                        for (int l = 0; l < dtNodeModbus.Rows.Count; l++)
                                        {
                                            if (codeNumber - 1 > l)
                                            {
                                                jumpcount = jumpcount + dtNodeModbus.Rows[l]["formwork"].ToString().Split(',').Count();
                                            }
                                        }
                                        int mcount = dtNodeModbus.Rows[codeNumber - 1]["formwork"].ToString().Split(',').Count();

                                        List<String> mb = new List<string>();
                                        for (int x = jumpcount; x < jumpcount + mcount; x++)
                                        {
                                            mb.Add(dtHeartBeat.Rows[k]["mbadd" + (x + 1).ToString()].ToString());
                                        }
                                        bool checkdata = true;
                                        foreach (var item in mb)
                                        {
                                            if (item.Length < 10)
                                            {
                                                checkdata = false;
                                            }
                                        }
                                        if (checkdata)
                                        {
                                            //String msql = "select ";
                                            //for (int x = 0; x < mb.Count; x++)
                                            //{
                                            //    msql = msql + "dbo.HexToIntFor485_V2('" + mb[x] + "') , ";
                                            //}
                                            //msql = msql.Substring(0, msql.Length - 1);

                                            //DataTable dtCal = SQLHelper.Query(msql.Substring(0, msql.Length - 1)).Tables[0];
                                            //List<double> M = new List<double>();
                                            //for (int x = 0; x < dtCal.Columns.Count; x++)
                                            //{
                                            //    M.Add(double.Parse(dtCal.Rows[0][x].ToString()));
                                            //}
                                            List<double> M = new List<double>();
                                            for (int x = 0; x < mb.Count; x++)
                                            {
                                                M.Add(HextoInt(mb[x]));
                                            }

                                            DataTable dtFormworks = SQLHelper.Query("select * from formworks where modelid= " + dtDevice.Rows[j]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int x = 0; x < dtFormworks.Rows.Count; x++)
                                            {
                                                if (dtFormworks.Rows[x]["Crule"].ToString() != "")
                                                {
                                                    M[x] = double.Parse(SQLHelper.Query("select " + M[x].ToString() + dtFormworks.Rows[x]["Crule"].ToString()).Tables[0].Rows[0][0].ToString());
                                                }
                                                formworkShow.Add(dtFormworks.Rows[x]["Remark"].ToString(), M[x].ToString());
                                            }

                                            List<string> tt = new List<string>();
                                            String strM = "";
                                            String origin = "";

                                            foreach (var item in mb)
                                            {
                                                origin = origin + item + ":";
                                            }
        ; for (int l = 0; l < dtDMMapping.Rows.Count; l++)
                                            {
                                                if (dtDMMapping.Rows[l]["isCalculate"].ToString() == "1")
                                                {
                                                    sql = " Select dbo.GetFormat(" + dtDMMapping.Rows[l]["id"].ToString() + ")";
                                                    string strFormat = SQLHelper.Query(sql).Tables[0].Rows[0][0].ToString();

                                                    foreach (var item in formworkShow)
                                                    {
                                                        strFormat = strFormat.Replace(item.Key, item.Value);
                                                    }
                                                    tt.Add(new DataTable().Compute(strFormat, "").ToString());

                                                }
                                                sql = "";
                                                sql = sql + " INSERT INTO [dbo].[KUAIGE_4_DIANBiao_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                                sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                                sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                                sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + "'";
                                                sql = sql + ", '" + getString(tt[l], int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + ":" + getString(tt[l], int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                sql = sql + ", '" + origin + "'";
                                                sql = sql + ", '" + dtHeartBeat.Rows[k]["id"].ToString() + "';";
                                                SQLHelper.ExecuteSql(sql);
                                            }

                                            double power = double.Parse(tt[0]);
                                            double cumulant = double.Parse(tt[1]);


                                            //sql = "INSERT INTO [dbo].[KUAIGE_4_DIANBIAO]([deviceId],[CreateDate],[power],[cumulant],[ShowData],[originalValue])";
                                            //sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            //sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            //sql = sql + ", '" + power.ToString() + "'";
                                            //sql = sql + ", '" + cumulant.ToString() + "'";

                                            //sql = sql + ", '功率:" + power.ToString("0.##") + "KW;累计电量:" + cumulant.ToString("0.##") + "KWH'";
                                            //sql = sql + ", '" + mb[1].ToString() + ";" + mb[0].ToString() + ";" + mb[2].ToString() + ";" + mb[3].ToString() + "'";

                                            //SQLHelper.ExecuteSql(sql);

                                            //sql = "Update devices set LastDataDate='" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "',LastData='功率:" + power.ToString("0.##") + "KW;累计电量:" + cumulant.ToString("0.##") + "KWH" + "' WHERE ID=" + dtDevice.Rows[j]["id"].ToString();
                                            //SQLHelper.ExecuteSql(sql);
                                        }
                                    }

                                    if (dtDevice.Rows[j]["typeid"].ToString() == "8")
                                    {

                                        DataTable dtNodeModbus = SQLHelper.Query("select * from [dbo].[NodeModbus] where nodeid=" + dtNodes.Rows[i]["id"].ToString()).Tables[0];
                                        DataTable dtDMMapping = SQLHelper.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + dtDevice.Rows[j]["Modelid"].ToString()).Tables[0];

                                        String code = dtDevice.Rows[j]["Code"].ToString().Trim();
                                        int codeNumber = int.Parse(code.Substring(code.Length - 1, 1));
                                        Dictionary<String, String> formworkShow = new Dictionary<string, string>();
                                        int jumpcount = 0;

                                        for (int l = 0; l < dtNodeModbus.Rows.Count; l++)
                                        {
                                            if (codeNumber - 1 > l)
                                            {
                                                jumpcount = jumpcount + dtNodeModbus.Rows[l]["formwork"].ToString().Split(',').Count();
                                            }
                                        }
                                        int mcount = dtNodeModbus.Rows[codeNumber - 1]["formwork"].ToString().Split(',').Count();

                                        List<String> mb = new List<string>();
                                        for (int x = jumpcount; x < jumpcount + mcount; x++)
                                        {
                                            mb.Add(dtHeartBeat.Rows[k]["mbadd" + (x + 1).ToString()].ToString());
                                        }

                                        bool checkdata = true;
                                        foreach (var item in mb)
                                        {
                                            if (item.Length < 10)
                                            {
                                                checkdata = false;
                                            }
                                        }
                                        if (checkdata)
                                        {


                                            //String msql = "select ";
                                            //for (int x = 0; x < mb.Count; x++)
                                            //{
                                            //    msql = msql + "dbo.HexToIntFor485_V2('" + mb[x] + "') , ";
                                            //}
                                            //msql = msql.Substring(0, msql.Length - 1);

                                            //DataTable dtCal = SQLHelper.Query(msql.Substring(0, msql.Length - 1)).Tables[0];
                                            List<double> M = new List<double>();
                                            for (int x = 0; x < mb.Count; x++)
                                            {
                                                M.Add(HextoInt(mb[x]));
                                            }


                                            DataTable dtFormworks = SQLHelper.Query("select * from formworks where modelid= " + dtDevice.Rows[j]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int x = 0; x < dtFormworks.Rows.Count; x++)
                                            {
                                                if (dtFormworks.Rows[x]["Crule"].ToString() != "")
                                                {
                                                    M[x] = double.Parse(SQLHelper.Query("select " + M[x].ToString() + dtFormworks.Rows[x]["Crule"].ToString()).Tables[0].Rows[0][0].ToString());
                                                }

                                                formworkShow.Add(dtFormworks.Rows[x]["id"].ToString(), M[x].ToString());
                                                formworkShow.Add(dtFormworks.Rows[x]["Remark"].ToString(), M[x].ToString());

                                            }

                                            string origin = "";
                                            String data = "";
                                            foreach (var item in mb)
                                            {
                                                origin = origin + item + ":";
                                            }
        ; for (int l = 0; l < dtDMMapping.Rows.Count; l++)
                                            {
                                                if (dtDMMapping.Rows[l]["isCalculate"].ToString() == "0")
                                                {

                                                    data = formworkShow[dtDMMapping.Rows[l]["formwoksid"].ToString()].ToString();


                                                    sql = "";
                                                    sql = sql + " INSERT INTO [dbo].[KUAIGE_8_LENJI_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                                    sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                                    sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                                    sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + "'";
                                                    sql = sql + ", '" + getString(data, int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                    sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + ":" + getString(data, int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                    sql = sql + ", '" + origin + "'";
                                                    sql = sql + ", '" + dtHeartBeat.Rows[k]["id"].ToString() + "';";
                                                    SQLHelper.ExecuteSql(sql);
                                                }
                                            }

                                            //String showData = "运行状态:" + M[0].ToString() + ";" +
                                            //"设定供水温 ℃" + M[1].ToString() + "℃;" +
                                            //"冷冻供水温 ℃" + M[2].ToString() + "℃;" +
                                            //"冷冻回水温 ℃" + M[3].ToString() + "℃;" +
                                            //"冷却供水温 ℃" + M[4].ToString() + "℃;" +
                                            //"冷却回水温 ℃" + M[5].ToString() + "℃;" +
                                            //"电流百分比" + M[6].ToString() + "%;" +
                                            //"报警状态" + M[7].ToString() + ";" +
                                            //"控制状态" + M[8].ToString() + "";
                                            //sql = "INSERT INTO [dbo].[KUAIGE_8_LENJI]([deviceId],[CreateDate],[runStatus],[temperatureSet],[controlMode],[freezeOutTemperature],[freezeInTemperature],[coolOutTemperature],[coolInTemperature],[power],[statusCode],[ShowData],originalValue)";
                                            //sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            //sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            //sql = sql + ", '" + M[0].ToString() + "'";
                                            //sql = sql + ", '" + M[1].ToString() + "'";
                                            //sql = sql + ", '" + M[2].ToString() + "'";
                                            //sql = sql + ", '" + M[3].ToString() + "'";
                                            //sql = sql + ", '" + M[4].ToString() + "'";
                                            //sql = sql + ", '" + M[5].ToString() + "'";
                                            //sql = sql + ", '" + M[6].ToString() + "'";
                                            //sql = sql + ", '" + M[7].ToString() + "'";
                                            //sql = sql + ", '" + M[8].ToString() + "'";
                                            //sql = sql + ", '" + showData + "'";
                                            //sql = sql + ", '" + origin + "'";

                                            //SQLHelper.ExecuteSql(sql);

                                            //sql = "Update devices set LastDataDate='" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "',LastData='" + showData + "' WHERE ID=" + dtDevice.Rows[j]["id"].ToString();
                                            //SQLHelper.ExecuteSql(sql);
                                        }
                                    }

                                    if (dtDevice.Rows[j]["typeid"].ToString() == "7")
                                    {

                                        DataTable dtNodeModbus = SQLHelper.Query("select * from [dbo].[NodeModbus] where nodeid=" + dtNodes.Rows[i]["id"].ToString()).Tables[0];
                                        DataTable dtDMMapping = SQLHelper.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + dtDevice.Rows[j]["Modelid"].ToString()).Tables[0];

                                        String code = dtDevice.Rows[j]["Code"].ToString().Trim();
                                        int codeNumber = int.Parse(code.Substring(code.Length - 1, 1));
                                        Dictionary<String, String> formworkShow = new Dictionary<string, string>();
                                        int jumpcount = 0;

                                        for (int l = 0; l < dtNodeModbus.Rows.Count; l++)
                                        {
                                            if (codeNumber - 1 > l)
                                            {
                                                jumpcount = jumpcount + dtNodeModbus.Rows[l]["formwork"].ToString().Split(',').Count();
                                            }
                                        }
                                        int mcount = dtNodeModbus.Rows[codeNumber - 1]["formwork"].ToString().Split(',').Count();

                                        List<String> mb = new List<string>();
                                        for (int x = jumpcount; x < jumpcount + mcount; x++)
                                        {
                                            mb.Add(dtHeartBeat.Rows[k]["mbadd" + (x + 1).ToString()].ToString());
                                        }

                                        bool checkdata = true;
                                        foreach (var item in mb)
                                        {
                                            if (item.Length < 10)
                                            {
                                                checkdata = false;
                                            }
                                        }
                                        if (checkdata)

                                        {
                                            List<double> M = new List<double>();
                                            for (int x = 0; x < mb.Count; x++)
                                            {
                                                M.Add(HextoInt(mb[x]));
                                            }
                                            //String msql = "select ";
                                            //for (int x = 0; x < mb.Count; x++)
                                            //{
                                            //    msql = msql + "dbo.HexToIntFor485_V2('" + mb[x] + "') , ";
                                            //}
                                            //msql = msql.Substring(0, msql.Length - 1);

                                            //DataTable dtCal = SQLHelper.Query(msql.Substring(0, msql.Length - 1)).Tables[0];
                                            //List<double> M = new List<double>();
                                            //for (int x = 0; x < dtCal.Columns.Count; x++)
                                            //{
                                            //    M.Add(double.Parse(dtCal.Rows[0][x].ToString()));
                                            //}


                                            DataTable dtFormworks = SQLHelper.Query("select * from formworks where modelid= " + dtDevice.Rows[j]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int x = 0; x < dtFormworks.Rows.Count; x++)
                                            {
                                                if (dtFormworks.Rows[x]["Crule"].ToString() != "")
                                                {
                                                    M[x] = double.Parse(SQLHelper.Query("select " + M[x].ToString() + dtFormworks.Rows[x]["Crule"].ToString()).Tables[0].Rows[0][0].ToString());
                                                }

                                                formworkShow.Add(dtFormworks.Rows[x]["id"].ToString(), M[x].ToString());
                                                formworkShow.Add(dtFormworks.Rows[x]["Remark"].ToString(), M[x].ToString());

                                            }

                                            string origin = "";
                                            String data = "";
                                            foreach (var item in mb)
                                            {
                                                origin = origin + item + ":";
                                            }
        ; for (int l = 0; l < dtDMMapping.Rows.Count; l++)
                                            {
                                                if (dtDMMapping.Rows[l]["isCalculate"].ToString() == "0")
                                                {

                                                    data = formworkShow[dtDMMapping.Rows[l]["formwoksid"].ToString()].ToString();


                                                    sql = "";
                                                    sql = sql + " INSERT INTO [dbo].[KUAIGE_7_BIANPINGQI_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                                    sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                                    sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                                    sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + "'";
                                                    sql = sql + ", '" + getString(data, int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                    sql = sql + ", '" + dtDMMapping.Rows[l]["ValueName"].ToString() + ":" + getString(data, int.Parse(dtDMMapping.Rows[l]["Digits"].ToString())) + dtDMMapping.Rows[l]["Unit"].ToString() + "'";
                                                    sql = sql + ", '" + origin + "'";
                                                    sql = sql + ", '" + dtHeartBeat.Rows[k]["id"].ToString() + "';";
                                                    SQLHelper.ExecuteSql(sql);
                                                }
                                            }



                                            //String showData = "频率 Hz:" + M[0].ToString() + "HZ;" +
                                            //"功率 kW :" + M[1].ToString() + "kW;" +
                                            //"报警状态:" + M[2].ToString() + "℃;" +
                                            //"控制状态:" + M[3].ToString() + "℃;";

                                            //sql = "INSERT INTO [dbo].[KUAIGE_7_BIANPINGQI]([deviceId],[CreateDate],[frequency],[power],[controlMode],[defectCode],[ShowData],[originalValue])";
                                            //sql = sql + " Select " + dtDevice.Rows[j]["id"].ToString();
                                            //sql = sql + ", '" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "'";
                                            //sql = sql + ", '" + M[0].ToString() + "'";
                                            //sql = sql + ", '" + M[1].ToString() + "'";
                                            //sql = sql + ", '" + M[2].ToString() + "'";
                                            //sql = sql + ", '" + M[3].ToString() + "'";

                                            //sql = sql + ", '" + showData + "'";
                                            //sql = sql + ", '" + mb[0].ToString() + ";" + mb[1].ToString() + ";" + mb[2].ToString() + ";" + mb[3].ToString() + "'";

                                            //SQLHelper.ExecuteSql(sql);

                                            //sql = "Update devices set LastDataDate='" + dtHeartBeat.Rows[k]["CreateDate"].ToString() + "',LastData='" + showData + "' WHERE ID=" + dtDevice.Rows[j]["id"].ToString();
                                            //SQLHelper.ExecuteSql(sql);
                                        }
                                    }




                                }


                                sql = "Update Api_Heartbeat set dealed=1 where id= " + dtHeartBeat.Rows[k]["id"].ToString();

                                SQLHelper.ExecuteSql(sql);
                            }

                            catch (Exception)
                            {

                                sql = "Update Api_Heartbeat set dealed=3 where id= " + dtHeartBeat.Rows[k]["id"].ToString();

                                SQLHelper.ExecuteSql(sql);
                            }
                        }
                    }
                }




                SQLHelper.ExecuteSql("exec uspDealSource ");
            }
            catch (Exception)
            {


            }


        }

        private void button2_Click(object sender, EventArgs e)
        {
            timer1.Enabled = false;
            button1.Enabled = true;
        }

        private string getString(String str, int digits)
        {
            string format = "0";
            if (digits == 0)
            {
                return int.Parse(str).ToString();
            }
            else
            {

                format = "0.";
                for (int i = 0; i < digits; i++)
                {
                    format = format + "#";
                }
            }

            return double.Parse(str).ToString(format).ToString();

        }
        private int HextoInt(String str)
        {

            int count = int.Parse(str.Substring(4, 2));
            string strTest = "0x" + str.Substring(6, count * 2);



            return System.Convert.ToInt32(strTest, 16);
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {

            Doversion = cboVersion.Text;

            apiKey = "ad0e8e56e75a45218ba6c7ab07a0256e";

            string strBegin = DateTimeUtil.DateTimeToTimeStamp(dtpBegin.Value).ToString();
            string strEnd = DateTimeUtil.DateTimeToTimeStamp(dtpEnd.Value).ToString();

            if (Doversion=="3")
            {
                locationURL = "http://aiot.energy-chains.cn:8013/api/list/location";
                deviceURL = "http://aiot.energy-chains.cn:8013/api/list/device/location/";

                deviceURL = "http://aiot.energy-chains.cn:8013/api/history/";

                GetData(strBegin, strEnd);

            }
            
            if (Doversion=="4")
            {
                locationURL = "http://120.55.46.204:8002/api/data-provide/locations";
                HistoryURL = "http://120.55.46.204:8002/api/data-provide/history/";
                deviceURL = "http://120.55.46.204:8002/api/data-provide/devices/";
                GetDataV4(strBegin, strEnd);
            }
            if (Doversion == "5")
            {
                locationURL = "http://47.97.169.36:8092/buildings";
                deviceURL = "http://47.97.169.36:8092/devices";
                HistoryURL = "http://47.97.169.36:8092/history";
                GetDataV5(strBegin, strEnd);
            }


        }

        private static string Doversion;
        private static string locationURL;
        private static string apiKey;
        private static string deviceURL;
        private static string HistoryURL;
        //TTTT
        public static void GetDataV5(String strBegin, String strEnd)
        {
            try
            {
                Logger.Instance.WriteLog("Start" + Doversion);
                //SQLHelper.ExecuteSql("UPDATE [dbo].[SHILIAN_LOCATION_V5] SET STATUS =1,UDT=GETDATE()");
                DataTable Location = SQLHelper.Query("Select * from Yuanyi.dbo.SHILIAN_LOCATION_V5 ").Tables[0];

                for (int i = 0; i < Location.Rows.Count; i++)
                {

                    String locationid = Location.Rows[i]["APIid"].ToString();
                    String APIDevice = HttpGetDevicev5(deviceURL, apiKey, locationid);


                    JObject JoAPIDevice = (JObject)JsonConvert.DeserializeObject(APIDevice);




                    JArray jaAPIDevice = (JArray)JoAPIDevice["data"];
                    //DataTable dtAPIDevice = JsonConvert.DeserializeObject<DataTable>(JoAPIDevice["data"].ToString());

                    for (int j = 0; j < jaAPIDevice.Count; j++)
                    {
                        JObject jadeviceData = (JObject)jaAPIDevice[j];//["deviceData"];

                        //JObject jadeviceDataData = (JObject)JoAPIDevice[i]["data"];

                      

                        //if (!(jadeviceDataData is null))
                        //{
                            string QueryDeviceid = jadeviceData["device_id"].ToString();
                            String APIDeviceHis = HttpGetDevicev5History(HistoryURL, apiKey, locationid, QueryDeviceid, strBegin, strEnd);
                            JObject JoAPIDeviceHis = (JObject)JsonConvert.DeserializeObject(APIDeviceHis);
                            JArray jaAPIDeviceHis = (JArray)JoAPIDeviceHis["data"];

                            for (int k = 0; k < jaAPIDeviceHis.Count; k++)
                            {
                                string iSql = "INSERT INTO Yuanyi.[dbo].[TEMP_SHILIAN_DEVICE_V5_MAIN_HIS]([buildingid],[deviceId],[deviceTypeName],[deviceTypeId],[time],[dataTag],[name],[nrssi],[grssi])";
                                iSql = iSql + "Select '" + jadeviceData["building_id"].ToString() + "','" +
                                        jadeviceData["device_id"].ToString() + "','" +
                                        jadeviceData["device_type_name"].ToString() + "','" +
                                        jadeviceData["device_type_id"].ToString() + "','" +
                                        jaAPIDeviceHis[k]["data_time"].ToString() + "','" +
                                        jaAPIDeviceHis[k]["data_tag"].ToString() + "','" +
                                        jadeviceData["name"].ToString() + "','" +
                                        jadeviceData["data"]["nrssi"].ToString() + "','" +
                                        jadeviceData["data"]["grssi"].ToString() + "' ";

                                SQLHelper.ExecuteSql(iSql);

                                JArray jaAPIvalueList = (JArray)jaAPIDeviceHis[k]["value_list"];

                                for (int l = 0; l < jaAPIvalueList.Count; l++)
                                {
                                    JObject javalueListData = (JObject)jaAPIvalueList[l];
                                    iSql = "INSERT INTO Yuanyi.[dbo].[TEMP_SHILIAN_DEVICE_V5_DETAIL_HIS]([buildingid],[deviceId],[time],[idx],[valuex],[name],[Value],[originalValue])";
                                    iSql = iSql + "Select '" + jadeviceData["building_id"].ToString() + "','" +
                                            jadeviceData["device_id"].ToString() + "','" +
                                            jaAPIDeviceHis[k]["data_time"].ToString() + "','" +
                                            javalueListData["idx"].ToString() + "','" +
                                            javalueListData["valuex"].ToString() + "','" +
                                            javalueListData["name"].ToString() + "','" +
                                            javalueListData["value"].ToString() + "','" +
                                            javalueListData["originalValue"].ToString() + "'";
                                    SQLHelper.ExecuteSql(iSql);
                                }
                            }
                        //}
                        //else
                        //{
                        //    string a = "1";
                        //}

                    }
                    //InsertAPIDevicev5(JoAPIDevice, Location.Rows[i]["APIid"].ToString());

                }

                SQLHelper.ExecuteSql("exec dbo.[uspShiLianTranDataV5]");

                Logger.Instance.WriteLog("End");
            }
            catch (Exception ex)
            {
                Logger.Instance.WriteException(ex);
            }
        }

        public static void GetDataV4(String strBegin,String strEnd)
        {
            try
            {
                Logger.Instance.WriteLog("Start" + Doversion);
                DataTable Location;
             

                Location = SQLHelper.Query("Select * from Yuanyi.dbo.SHILIAN_LOCATION_V4 ").Tables[0];

                for (int i = 0; i < Location.Rows.Count; i++)
                {
                    String locationid = Location.Rows[i]["APIid"].ToString();
                    String APIDevice = HttpGetDevice(deviceURL, apiKey, locationid);


                    JObject JoAPIDevice = (JObject)JsonConvert.DeserializeObject(APIDevice);

                    //DataTable dtAPIDevice = JsonConvert.DeserializeObject<DataTable>(JoAPIDevice["data"].ToString());
                    JArray jaAPIDevice = (JArray)JoAPIDevice["data"];
                    for (int j   = 0; j < jaAPIDevice.Count; j++)
                    {
                        JObject jadeviceData = (JObject)jaAPIDevice[j]["deviceData"];
                        String QueryDeviceid = jaAPIDevice[j]["id"].ToString();
                        String deviceid = jadeviceData["id"].ToString();

                        String APIDeviceHis = HttpGetDeviceHistory(HistoryURL, apiKey, locationid, QueryDeviceid, strBegin, strEnd);
                        JObject JoAPIDeviceHis = (JObject)JsonConvert.DeserializeObject(APIDeviceHis);
                        JArray jaAPIDeviceHis = (JArray)JoAPIDeviceHis["data"];

                        for (int k = 0; k < jaAPIDeviceHis.Count; k++)
                        {
                            JObject jaAPIDeviceHisI= (JObject)jaAPIDeviceHis[k];
                            string iSql = "INSERT INTO Yuanyi.[dbo].[TEMP_SHILIAN_DEVICE_V4_HIS]([locationId],[deviceId],[deviceTypeName],[alertCode],[deviceStatus],[grssi],[name],[nrssi],[utime],[value12],[value11],[value10],[value9],[value8],[value7],[value6],[value5],[value4],[value3],[value2],[value1],[value0],[allValues],[valueMap])";
                            iSql = iSql + "Select '" + locationid + "','" +
                                    jadeviceData["id"].ToString() + "','" +
                                    jaAPIDevice[i]["deviceTypeName"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["dataTag"].ToString() + "','','" +

                                    jadeviceData["grssi"].ToString() + "','" +
                                    jaAPIDevice[i]["name"].ToString() + "','" +
                                    jadeviceData["nrssi"].ToString() + "','" +
                                    jaAPIDeviceHisI["dataTime"].ToString() + "','" +
                                    jaAPIDeviceHisI["value12"].ToString() + "','" +
                                    jaAPIDeviceHisI["value11"].ToString() + "','" +
                                    jaAPIDeviceHisI["value10"].ToString() + "','" +
                                    jaAPIDeviceHisI["value9"].ToString() + "','" +
                                    jaAPIDeviceHisI["value8"].ToString() + "','" +
                                    jaAPIDeviceHisI["value7"].ToString() + "','" +
                                    jaAPIDeviceHisI["value6"].ToString() + "','" +
                                    jaAPIDeviceHisI["value5"].ToString() + "','" +
                                    jaAPIDeviceHisI["value4"].ToString() + "','" +
                                    jaAPIDeviceHisI["value3"].ToString() + "','" +
                                    jaAPIDeviceHisI["value2"].ToString() + "','" +
                                    jaAPIDeviceHisI["value1"].ToString() + "','" +
                                    jaAPIDeviceHisI["value0"].ToString() + "','',''";

                            SQLHelper.ExecuteSql(iSql);
                        }

                        

                    }

                }

                
            }
            catch (Exception ex)
            {
                Logger.Instance.WriteException(ex);
            }
        }

        public static void GetData(String strBegin, String strEnd)
        {
            try
            {
                Logger.Instance.WriteLog("Start" + Doversion);
                DataTable Location;

                Location = SQLHelper.Query("Select * from Yuanyi.dbo.SHILIAN_LOCATION ").Tables[0];

                for (int i = 0; i < Location.Rows.Count; i++)
                {
                    String locationid = Location.Rows[i]["APIid"].ToString();
                    String APIDevice = HttpGetDevice(deviceURL, apiKey, locationid);


                    JObject JoAPIDevice = (JObject)JsonConvert.DeserializeObject(APIDevice);
                    DataTable dtAPIDevice = JsonConvert.DeserializeObject<DataTable>(JoAPIDevice["data"].ToString());

                    for (int j = 0; j < dtAPIDevice.Rows.Count; j++)
                    {
                        String QueryDeviceid = dtAPIDevice.Rows[i]["id"].ToString();
                        String APIDeviceHis = HttpGetDeviceHistory(HistoryURL, apiKey, locationid, QueryDeviceid, strBegin, strEnd);
                        JObject JoAPIDeviceHis = (JObject)JsonConvert.DeserializeObject(APIDeviceHis);
                        JArray jaAPIDeviceHis = (JArray)JoAPIDeviceHis["data"];

                        for (int k = 0; k < jaAPIDeviceHis.Count; k++)
                        {
                            string iSql = "INSERT INTO Yuanyi.[dbo].[TEMP_SHILIAN_DEVICE_HIS]([locationId],[deviceId],[deviceTypeId],[grssi],[msg],[name],[nrssi],[statusUpdateTime],[tableName],[timeout],[value12],[value11],[value10],[value9],[value8],[value7],[value6],[value5],[value4],[value3],[value2],[value1],[value0])";
                            iSql = iSql + "Select '" + locationid + "','" +
                                    dtAPIDevice.Rows[i]["id"].ToString() + "','" +
                                    dtAPIDevice.Rows[i]["deviceTypeId"].ToString() + "','" +
                                    dtAPIDevice.Rows[i]["grssi"].ToString() + "','" +
                                    dtAPIDevice.Rows[i]["msg"].ToString() + "','" +
                                    dtAPIDevice.Rows[i]["name"].ToString() + "','" +
                                    dtAPIDevice.Rows[i]["nrssi"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["data_time"].ToString() + "','','','" +
                                    jaAPIDeviceHis[k]["value12"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value11"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value10"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value9"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value8"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value7"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value6"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value5"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value4"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value3"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value2"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value1"].ToString() + "','" +
                                    jaAPIDeviceHis[k]["value0"].ToString() + "'";
                            SQLHelper.ExecuteSql(iSql);
                        }
                    }

                }
      
            }
            catch (Exception ex)
            {
                Logger.Instance.WriteException(ex);
            }
        }

 
        public static void InsertAPIDevicev5(JObject strDevice, string locationid)
        {


            JArray jaAPIDevice = (JArray)strDevice["data"];

            for (int i = 0; i < jaAPIDevice.Count; i++)
            {
                JObject jadeviceData = (JObject)jaAPIDevice[i];//["deviceData"];

                JObject jadeviceDataData = (JObject)jaAPIDevice[i]["data"];
                if (!(jadeviceDataData is null))
                {


                    string iSql = "INSERT INTO [dbo].[TEMP_SHILIAN_DEVICE_V5_MAIN]([buildingid],[deviceId],[deviceTypeName],[deviceTypeId],[time],[dataTag],[name],[nrssi],[grssi])";
                    iSql = iSql + "Select '" + jadeviceData["building_id"].ToString() + "','" +
                            jadeviceData["device_id"].ToString() + "','" +
                            jaAPIDevice[i]["device_type_name"].ToString() + "','" +
                            jaAPIDevice[i]["device_type_id"].ToString() + "','" +
                            jadeviceDataData["time"].ToString() + "','" +
                            jadeviceDataData["dataTag"].ToString() + "','" +
                            jaAPIDevice[i]["name"].ToString() + "','" +
                            jadeviceDataData["nrssi"].ToString() + "','" +
                            jadeviceDataData["grssi"].ToString() + "' ";

                    SQLHelper.ExecuteSql(iSql);

                    JArray jaAPIvalueList = (JArray)jaAPIDevice[i]["data"]["valueList"];

                    for (int j = 0; j < jaAPIvalueList.Count; j++)
                    {
                        JObject javalueListData = (JObject)jaAPIvalueList[j];
                        iSql = "INSERT INTO [dbo].[TEMP_SHILIAN_DEVICE_V5_DETAIL]([buildingid],[deviceId],[time],[idx],[valuex],[name],[Value],[originalValue])";
                        iSql = iSql + "Select '" + jadeviceData["building_id"].ToString() + "','" +
                                jadeviceData["device_id"].ToString() + "','" +
                                jadeviceDataData["time"].ToString() + "','" +
                                javalueListData["idx"].ToString() + "','" +
                                javalueListData["valuex"].ToString() + "','" +
                                javalueListData["name"].ToString() + "','" +
                                javalueListData["value"].ToString() + "','" +
                                javalueListData["originalValue"].ToString() + "'";
                        SQLHelper.ExecuteSql(iSql);
                    }
                }
                else
                {
                    string a = "1";
                }

            }
        }

        public static string HttpGetLocation(string url, string apiKey)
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
                retStr = reader.ReadToEnd();
            }

            //DBLog("location", retStr);
            return retStr;
        }
        public static string HttpGetLocationV5(string url, string apiKey)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url + "?api_key=" + apiKey);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            //request.Headers.Add("api_key", apiKey);
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                retStr = reader.ReadToEnd();
            }

            DBLog("location", retStr);
            return retStr;
        }

        public static void DBLog(String type, String content)
        {
            string sql = "INSERT INTO Yuanyi.[dbo].[CALLWEBAPI_LOG]([Type],[ResponseString],[Cdt])";
            sql = sql + " Select '" + type + "','" + content + "', getdate()";
            SQLHelper.ExecuteSql(sql);

        }

        public static string HttpGetDevice(string url, string apiKey, string id)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url + id);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.Headers.Add("apiKey", apiKey);
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                retStr = reader.ReadToEnd();
            }

            //DBLog("device", retStr);
            return retStr;
        }

        public static string HttpGetDeviceHistory(string url, string apiKey, string id,string QueryDeviceid, string strBegin, String strEnd)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url + id+"/" + QueryDeviceid + "/" + strBegin + "/" + strEnd);
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.Headers.Add("apiKey", apiKey);
            request.ContentType = "application/json";

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                retStr = reader.ReadToEnd();
            }

            //DBLog("device", retStr);
            return retStr;
        }


        public static string HttpGetDevicev5History(string url, string apiKey, string id, string QueryDeviceid, string strBegin, String strEnd)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            url = url + "?api_key=" + apiKey + "&building_id=" + id + "&device_id=" + QueryDeviceid + "&start=" + strBegin + "&end=" + strEnd;
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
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
        public static string HttpGetDevicev5(string url, string apiKey, string id)
        {
            //ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
            string retStr = "";
            url = url + "?api_key=" + apiKey + "&building_id=" + id;
            Encoding encoding = Encoding.UTF8;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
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

        private void timer2_Tick(object sender, EventArgs e)
        {
            cboVersion.Text = "4";

        }

        private void button4_Click(object sender, EventArgs e)
        {
            String fileName = DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xls";


            string sql = @"select A.ID,A.NAME,C.NAME,C.VALUE,C.createdate from devices a  inner join(select deviceid, max(heartid) as heartid from[dbo].KUAIGE_4_DIANBiao_Detail a
where  createdate < '" + dateTimePicker1.Value + @"'
and deviceid in (3674, 3693)
group by a.deviceid
)b on  a.id = b.deviceid
inner join KUAIGE_4_DIANBiao_Detail c on b.heartid = c.heartid
where a.id in (3674, 3693)

UNION
select A.ID,A.NAME,C.NAME,C.VALUE,C.createdate from devices a  inner join(select deviceid, max(heartid) as heartid from[dbo].KUAIGE_5_LiuLiangJi_Detail a
where  createdate < '" + dateTimePicker1.Value + @"'
and deviceid in (3751, 3752)
group by a.deviceid
)b on  a.id = b.deviceid
inner join KUAIGE_5_LiuLiangJi_Detail c on b.heartid = c.heartid
where a.id in (3751, 3752)";
//            string sql = "select id,code,name,dbo.[GetAppData](id,typeid,'"+ dateTimePicker1.Value+ "') as Result from DEVICES where CODE in ";
//            sql = sql + @"
//(
//'ELP31338CDE',
//'ELP3133893B',
//'ELP31338C9F',
//'ELP31339150',
//'ELP31338CB5',
//'ELP313388BE',
//'ELP31338817',
//'ELP3133882C',
//'ELP3133882F',
//'END32473E50_modbus_01_1',
//'END32473E50_modbus_01_1',
//'ELP31338819',
//'ELP31339004',
//'ELP3133901E',
//'ELP3133901E',
//'ELP31338803',
//'END32476C6C_modbus_01_1',
//'END32476C6C_modbus_02_2',
//'END32476C6C_modbus_03_3',
//'END3247046D_modbus_01_1',
//'END32475D1D_modbus_01_1',
//'END3247666C_modbus_01_1',
//'END32473350_modbus_01_1',
//'END32475E1D_modbus_01_1',
//'END3247056D_modbus_01_1',
//'END32473E50_modbus_01_1',
//'ELP31338824',
//'ELP31338801',
//'ELP3133922F',
//'ELP3133882F',
//'ELP3133886C',
//'ELP3133885E',
//'ELP31338806'
//)";


            //if (dtQueryResult is null)
            //{
                DataTable dtQueryResult = SQLHelper.Query(sql).Tables[0];
                ExportDataToExcel(dtQueryResult, fileName);

            //}
            //else
            //{
            //    ExportDataToExcel(dtQueryResult, fileName);
            //}
        }




        public void ExportDataToExcel(DataTable TableName, string FileName)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            //设置文件标题
            saveFileDialog.Title = "导出Excel文件";
            //设置文件类型
            saveFileDialog.Filter = "Excel 工作簿(*.xlsx)|*.xlsx|Excel 97-2003 工作簿(*.xls)|*.xls";
            //设置默认文件类型显示顺序  
            saveFileDialog.FilterIndex = 1;
            //是否自动在文件名中添加扩展名
            saveFileDialog.AddExtension = true;
            //是否记忆上次打开的目录
            saveFileDialog.RestoreDirectory = true;
            //设置默认文件名
            saveFileDialog.FileName = FileName;
            //按下确定选择的按钮  
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                //获得文件路径 
                string localFilePath = saveFileDialog.FileName.ToString();

                //数据初始化
                int TotalCount;     //总行数
                int RowRead = 0;    //已读行数
                int Percent = 0;    //百分比

                TotalCount = TableName.Rows.Count;
                lblStatus.Text = "共有" + TotalCount + "条数据";
                lblStatus.Visible = true;
                barStatus.Visible = true;

                //NPOI
                IWorkbook workbook;
                string FileExt = Path.GetExtension(localFilePath).ToLower();
                if (FileExt == ".xlsx")
                {
                    workbook = new XSSFWorkbook();
                }
                else if (FileExt == ".xls")
                {
                    workbook = new HSSFWorkbook();
                }
                else
                {
                    workbook = null;
                }
                if (workbook == null)
                {
                    return;
                }
                ISheet sheet = string.IsNullOrEmpty(FileName) ? workbook.CreateSheet("Sheet1") : workbook.CreateSheet(FileName);


                //秒钟
                Stopwatch timer = new Stopwatch();
                timer.Start();

                try
                {
                    //读取标题  
                    IRow rowHeader = sheet.CreateRow(0);
                    for (int i = 0; i < TableName.Columns.Count; i++)
                    {
                        ICell cell = rowHeader.CreateCell(i);
                        cell.SetCellValue(TableName.Columns[i].ColumnName);
                    }

                    //读取数据  
                    for (int i = 0; i < TableName.Rows.Count; i++)
                    {
                        IRow rowData = sheet.CreateRow(i + 1);
                        for (int j = 0; j < TableName.Columns.Count; j++)
                        {
                            ICell cell = rowData.CreateCell(j);
                            cell.SetCellValue(TableName.Rows[i][j].ToString());
                        }
                        //状态栏显示
                        RowRead++;
                        Percent = (int)(100 * RowRead / TotalCount);
                        barStatus.Maximum = TotalCount;
                        barStatus.Value = RowRead;
                        lblStatus.Text = "共有" + TotalCount + "条数据，已读取" + Percent.ToString() + "%的数据。";
                        Application.DoEvents();
                    }

                    //状态栏更改
                    lblStatus.Text = "正在生成Excel...";
                    Application.DoEvents();

                    //转为字节数组  
                    MemoryStream stream = new MemoryStream();
                    workbook.Write(stream);
                    var buf = stream.ToArray();

                    //保存为Excel文件  
                    using (FileStream fs = new FileStream(localFilePath, FileMode.Create, FileAccess.Write))
                    {
                        fs.Write(buf, 0, buf.Length);
                        fs.Flush();
                        fs.Close();
                    }

                    //状态栏更改
                    lblStatus.Text = "生成Excel成功，共耗时" + timer.ElapsedMilliseconds + "毫秒。";
                    Application.DoEvents();

                    //关闭秒钟
                    timer.Reset();
                    timer.Stop();

                    //成功提示
                    if (MessageBox.Show("导出成功，是否立即打开？", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start(localFilePath);
                    }

                    //赋初始值
                    lblStatus.Visible = false;
                    barStatus.Visible = false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    //关闭秒钟
                    timer.Reset();
                    timer.Stop();
                    //赋初始值
                    lblStatus.Visible = false;
                    barStatus.Visible = false;
                }
            }
        }


    }
}