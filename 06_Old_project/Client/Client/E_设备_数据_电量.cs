using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using COMLIB;
using System.Collections;
using System.Web.Script.Serialization;

using System.IO;
using System.Data.SqlClient;
using System.Diagnostics;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Client
{
    public partial class E_设备_数据_电量 : Form
    {
        private SettingManager m_SettingLoader;
        private Hashtable m_htApiInfo;
        private string sqlGetData = @"SELECT AA.ID,AA.Code,AA.Modelid,AA.typeid, AA.Name,AA.Remark,aa.lastdatadate as '最新更新时间', REPLACE(REPLACE(aa.LastData,'{',''),'}','') as '最新数据',
case when ee22.ModName is null then isnull(ee2.ModName,'') else ee22.ModName+'/'+ee2.ModName end as '能耗',
dd.Name as '设备品牌', A.Name AS '节点名称', b.Name as '网关名称',c.Name as '楼宇' 
 FROM Devices AA INNER JOIN[dbo].[Nodes] a ON AA.NodeID=A.ID inner join[dbo].[Gateway] b on a.gatewayid = b.id inner join Building c on b.BuildingID=c.ID
left JOIN[DeviceModel] dd on aa.ModelID=dd.ID
left join EnergyType2 ee2 on  aa.EnergyID= ee2.ModID left join EnergyType2 ee22 on ee22.parentid = ee22.ModID
where AA.typeid in (3,4) and 1=1 
";
        Boolean NoEquipmentBrand;
        // (c.Code!='SL' and len(a.Code)= 11) 
        public E_设备_数据_电量()
        {
            InitializeComponent();
            m_SettingLoader = new SettingManager("Settings.xml");
            m_htApiInfo = SettingManager.GetSetting("API");
            //DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            //DG_节点信息.DataSource = dt;
            CboBuildingInfo(cboBuilding);
            //CboBuildingInfo(cboIBuilding);
            ////ListNodeType();

            //iniEnergyType(cboIEnergyType);

            //iniDeviceType(cboEquipmentType);

            dtpEnd.Value = DateTime.Now;

            dtpBegin.Value = DateTime.Now.AddHours(-24);


        }


        private void DG_节点信息_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }


        private void CboBuildingInfo(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from Building ").Tables[0];


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            }

            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
            //CboGatewayInfo(-1);

        }

        private void CboGatewayInfo(ComboBox cb, ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;
            if (!(lt1 is null))
            {



                if (lt1.Key != "-1")
                {

                    DataTable dt = SQLHelper.Query(" select id,name from Gateway where BuildingID =" + bcb.SelectedValue.ToString()).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                    }


                }
            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
        }

        private void CboNodesInfo(ComboBox cb, ComboBox gcb)
        {
            cb.DataSource = null;


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)gcb.SelectedItem;
            if (lt1 is null)
            {
                return;
            }
            else
            {
                if (lt1.Key != "-1")
                {
                    DataTable dt = SQLHelper.Query(" select id,name from  nodes where GatewayID = " + gcb.SelectedValue.ToString()).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                    }
                }
            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";
            cb.SelectedIndex = 0;
        }


        private void CboDeviceInfo(ComboBox cb, ComboBox Ncb)
        {
            cb.DataSource = null;


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)Ncb.SelectedItem;
            if (lt1 is null)
            {
                return;
            }
            else
            {
                if (lt1.Key != "-1")
                {
                    DataTable dt = SQLHelper.Query(" select * from Devices  where typeid in (3,4) and Nodeid = " + Ncb.SelectedValue.ToString()).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                    }
                }
            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";
            cb.SelectedIndex = 0;
        }
        private void cboBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboGatewayInfo(cboGateWay, cboBuilding);
        }

        private void cboGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboNodesInfo(cboNodes, cboGateWay);
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboBuilding.SelectedItem;
            ListItem ltg1 = (ListItem)cboGateWay.SelectedItem;
            ListItem ltn1 = (ListItem)cboNodes.SelectedItem;
            ListItem ltd1 = (ListItem)cboDevice.SelectedItem;


            if (ltb1.Key != "-1")
            {
                str = str + " and c.id=" + ltb1.Key.ToString();
            }
            if (ltg1.Key != "-1")
            {
                str = str + " and b.id=" + ltg1.Key.ToString();
            }
            if (ltn1.Key != "-1")
            {
                str = str + " and a.id=" + ltn1.Key.ToString();
            }
            if (ltd1.Key != "-1")
            {
                str = str + " and aa.id=" + ltd1.Key.ToString();
            }
            DataTable dt = SQLHelper.Query(str).Tables[0];
            DG_节点信息.DataSource = dt;



            StringBuilder strSql = new StringBuilder();
            //for (int i = 0; i < DG_节点信息.Rows.Count; i++)
            //{
            //    strSql.Clear();
            //    strSql.Append(" select a.id,a.name from InstructionGroup a");
            //    strSql.Append(" LEFT JOIN Devices c ON c.ModelID = a.ModelID ");
            //    strSql.Append(" where c.ID=" + DG_节点信息.Rows[i].Cells["ID"].Value.ToString());
            //    strSql.Append(" order by a.name");
            //    DataSet dtsb = SQLHelper.Query(strSql.ToString());
            //    if (dtsb.Tables[0].Rows.Count > 0)
            //    {
            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DataSource = dtsb.Tables[0].DefaultView;
            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DisplayMember = "name";
            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).ValueMember = "id";



            //    }
            //    if (DG_节点信息.Rows[i].Cells["Code"].Value.ToString().Contains("开关"))
            //    {
            //        List<ListItem> lt = new List<ListItem>();
            //        //lt.Add(new ListItem("0", "未知"));
            //        lt.Add(new ListItem("1", "开"));
            //        lt.Add(new ListItem("2", "关"));

            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DataSource = lt;
            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DisplayMember = "value";
            //        ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).ValueMember = "key";


            //    }

            //}






        }

        private void label1_Click(object sender, EventArgs e)
        {

        }





        //private void cboIBuilding_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    CboGatewayInfo(cboIGateWay, cboIBuilding);
        //}

        //private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        //{


        //    CboNodesInfo(cboINode, cboIGateWay);

        //    ListItem lt = (ListItem)cboIGateWay.SelectedItem;
        //    if (lt is null)
        //    {
        //        return;
        //    }

        //    if (lt.Key == "-1")
        //    {
        //        return;
        //    }
        //    DataTable dt = SQLHelper.Query("select * from [dbo].[Gateway] where id=" + lt.Key).Tables[0];



        //    if (dt.Rows.Count > 0)
        //    {
        //        txtGateWaySN.Text = dt.Rows[0]["Code"].ToString();
        //    }

        //}


        //private void iniDeviceType(ComboBox cb)
        //{
        //    DataTable dt = SQLHelper.Query(" select id,name from DeviceType ").Tables[0];


        //    //List<ListItem> lt = new List<ListItem>();

        //    //lt.Add(new ListItem("-1", "ALL"));

        //    //for (int i = 0; i < dt.Rows.Count; i++)
        //    //{
        //    //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
        //    //}

        //    cb.DataSource = dt;
        //    cb.DisplayMember = "Name";
        //    cb.ValueMember = "id";

        //    //cb.SelectedIndex = 0;
        //    //CboGatewayInfo(-1);

        //}
        private void IniDeviceModel(ComboBox cb, string DeviceID)
        {
            DataTable dt = SQLHelper.Query(" select id,name from DeviceModel where typeid= " + DeviceID).Tables[0];


            //List<ListItem> lt = new List<ListItem>();

            //lt.Add(new ListItem("-1", "ALL"));

            //for (int i = 0; i < dt.Rows.Count; i++)
            //{
            //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            //}

            cb.DataSource = dt;
            cb.DisplayMember = "Name";
            cb.ValueMember = "id";

            cb.SelectedIndex = -1;
            //CboGatewayInfo(-1);

        }


        private void IniSwitchModel(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from Switch_Model ").Tables[0];


            //List<ListItem> lt = new List<ListItem>();

            //lt.Add(new ListItem("-1", "ALL"));

            //for (int i = 0; i < dt.Rows.Count; i++)
            //{
            //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            //}

            cb.DataSource = dt;
            cb.DisplayMember = "Name";
            cb.ValueMember = "id";

            cb.SelectedIndex = -1;
            //CboGatewayInfo(-1);

        }

        private void DG_节点信息_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            //if (e.RowIndex == -1)
            //{
            //    return;
            //}
            //if (DG_节点信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value == null)
            //{
            //    return;
            //}
            //try
            //{
            //    string buttonText = DG_节点信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            //    String id;
            //    if (buttonText == "修改")
            //    {

            //        btnAddUpdate.Visible = true;
            //        btnAddUpdate.Text = "修改";

            //        String sql;
            //        id = this.DG_节点信息.Rows[e.RowIndex].Cells[7].Value.ToString();
            //        lblId.Text = id;
            //        sql = "select * from [dbo].[Devices] where id= " + id;
            //        DataTable dtDevices = SQLHelper.Query(sql).Tables[0];

            //        txtCode.Text = dtDevices.Rows[0]["Code"].ToString();
            //        txtName.Text = dtDevices.Rows[0]["Name"].ToString();

            //        sql = "Select * from Nodes where id=" + dtDevices.Rows[0]["Nodeid"].ToString();
            //        DataTable dtNodes = SQLHelper.Query(sql).Tables[0];

            //        sql = "Select * from Gateway where id=" + dtNodes.Rows[0]["GateWayId"].ToString();
            //        DataTable dtGateWay = SQLHelper.Query(sql).Tables[0];

            //        cboIBuilding.SelectedValue = dtGateWay.Rows[0]["BuildingId"].ToString();


            //        cboEquipmentType.SelectedValue = dtDevices.Rows[0]["TypeId"].ToString();


            //        cboIGateWay.SelectedValue = dtNodes.Rows[0]["GateWayId"].ToString();
            //        //cboNodeSN.Text = dtNodes.Rows[0]["Code"].ToString();

            //        cboIEnergyType.SelectedValue = dtDevices.Rows[0]["energyid"].ToString();



            //        cboEquipmentBrand.SelectedValue = dtDevices.Rows[0]["modelid"].ToString();

            //        NoEquipmentBrand = true;

            //        if (dtDevices.Rows[0]["modelid"].ToString() != "0")
            //        {
            //            NoEquipmentBrand = false;
            //        }

            //        cboINode.SelectedValue = dtDevices.Rows[0]["Nodeid"].ToString();

            //        txtRemark.Text = dtDevices.Rows[0]["Remark"].ToString();

            //        txtTimeout.Text = dtDevices.Rows[0]["Timeout"].ToString();

            //        chkAPP.Checked = false;
            //        chkGraf.Checked = false;

            //        if (dtDevices.Rows[0]["AppShow"].ToString() == "1")
            //        {
            //            chkAPP.Checked = true;
            //        }
            //        if (dtDevices.Rows[0]["GrafanaShow"].ToString() == "1")
            //        {
            //            chkGraf.Checked = true;
            //        }



            //    }
            //    if (buttonText == "删除")
            //    {
            //        id = this.DG_节点信息.Rows[e.RowIndex].Cells[7].Value.ToString();
            //        String name = this.DG_节点信息.Rows[e.RowIndex].Cells[8].Value.ToString();
            //        if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
            //        {
            //            String sql;
            //            sql = "Delete [dtDevices] where id=" + id;
            //            SQLHelper.ExecuteSql(sql);

            //            sql = "Delete [Device_Mapping] where Deviceid=" + id;
            //            SQLHelper.ExecuteSql(sql);

            //            sql = "Delete [Device_Mappings] where Deviceid=" + id;
            //            SQLHelper.ExecuteSql(sql);


            //            MessageBox.Show("删除成功");
            //        }
            //        btnAddUpdate_Click(null, null);
            //    }

            //    if (buttonText == "值映射")
            //    {
            //        id = this.DG_节点信息.Rows[e.RowIndex].Cells[7].Value.ToString();

            //        String sql = "select * from [dbo].[Devices] where id= " + id;
            //        DataTable dtDevices = SQLHelper.Query(sql).Tables[0];
            //        string modelid = dtDevices.Rows[0]["Modelid"].ToString();
            //        if (modelid == "0" || modelid == "")
            //        {
            //            MessageBox.Show("设备没有维护");
            //            return;
            //        }
            //        Form fm = new D_设备品牌_显示(modelid, id);
            //        fm.StartPosition = FormStartPosition.CenterScreen;
            //        fm.ShowDialog();

            //    }
            //    if (buttonText == "历史数据")
            //    {
            //        id = this.DG_节点信息.Rows[e.RowIndex].Cells[7].Value.ToString();
            //        Form fm = new C_历史数据(id);
            //        fm.StartPosition = FormStartPosition.CenterScreen;
            //        fm.ShowDialog();

            //    }
            //    if (buttonText == "发送指令")
            //    {
            //        if (DG_节点信息.Rows[e.RowIndex].Cells["选择指令"].Value == null)
            //        {
            //            MessageBox.Show("没有选中指令");
            //            return;
            //        }
            //        string code = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["code"].Value.ToString();
            //        string 指令id = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["选择指令"].Value.ToString();
            //        if (code.Contains("开关"))
            //        {
            //            //if (DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["值"].Value == null)
            //            //{
            //            //MessageBox.Show("开关设备需要4个值,并用逗号隔开");
            //            //return;
            //            //}
            //            //string 值 = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["值"].Value.ToString();
            //            //if (值.Split(',').Length != 4)
            //            //{
            //            // MessageBox.Show("开关设备需要4个值,并用逗号隔开");
            //            //return;
            //            //}
            //            //if (MessageBox.Show("确定要执行该指令吗", "执行", MessageBoxButtons.YesNo) == DialogResult.Yes)
            //            //{
            //            //api_node_relay_para apirelay = new api_node_relay_para();
            //            //apirelay.node_sn = code.Split('_')[0];
            //            //apirelay.content.relay_1 = int.Parse(值.Split(',')[0]);
            //            //apirelay.content.relay_2 = int.Parse(值.Split(',')[1]);
            //            //apirelay.content.relay_3 = int.Parse(值.Split(',')[2]);
            //            //apirelay.content.relay_4 = int.Parse(值.Split(',')[3]);
            //            //string result = Api_NodeRelay(apirelay);
            //            //MessageBox.Show(result);
            //            //}

            //            //调用接口查询开关状态                       
            //            api_node_info_para ani = new api_node_info_para();
            //            ani.node_sn = code.Split('_')[0];
            //            api_nodeinfo_json anj = Api_Node_Info(ani);
            //            if (anj != null && code.Contains("开关量_1") && 指令id == "1")
            //            {
            //                api_node_relay_para arp = new api_node_relay_para();
            //                arp.node_sn = ani.node_sn;
            //                arp.content.relay_1 = 1;
            //                arp.content.relay_2 = 0;
            //                arp.content.relay_3 = anj.info.note.relay3;
            //                arp.content.relay_4 = anj.info.note.relay4;
            //                string result = Api_NodeRelay(arp);
            //                MessageBox.Show(result);
            //            }
            //            if (anj != null && code.Contains("开关量_1") && 指令id == "2")
            //            {
            //                api_node_relay_para arp = new api_node_relay_para();
            //                arp.node_sn = ani.node_sn;
            //                arp.content.relay_1 = 0;
            //                arp.content.relay_2 = 1;
            //                arp.content.relay_3 = anj.info.note.relay3;
            //                arp.content.relay_4 = anj.info.note.relay4;
            //                string result = Api_NodeRelay(arp);
            //                MessageBox.Show(result);
            //            }
            //            if (anj != null && !code.Contains("开关量_1") && 指令id == "1")
            //            {
            //                api_node_relay_para arp = new api_node_relay_para();
            //                arp.node_sn = ani.node_sn;
            //                arp.content.relay_1 = anj.info.note.relay1;
            //                arp.content.relay_2 = anj.info.note.relay2;
            //                arp.content.relay_3 = 1;
            //                arp.content.relay_4 = 0;
            //                string result = Api_NodeRelay(arp);
            //                MessageBox.Show(result);

            //            }
            //            if (anj != null && !code.Contains("开关量_1") && 指令id == "2")
            //            {
            //                api_node_relay_para arp = new api_node_relay_para();
            //                arp.node_sn = ani.node_sn;
            //                arp.content.relay_1 = anj.info.note.relay1;
            //                arp.content.relay_2 = anj.info.note.relay2;
            //                arp.content.relay_3 = 0;
            //                arp.content.relay_4 = 1;
            //                string result = Api_NodeRelay(arp);
            //                MessageBox.Show(result);

            //            }
            //            return;
            //        }


            //        if (MessageBox.Show("确定要执行该指令吗", "执行", MessageBoxButtons.YesNo) == DialogResult.Yes)
            //        {
            //            string 操作指令id = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["选择指令"].Value.ToString();
            //            string 值 = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["值"].Value.ToString();
            //            doInstructionGroup(操作指令id, 值);
            //        }

            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show(ex.Message);
            //}
        }
        public bool doInstructionGroup(string igid, string value)
        {

            StringBuilder strSql = new StringBuilder();
            api_modbus_write_para_list ModbusWritePara = new api_modbus_write_para_list();
            //获取指令组下的所有指令
            strSql.Clear();
            strSql.Append(" select a.name,s.name Formwork,s.ControlDefualt,s.ValueType,s.Value from InstructionGroup a");
            strSql.Append(" left join InstructionGroup_Detail i on i.IGID=a.ID");
            strSql.Append(" left join Formworks s on s.ID=i.IID");
            strSql.Append(" where a.ID=" + igid + " order by s.id asc");

            DataTable dtReturn = SQLHelper.Query(strSql.ToString()).Tables[0];
            if (dtReturn.Rows.Count == 0)
            {
                MessageBox.Show("没有基础指令");
                return false;
            }

            List<api_modbus_write_info> listinfo = new List<api_modbus_write_info>();
            string 设备id = DG_节点信息.Rows[DG_节点信息.CurrentRow.Index].Cells["ID"].Value.ToString();
            DataTable dtDevice = SQLHelper.Query("select code from devices where code like '%modbus%' and id= " + 设备id).Tables[0];
            for (int i = 0; i < dtReturn.Rows.Count; i++)
            {
                if (dtDevice.Rows.Count > 0)
                {
                    ModbusWritePara.deviceCode = dtDevice.Rows[0]["Code"].ToString();
                    api_modbus_write_info apiinfo = new api_modbus_write_info();
                    if (dtReturn.Rows[i]["ValueType"].ToString() == "1")
                    {
                        apiinfo.cmd = value;
                    }
                    else
                    {
                        apiinfo.cmd = dtReturn.Rows[i]["ControlDefualt"].ToString();
                    }
                    //apiinfo.controlType = "ABCD";
                    apiinfo.formwork = dtReturn.Rows[i]["Formwork"].ToString().Split('-')[0];
                    listinfo.Add(apiinfo);
                }

            }
            ModbusWritePara.mb_cmd_cfg = listinfo;
            string result = Api_Modbus_Write(ModbusWritePara);
            MessageBox.Show(result);
            return true;
        }



        public string Api_NodeRelay(api_node_relay_para RelayPara)
        {
            api_modbus_json modbusJson = new api_modbus_json();
            try
            {
                string serviceAddress = m_htApiInfo["RelayApi"].ToString();
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";
                string strContent = toString(RelayPara);
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strContent);
                    dataStream.Close();
                }
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }
                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();

                modbusJson = Deserialize<api_modbus_json>(retString);
                api_info_json resultJson = new api_info_json();
                if (modbusJson.status != 1)
                {
                    resultJson.code = "0";
                    resultJson.message = "msg:" + modbusJson.error_msg + " code:" + modbusJson.error_code + "发送参数:" + strContent;
                    return resultJson.message;
                }
                resultJson.message = "msg:" + modbusJson.msg + " data:" + modbusJson.data + "发送参数:" + strContent;
                return resultJson.message;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }


        }
        public string Api_Modbus_Write(api_modbus_write_para_list ModbusWritePara)
        {
            api_modbus_json modbusJson = new api_modbus_json();
            try
            {
                StringBuilder strSql = new StringBuilder();
                //解析参数
                //通过设备id获取节点
                string[] codelist = ModbusWritePara.deviceCode.Split('_');
                string slvid = "";
                List<api_modbus_write_content> listContent = new List<api_modbus_write_content>();
                for (int i = 0; i < ModbusWritePara.mb_cmd_cfg.Count; i++)
                {
                    string formwork = ModbusWritePara.mb_cmd_cfg[i].formwork;
                    api_modbus_write_content amwc = new api_modbus_write_content();
                    if (codelist.Length == 4) slvid = codelist[2];
                    if (formwork.Length == 6 || formwork.Length == 12)
                    {
                        string result = slvid + formwork;
                        //10进制转16进制 
                        string cmdx = int.Parse(ModbusWritePara.mb_cmd_cfg[i].cmd).ToString("X");
                        if (cmdx.Length < 2)
                        {
                            cmdx = "0" + cmdx;
                        }
                        //01不补0 02补0
                        if (formwork.Length == 12 && formwork.Substring(formwork.Length - 2) == "01")
                        {
                            result += cmdx;
                        }
                        else
                        {
                            result += cmdx.PadLeft(4, '0');
                        }

                        var Byteret = RequestBiz.CRC16(result);
                        string crc = RequestBiz.ByteToString(Byteret, true);
                        result += crc;
                        amwc.cmd_k = "cmd_" + (i + 1);
                        amwc.cmd_v = result;
                        listContent.Add(amwc);
                    }
                    else
                    {
                        string result = slvid + formwork;
                        var Byteret = RequestBiz.CRC16(result);
                        string crc = RequestBiz.ByteToString(Byteret, true);
                        result += crc;
                        amwc.cmd_k = "cmd_" + (i + 1);
                        amwc.cmd_v = result;
                        listContent.Add(amwc);
                    }

                }

                api_modbus_write_para amwp = new api_modbus_write_para();
                amwp.node_sn = codelist[0];
                amwp.mb_cmd = listContent;

                string serviceAddress = m_htApiInfo["ModbusWrite"].ToString();
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";
                string strContent = toString(amwp);

                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strContent);
                    dataStream.Close();
                }
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }
                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();
                modbusJson = Deserialize<api_modbus_json>(retString);
                api_info_json resultJson = new api_info_json();
                if (modbusJson.status != 1)
                {
                    resultJson.code = "0";
                    resultJson.message = "msg:" + modbusJson.error_msg + " code:" + modbusJson.error_code + "发送参数:" + strContent;
                    return resultJson.message;
                }
                resultJson.message = "msg:" + modbusJson.msg + " data:" + modbusJson.data + "发送参数:" + strContent;
                return resultJson.message;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }


        }

        public api_nodeinfo_json Api_Node_Info(api_node_info_para NodeInfoPara)
        {

            api_nodeinfo_json nodeinfoJson = new api_nodeinfo_json();
            try
            {
                string serviceAddress = m_htApiInfo["NodeInfoApi"].ToString();
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";
                string strContent = toString(NodeInfoPara);
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strContent);
                    dataStream.Close();
                }
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }
                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();

                nodeinfoJson = Deserialize<api_nodeinfo_json>(retString);
                api_info_json resultJson = new api_info_json();
                return nodeinfoJson;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public static T Deserialize<T>(string json)//反序列化为对象
        {
            T obj = Activator.CreateInstance<T>();
            MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
            System.Runtime.Serialization.Json.DataContractJsonSerializer serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(obj.GetType());
            obj = (T)serializer.ReadObject(ms);
            ms.Close();
            return obj;
        }
        public static string toString(Object obj)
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
            return str;
        }

        //private void btnClear_Click(object sender, EventArgs e)
        //{


        //    lblId.Text = "0";

        //    txtTimeout.Text = "";
        //    txtCode.Text = "";
        //    txtName.Text = "";
        //    txtRemark.Text = "";

        //    cboIBuilding.SelectedIndex = -1;
        //    cboIGateWay.SelectedIndex = -1;

        //    cboINode.SelectedIndex = -1;

        //    cboIEnergyType.SelectedIndex = -1;

        //    txtGateWaySN.Text = "";
        //    cboEquipmentType.SelectedIndex = -1;
        //    cboEquipmentBrand.SelectedIndex = -1;
        //    //chkAPP.Checked = false; 
        //    btnAddUpdate.Visible = true;
        //    btnAddUpdate.Text = "新增";
        //}



        //private void btnAddUpdate_Click(object sender, EventArgs e)
        //{
        //    if (lblId.Text == "" || lblId.Text == "0")
        //    {
        //        if (CheckData())
        //        {

        //            //InsertData();
        //            MessageBox.Show("现阶段不同工新增功能");
        //        }
        //    }
        //    else
        //    {
        //        if (CheckData())
        //        {
        //            UpateData(lblId.Text);
        //            MessageBox.Show("更新成功");
        //            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
        //            DG_节点信息.DataSource = dt;
        //        }
        //    }

        //}

        private void cboNodes_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboDeviceInfo(cboDevice, cboNodes);
        }

        private void iniEnergyType(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select c.ModID as id,case when d.ModName is null then c.ModName else d.ModName+'/'+c.ModName end as Name from  EnergyType2 c left join EnergyType2 d on c.parentid = d.ModID ").Tables[0];


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            }

            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
            //CboGatewayInfo(-1);
        }

        //private void InsertData()
        //{
        //    string sql = "Select * from Nodes where id=" + cboINode.SelectedValue.ToString();
        //    DataTable dtNodes = SQLHelper.Query(sql).Tables[0];

        //    sql = "Select * from DeviceModel where id=" + cboEquipmentType.SelectedValue.ToString();
        //    DataTable dtDModule = SQLHelper.Query(sql).Tables[0];

        //    sql = "INSERT INTO [dbo].[Devices]([Code],[ModelID],[TypeID],[Name],[PicUrl],[Status],[Unit],[Remark],[TimeOut],[Show],[App],[Script],[NodeID],[NodeTypeID],[EnergyID] ,[SN]) ";
        //    sql = sql + " Select '" + txtCode.Text + "','" + cboEquipmentBrand.SelectedValue + "','" + cboEquipmentType.SelectedValue + "','" + txtName.Text + "','','','','" + txtRemark.Text + "','" + txtTimeout.Text + "','','',''" + cboNodes.SelectedValue + "','"
        //        + dtNodes.Rows[0]["TypeID"].ToString() + "','"
        //        + cboIEnergyType.SelectedValue + "',''";

        //    SQLHelper.ExecuteSql(sql);


        //}


        private void iniDeviceType(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from DeviceType ").Tables[0];


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            }

            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
            //CboGatewayInfo(-1);

        }

        //private void UpateData(string id)
        //{

        //    string sql = "Select * from Nodes where id=" + cboINode.SelectedValue.ToString();
        //    DataTable dtNodes = SQLHelper.Query(sql).Tables[0];

        //    sql = "";
        //    //sql = sql + " UPDATE[dbo].[DeviceModel]";
        //    //sql = sql + "SET[Name] = '" + txtDeviceModel.Text + "'";
        //    //sql = sql + ",[EnergyTypeID] = '" + cboIEnergyType.SelectedValue + "'";
        //    //sql = sql + ",[TypeID] = '" + cboIEquipmentType.SelectedValue + "'";
        //    //sql = sql + ",[Remark] = '" + txtRemark.Text + "'";
        //    //sql = sql + " WHERE id=" + modelid;

        //    //SQLHelper.ExecuteSql(sql);
        //    sql = sql + "   UPDATE[dbo].[Devices]";
        //    sql = sql + "  SET[Code] = '" + txtCode.Text + "'";
        //    if (NoEquipmentBrand && cboEquipmentBrand.SelectedValue == "")
        //    {

        //    }
        //    else
        //    {
        //        sql = sql + " ,[ModelID] = '" + cboEquipmentBrand.SelectedValue + "'";
        //    }

        //    sql = sql + ",[TypeID] = '" + cboEquipmentType.SelectedValue + "'";
        //    sql = sql + ",[Name] = '" + txtName.Text + "'";

        //    sql = sql + ",[Remark] =  '" + txtRemark.Text + "'";
        //    sql = sql + " ,[TimeOut] =  '" + txtTimeout.Text + "'";

        //    sql = sql + ",[NodeID] ='" + cboINode.SelectedValue + "'";
        //    sql = sql + ",[NodeTypeID] = '" + dtNodes.Rows[0]["TypeID"].ToString() + "'";
        //    sql = sql + ",[EnergyID] = '" + cboIEnergyType.SelectedValue + "'";
        //    if (chkAPP.Checked)
        //    {
        //        sql = sql + "  ,[AppShow]= '1'";
        //    }
        //    else
        //    {
        //        sql = sql + "  ,[AppShow]= '0'";
        //    }
        //    if (chkGraf.Checked)
        //    {
        //        sql = sql + "  ,[GrafanaShow]= '1'";
        //    }
        //    else
        //    {
        //        sql = sql + "  ,[GrafanaShow]= '0'";
        //    }
        //    sql = sql + " WHERE id=" + id;
        //    SQLHelper.ExecuteSql(sql);

        //    appShow(chkAPP.Checked, id);

        //    appEnergy(id);
        //}


        //private bool CheckData()
        //{

        //    if (txtCode.Text == "")
        //    {
        //        MessageBox.Show("请输入序号");

        //        txtCode.Focus();
        //        return false;
        //    }
        //    if (txtName.Text == "")
        //    {
        //        MessageBox.Show("请输入名称");
        //        txtCode.Focus();
        //        return false;
        //    }

        //    if (cboIEnergyType.Text == "")
        //    {
        //        MessageBox.Show("请选择能耗类别");
        //        return false;
        //    }
        //    if (int.Parse(cboEquipmentType.SelectedValue.ToString()) < 1)
        //    {
        //        MessageBox.Show("请选择设备类型");
        //        return false;
        //    }
        //    if (!(NoEquipmentBrand))
        //    {
        //        if (int.Parse(cboEquipmentBrand.SelectedValue.ToString()) < 1)
        //        {
        //            MessageBox.Show("请选择设备品牌");
        //            return false;
        //        }
        //    }


        //    if (int.Parse(cboINode.SelectedValue.ToString()) < 1)
        //    {
        //        MessageBox.Show("请选择节点");
        //        return false;
        //    }

        //    return true;
        //}

        private void cboEquipmentBrand_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        //private void cboEquipmentType_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    CbocboEquipmentTypeInfo(cboEquipmentBrand, cboEquipmentType);
        //}

        private void CbocboEquipmentTypeInfo(ComboBox cb, ComboBox ecb)
        {
            cb.DataSource = null;


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)ecb.SelectedItem;
            if (lt1 is null)
            {
                return;
            }
            else
            {
                if (lt1.Key != "-1")
                {
                    DataTable dt = SQLHelper.Query(" select * from DeviceModel where typeid= " + ecb.SelectedValue.ToString()).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                    }
                }
            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";
            cb.SelectedIndex = 0;
        }
        private void appShow(Boolean check, String deviceid)
        {
            String sql = "";
            if (check)
            {
                sql = " delete [dbo].[App_DeviceFilter] where deviceid = " + deviceid;

                SQLHelper.ExecuteSql(sql);
            }
            else
            {
                sql = @"insert [App_DeviceFilter](DeviceID,DeviceTypeID,CustID,Remark)
select e.ID,e.TypeID,a.ID,a.Name+'_'+e.Name from Customer a inner join Building b on a.ID=b.CustomerID inner join Gateway c on b.ID = c.BuildingID inner join Nodes d on c.id = d.GatewayID inner join Devices e on d.id=e.nodeid
";
                sql = sql + " Where e.id=" + deviceid;
                SQLHelper.ExecuteSql(sql);
            }
        }

        //        private void appEnergy(String deviceid)
        //        {

        //            String modelid = cboIEnergyType.SelectedValue.ToString();
        //            DataTable dt = SQLHelper.Query("SELECT * FROM [dbo].[EnergyType2]").Tables[0];
        //            Boolean bResult = false;
        //            Boolean isEnergy = false;
        //            Boolean DeviceExists = false;

        //            DataTable dtEx = SQLHelper.Query("SELECT * FROM [dbo].[EnergyStatistic] where Deviceid=" + deviceid).Tables[0];

        //            if (dtEx.Rows.Count > 0)
        //            {
        //                DeviceExists = true;
        //            }

        //            String QueryId = modelid;
        //            while (bResult == false)
        //            {
        //                DataRow[] dr = dt.Select("Modid=" + QueryId);

        //                if (dr.Count() > 0)
        //                {
        //                    if (dr[0]["parentid"].ToString() == "0")
        //                    {
        //                        bResult = true;
        //                        if (dr[0]["ModName"].ToString() == "电")
        //                        {
        //                            isEnergy = true;
        //                        }
        //                    }
        //                    else
        //                    {
        //                        QueryId = dr[0]["parentid"].ToString();
        //                    }

        //                }
        //                else
        //                {
        //                    bResult = true;
        //                    return;
        //                }

        //            }


        //            if (isEnergy)
        //            {
        //                if (DeviceExists)
        //                {
        //                    return;
        //                }
        //                else
        //                {
        //                    String sql = @"INSERT INTO [dbo].[EnergyStatistic]([CustID],[EnergyType],[DeviceTypeID],[DeviceTypeName],[DeviceID] ,[DeviceName]) 
        //select e.customerid,b.ModName,a.TypeID,f.name,A.ID,A.Name from devices a inner join [EnergyType2] b on a.EnergyID=b.ModID

        //inner join nodes c on a.NodeID = c.ID

        //inner join Gateway d on c.GatewayID=d.ID

        //inner join Building e on d.buildingid = e.id 

        //inner join DeviceType f on a.TypeID =f.ID

        //WHERE a.id=";
        //                    sql = sql + deviceid;
        //                    SQLHelper.ExecuteSql(sql);
        //                }
        //            }
        //            else
        //            {
        //                if (DeviceExists)
        //                {
        //                    String sql = "delete [EnergyStatistic] WHERE [DeviceID]=";
        //                    sql = sql + deviceid;
        //                    SQLHelper.ExecuteSql(sql);
        //                }
        //                else
        //                {
        //                    return;
        //                }
        //            }


        //        }
        //        ComboBox cbo = new ComboBox();
        //        private void DG_节点信息_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        //        {
        //            try
        //            {
        //                //判断相应的列
        //                DG_节点信息.Tag = DG_节点信息.CurrentCell.RowIndex; //保存索引值               
        //                if (DG_节点信息.CurrentCell.OwningColumn.Name == "选择指令" && DG_节点信息.CurrentCell.RowIndex != -1)
        //                {
        //                    cbo = e.Control as ComboBox; //保存当前的事件源。为了触发事件后。在取消

        //                    //StringBuilder strSql = new StringBuilder();
        //                    //strSql.Clear();
        //                    //strSql.Append(" select a.id,a.name from InstructionGroup a");
        //                    //strSql.Append(" LEFT JOIN Devices c ON c.ModelID = a.ModelID ");
        //                    //strSql.Append(" where c.ID=" + DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["ID"].Value.ToString());
        //                    //strSql.Append(" order by a.name");
        //                    //DataSet dtsb = SQLHelper.Query(strSql.ToString());
        //                    //if (dtsb.Tables[0].Rows.Count > 0)
        //                    //{
        //                    //    ((DataGridViewComboBoxCell)DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["选择指令"]).DataSource = dtsb.Tables[0].DefaultView;
        //                    //    ((DataGridViewComboBoxCell)DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["选择指令"]).DisplayMember = "name";
        //                    //    ((DataGridViewComboBoxCell)DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["选择指令"]).ValueMember = "id";

        //                    //    //cbo.DataSource = dtsb.Tables[0].DefaultView;
        //                    //    //cbo.DisplayMember = "name";
        //                    //    //cbo.ValueMember = "id";

        //                    //}

        //                    cbo.SelectedIndexChanged += f_选择指令_SelectedIndexChanged;

        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                MessageBox.Show(ex.Message);


        //            }
        //        }
        //private void f_选择指令_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    try
        //    {
        //        cbo.SelectedIndexChanged -= f_选择指令_SelectedIndexChanged;
        //        if (cbo.SelectedValue == null)
        //        {
        //            return;
        //        }
        //        StringBuilder strSql = new StringBuilder();
        //        strSql.Clear();
        //        strSql.Append(" select f.ControlDefualt,f.Value from InstructionGroup a");
        //        strSql.Append(" inner JOIN  InstructionGroup_Detail b ON b.IGID = a.ID");
        //        strSql.Append(" inner JOIN Formworks f ON f.ID = b.IID and f.valueType='1' ");
        //        strSql.Append(" where a.ID=" + cbo.SelectedValue.ToString());
        //        DataSet dtsb = SQLHelper.Query(strSql.ToString());
        //        if (dtsb.Tables[0].Rows.Count > 0)
        //        {
        //            //((DataGridViewComboBoxCell)DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["值"]).Value = dtsb.Tables[0].Rows[0]["ControlDefualt"].ToString();
        //            DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["值"].Value = dtsb.Tables[0].Rows[0]["Value"].ToString();
        //        }
        //        if (dtsb.Tables[0].Rows.Count == 0)
        //        {
        //            strSql.Clear();
        //            strSql.Append(" select f.ControlDefualt,f.Value from InstructionGroup a");
        //            strSql.Append(" inner JOIN  InstructionGroup_Detail b ON b.IGID = a.ID");
        //            strSql.Append(" inner JOIN Formworks f ON f.ID = b.IID ");
        //            strSql.Append(" where a.ID=" + cbo.SelectedValue.ToString());
        //            DataSet dtsb2 = SQLHelper.Query(strSql.ToString());
        //            DG_节点信息.Rows[DG_节点信息.CurrentCell.RowIndex].Cells["值"].Value = dtsb2.Tables[0].Rows[0]["ControlDefualt"].ToString();
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        //MessageBox.Show(ex.Message);

        //    }
        //}

        private void C_设备_Load(object sender, EventArgs e)
        {
            return;
            StringBuilder strSql = new StringBuilder();
            for (int i = 0; i < DG_节点信息.Rows.Count; i++)
            {
                strSql.Clear();
                strSql.Append(" select a.id,a.name from InstructionGroup a");
                strSql.Append(" LEFT JOIN Devices c ON c.ModelID = a.ModelID ");
                strSql.Append(" where c.ID=" + DG_节点信息.Rows[i].Cells["ID"].Value.ToString());
                strSql.Append(" order by a.name");
                DataSet dtsb = SQLHelper.Query(strSql.ToString());
                if (dtsb.Tables[0].Rows.Count > 0)
                {
                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DataSource = dtsb.Tables[0].DefaultView;
                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DisplayMember = "name";
                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).ValueMember = "id";



                }
                if (DG_节点信息.Rows[i].Cells["Code"].Value.ToString().Contains("开关"))
                {
                    List<ListItem> lt = new List<ListItem>();
                    //lt.Add(new ListItem("0", "未知"));
                    lt.Add(new ListItem("1", "开"));
                    lt.Add(new ListItem("2", "关"));

                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DataSource = lt;
                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).DisplayMember = "value";
                    ((DataGridViewComboBoxCell)DG_节点信息.Rows[i].Cells["选择指令"]).ValueMember = "key";


                }


            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            String pTypeid, pModelid;
            string pdeviceid, DeviceName;
            int SelectCoutn = 0;

            pdeviceid = "";
            DeviceName = "";
            DataSet ds = new DataSet();
            DataTable dtQueryResult = null;

            for (int i = 0; i < DG_节点信息.Rows.Count; i++)
            {
                string _selectValue = DG_节点信息.Rows[i].Cells[0].EditedFormattedValue.ToString();


                //pTypeid = this.DG_节点信息.Rows[i].Cells[4].Value.ToString();
                //pModelid = this.DG_节点信息.Rows[i].Cells[3].Value.ToString();
                //DeviceName= this.DG_节点信息.Rows[i].Cells[5].Value.ToString();
                if (_selectValue == "True")
                {
                    SelectCoutn = SelectCoutn + 1;
                    pdeviceid = pdeviceid + this.DG_节点信息.Rows[i].Cells[1].Value.ToString() + ",";
                    DeviceName = DeviceName + this.DG_节点信息.Rows[i].Cells[5].Value.ToString() + ",";
                    //DataTable dtQueryResult = new DataTable(DeviceName+'_'+pdeviceid);
                    //DataTable dtQueryResult = SQLHelper.Query("exec uspGetHistoryDataChart '" + pdeviceid + "','" + dtpBegin.Value.ToString() + "','" + dtpEnd.Value.ToString() + "','" + pTypeid + "','" + pModelid + "'").Tables[0];
                    ////dtQueryResult.TableName = DeviceName;
                    //ds.Tables.Add(dtQueryResult.Copy());
                }
            }

            if (chkType.Checked)
            {
                if (SelectCoutn != 1)
                {
                    MessageBox.Show("By 小时只能选择一个设备");
                    return;
                }
                pdeviceid = pdeviceid.Substring(0, pdeviceid.Length - 1);
                DeviceName = DeviceName.Substring(0, DeviceName.Length - 1);
                dtQueryResult = SQLHelper.Query("exec yuanyi.dbo.uspGetDataByHour '" + pdeviceid + "','" + dtpBegin.Value.ToString() + "','" + dtpEnd.Value.ToString() + "'").Tables[0];
                ExportDataToExcelHour(dtQueryResult, DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xlsx", dtpBegin.Value, dtpEnd.Value, pdeviceid, DeviceName);

            }
            else
            {
                if (SelectCoutn == 0)
                {
                    MessageBox.Show("请选择一个设备");
                    return;
                }
                pdeviceid = pdeviceid.Substring(0, pdeviceid.Length - 1);
                DeviceName = DeviceName.Substring(0, DeviceName.Length - 1);

                dtQueryResult = SQLHelper.Query("exec Yuanyi.dbo.uspGetDataByDay '" + pdeviceid + "','" + dtpBegin.Value.ToString() + "','" + dtpEnd.Value.ToString() + "'").Tables[0];
                ExportDataToExcel(dtQueryResult, DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xlsx", dtpBegin.Value, dtpEnd.Value, pdeviceid.Split(','), DeviceName.Split(','));

            }

            //ExportDataToExcel(ds, DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xls");
            //pdeviceid = deviceid;
            //String sql = "Select * from DEVICES where id = " + deviceid;
            //DataTable dt = SQLHelper.Query(sql).Tables[0];


            //pTypeid = dt.Rows[0]["TypeID"].ToString();

            //pModelid = dt.Rows[0]["Modelid"].ToString();


        }


        public void ExportDataToExcel(DataSet ds, string FileName)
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

                //秒钟
                Stopwatch timer = new Stopwatch();
                timer.Start();
                try
                {

                    foreach (DataTable TableName in ds.Tables)
                    {
                        //数据初始化
                        int TotalCount;     //总行数
                        int RowRead = 0;    //已读行数
                        int Percent = 0;    //百分比
                        TotalCount = TableName.Rows.Count;
                        lblStatus.Text = "共有" + TotalCount + "条数据";
                        lblStatus.Visible = true;
                        barStatus.Visible = true;

                        ISheet sheet = string.IsNullOrEmpty(TableName.TableName) ? workbook.CreateSheet("Sheet1") : workbook.CreateSheet(TableName.TableName);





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

        public void ExportDataToExcelHour(DataTable TableName, string FileName, DateTime TBegin, DateTime TEnd, String DeviceIds, string DeviceNames)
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
            DateTime TCurrent = DateTime.Parse(TBegin.ToString("yyyy-MM-dd"));
            int RowCount;
            int CellCount;
            float SumDay;
            string StrHour;
            //按下确定选择的按钮  
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                //获得文件路径 
                string localFilePath = saveFileDialog.FileName.ToString();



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

                //秒钟
                Stopwatch timer = new Stopwatch();
                timer.Start();
                try
                {


                    //数据初始化
                    int TotalCount;     //总行数
                    int RowRead = 0;    //已读行数
                    int Percent = 0;    //百分比
                    TotalCount = TableName.Rows.Count;
                    lblStatus.Text = "共有" + TotalCount + "条数据";
                    lblStatus.Visible = true;
                    barStatus.Visible = true;

                    ISheet sheet = string.IsNullOrEmpty(TableName.TableName) ? workbook.CreateSheet("Sheet1") : workbook.CreateSheet(TableName.TableName);





                    //读取标题  
                    IRow rowHeader = sheet.CreateRow(0);
                    ICell cell = rowHeader.CreateCell(0);
                    cell.SetCellValue(DeviceNames);

                    rowHeader = sheet.CreateRow(1);
                    cell = rowHeader.CreateCell(0);
                    cell.SetCellValue(" ");
                    CellCount = 1;
                    while (TCurrent <= TEnd)
                    {
                        cell = rowHeader.CreateCell(CellCount);
                        cell.SetCellValue(TCurrent.ToString("yyyy-MM-dd"));
                        TCurrent = TCurrent.AddDays(1);
                        CellCount = CellCount + 1;
                    }
                    TCurrent= DateTime.Parse(TBegin.ToString("yyyy-MM-dd"));
                    RowCount = 2;
                    
                    while (RowCount-2<24)
                    {
                        CellCount = 0;
                        IRow rowData = sheet.CreateRow(RowCount);
                        StrHour = "";
                        if (RowCount==2)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "00";
                            cell.SetCellValue("0:00:00");
                        }
                        if (RowCount == 3)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "01";
                            cell.SetCellValue("1:00:00");
                        }
                        if (RowCount == 4)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "02";
                            cell.SetCellValue("2:00:00");
                        }
                        if (RowCount == 5)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "03";
                            cell.SetCellValue("3:00:00");
                        }
                        if (RowCount == 6)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "04";
                            cell.SetCellValue("4:00:00");
                        }
                        if (RowCount == 7)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "05";
                            cell.SetCellValue("5:00:00");
                        }
                        if (RowCount == 8)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "06";
                            cell.SetCellValue("6:00:00");
                        }
                        if (RowCount == 9)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "07";
                            cell.SetCellValue("7:00:00");
                        }
                        if (RowCount == 10)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "08";
                            cell.SetCellValue("8:00:00");
                        }
                        if (RowCount == 11)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "09";
                            cell.SetCellValue("9:00:00");
                        }
                        if (RowCount == 12)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "10";
                            cell.SetCellValue("10:00:00");
                        }
                        if (RowCount == 13)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "11";
                            cell.SetCellValue("11:00:00");
                        }
                        if (RowCount == 14)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "12";
                            cell.SetCellValue("12:00:00");
                        }
                        if (RowCount == 15)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "13";
                            cell.SetCellValue("13:00:00");
                        }
                        if (RowCount == 16)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "14";
                            cell.SetCellValue("14:00:00");
                        }
                        if (RowCount == 17)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "15";
                            cell.SetCellValue("15:00:00");
                        }
                        if (RowCount == 18)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "16";
                            cell.SetCellValue("16:00:00");
                        }
                        if (RowCount == 19)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "17";
                            cell.SetCellValue("17:00:00");
                        }
                        if (RowCount == 20)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "18";
                            cell.SetCellValue("18:00:00");
                        }
                        if (RowCount == 21)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "19";
                            cell.SetCellValue("19:00:00");
                        }
                        if (RowCount == 22)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "20";
                            cell.SetCellValue("20:00:00");
                        }
                        if (RowCount == 23)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "21";
                            cell.SetCellValue("21:00:00");
                        }
                        if (RowCount == 24)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "22";
                            cell.SetCellValue("22:00:00");
                        }
                        if (RowCount == 25)
                        {
                            cell = rowData.CreateCell(CellCount);
                            StrHour = "23";
                            cell.SetCellValue("23:00:00");
                        }
                        TCurrent = DateTime.Parse(TBegin.ToString("yyyy-MM-dd"));
                        CellCount = CellCount + 1;

                        while (TCurrent <= TEnd)
                        {
                            ICell icell = rowData.CreateCell(CellCount);
                            String strCurrent = TCurrent.ToString("yyyy-MM-dd")+" "+ StrHour;
                            SumDay = 0;
                            String strValue = "";
                            var sResult = TableName.Select("cDay='" + strCurrent + "'");
                            if (sResult.Length == 0)
                            {
                                strValue = "0";
                            }
                            else
                            {
                                strValue = sResult[0]["cPower"].ToString();
                            }

                            icell.SetCellValue(strValue.ToString());
                          
                            TCurrent = TCurrent.AddDays(1);
                            CellCount = CellCount + 1;
                        }
                        RowCount = RowCount + 1;
                    }
                   
                    

                    Application.DoEvents();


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


        public void ExportDataToExcel(DataTable TableName, string FileName, DateTime TBegin, DateTime TEnd, String[] DeviceIds, string[] DeviceNames)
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
            DateTime TCurrent = DateTime.Parse(TBegin.ToString("yyyy-MM-dd"));
            int RowCount;
            float SumDay;
            //按下确定选择的按钮  
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                //获得文件路径 
                string localFilePath = saveFileDialog.FileName.ToString();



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

                //秒钟
                Stopwatch timer = new Stopwatch();
                timer.Start();
                try
                {


                    //数据初始化
                    int TotalCount;     //总行数
                    int RowRead = 0;    //已读行数
                    int Percent = 0;    //百分比
                    TotalCount = TableName.Rows.Count;
                    lblStatus.Text = "共有" + TotalCount + "条数据";
                    lblStatus.Visible = true;
                    barStatus.Visible = true;

                    ISheet sheet = string.IsNullOrEmpty(TableName.TableName) ? workbook.CreateSheet("Sheet1") : workbook.CreateSheet(TableName.TableName);





                    //读取标题  
                    IRow rowHeader = sheet.CreateRow(0);
                    //for (int i = 0; i < TableName.Columns.Count; i++)
                    //{
                    //    ICell cell = rowHeader.CreateCell(i);
                    //    cell.SetCellValue(TableName.Columns[i].ColumnName);
                    //}
                    ICell cell = rowHeader.CreateCell(0);
                    cell.SetCellValue("");
                    cell = rowHeader.CreateCell(1);
                    cell.SetCellValue("总用电量");
                    for (int i = 0; i < DeviceNames.Length; i++)
                    {
                        ICell Ocell = rowHeader.CreateCell(i + 2);
                        Ocell.SetCellValue(DeviceNames[i]);
                    }
                    RowCount = 1;
                    while (TCurrent <= TEnd)
                    {
                        IRow rowData = sheet.CreateRow(RowCount);
                        String strCurrent = TCurrent.ToString("yyyy-MM-dd");
                        SumDay = 0;
                        String strValue = "";
                        ICell icell = rowData.CreateCell(0);
                        icell.SetCellValue(strCurrent);
                        for (int i = 0; i < DeviceNames.Length; i++)
                        {
                            ICell Ocell = rowData.CreateCell(i + 2);
                            var sResult = TableName.Select("cDay='" + strCurrent + "' and deviceid=" + DeviceIds[i]);
                            if (sResult.Length == 0)
                            {
                                strValue = "0";
                            }
                            else
                            {
                                strValue = sResult[0]["cPower"].ToString();
                            }
                            Ocell.SetCellValue(strValue);
                            SumDay = SumDay + float.Parse(strValue);
                        }
                        icell = rowData.CreateCell(1);
                        icell.SetCellValue(SumDay.ToString());
                        RowCount = RowCount + 1;
                        TCurrent = TCurrent.AddDays(1);

                    }

                    ////读取数据  
                    //for (int i = 0; i < TableName.Rows.Count; i++)
                    //{
                    //    IRow rowData = sheet.CreateRow(i + 1);
                    //    for (int j = 0; j < TableName.Columns.Count; j++)
                    //    {
                    //        ICell cell = rowData.CreateCell(j);
                    //        cell.SetCellValue(TableName.Rows[i][j].ToString());
                    //    }
                    //    //状态栏显示
                    //    RowRead++;
                    //    Percent = (int)(100 * RowRead / TotalCount);
                    //    barStatus.Maximum = TotalCount;
                    //    barStatus.Value = RowRead;
                    //    lblStatus.Text = "共有" + TotalCount + "条数据，已读取" + Percent.ToString() + "%的数据。";
                    //    Application.DoEvents();
                    //}

                    Application.DoEvents();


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

        private void cboDevice_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

      
    }



}
