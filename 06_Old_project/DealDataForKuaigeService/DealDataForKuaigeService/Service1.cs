using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace DealDataForKuaigeService
{
    public partial class Service1 : ServiceBase
    {
        public Service1()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            DoIt();
        }

        protected override void OnStop()
        {
        }


        private  void DoIt()
        {
            
            while (true)
            {
                Boolean bChange = false;


                try
                {
                    // DateTime now = DateTime.Now;
                    // Logger.Instance.WriteLog("Begin" + j.ToString()+" " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                    //// DataTable table = DbHelperSQL.Query("select * from nodes where len(code)=11 and source='有源'     ").Tables[0];
                    // Logger.Instance.WriteLog("Nodes" + j.ToString()+" " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                    //for (int i = 0; i < table.Rows.Count; i++)
                    //{
                    //
                    //select* from[dbo].[Api_Heartbeat] where ndsn = '" + table.Rows[i]["Code"].ToString() + "' and dealed = 0 order by id
                    // StringBuilder sqlB = new StringBuilder();

                    DataTable table2 = DbHelperSQL.Query(@"
select   a.id as Nodeid, b.* from nodes a inner join Api_Heartbeat b on a.code = b.ndsn where len(code)=11 and source='有源'
and B.DEALED=0
order by a.code,b.id    ").Tables[0];
                    DataTable dt = DbHelperSQL.Query("select * from DeviceModel_Mapping2 ").Tables[0];

                    DataTable devices = DbHelperSQL.Query("select * from devices  order by code").Tables[0];
                    //Logger.Instance.WriteLog("Heartbeat" + " " + table2.Rows.Count, LogType.Information, null);
                    //if (table.Rows[i]["Source"].ToString() == "有源")
                    //{
                    //using (SqlConnection connection = new SqlConnection(connectionString))
                    {


                        Parallel.For(0, table2.Rows.Count, j =>
                        {
                            try
                            {

                                DataRow[] table3 = devices.Select("nodeid=" + table2.Rows[j]["Nodeid"].ToString());//DbHelperSQL.Query("select * from devices where nodeid=" + table2.Rows[j]["Nodeid"].ToString() + " order by code").Tables[0];


                                for (int k = 0; k < table3.Length; k++)
                                {
                                    string str;
                                    int num19;
                                    double num22;

                                    if (table3[k]["typeid"].ToString() == "0")
                                    {
                                        //Logger.Instance.WriteLog("0B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);

                                        string str2 = table3[k]["Code"].ToString().Trim();
                                        string[] textArray1 = new string[] { "select* from[dbo].[NodeItemValues] where nodeid =", table2.Rows[j]["Nodeid"].ToString(), " and Name='模拟量", str2.Substring(str2.Length - 1, 1), "'" };
                                        DataTable table5 = DbHelperSQL.Query(string.Concat(textArray1)).Tables[0];
                                        if (table5.Rows.Count > 0)
                                        {
                                            double num4 = double.Parse(table2.Rows[j]["An" + str2.Substring(str2.Length - 1, 1)].ToString());
                                            double num5 = double.Parse(table5.Rows[0]["upper"].ToString());
                                            double num6 = double.Parse(table5.Rows[0]["Lower"].ToString());
                                            double num7 = double.Parse(table5.Rows[0]["RangeMin"].ToString());
                                            double num8 = double.Parse(table5.Rows[0]["RangeMax"].ToString());
                                            double num9 = double.Parse(table5.Rows[0]["MC"].ToString());
                                            double num10 = num4 / 1000.0;
                                            double num11 = ((((num8 - num7) * (num10 - num6)) / (num5 - num6)) + num7) * num9;
                                            //double num12 = 0.85;
                                            //double num13 = ((((num11 * num9) * 1.732) * 380.0) * num12) / 1000.0;
                                            str = " INSERT INTO [dbo].[KUAIGE_0_WENDU]([deviceId],[CreateDate],[temperature],[ShowData],[cdt],[heartid])";
                                            str = str + " Select " + table3[k]["id"].ToString() + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'" + "," + num11.ToString("0.##") + ",'温度:" + num11.ToString("0.##") + "℃', getdate(), '" + table2.Rows[j]["id"].ToString() + "';";

                                            DbHelperSQL.ExecuteSql(str + " Update devices set LastDataDate='" + table2.Rows[j]["CreateDate"].ToString() + "',LastData='温度:" + num11.ToString("0.##") + "℃' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        //Logger.Instance.WriteLog("0E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }

                                    if (table3[k]["typeid"].ToString() == "3")
                                    {
                                        //  Logger.Instance.WriteLog("3B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        string str2 = table3[k]["Code"].ToString().Trim();
                                        string[] textArray1 = new string[] { "select* from[dbo].[NodeItemValues] where nodeid =", table2.Rows[j]["Nodeid"].ToString(), " and Name='模拟量", str2.Substring(str2.Length - 1, 1), "'" };
                                        DataTable table5 = DbHelperSQL.Query(string.Concat(textArray1)).Tables[0];
                                        if (table5.Rows.Count > 0)
                                        {
                                            double num4 = double.Parse(table2.Rows[j]["An" + str2.Substring(str2.Length - 1, 1)].ToString());
                                            double num5 = double.Parse(table5.Rows[0]["upper"].ToString());
                                            double num6 = double.Parse(table5.Rows[0]["Lower"].ToString());
                                            double num7 = double.Parse(table5.Rows[0]["RangeMin"].ToString());
                                            double num8 = double.Parse(table5.Rows[0]["RangeMax"].ToString());
                                            double num9 = double.Parse(table5.Rows[0]["MC"].ToString());
                                            double num10 = num4 / 1000.0;
                                            double num11 = ((((num8 - num7) * (num10 - num6)) / (num5 - num6)) + num7) * num9;
                                            double num12 = 0.85;
                                            double num13 = ((((num11 * num9) * 1.732) * 380.0) * num12) / 1000.0;
                                            str = " INSERT INTO [dbo].[KUAIGE_3_DIANLIU_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                            str = ((((((((((((((str + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '电流'") + ", '" + num11.ToString("0.##") + "A'") + ", '电流:" + num11.ToString("0.##") + "A'") + ", '" + num4.ToString() + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';") + " INSERT INTO [dbo].[KUAIGE_3_DIANLIU_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '功率'") + ", '" + num13.ToString("0.##") + "KW'") + ", '功率:" + num13.ToString("0.##") + "KW'") + ", '" + num4.ToString() + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';";
                                            DbHelperSQL.ExecuteSql(str + " Update devices set LastDataDate='" + table2.Rows[j]["CreateDate"].ToString() + "',LastData= '电流:" + num11.ToString("0.##") + "A;功率:" + num13.ToString("0.##") + "KW' WHERE ID=" + table3[k]["id"].ToString());
                                        }
                                        //  Logger.Instance.WriteLog("3E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }

                                    if (table3[k]["typeid"].ToString() == "11")
                                    {
                                        // Logger.Instance.WriteLog("11B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        string str2 = table3[k]["Code"].ToString().Trim();
                                        string[] textArray1 = new string[] { "select* from[dbo].[NodeItemValues] where nodeid =", table2.Rows[j]["Nodeid"].ToString(), " and Name='模拟量", str2.Substring(str2.Length - 1, 1), "'" };
                                        DataTable table5 = DbHelperSQL.Query(string.Concat(textArray1)).Tables[0];
                                        if (table5.Rows.Count > 0)
                                        {
                                            double num4 = double.Parse(table2.Rows[j]["An" + str2.Substring(str2.Length - 1, 1)].ToString());
                                            double num5 = double.Parse(table5.Rows[0]["upper"].ToString());
                                            double num6 = double.Parse(table5.Rows[0]["Lower"].ToString());
                                            double num7 = double.Parse(table5.Rows[0]["RangeMin"].ToString());
                                            double num8 = double.Parse(table5.Rows[0]["RangeMax"].ToString());
                                            double num9 = double.Parse(table5.Rows[0]["MC"].ToString());
                                            double num10 = num4 / 1000.0;
                                            double num11 = ((((num8 - num7) * (num10 - num6)) / (num5 - num6)) + num7) * num9;
                                            //double num12 = 0.85;
                                            //double num13 = ((((num11 * num9) * 1.732) * 380.0) * num12) / 1000.0;
                                            str = " INSERT INTO [dbo].KUAIGE_11_Detail([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)";
                                            str = str + " Select " + table3[k]["id"].ToString() + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'" + ", '液位'" + ", '" + num11.ToString("0.##") + "m','液位:" + num11.ToString("0.##") + "m', '" + num4.ToString() + "', '" + table2.Rows[j]["id"].ToString() + "';";

                                            DbHelperSQL.ExecuteSql(str + " Update devices set LastDataDate='" + table2.Rows[j]["CreateDate"].ToString() + "',LastData='液位:" + num11.ToString("0.##") + "m' WHERE ID=" + table3[k]["id"].ToString());
                                        }
                                    }
                                    if (table3[k]["typeid"].ToString() == "4")
                                    {
                                        DataTable table6 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table7 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        String strShowData = "";
                                        String strLastDate = "";
                                        string str3 = table3[k]["Code"].ToString().Trim();
                                        int num14 = int.Parse(str3.Substring(str3.Length - 1, 1));
                                        Dictionary<string, string> dictionary = new Dictionary<string, string>();
                                        int num15 = 0;
                                        for (int m = 0; m < table6.Rows.Count; m++)
                                        {
                                            if ((num14 - 1) > m)
                                            {
                                                char[] chArray1 = new char[] { ',' };
                                                num15 += table6.Rows[m]["formwork"].ToString().Split(chArray1).Count<string>();
                                            }
                                        }
                                        char[] separator = new char[] { ',' };
                                        int num16 = table6.Rows[num14 - 1]["formwork"].ToString().Split(separator).Count<string>();
                                        List<string> list = new List<string>();
                                        for (int n = num15; n < (num15 + num16); n++)
                                        {
                                            num19 = n + 1;
                                            list.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag5 = true;
                                        foreach (string str4 in list)
                                        {
                                            if (str4.Length < 10)
                                            {
                                                flag5 = false;
                                            }
                                        }
                                        if (flag5)
                                        {
                                            List<double> list2 = new List<double>();
                                            for (int num20 = 0; num20 < list.Count; num20++)
                                            {
                                                list2.Add((double)HextoInt(list[num20]));
                                            }
                                            DataTable table8 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num21 = 0; num21 < table8.Rows.Count; num21++)
                                            {
                                                if (table8.Rows[num21]["Crule"].ToString() != "")
                                                {
                                                    num22 = list2[num21];
                                                    list2[num21] = double.Parse(
                                                        new DataTable().Compute(num22.ToString() + table8.Rows[num21]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list2[num21];
                                                dictionary.Add(table8.Rows[num21]["Remark"].ToString(), num22.ToString());
                                            }
                                            List<string> list3 = new List<string>();
                                            string str6 = "";
                                            foreach (string str7 in list)
                                            {
                                                str6 = str6 + str7 + ":";
                                            }
                                            for (int num23 = 0; num23 < table7.Rows.Count; num23++)
                                            {
                                                if (table7.Rows[num23]["isCalculate"].ToString() == "1")
                                                {
                                                    string expression = DbHelperSQL.Query(" Select dbo.GetFormat(" + table7.Rows[num23]["id"].ToString() + ")").Tables[0].Rows[0][0].ToString();
                                                    foreach (KeyValuePair<string, string> pair in dictionary)
                                                    {
                                                        expression = expression.Replace(pair.Key, pair.Value);
                                                    }
                                                    list3.Add(new DataTable().Compute(expression, "").ToString());
                                                }
                                                else
                                                {
                                                    list3.Add(dictionary[table7.Rows[num23]["formwoksid"].ToString()].ToString());
                                                }
                                                str = "";
                                                str = (((str + " INSERT INTO [dbo].[KUAIGE_4_DIANBiao_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table7.Rows[num23]["ValueName"].ToString() + "'";
                                                string[] textArray3 = new string[] { str, ", '", getString(list3[num23], int.Parse(table7.Rows[num23]["Digits"].ToString())), table7.Rows[num23]["Unit"].ToString(), "'" };
                                                str = string.Concat(textArray3);
                                                DbHelperSQL.ExecuteSql(((str + ", '" + table7.Rows[num23]["ValueName"].ToString() + ":" + getString(list3[num23], int.Parse(table7.Rows[num23]["Digits"].ToString())) + table7.Rows[num23]["Unit"].ToString() + "'") + ", '" + str6 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                strShowData = strShowData + table7.Rows[num23]["ValueName"].ToString() + ":" + getString(list3[num23], int.Parse(table7.Rows[num23]["Digits"].ToString())) + table7.Rows[num23]["Unit"].ToString() + ";";

                                            }

                                            DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        //  Logger.Instance.WriteLog("11E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "8")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        //Logger.Instance.WriteLog("8B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table9 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table10 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str9 = table3[k]["Code"].ToString().Trim();
                                        int num24 = int.Parse(str9.Substring(str9.Length - 1, 1));
                                        Dictionary<string, string> dictionary2 = new Dictionary<string, string>();
                                        int num25 = 0;
                                        for (int num27 = 0; num27 < table9.Rows.Count; num27++)
                                        {
                                            if ((num24 - 1) > num27)
                                            {
                                                char[] chArray3 = new char[] { ',' };
                                                num25 += table9.Rows[num27]["formwork"].ToString().Split(chArray3).Count<string>();
                                            }
                                        }
                                        char[] chArray4 = new char[] { ',' };
                                        int num26 = table9.Rows[num24 - 1]["formwork"].ToString().Split(chArray4).Count<string>();
                                        List<string> list4 = new List<string>();
                                        for (int num28 = num25; num28 < (num25 + num26); num28++)
                                        {
                                            num19 = num28 + 1;
                                            list4.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag17 = true;
                                        foreach (string str10 in list4)
                                        {
                                            if (str10.Length < 10)
                                            {
                                                flag17 = false;
                                            }
                                        }
                                        if (flag17)
                                        {
                                            List<double> list5 = new List<double>();
                                            //for (int num29 = 0; num29 < list4.Count; num29++)
                                            //{
                                            //    list5.Add((double)HextoInt(list4[num29]));
                                            //}
                                            DataTable table11 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num30 = 0; num30 < table11.Rows.Count; num30++)
                                            {
                                                list5.Add((double)HextoInt(list4[num30], table11.Rows[num30]["ControlType"].ToString()));

                                                if (table11.Rows[num30]["Crule"].ToString() != "")
                                                {
                                                    num22 = list5[num30];
                                                    list5[num30] = double.Parse(new DataTable().Compute(num22.ToString() + table11.Rows[num30]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list5[num30];
                                                dictionary2.Add(table11.Rows[num30]["id"].ToString(), num22.ToString());
                                                num22 = list5[num30];
                                                dictionary2.Add(table11.Rows[num30]["Remark"].ToString(), num22.ToString());
                                            }
                                            string str11 = "";
                                            string str12 = "";
                                            foreach (string str13 in list4)
                                            {
                                                str11 = str11 + str13 + ":";
                                            }
                                            str = "";
                                            for (int num31 = 0; num31 < table10.Rows.Count; num31++)
                                            {
                                                if (table10.Rows[num31]["isCalculate"].ToString() == "0")
                                                {
                                                    str12 = dictionary2[table10.Rows[num31]["formwoksid"].ToString()].ToString();

                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_8_LENJI_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table10.Rows[num31]["ValueName"].ToString() + "'";
                                                    string[] textArray5 = new string[] { str, ", '", getString(str12, int.Parse(table10.Rows[num31]["Digits"].ToString())), table10.Rows[num31]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray5);
                                                    str = ((str + ", '" + table10.Rows[num31]["ValueName"].ToString() + ":" + ValueMapping(getString(str12, int.Parse(table10.Rows[num31]["Digits"].ToString())), dt, table10.Rows[num31]["id"].ToString()) + table10.Rows[num31]["Unit"].ToString() + "'") + ", '" + str11 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';";
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table10.Rows[num31]["ValueName"].ToString() + ":" + ValueMapping(getString(str12, int.Parse(table10.Rows[num31]["Digits"].ToString())), dt, table10.Rows[num31]["id"].ToString()) + table10.Rows[num31]["Unit"].ToString() + ";";

                                                }
                                            }
                                            str = str + "; Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString();
                                            DbHelperSQL.ExecuteSql(str);
                                        }
                                        //Logger.Instance.WriteLog("8E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "7")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        // Logger.Instance.WriteLog("7B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table12 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table13 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str14 = table3[k]["Code"].ToString().Trim();
                                        int num32 = int.Parse(str14.Substring(str14.Length - 1, 1));
                                        Dictionary<string, string> dictionary3 = new Dictionary<string, string>();
                                        int num33 = 0;
                                        for (int num35 = 0; num35 < table12.Rows.Count; num35++)
                                        {
                                            if ((num32 - 1) > num35)
                                            {
                                                char[] chArray5 = new char[] { ',' };
                                                num33 += table12.Rows[num35]["formwork"].ToString().Split(chArray5).Count<string>();
                                            }
                                        }
                                        char[] chArray6 = new char[] { ',' };
                                        int num34 = table12.Rows[num32 - 1]["formwork"].ToString().Split(chArray6).Count<string>();
                                        List<string> list6 = new List<string>();
                                        for (int num36 = num33; num36 < (num33 + num34); num36++)
                                        {
                                            num19 = num36 + 1;
                                            list6.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag29 = true;
                                        foreach (string str15 in list6)
                                        {
                                            if (str15.Length < 10)
                                            {
                                                flag29 = false;
                                            }
                                        }
                                        if (flag29)
                                        {
                                            List<double> list7 = new List<double>();
                                            //for (int num37 = 0; num37 < list6.Count; num37++)
                                            //{
                                            //    list7.Add((double)HextoInt(list6[num37]));
                                            //}
                                            DataTable table14 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num38 = 0; num38 < table14.Rows.Count; num38++)
                                            {
                                                list7.Add((double)HextoInt(list6[num38], table14.Rows[num38]["ControlType"].ToString()));
                                                if (table14.Rows[num38]["Crule"].ToString() != "")
                                                {
                                                    num22 = list7[num38];
                                                    list7[num38] = double.Parse(new DataTable().Compute(num22.ToString() + table14.Rows[num38]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list7[num38];
                                                dictionary3.Add(table14.Rows[num38]["id"].ToString(), num22.ToString());
                                                num22 = list7[num38];
                                                dictionary3.Add(table14.Rows[num38]["Remark"].ToString(), num22.ToString());
                                            }
                                            string str16 = "";
                                            string str17 = "";
                                            foreach (string str18 in list6)
                                            {
                                                str16 = str16 + str18 + ":";
                                            }
                                            for (int num39 = 0; num39 < table13.Rows.Count; num39++)
                                            {
                                                if (table13.Rows[num39]["isCalculate"].ToString() == "0")
                                                {
                                                    str17 = dictionary3[table13.Rows[num39]["formwoksid"].ToString()].ToString();
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_7_BIANPINGQI_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table13.Rows[num39]["ValueName"].ToString() + "'";
                                                    string[] textArray7 = new string[] { str, ", '", getString(str17, int.Parse(table13.Rows[num39]["Digits"].ToString())), table13.Rows[num39]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray7);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table13.Rows[num39]["ValueName"].ToString() + ":" + ValueMapping(getString(str17, int.Parse(table13.Rows[num39]["Digits"].ToString())), dt, table13.Rows[num39]["id"].ToString()) + table13.Rows[num39]["Unit"].ToString() + "'") + ", '" + str16 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table13.Rows[num39]["ValueName"].ToString() + ":" + ValueMapping(getString(str17, int.Parse(table13.Rows[num39]["Digits"].ToString())), dt, table13.Rows[num39]["id"].ToString()) + table13.Rows[num39]["Unit"].ToString() + ";";

                                                }
                                            }
                                            DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        //Logger.Instance.WriteLog("8E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "5")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        //Logger.Instance.WriteLog("5B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table15 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table16 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str19 = table3[k]["Code"].ToString().Trim();
                                        int num40 = int.Parse(str19.Substring(str19.Length - 1, 1));
                                        Dictionary<string, string> dictionary4 = new Dictionary<string, string>();
                                        int num41 = 0;
                                        for (int num43 = 0; num43 < table15.Rows.Count; num43++)
                                        {
                                            if ((num40 - 1) > num43)
                                            {
                                                char[] chArray7 = new char[] { ',' };
                                                num41 += table15.Rows[num43]["formwork"].ToString().Split(chArray7).Count<string>();
                                            }
                                        }
                                        char[] chArray8 = new char[] { ',' };
                                        int num42 = table15.Rows[num40 - 1]["formwork"].ToString().Split(chArray8).Count<string>();
                                        List<string> list8 = new List<string>();
                                        for (int num44 = num41; num44 < (num41 + num42); num44++)
                                        {
                                            num19 = num44 + 1;
                                            list8.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag41 = true;
                                        foreach (string str20 in list8)
                                        {
                                            if (str20.Length < 10)
                                            {
                                                flag41 = false;
                                            }
                                        }
                                        if (flag41)
                                        {
                                            List<double> list9 = new List<double>();
                                            DataTable table17 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num45 = 0; num45 < table17.Rows.Count; num45++)
                                            {
                                                list9.Add((double)HextoInt(list8[num45], table17.Rows[num45]["ControlType"].ToString()));
                                                if (table17.Rows[num45]["Crule"].ToString() != "")
                                                {
                                                    num22 = list9[num45];
                                                    list9[num45] = double.Parse(new DataTable().Compute(num22.ToString() + table17.Rows[num45]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list9[num45];
                                                dictionary4.Add(table17.Rows[num45]["id"].ToString(), num22.ToString());
                                                num22 = list9[num45];
                                                dictionary4.Add(table17.Rows[num45]["Remark"].ToString(), num22.ToString());
                                            }
                                            string str21 = "";
                                            string str22 = "";
                                            foreach (string str23 in list8)
                                            {
                                                str21 = str21 + str23 + ":";
                                            }
                                            for (int num46 = 0; num46 < table16.Rows.Count; num46++)
                                            {
                                                if (table16.Rows[num46]["isCalculate"].ToString() == "0")
                                                {
                                                    str22 = dictionary4[table16.Rows[num46]["formwoksid"].ToString()].ToString();
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_5_LiuLiangJi_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table16.Rows[num46]["ValueName"].ToString() + "'";
                                                    string[] textArray9 = new string[] { str, ", '", getString(str22, int.Parse(table16.Rows[num46]["Digits"].ToString())), table16.Rows[num46]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray9);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table16.Rows[num46]["ValueName"].ToString() + ":" + ValueMapping(getString(str22, int.Parse(table16.Rows[num46]["Digits"].ToString())), dt, table16.Rows[num46]["id"].ToString()) + table16.Rows[num46]["Unit"].ToString() + "'") + ", '" + str21 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table16.Rows[num46]["ValueName"].ToString() + ":" + ValueMapping(getString(str22, int.Parse(table16.Rows[num46]["Digits"].ToString())), dt, table16.Rows[num46]["id"].ToString()) + table16.Rows[num46]["Unit"].ToString() + ";";

                                                }
                                                else
                                                {
                                                    List<string> list10 = new List<string>();
                                                    string str24 = DbHelperSQL.Query(" Select dbo.GetFormat(" + table16.Rows[num46]["id"].ToString() + ")").Tables[0].Rows[0][0].ToString();
                                                    foreach (KeyValuePair<string, string> pair2 in dictionary4)
                                                    {
                                                        str24 = str24.Replace(pair2.Key, pair2.Value);
                                                    }
                                                    list10.Add(new DataTable().Compute(str24, "").ToString());
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_5_LiuLiangJi_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table16.Rows[num46]["ValueName"].ToString() + "'";
                                                    string[] textArray11 = new string[] { str, ", '", getString(list10[0], int.Parse(table16.Rows[num46]["Digits"].ToString())), table16.Rows[num46]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray11);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table16.Rows[num46]["ValueName"].ToString() + ":" + getString(list10[0], int.Parse(table16.Rows[num46]["Digits"].ToString())) + table16.Rows[num46]["Unit"].ToString() + "'") + ", '" + str21 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table16.Rows[num46]["ValueName"].ToString() + ":" + getString(list10[0], int.Parse(table16.Rows[num46]["Digits"].ToString())) + table16.Rows[num46]["Unit"].ToString() + ";";

                                                }
                                            }
                                            DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        // Logger.Instance.WriteLog("5E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "6")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";

                                        //Logger.Instance.WriteLog("6B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table18 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table19 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str25 = table3[k]["Code"].ToString().Trim();
                                        int num47 = int.Parse(str25.Substring(str25.Length - 1, 1));
                                        Dictionary<string, string> dictionary5 = new Dictionary<string, string>();
                                        int num48 = 0;
                                        for (int num50 = 0; num50 < table18.Rows.Count; num50++)
                                        {
                                            if ((num47 - 1) > num50)
                                            {
                                                char[] chArray9 = new char[] { ',' };
                                                num48 += table18.Rows[num50]["formwork"].ToString().Split(chArray9).Count<string>();
                                            }
                                        }
                                        char[] chArray10 = new char[] { ',' };
                                        int num49 = table18.Rows[num47 - 1]["formwork"].ToString().Split(chArray10).Count<string>();
                                        List<string> list11 = new List<string>();
                                        for (int num51 = num48; num51 < (num48 + num49); num51++)
                                        {
                                            num19 = num51 + 1;
                                            list11.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag52 = true;
                                        foreach (string str26 in list11)
                                        {
                                            if (str26.Length < 10)
                                            {
                                                flag52 = false;
                                            }
                                        }
                                        if (flag52)
                                        {
                                            List<double> list12 = new List<double>();
                                            DataTable table20 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num52 = 0; num52 < table20.Rows.Count; num52++)
                                            {
                                                list12.Add((double)HextoInt(list11[num52], table20.Rows[num52]["ControlType"].ToString()));
                                                if (table20.Rows[num52]["Crule"].ToString() != "")
                                                {
                                                    num22 = list12[num52];
                                                    list12[num52] = double.Parse(new DataTable().Compute(num22.ToString() + table20.Rows[num52]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list12[num52];
                                                dictionary5.Add(table20.Rows[num52]["id"].ToString(), num22.ToString());
                                                num22 = list12[num52];
                                                dictionary5.Add(table20.Rows[num52]["Remark"].ToString(), num22.ToString());
                                            }
                                            string str27 = "";
                                            string str28 = "";
                                            foreach (string str29 in list11)
                                            {
                                                str27 = str27 + str29 + ":";
                                            }
                                            for (int num53 = 0; num53 < table19.Rows.Count; num53++)
                                            {
                                                if (table19.Rows[num53]["isCalculate"].ToString() == "0")
                                                {
                                                    str28 = dictionary5[table19.Rows[num53]["formwoksid"].ToString()].ToString();
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_6_ReLiangBiao_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table19.Rows[num53]["ValueName"].ToString() + "'";
                                                    string[] textArray13 = new string[] { str, ", '", getString(str28, int.Parse(table19.Rows[num53]["Digits"].ToString())), table19.Rows[num53]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray13);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table19.Rows[num53]["ValueName"].ToString() + ":" + ValueMapping(getString(str28, int.Parse(table19.Rows[num53]["Digits"].ToString())), dt, table19.Rows[num53]["id"].ToString()) + table19.Rows[num53]["Unit"].ToString() + "'") + ", '" + str27 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table19.Rows[num53]["ValueName"].ToString() + ":" + ValueMapping(getString(str28, int.Parse(table19.Rows[num53]["Digits"].ToString())), dt, table19.Rows[num53]["id"].ToString()) + table19.Rows[num53]["Unit"].ToString() + ";";

                                                }
                                                else
                                                {
                                                    List<string> list13 = new List<string>();
                                                    string str30 = DbHelperSQL.Query(" Select dbo.GetFormat(" + table19.Rows[num53]["id"].ToString() + ")").Tables[0].Rows[0][0].ToString();
                                                    foreach (KeyValuePair<string, string> pair3 in dictionary5)
                                                    {
                                                        str30 = str30.Replace(pair3.Key, pair3.Value);
                                                    }
                                                    list13.Add(new DataTable().Compute(str30, "").ToString());
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_6_ReLiangBiao_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table19.Rows[num53]["ValueName"].ToString() + "'";
                                                    string[] textArray15 = new string[] { str, ", '", getString(list13[0], int.Parse(table19.Rows[num53]["Digits"].ToString())), table19.Rows[num53]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray15);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table19.Rows[num53]["ValueName"].ToString() + ":" + getString(list13[0], int.Parse(table19.Rows[num53]["Digits"].ToString())) + table19.Rows[num53]["Unit"].ToString() + "'") + ", '" + str27 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table19.Rows[num53]["ValueName"].ToString() + ":" + getString(list13[0], int.Parse(table19.Rows[num53]["Digits"].ToString())) + table19.Rows[num53]["Unit"].ToString() + ";";

                                                }
                                            }
                                        }
                                        DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        //Logger.Instance.WriteLog("6E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "15")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        //Logger.Instance.WriteLog("15B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table21 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table22 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str31 = table3[k]["Code"].ToString().Trim();
                                        int num54 = int.Parse(str31.Substring(str31.Length - 1, 1));
                                        Dictionary<string, string> dictionary6 = new Dictionary<string, string>();
                                        int num55 = 0;
                                        for (int num57 = 0; num57 < table21.Rows.Count; num57++)
                                        {
                                            if ((num54 - 1) > num57)
                                            {
                                                char[] chArray11 = new char[] { ',' };
                                                num55 += table21.Rows[num57]["formwork"].ToString().Split(chArray11).Count<string>();
                                            }
                                        }
                                        char[] chArray12 = new char[] { ',' };
                                        int num56 = table21.Rows[num54 - 1]["formwork"].ToString().Split(chArray12).Count<string>();
                                        List<string> list14 = new List<string>();
                                        for (int num58 = num55; num58 < (num55 + num56); num58++)
                                        {
                                            num19 = num58 + 1;
                                            list14.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag63 = true;
                                        foreach (string str32 in list14)
                                        {
                                            if (str32.Length < 10)
                                            {
                                                flag63 = false;
                                            }
                                        }
                                        if (flag63)
                                        {
                                            List<double> list15 = new List<double>();
                                            for (int num59 = 0; num59 < list14.Count; num59++)
                                            {
                                                list15.Add((double)HextoInt(list14[num59]));
                                            }
                                            DataTable table23 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num60 = 0; num60 < table23.Rows.Count; num60++)
                                            {
                                                if (table23.Rows[num60]["Crule"].ToString() != "")
                                                {
                                                    num22 = list15[num60];
                                                    list15[num60] = double.Parse(new DataTable().Compute(num22.ToString() + table23.Rows[num60]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list15[num60];
                                                dictionary6.Add(table23.Rows[num60]["id"].ToString(), num22.ToString());
                                                dictionary6.Add(table23.Rows[num60]["Remark"].ToString(), list15[num60].ToString());
                                            }
                                            string str33 = "";
                                            string str34 = "";
                                            foreach (string str35 in list14)
                                            {
                                                str33 = str33 + str35 + ":";
                                            }
                                            for (int num61 = 0; num61 < table22.Rows.Count; num61++)
                                            {
                                                if (table22.Rows[num61]["isCalculate"].ToString() == "0")
                                                {
                                                    str34 = dictionary6[table22.Rows[num61]["formwoksid"].ToString()].ToString();
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_15_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table22.Rows[num61]["ValueName"].ToString() + "'";
                                                    string[] textArray17 = new string[] { str, ", '", getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), table22.Rows[num61]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray17);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table22.Rows[num61]["ValueName"].ToString() + ":" + ValueMapping(getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), dt, table22.Rows[num61]["id"].ToString()) + table22.Rows[num61]["Unit"].ToString() + "'") + ", '" + str33 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table22.Rows[num61]["ValueName"].ToString() + ":" + ValueMapping(getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), dt, table22.Rows[num61]["id"].ToString()) + table22.Rows[num61]["Unit"].ToString() + ";";

                                                }
                                            }
                                            DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        //Logger.Instance.WriteLog("15E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                    if (table3[k]["typeid"].ToString() == "10")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        //Logger.Instance.WriteLog("10B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table24 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str36 = table3[k]["Code"].ToString().Trim();
                                        int num62 = int.Parse(str36.Substring(str36.Length - 1, 1));
                                        Dictionary<string, string> dictionary7 = new Dictionary<string, string>();
                                        string str37 = "";
                                        string str38 = "";
                                        string str39 = "";
                                        string str40 = "";
                                        if (num62 == 1)
                                        {
                                            str37 = table2.Rows[j]["ad_sw1"].ToString();
                                            str38 = table2.Rows[j]["ad_sw2"].ToString();
                                            str39 = table2.Rows[j]["ad_sw3"].ToString();
                                            str40 = table2.Rows[j]["RELAY1_FB"].ToString();
                                        }
                                        else
                                        {
                                            str37 = table2.Rows[j]["ad_sw4"].ToString();
                                            str38 = table2.Rows[j]["ad_sw5"].ToString();
                                            str39 = table2.Rows[j]["ad_sw6"].ToString();
                                            str40 = table2.Rows[j]["RELAY3_FB"].ToString();
                                        }
                                        string str41 = "";
                                        string[] textArray19 = new string[] { str37, ";", str38, ";", str39, ";", str40 };
                                        str41 = string.Concat(textArray19);
                                        string str42 = "";
                                        DataTable table25 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                        for (int num63 = 0; num63 < table25.Rows.Count; num63++)
                                        {
                                            if (table25.Rows[num63]["Remark"].ToString() == "信号状态")
                                            {
                                                dictionary7.Add(table25.Rows[num63]["Remark"].ToString(), str40);
                                                dictionary7.Add(table25.Rows[num63]["id"].ToString(), str40);
                                            }
                                            else
                                            {
                                                long num64 = ((num62 - 1) * 3) + long.Parse(table25.Rows[num63]["sortid"].ToString().Trim());
                                                dictionary7.Add(table25.Rows[num63]["Remark"].ToString(), table2.Rows[j]["ad_sw" + num64.ToString().Trim()].ToString());
                                                num64 = ((num62 - 1) * 3) + long.Parse(table25.Rows[num63]["sortid"].ToString().Trim());
                                                dictionary7.Add(table25.Rows[num63]["id"].ToString(), table2.Rows[j]["ad_sw" + num64.ToString().Trim()].ToString());
                                            }
                                        }
                                        str = "";
                                        for (int num65 = 0; num65 < table24.Rows.Count; num65++)
                                        {
                                            if (table24.Rows[num65]["isCalculate"].ToString() == "0")
                                            {
                                                str42 = dictionary7[table24.Rows[num65]["formwoksid"].ToString()].ToString();
                                                str = (((str + " INSERT INTO [dbo].[KUAIGE_10_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table24.Rows[num65]["ValueName"].ToString() + "'";
                                                string[] textArray20 = new string[] { str, ", '", getString(str42, int.Parse(table24.Rows[num65]["Digits"].ToString())), table24.Rows[num65]["Unit"].ToString(), "'" };
                                                str = string.Concat(textArray20);
                                                str = ((str + ", '" + table24.Rows[num65]["ValueName"].ToString() + ":" + ValueMapping(getString(str42, int.Parse(table24.Rows[num65]["Digits"].ToString())), dt, table24.Rows[num65]["id"].ToString()) + table24.Rows[num65]["Unit"].ToString() + "'") + ", '" + str41 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';";
                                                strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                strShowData = strShowData + table24.Rows[num65]["ValueName"].ToString() + ":" + ValueMapping(getString(str42, int.Parse(table24.Rows[num65]["Digits"].ToString())), dt, table24.Rows[num65]["id"].ToString()) + table24.Rows[num65]["Unit"].ToString() + ";";

                                            }
                                        }
                                        DbHelperSQL.ExecuteSql(str);
                                        DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());


                                        //Logger.Instance.WriteLog("10E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }

                                    if (table3[k]["typeid"].ToString() == "13")
                                    {
                                        String strShowData = "";
                                        String strLastDate = "";
                                        //Logger.Instance.WriteLog("13B: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                        DataTable table21 = DbHelperSQL.Query("select * from [dbo].[NodeModbus] where nodeid=" + table2.Rows[j]["Nodeid"].ToString()).Tables[0];
                                        DataTable table22 = DbHelperSQL.Query("select * from [dbo].[DeviceModel_Mapping] where modelid = " + table3[k]["Modelid"].ToString()).Tables[0];
                                        string str31 = table3[k]["Code"].ToString().Trim();
                                        int num54 = int.Parse(str31.Substring(str31.Length - 1, 1));
                                        Dictionary<string, string> dictionary6 = new Dictionary<string, string>();
                                        int num55 = 0;
                                        for (int num57 = 0; num57 < table21.Rows.Count; num57++)
                                        {
                                            if ((num54 - 1) > num57)
                                            {
                                                char[] chArray11 = new char[] { ',' };
                                                num55 += table21.Rows[num57]["formwork"].ToString().Split(chArray11).Count<string>();
                                            }
                                        }
                                        char[] chArray12 = new char[] { ',' };
                                        int num56 = table21.Rows[num54 - 1]["formwork"].ToString().Split(chArray12).Count<string>();
                                        List<string> list14 = new List<string>();
                                        for (int num58 = num55; num58 < (num55 + num56); num58++)
                                        {
                                            num19 = num58 + 1;
                                            list14.Add(table2.Rows[j]["mbadd" + num19.ToString()].ToString());
                                        }
                                        bool flag63 = true;
                                        foreach (string str32 in list14)
                                        {
                                            if (str32.Length < 10)
                                            {
                                                flag63 = false;
                                            }
                                        }
                                        if (flag63)
                                        {


                                            List<double> list15 = new List<double>();
                                            //for (int num59 = 0; num59 < list14.Count; num59++)
                                            //{
                                            //    list15.Add((double)HextoInt(list14[num59]));
                                            //}
                                            DataTable table23 = DbHelperSQL.Query("select * from formworks where modelid= " + table3[k]["modelid"].ToString() + " and groupid=1 order by id").Tables[0];
                                            for (int num60 = 0; num60 < table23.Rows.Count; num60++)
                                            {
                                                list15.Add((double)HextoInt(list14[num60], table23.Rows[num60]["ControlType"].ToString()));
                                                if (table23.Rows[num60]["Crule"].ToString() != "")
                                                {
                                                    num22 = list15[num60];
                                                    list15[num60] = double.Parse(new DataTable().Compute(num22.ToString() + table23.Rows[num60]["Crule"].ToString(), null).ToString());
                                                }
                                                num22 = list15[num60];
                                                dictionary6.Add(table23.Rows[num60]["id"].ToString(), num22.ToString());
                                                dictionary6.Add(table23.Rows[num60]["Remark"].ToString(), list15[num60].ToString());
                                            }
                                            string str33 = "";
                                            string str34 = "";
                                            foreach (string str35 in list14)
                                            {
                                                str33 = str33 + str35 + ":";
                                            }
                                            for (int num61 = 0; num61 < table22.Rows.Count; num61++)
                                            {
                                                if (table22.Rows[num61]["isCalculate"].ToString() == "0")
                                                {
                                                    str34 = dictionary6[table22.Rows[num61]["formwoksid"].ToString()].ToString();
                                                    str = "";
                                                    str = (((str + " INSERT INTO [dbo].[KUAIGE_13_Detail]([deviceId],[CreateDate],[name],[Value],[ShowData],[originalValue],heartid)") + " Select " + table3[k]["id"].ToString()) + ", '" + table2.Rows[j]["CreateDate"].ToString() + "'") + ", '" + table22.Rows[num61]["ValueName"].ToString() + "'";
                                                    string[] textArray17 = new string[] { str, ", '", getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), table22.Rows[num61]["Unit"].ToString(), "'" };
                                                    str = string.Concat(textArray17);
                                                    DbHelperSQL.ExecuteSql(((str + ", '" + table22.Rows[num61]["ValueName"].ToString() + ":" + ValueMapping(getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), dt, table22.Rows[num61]["id"].ToString()) + table22.Rows[num61]["Unit"].ToString() + "'") + ", '" + str33 + "'") + ", '" + table2.Rows[j]["id"].ToString() + "';");
                                                    strLastDate = table2.Rows[j]["CreateDate"].ToString();
                                                    strShowData = strShowData + table22.Rows[num61]["ValueName"].ToString() + ":" + ValueMapping(getString(str34, int.Parse(table22.Rows[num61]["Digits"].ToString())), dt, table22.Rows[num61]["id"].ToString()) + table22.Rows[num61]["Unit"].ToString() + ";";

                                                }
                                            }
                                            DbHelperSQL.ExecuteSql(" Update devices set LastDataDate='" + strLastDate + "',LastData= '" + strShowData + "' WHERE ID=" + table3[k]["id"].ToString());

                                        }
                                        //Logger.Instance.WriteLog("13E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                                    }
                                }
                                //DbHelperSQL.ExecuteSql(sqlB.ToString());
                                DbHelperSQL.ExecuteSql("Update Api_Heartbeat set dealed=1 where id= " + table2.Rows[j]["id"].ToString());
                                // Logger.Instance.WriteLog("E: " + j.ToString() + " " + table2.Rows[j]["id"].ToString(), LogType.Information, null);
                            }
                            catch (Exception ex)
                            {
                                Logger.Instance.WriteLog("ERROR: " + j.ToString() + " " + table2.Rows[j]["id"].ToString() + ex.ToString(), LogType.Information, null);
                                DbHelperSQL.ExecuteSql("Update Api_Heartbeat set dealed=3 where id= " + table2.Rows[j]["id"].ToString());
                            }
                        });
                    }
                       

                        //Logger.Instance.WriteLog("End", LogType.Information, null);
                 }
                
                catch (Exception exception2)
                {
                    Logger.Instance.WriteLog(exception2.Message, LogType.Information, null);
                }

                DateTime dt1 = DateTime.Now;
                while ((DateTime.Now - dt1).TotalMilliseconds < 10000)
                {
                    continue;
                };
            }
        }





        public static string getString(String str, int digits)
        {
            string format = "0";


            if (digits == 0)
            {
                return double.Parse(str).ToString("0").ToString();
            }
            else
            {
                if (str.IndexOf(".") == -1)
                {
                    str = str + ".";
                    for (int i = 0; i < digits; i++)
                    {
                        str = str + "0";
                    }
                    return str;
                }

                format = "0.";
                for (int i = 0; i < digits; i++)
                {
                    format = format + "#";
                }
            }

            return double.Parse(str).ToString(format).ToString();

        }
        public static int HextoInt(String str)
        {

            int count = int.Parse(str.Substring(4, 2));
            string strTest = "0x" + str.Substring(6, count * 2);



            return System.Convert.ToInt32(strTest, 16);
        }
        public static float HextoInt(String str, String ControlType)
        {
            if (ControlType == "NULL" || ControlType == "" || ControlType == "ALL" || ControlType == "10进制")
            {
                return HextoInt(str);
            }

            int count = int.Parse(str.Substring(4, 2));
            string strTest = str.Substring(6, count * 2);
            if (strTest.Length < 8)
            {
               // return System.Convert.ToInt32(strTest, 16);
                int iReturn = System.Convert.ToInt32(strTest, 16);

                if (ControlType == "5ABCD")
                {
                    String strReturn = DecimalToBinarySystem(iReturn).ToString();
                    iReturn = int.Parse(strReturn.Substring(strReturn.Length - 5, 1).ToString());
                    //double a = DecimalToBinarySystem(System.Convert.ToInt32(strTest, 16));
                }

                return iReturn;// System.Convert.ToInt32(strTest, 16);

            }

            String s1 = strTest.Substring(0, 2);
            String s2 = strTest.Substring(2, 2);
            String s3 = strTest.Substring(4, 2);
            String s4 = strTest.Substring(6, 2);

            if (ControlType == "ABCD")
            {
                return str16ToFloat(s4 + s3 + s2 + s1);
            }
            if (ControlType == "CDBA")
            {
                return str16ToFloat(s2 + s1 + s3 + s4);
            }
            if (ControlType == "10ABCD")
            {

                string strTestl = "0x" + s1 + s2 + s3 + s4;//str.Substring(6, count * 2);



                return System.Convert.ToInt32(strTestl, 16);
                //return HextoInt(s3 + s4 + s1 + s2);
                //return str16ToFloat(s2 + s1 + s4 + s3);
            }
            if (ControlType == "CDAB")
            {

                string strTestl = "0x" + s3 + s4 + s1 + s2;//str.Substring(6, count * 2);



                return System.Convert.ToInt32(strTestl, 16);
                //return HextoInt(s3 + s4 + s1 + s2);
                //return str16ToFloat(s2 + s1 + s4 + s3);
            }
            if (ControlType == "DCAB")
            {
                return str16ToFloat(s1 + s2 + s4 + s3);
            }
            if (ControlType == "DCBA")
            {
                return str16ToFloat(s1 + s2 + s3 + s4);
            }
            if (ControlType == "BADC")
            {
                return str16ToFloat(s3 + s4 + s1 + s2);
            }


            return System.Convert.ToInt32(strTest, 16);
        }

        public static float str16ToFloat(String tmp_b2)
        {
            byte[] b2 = new byte[4];//定义byte型数据，用于byte-float转换
            //将收到的字符串分成4个字节，这4个字节是字符串的形式
            string tmp_char1 = tmp_b2.Substring(0, 2);
            string tmp_char2 = tmp_b2.Substring(2, 2);
            string tmp_char3 = tmp_b2.Substring(4, 2);
            string tmp_char4 = tmp_b2.Substring(6, 2);
            //将4字节的字符串格式转换成16进制的byte格式
            b2[3] = Convert.ToByte(tmp_char1, 16);
            b2[2] = Convert.ToByte(tmp_char2, 16);
            b2[1] = Convert.ToByte(tmp_char3, 16);
            b2[0] = Convert.ToByte(tmp_char4, 16);

            //将16进制byte转换成浮点数格式
            return BitConverter.ToSingle(b2, 0);
        }

        public static string ValueMapping(String val, DataTable dt, String DMMPid)
        {
            var dtrs = dt.Select("DModleMappinglid=" + DMMPid);
            if (dtrs.Length > 0)
            {
                foreach (var item in dtrs)
                {
                    String Condition = item["Condition"].ToString();
                    String CompareValue = item["CompareValue"].ToString();
                    String ReturnContent = item["Script"].ToString();
                    if (Condition == "==")
                    {
                        if (CompareValue.Trim() == val.Trim())
                        {
                            return ReturnContent;
                        }
                    }
                    if (Condition == ">")
                    {
                        if (double.Parse(val.Trim()) > double.Parse(CompareValue.Trim()))
                        {
                            return ReturnContent;
                        }
                    }
                    if (Condition == ">=")
                    {
                        if (double.Parse(val.Trim()) >= double.Parse(CompareValue.Trim()))
                        {
                            return ReturnContent;
                        }
                    }
                    if (Condition == "<")
                    {
                        if (double.Parse(val.Trim()) < double.Parse(CompareValue.Trim()))
                        {
                            return ReturnContent;
                        }
                    }
                    if (Condition == "<=")
                    {
                        if (double.Parse(val.Trim()) <= double.Parse(CompareValue.Trim()))
                        {
                            return ReturnContent;
                        }
                    }
                }

            }
            else
            {
                return val;
            }

            return val;
        }

        private static double DecimalToBinarySystem(int decimalNumber)
        {
            double standard = 0;
            if (decimalNumber == 0)
            {
                return 00;
            }
            if (decimalNumber == 1)
            {
                return 01;
            }
            var doubleValue = (double)decimalNumber;
            var logarithm = Math.Log(doubleValue, 2);
            var logFormat = Math.Truncate(logarithm);
            var baseNum = Math.Pow(10, logFormat);
            if (logarithm.Equals(logFormat))
            {
                return baseNum;
            }

            var leftNumber = doubleValue - Math.Pow(2, logFormat);
            return baseNum + DecimalToBinarySystem((int)leftNumber);


        }


    }
}
