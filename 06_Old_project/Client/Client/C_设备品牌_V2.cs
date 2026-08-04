using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace Client
{
    public partial class C_设备品牌_V2 : Form
    {

        private string sqlGetData = "select a.id,a.name,b.name as DevicetypeName from DeviceModel A INNER JOIN DeviceType b on a.TypeID=b.ID where 1=1 ";

        //List<GroupBox> lstSGroupBox = new List<GroupBox>();
        //List<GroupBox> lstCGroupBox = new List<GroupBox>();
        //List<TextBox> lstSTextBox = new List<TextBox>();
        //List<TextBox> lstSRemarkTextBox = new List<TextBox>();
        //List<TextBox> lstSRuleTextBox = new List<TextBox>();
        //List<TextBox> lstCTextBox = new List<TextBox>();
        //List<TextBox> lstCRemarkTextBox = new List<TextBox>();
        //List<TextBox> lstCRuleTextBox = new List<TextBox>();
        //List<ComboBox> lstCParamComboBox = new List<ComboBox>();
        public C_设备品牌_V2()
        {
            InitializeComponent();

            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            DG_网关信息.DataSource = dt;
            

            iniDeviceType(cboIEquipmentType);
            iniDeviceType(cboEquipmentType);

            iniEnergyType(cboEnergyType);
            iniEnergyType(cboIEnergyType);

            iniControlType(cboCParam);

            iniControlType(cboSParam);


            List<ListItem> lt = new List<ListItem>();
            lt.Add(new ListItem("0","固定值"));
            lt.Add(new ListItem("1", "变量"));

            cboValueType.DataSource = lt;
            cboValueType.DisplayMember = "Value";
            cboValueType.ValueMember = "Key";

            cboValueType.SelectedIndex = 0;




        }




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
        private void iniControlType(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from Api_ControlType ").Tables[0];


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

            cb.SelectedIndex = 1;
            //CboGatewayInfo(-1);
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

       

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboEquipmentType.SelectedItem;
            ListItem ltg1 = (ListItem)cboEnergyType.SelectedItem;
            //ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

            if (ltb1.Key!="-1")
            {
                str = str + " and b.id=" + ltb1.Key.ToString();
            }
            //if (ltg1.Key != "-1")
            //{
            //    str = str + " and c.Modid=" + ltg1.Key.ToString();
            //}
            //if (ltn1.Key != "-1")
            //{
            //    str = str + " and a.id=" + ltn1.Key.ToString();
            //}
            DataTable dt = SQLHelper.Query(str).Tables[0];
            DG_网关信息.DataSource = dt;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }



        //private void ListNodeType()
        //{

        //    DataTable dt = SQLHelper.Query(" select id,name from [NodesType] ").Tables[0];


        //    List<ListItem> lt = new List<ListItem>();

        //    lt.Add(new ListItem("-1", "ALL"));

        //    for (int i = 0; i < dt.Rows.Count; i++)
        //    {
        //        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
        //    }

        //    cboNodesType.DataSource = lt;
        //    cboNodesType.DisplayMember = "Value";
        //    cboNodesType.ValueMember = "Key";
        //    cboNodesType.SelectedIndex = 0;

        //}

        private void cboIBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            //CboGatewayInfo(cboIGateWay, cboIBuilding);
        }

        //private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        //{

        //    txtGatewaySN.Text = cboIGateWay.Text;
        //    //ListItem lt = (ListItem)cboIGateWay.SelectedItem;
        //    //if (lt is null)
        //    //{
        //    //    return;
        //    //}
        //    //DataTable dt = SQLHelper.Query("select * from [dbo].[Gateway] where id="+lt.Key).Tables[0];

        //    //String strNodes;

        //    ////cboNodeSN.Items.Clear();
        //    //if (dt.Rows.Count>0)
        //    //{
        //    //    txtGateWaySN.Text = dt.Rows[0]["Code"].ToString();
        //    //    strNodes = dt.Rows[0]["DefaultSN"].ToString();
        //    //    String[] lNodes = strNodes.Split(',');
        //    //    String sql = "select Code from nodes where code in (";
        //    //    foreach (var item in lNodes)
        //    //    {
        //    //        sql = sql + "'" + item + "',";
        //    //    }
        //    //    sql = sql + "'')";

        //    //    DataTable dt2 = SQLHelper.Query(sql).Tables[0];

        //    //    List<ListItem> lts = new List<ListItem>();

        //    //    foreach (var item in lNodes)
        //    //    {
        //    //        bool isExists = false;
        //    //        for (int i = 0; i < dt2.Rows.Count; i++)
        //    //        {
        //    //            if (dt2.Rows[i]["Code"].ToString()== item)
        //    //            {
        //    //                isExists = true;
        //    //            }
        //    //        }
        //    //        if (isExists==false)
        //    //        {
        //    //            lts.Add(new ListItem(item, item));
        //    //        }
        //    //    }
        //    //    cboNodeSN.DataSource = lts;
        //    //    cboNodeSN.DisplayMember = "Value";
        //    //    cboNodeSN.ValueMember = "Key";
        //    //}
        //}

        //private void cboSource_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    cboControlItems.Text = "";
        //    cboControlItems.Items.Clear();
        //    if (cboSource.Text=="有源")
        //    {
              
        //        cboControlItems.Items.Add("模拟量");
        //        cboControlItems.Items.Add("开关量");
        //        cboControlItems.Items.Add("modbus");
        //        cboControlItems.Items.Add("模拟量, modbus");
        //        cboControlItems.Items.Add("开关量,modbus");
        //        gbHasSource.Visible = true;
        //    }
        //    if (cboSource.Text == "无源")
        //    {
               
        //        cboControlItems.Items.Add("温度");
        //        cboControlItems.Items.Add("温湿度");
        //        cboControlItems.Items.Add("压力");
        //        gbHasSource.Visible = false;
        //    }
        //}

        //private void cboControlItems_SelectedIndexChanged(object sender, EventArgs e)
        //{

        //    if (cboControlItems.Text == "模拟量")
        //    {
        //        gbMNL.Visible = true;
        //        gbModus.Visible = false;
        //        gbKaiguan.Visible = false;

        //    }
        //    if (cboControlItems.Text == "开关量")
        //    {
        //        gbMNL.Visible = false;
        //        gbModus.Visible = false;
        //        gbKaiguan.Visible = true;
        //    }
        //    if (cboControlItems.Text == "modbus")
        //    {
        //        gbMNL.Visible = false;
        //        gbModus.Visible = true;
        //        gbKaiguan.Visible = false;
        //    }
        //    if (cboControlItems.Text == "模拟量, modbus")
        //    {
        //        gbMNL.Visible = true;
        //        gbModus.Visible = true;
        //        gbKaiguan.Visible = false;
        //    }
        //    if (cboControlItems.Text == "开关量,modbus")
        //    {
        //        gbMNL.Visible = false;
        //        gbModus.Visible = true;
        //        gbKaiguan.Visible = true;
        //    }
        //}

        //private void AddMN( ComboBox cb)
        //{
        //    cb.Items.Add("4-20");
        //    cb.Items.Add("0-10");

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
        private void IniDeviceModel(ComboBox cb,string DeviceID)
        {
            DataTable dt = SQLHelper.Query(" select id,name from DeviceModel where typeid= "+ DeviceID).Tables[0];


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

        //private void cboEqupmentType1_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    if (cboEqupmentType1.SelectedValue.ToString() == "System.Data.DataRowView") return;
        //    IniDeviceModel(cboEqupmentBrand1, cboEqupmentType1.SelectedValue.ToString());
        //}

        //private void cboEqupmentType2_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    if (cboEqupmentType2.SelectedValue.ToString() == "System.Data.DataRowView") return;
        //    IniDeviceModel(cboEqupmentBrand2, cboEqupmentType2.SelectedValue.ToString());
        //}

        //private void cboEqupmentType3_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    if (cboEqupmentType3.SelectedValue.ToString() == "System.Data.DataRowView") return;
        //    IniDeviceModel(cboEqupmentBrand3, cboEqupmentType3.SelectedValue.ToString());
        //}

        //private void cboEqupmentType4_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    if (cboEqupmentType4.SelectedValue.ToString() == "System.Data.DataRowView") return;
        //    IniDeviceModel(cboEqupmentBrand4, cboEqupmentType4.SelectedValue.ToString());
        //}

        private void DG_网关信息_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            if (e.RowIndex == -1|| e.ColumnIndex==-1)
            {
                return;
            }

            string buttonText;

            try
            {
                buttonText = DG_网关信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();
            }
            catch (Exception ex)
            {

                return; ;
            }

            

            //string buttonText = DG_网关信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改" || buttonText == "复制")
            {

                
                String sql;
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[4].Value.ToString();
                lblId.Text = id;
                lblModelid.Text = id;
                sql = "Select * from [DeviceModel] where id=" + id;
                DataTable dtDeviceModel = SQLHelper.Query(sql).Tables[0];

                txtDeviceModel.Text = dtDeviceModel.Rows[0]["Name"].ToString();

                cboIEquipmentType.SelectedValue = dtDeviceModel.Rows[0]["TypeID"].ToString();

                cboIEnergyType.SelectedValue = dtDeviceModel.Rows[0]["EnergyTypeID"].ToString();
                txtRemark.Text = dtDeviceModel.Rows[0]["Remark"].ToString();

                groupBox2.Visible = false;
                groupBox1.Visible = false;

                if (buttonText == "复制")
                {
                    lblId.Text = "0";

                    btnAddUpdate.Visible = true;
                    btnAddUpdate.Text = "新增";
                }
                else
                {
                    btnAddUpdate.Visible = true;
                    btnAddUpdate.Text = "修改";
                }
            }
            if (buttonText == "删除")
            {
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[4].Value.ToString();
                String name = this.DG_网关信息.Rows[e.RowIndex].Cells[5].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [DeviceModel] where id=" + id;
                    SQLHelper.ExecuteSql(sql);

                    sql = "Delete [Formworks] where Modelid=" + id;
                    SQLHelper.ExecuteSql(sql);
                    MessageBox.Show("删除成功");
                    //String Content = "";
                    //Content = "{";



                    //Content = Content + "\"id\": [";

                    //Content = Content + id + "],";

                    //Content = Content + "}";

                    //String retString = WebAPIHelp.PostFunction("/api/ESC/DeleteGateway", Content);
                    //JObject jo = JObject.Parse(retString);
                    //MessageBox.Show(jo["message"].ToString());
                    DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
                    DG_网关信息.DataSource = dt;
                }
                btnClear_Click(null, null);
            }
            if (buttonText == "值映射" )
            {
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[4].Value.ToString();
                Form fm = new S_值映射(id);
                fm.StartPosition = FormStartPosition.CenterScreen;
                fm.ShowDialog();

            }
            if (buttonText == "维护命令")
            {

                btnAddUpdate.Visible = false;
                groupBox1.Visible = true;
                groupBox2.Visible = true;
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[4].Value.ToString();

                lblModelid.Text = id;
                String sql = "Select * from [DeviceModel] where id=" + id;
                DataTable dtDeviceModel = SQLHelper.Query(sql).Tables[0];

                txtDeviceModel.Text = dtDeviceModel.Rows[0]["Name"].ToString();

                cboIEquipmentType.SelectedValue = dtDeviceModel.Rows[0]["TypeID"].ToString();

                cboIEnergyType.SelectedValue = dtDeviceModel.Rows[0]["EnergyTypeID"].ToString();
                txtRemark.Text = dtDeviceModel.Rows[0]["Remark"].ToString();

                //string sql = "";
                DataTable dtf1 = SQLHelper.Query("Select id,name,remark,sortid as '通道',Crule as '接收处理' ,ControlType as '接收类型'from [Formworks] where groupid=1 and modelid=" + id).Tables[0];

                dgFormworks1.DataSource = dtf1;

                sql = "Select id,name,remark,ControlType as '参数类型',Crule as '接收处理',ControlDefualt as '默认值',valueType as '变量类型' from [Formworks] where groupid=2 and modelid=" + id;
                DataTable dtf2 = SQLHelper.Query(sql).Tables[0];

                dgFormworks2.DataSource = dtf2;

            }
        }

      
        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";


          
            txtDeviceModel.Text = "";

            cboIEquipmentType.SelectedIndex =0 ;

            cboIEnergyType.SelectedIndex = 0;
            txtRemark.Text = "";
            lblModelid.Text = "0";


            btnAddUpdate.Visible = true;
            btnAddUpdate.Text = "新增";
            dgFormworks1.DataSource = null;
            dgFormworks2.DataSource = null;

            txtSModbus.Text = "";
            lblF1.Text = "0";
            txtSRemark.Text = "";
            txtSRule.Text = "";
            cboSParam.Text = "";


            txtCModbus.Text = "";
            lblF2.Text = "0";
            txtCRemark.Text = "";
            txtCRule.Text = "";
            cboCParam.Text = "";
            txtDefault.Text = "";

            groupBox1.Visible = false;
            groupBox2.Visible = false;


        }


        private string getFormwokrs( string DeviceModelid)
        {
            string strReturn = "";

            DataTable dt = SQLHelper.Query(" select * from Formworks where groupid=1 and  modelid= "+DeviceModelid).Tables[0];

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                strReturn = strReturn + dt.Rows[i]["Name"].ToString().Trim() + ",";
            }
            if (strReturn.Length>0)
            {
                strReturn = strReturn.Substring(0, strReturn.Length - 1);
            }

            return strReturn;

        }
        private void btnAddUpdate_Click(object sender, EventArgs e)
        {
            if (lblId.Text =="" || lblId.Text == "0")
            {
                if (CheckData())
                {

                    InsertData();
                    MessageBox.Show("新增成功");
                }
            }
            else
            {
                if (CheckData())
                {
                    UpateData(lblId.Text);
                    MessageBox.Show("更新成功");
                    DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
                    DG_网关信息.DataSource = dt;
                }            
            }
            btnClear_Click(null, null);
            btnAddUpdate.Text = "新增";
            btnAddUpdate.Enabled = true;
            btnQuery_Click(null, null);

            //Content = Content + "\"id\": " + lblId.Text + ",";
            //Content = Content + "\"name\":\"" + txtGateWay.Text + "\",";
            //Content = Content + "\"code\":\"" + txtGatewaySN.Text + "\",";
            //Content = Content + "\"model\":\"\",";
            //if (cboType.Text=="SIM")
            //{
            //    Content = Content + "\"sim\":\"" + txtSIM.Text + "\",";
            //    Content = Content + "\"rg45\":\"\",";
            //}
            //else
            //{
            //    Content = Content + "\"sim\":\"\",";
            //    Content = Content + "\"rg45\":\"\",";
            //}
            //Content = Content + "\"picUrl\":\"\",";
            //if (rbStart.Checked)
            //{
            //    Content = Content + "\"status\": 1,";
            //}
            //else
            //{
            //    Content = Content + "\"status\": 0,";
            //}
            //Content = Content + "\"route\":\"" + cboChannel.Text + "\",";
            //Content = Content + "\"power\":\"\",";
            //Content = Content + "\"rate\":\"\",";

            //Content = Content + "\"timeOut\":\"" + txtTimeout.Text.ToString() + "\",";

            //Content = Content + "\"encryptKey\":\"\",";
            //Content = Content + "\"remark\":\"" + txtRemark.Text.ToString() + "\",";

            //Content = Content + "\"buildingId\":\"" + cboIBuilding.SelectedValue.ToString() + "\",";
            //Content = Content + "\"buildingName\":\"" + cboIBuilding.Text.ToString() + "\",";
            //Content = Content + "\"report_cfg\":\"\",";
            //Content = Content + "\"ctrl_cfg\":\"\",";
            //Content = Content + "\"channel\":\"\","; 

            //Content = Content + "\"dataSource\":\"" + cboDataSource.Text.ToString() + "\",";

            //String defaultSN = "";
            //String defaultSNArry = "";

            //Content = Content + "\"defaultSnArray\": [";
            //foreach (var item in lstNodesNo.Items)
            //{
            //    if (item.ToString().Length > 0)
            //    {
            //        defaultSN = defaultSN + item + ",";
            //        defaultSNArry = defaultSNArry + "\"" + item + "\",";
            //    }
            //}
            //if (defaultSN.Length>0)
            //{
            //    defaultSNArry = defaultSNArry.Substring(0, defaultSNArry.Length - 2)+"\"";
            //    defaultSN = defaultSN.Substring(0, defaultSN.Length - 1);
            //}
            //Content = Content+ defaultSNArry + "],";
            //Content = Content + "\"defaultSn\":\"" + defaultSN + "\"";
            //Content = Content + "}";

            //String retString = WebAPIHelp.PostFunction("/api/ESC/AddOrEditGateway", Content);
            //JObject jo = JObject.Parse(retString);
            //MessageBox.Show(jo["message"].ToString());
        }

        private void cboIEquipmentType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboIEquipmentType.SelectedValue is null)
            {
                return;
            }

            String deviceid = cboIEquipmentType.SelectedValue.ToString();

            DataTable dt = SQLHelper.Query(" Select * from DeviceType_Modbus where DeviceTypeId= " + deviceid+" order by groupid,sortid").Tables[0];

            
            var str1 = dt.Select("groupid=1");
            
            if (str1.Count()>0)
            {
                //tabModbusS.Visible = true;


                //cboSRemarks.DataSource = dt;

                cboSRemarks.Items.Clear();
                for (int i = 0; i < str1.Count(); i++)
                {

                    cboSRemarks.Items.Add( str1[i]["FormworksRemark"].ToString());
                    

                }
               
            }
            //else
            //{
            //    tabModbusS.Visible = false;

            //}
            var str2 = dt.Select("groupid=2");
            if (str2.Count() > 0)
            {

                //tabModbusC.Visible = true;
                cboCRemarks.Items.Clear();
                for (int i = 0; i < str2.Count(); i++)
                {

                    cboCRemarks.Items.Add(str2[i]["FormworksRemark"].ToString());
                   
                }
               
            }
            //else
            //{
            //    tabModbusC.Visible = false;
            //}


        }



        private void InsertData()
        {
            String sql = "INSERT INTO [dbo].[DeviceModel]([Name],[EnergyTypeID],[TypeID],[Remark]) ";
            sql = sql + " Select '"+txtDeviceModel.Text+"','"+ cboIEnergyType.SelectedValue+"','"+cboIEquipmentType.SelectedValue+"','"+txtRemark.Text+"'";

            SQLHelper.ExecuteSql(sql);

            //DataTable dt = SQLHelper.Query("Select top 1 * from DeviceModel order by id desc ").Tables[0];
            //string modelid = dt.Rows[0]["id"].ToString();
            
            //for (int i = 0; i < lstSGroupBox.Count(); i++)
            //{
            //    if (lstSGroupBox[i].Enabled==true && tabModbusS.Visible == true && lstSTextBox[i].Text.ToString() != "")
            //    {
            //        sql = "INSERT INTO [dbo].[Formworks]([Name],[ModelID],[Remark],[GroupID],[ControlType],[CRule],Sortid)";
            //        sql = sql + " Select '" + lstSTextBox[i].Text + "','" + modelid + "','" + lstSRemarkTextBox[i].Text + "','1','','" + lstSRuleTextBox[i].Text + "','"+(i+1).ToString()+"'";
            //        SQLHelper.ExecuteSql(sql);
            //    }
            //}

            //for (int i = 0; i < lstCGroupBox.Count(); i++)
            //{
            //    if (lstCGroupBox[i].Enabled == true && tabModbusC.Visible == true && lstCTextBox[i].Text.ToString()!="")
            //    {
            //        sql = "INSERT INTO [dbo].[Formworks]([Name],[ModelID],[Remark],[GroupID],[ControlType],[CRule],Sortid) ";
            //        sql = sql + " Select '" + lstCTextBox[i].Text + "','" + modelid + "','" + lstCRemarkTextBox[i].Text + "','2','" + lstCParamComboBox[i].Text + "','" + lstCRuleTextBox[i].Text + "','" + i.ToString() + "'";
            //        SQLHelper.ExecuteSql(sql);
            //    }
            //}

        }


        private void InsertDataF1(string id)
        {
            string sql = "INSERT INTO [dbo].[Formworks]([Name],[ModelID],[Remark],[GroupID],[ControlType],[CRule],Sortid)";
            sql = sql + " Select '" + txtSModbus.Text + "','" + id + "','" + txtSRemark.Text + "','1','" + cboSParam.Text + "','" + txtSRule.Text + "','" + nUDSort.Value.ToString()+"'";
            SQLHelper.ExecuteSql(sql);
               
        }

        private void InsertDataF2(string id)
        {
            string sql = "INSERT INTO [dbo].[Formworks]([Name],[ModelID],[Remark],[GroupID],[ControlType],[CRule],Sortid,ControlDefualt,valuetype,value) ";
            sql = sql + " Select '" + txtCModbus.Text + "','" + id + "','" + txtCRemark.Text + "','2','" + cboCParam.Text + "','" + txtCRule.Text + "','1','"+txtDefault.Text+"','" + cboValueType.SelectedValue + "','" + textValue.Text + "'";
            SQLHelper.ExecuteSql(sql);
        }

        private void UpateData( string modelid)
        {
            String sql = "";
            sql = sql + " UPDATE[dbo].[DeviceModel]";
            sql = sql + "SET[Name] = '" + txtDeviceModel.Text + "'";
            sql = sql + ",[EnergyTypeID] = '" + cboIEnergyType.SelectedValue + "'";
            sql = sql + ",[TypeID] = '" + cboIEquipmentType.SelectedValue + "'";

            sql = sql + ",[Remark] = '" + txtRemark.Text + "'";
            sql = sql + " WHERE id=" + modelid;

              SQLHelper.ExecuteSql(sql);


            //for (int i = 0; i < lstSGroupBox.Count(); i++)
            //{
            //    if (lstSGroupBox[i].Enabled == true && tabModbusS.Visible == true && lstSTextBox[i].Text.ToString() != "")
            //    {
            //        sql = "UPDATE[dbo].[Formworks]";

            //        sql = sql + " SET[Name] ='" + lstSTextBox[i].Text + "'";
            //        sql = sql + ",[Remark] = '" + lstSRemarkTextBox[i].Text + "'";
            //        sql = sql + ",[CRule] =  '" + lstSRuleTextBox[i].Text + "'";

            //        sql = sql + " Where groupid=1 and ModelID=" + modelid + " and Sortid =" + (i+1).ToString();
                   
            //        SQLHelper.ExecuteSql(sql);
            //    }
            //}

            //for (int i = 0; i < lstCGroupBox.Count(); i++)
            //{
            //    if (lstCGroupBox[i].Enabled == true && tabModbusC.Visible == true && lstCTextBox[i].Text.ToString() != "")
            //    {
            //        sql = "UPDATE[dbo].[Formworks]";

            //        sql = sql + " SET[Name] ='" + lstCTextBox[i].Text + "'";
            //        sql = sql + ",[Remark] = '" + lstCRemarkTextBox[i].Text + "'";
            //        sql = sql + ",[ControlType] = '" + lstCParamComboBox[i].Text + "'";
            //        sql = sql + ",[CRule] =  '" + lstCRuleTextBox[i].Text + "'";

            //        sql = sql + " Where groupid=2 and ModelID=" + modelid + " and Sortid =" + (i+1).ToString();
            //         SQLHelper.ExecuteSql(sql);
            //    }
            //}

        }

        private void UpateDataF1(string id)
        {
            String sql = "";


            sql = "UPDATE[dbo].[Formworks]";

            sql = sql + " SET[Name] ='" + txtSModbus.Text + "'";
            sql = sql + ",[Remark] = '" + txtSRemark.Text + "'";
            sql = sql + ",[ControlType] = '" + cboSParam.Text + "'";
            sql = sql + ",[Sortid] = '" + nUDSort.Value.ToString() + "'";
            sql = sql + ",[CRule] =  '" + txtSRule.Text + "'";
            sql = sql + " Where id=" + id;

            SQLHelper.ExecuteSql(sql);

        }
        private void UpateDataF2(string id)
        {
            String sql = "";
          
            sql = "UPDATE[dbo].[Formworks]";

            sql = sql + " SET[Name] ='" + txtCModbus.Text + "'";
            sql = sql + ",[Remark] = '" + txtCRemark.Text + "'";
            sql = sql + ",[ControlType] = '" + cboCParam.Text + "'";
            sql = sql + ",[CRule] =  '" + txtCRule.Text + "'";
            sql = sql + ",[ControlDefualt] =  '" + txtDefault.Text + "'";
            sql = sql + ",[ValueType] =  '" + cboValueType.SelectedValue + "'";
            sql = sql + ",[Value] =  '" + textValue.Text + "'";
            sql = sql + " Where id="+id;
            SQLHelper.ExecuteSql(sql);
                

        }

        private bool CheckData()
        {

            if (txtDeviceModel.Text == "")
            {
                MessageBox.Show("请输入品牌");

                txtDeviceModel.Focus();
                return false;
            }
            

            return true;
        }

        private bool  CheckDataF1()
        {

            if (txtSModbus.Text=="")
            {
                MessageBox.Show("请输入指令");

                txtSModbus.Focus();
                return false;
            }
            if (txtSRemark.Text == "")
            {
                MessageBox.Show("请输入备注");

                return false;
            }
           
            return true;
        }
        private bool CheckDataF2()
        {

            if (txtCModbus.Text == "")
            {
                MessageBox.Show("请输入指令");

                txtCModbus.Focus();
                return false;
            }
            if (txtCRemark.Text == "")
            {
                MessageBox.Show("请输入备注");

                return false;
            }

            return true;
        }


        private void dgFormworks1_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            if (e.RowIndex == -1|| e.ColumnIndex==-1)
            {
                return;
            }

            string buttonText = dgFormworks1.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改" )
            {



                btnAddAndUpdate1.Text = "更新 读取命令";
                String sql;
                id = this.dgFormworks1.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblF1.Text = id;
                sql = "Select * from [Formworks] where id=" + id;
                DataTable dtf = SQLHelper.Query(sql).Tables[0];

                txtSModbus.Text = dtf.Rows[0]["Name"].ToString();
                txtSRemark.Text = dtf.Rows[0]["Remark"].ToString();
                txtSRule.Text = dtf.Rows[0]["Crule"].ToString();
                cboSParam.Text = dtf.Rows[0]["ControlType"].ToString();
                nUDSort.Value =int.Parse( dtf.Rows[0]["Sortid"].ToString());
            }
            if (buttonText == "删除")
            {
                id = this.dgFormworks1.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.dgFormworks1.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [Formworks] where id=" + id;
                    SQLHelper.ExecuteSql(sql);
                    MessageBox.Show("删除成功");
                 
                    DataTable dt = SQLHelper.Query("Select id,name,remark,sortid as '通道',Crule as '接收处理',ControlType as '接收类型' from [Formworks] where groupid=1 and modelid=" + lblModelid.Text).Tables[0];
                    dgFormworks1.DataSource = dt;
                }

                txtSModbus.Text = "";
                lblF1.Text = "0";
                txtSRemark.Text = "";
                txtSRule.Text = "";
                cboSParam.Text = "";
                btnAddAndUpdate1.Text = "新增";
            }
        }

        private void dgFormworks2_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex == -1|| e.ColumnIndex==-1)
            {
                return;
            }
            string buttonText = dgFormworks2.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {


                btnAddAndUpdate2.Text = "修改 控制命令";

                String sql;
                id = this.dgFormworks2.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblF2.Text = id;
                sql = "Select * from [Formworks] where id=" + id;
                DataTable dtf = SQLHelper.Query(sql).Tables[0];

                txtCModbus.Text = dtf.Rows[0]["Name"].ToString();
                txtCRemark.Text = dtf.Rows[0]["Remark"].ToString();
                txtCRule.Text = dtf.Rows[0]["Crule"].ToString();
                cboCParam.Text = dtf.Rows[0]["ControlType"].ToString();
                txtDefault.Text = dtf.Rows[0]["ControlDefualt"].ToString();
                cboValueType.SelectedValue = dtf.Rows[0]["ValueType"].ToString();
                textValue.Text = dtf.Rows[0]["Value"].ToString();
            }
            if (buttonText == "删除")
            {
                id = this.dgFormworks2.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.dgFormworks2.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [Formworks] where id=" + id;
                    SQLHelper.ExecuteSql(sql);
                    MessageBox.Show("删除成功");
                    //String Content = "";
                    //Content = "{";



                    DataTable dt = SQLHelper.Query("Select id,name,remark,ControlType as '参数类型',Crule as '接收处理',ControlDefualt as '默认值',valueType as '变量类型' FROM [Formworks] where groupid=2 and modelid=" + lblModelid.Text).Tables[0];
                    dgFormworks2.DataSource = dt;
                }

                txtCModbus.Text = "";
                lblF2.Text = "0";
                txtCRemark.Text = "";
                txtCRule.Text = "";
                cboCParam.Text = "";
                txtDefault.Text = "";
                cboValueType.SelectedValue = "0";
                btnAddAndUpdate2.Text = "修改 控制命令";
            }
        }

        private void cboSRemarks_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtSRemark.Text = cboSRemarks.Text;
        }

        private void btnAddAndUpdate1_Click(object sender, EventArgs e)
        {
            if (lblF1.Text == "" || lblF1.Text == "0")
            {
                if (CheckDataF1())
                {

                    InsertDataF1(lblModelid.Text);

                    DataTable dtf1 = SQLHelper.Query("Select id,name,remark,sortid as '通道',Crule as '接收处理',ControlType as '接收类型' from [Formworks] where groupid=1 and modelid=" + lblModelid.Text).Tables[0];


                    dgFormworks1.DataSource = dtf1;


                    txtSModbus.Text = "";
                    lblF1.Text = "0";
                    txtSRemark.Text = "";
                    txtSRule.Text = "";
                    cboSParam.Text = "";
                    MessageBox.Show("新增成功");
                }
            }
            else
            {
                if (CheckDataF1())
                {
                    UpateDataF1(lblF1.Text);

                    string sql = "Select id,name,remark,sortid as '通道',Crule as '接收处理',ControlType as '接收类型' from [Formworks] where groupid=1 and modelid=" + lblModelid.Text;
                    DataTable dtf1 = SQLHelper.Query(sql).Tables[0];

                    dgFormworks1.DataSource = dtf1;
                    MessageBox.Show("更新成功");
                    txtSModbus.Text = "";
                    lblF1.Text = "0";
                    txtSRemark.Text = "";
                    txtSRule.Text = "";
                    cboSParam.Text = "";
                }
            }

            btnAddAndUpdate1.Text = "新增 读取命令";
        }

        private void btnAddAndUpdate2_Click(object sender, EventArgs e)
        {
            if (lblF2.Text == "" || lblF2.Text == "0")
            {
                if (CheckDataF2())
                {

                    InsertDataF2(lblModelid.Text);

                   

                    string sql = "Select id,name,remark,ControlType as '参数类型',Crule as '接收处理',ControlDefualt as '默认值',valueType as '变量类型' from [Formworks] where groupid=2 and modelid=" + lblModelid.Text;
                    DataTable dtf2 = SQLHelper.Query(sql).Tables[0];

                    dgFormworks2.DataSource = dtf2;

                    MessageBox.Show("新增成功");
                    txtCModbus.Text = "";
                    lblF2.Text = "0";
                    txtCRemark.Text = "";
                    txtCRule.Text = "";
                    cboCParam.Text = "";
                    txtDefault.Text = "";
                    cboValueType.SelectedValue = 0;
                    textValue.Enabled = false;
                    textValue.Text = "";
                }
            }
            else
            {
                if (CheckDataF2())
                {
                    UpateDataF2(lblF2.Text);

                    string sql = "Select id,name,remark,ControlType as '参数类型',Crule as '接收处理',ControlDefualt as '默认值' ,valueType as '变量类型' from [Formworks] where groupid=2 and modelid=" + lblModelid.Text;
                    DataTable dtf2 = SQLHelper.Query(sql).Tables[0];

                    dgFormworks2.DataSource = dtf2;
                    MessageBox.Show("更新成功");
                    txtCModbus.Text = "";
                    lblF2.Text = "0";
                    txtCRemark.Text = "";
                    txtCRule.Text = "";
                    cboCParam.Text = "";
                    txtDefault.Text = "";
                    cboValueType.SelectedValue = 0;
                    textValue.Enabled = false;
                    textValue.Text = "";

                }
            }

            btnAddAndUpdate2.Text = "新增 控制命令";
        }

        private void cboValueType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboValueType.Text == "变量")
            {
                textValue.Enabled = true;
                  
            }
            else
            {
                textValue.Enabled = false;
                textValue.Text = "";
            }

        }

        private void cboEquipmentType_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }


}
