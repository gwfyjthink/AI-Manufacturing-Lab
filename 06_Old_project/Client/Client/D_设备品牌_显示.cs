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
    public partial class D_设备品牌_显示 : Form
    {

        private string sqlGetData1 = "select a.id,Row_Number() over ( order by a.id) as init, c.Name as '设备类型',b.name as'设备型号',a.valuename AS '显示内容',a.digits as '显示小数位数',a.unit as '显示单位',''as '资料来源'   from [DeviceModel_Mapping] a inner join [DeviceModel] b on a.modelid=b.id inner join DeviceType c on b.typeid = c.id where 1=1 ";

        private string sqlGetData2 = "select a.id,Row_Number() over ( order by a.id) as init, c.Name as '设备类型',b.name as'设备型号',a.valuename AS '显示内容',a.digits as '显示小数位数',a.unit as '显示单位',''as '资料来源'   from [Device_Mapping] a inner join [DeviceModel] b on a.modelid=b.id inner join DeviceType c on b.typeid = c.id where 1=1 ";

        private string sqlConditionGetData1 = @"SELECT [ID],[Name],[Condition],[CompareValue],[Script] FROM [dbo].[DeviceModel_Mapping2]  Where DModleMappinglid = ";

        private string sqlConditionGetData2 = @"SELECT [ID],[Name],[Condition],[CompareValue],[Script] FROM [dbo].[Device_Mappings]  Where DModleMappinglid = ";

        private String sqlGetData;
        private String sqlConditionGetData;

        private string MModelid;
        private string MDeviceid;
        string DModleMappinglid;

        Boolean isMapping = false;
        Boolean isMapping2 = false;
        //List<GroupBox> lstSGroupBox = new List<GroupBox>();
        //List<GroupBox> lstCGroupBox = new List<GroupBox>();
        //List<TextBox> lstSTextBox = new List<TextBox>();
        //List<TextBox> lstSRemarkTextBox = new List<TextBox>();
        //List<TextBox> lstSRuleTextBox = new List<TextBox>();
        //List<TextBox> lstCTextBox = new List<TextBox>();
        //List<TextBox> lstCRemarkTextBox = new List<TextBox>();
        //List<TextBox> lstCRuleTextBox = new List<TextBox>();
        //List<ComboBox> lstCParamComboBox = new List<ComboBox>();
        public D_设备品牌_显示()
        {
            InitializeComponent();
        }
        public D_设备品牌_显示(String Modelid,String Deviceid)
        {
            InitializeComponent();

            MModelid = Modelid;
            MDeviceid = Deviceid;

            btnReset.Enabled = true;
            btnAddUpdate.Enabled = false;
            btnAddUpdateCondition.Enabled = false;

            DataTable dt = SQLHelper.Query("select * from [Device_Mapping] where Deviceid=" + Deviceid + " and Modelid=" + Modelid).Tables[0];

            if (dt.Rows.Count>0)
            {
                isMapping = true;
            }
            dt = SQLHelper.Query("SELECT * FROM [dbo].[Device_Mapping] A INNER JOIN  [Device_Mappings] B ON A.ID=B.DModleMappinglid where a.Deviceid=" + Deviceid + " and a.Modelid=" + Modelid).Tables[0];

            if (dt.Rows.Count > 0)
            {
                isMapping2 = true;
            }
            sqlGetData = sqlGetData1 + " AND A.Modelid=" + Modelid;
            if (isMapping)
            {
                sqlGetData= sqlGetData2+ " AND A.Modelid=" + Modelid+" AND a.Deviceid="+Deviceid;
                btnReset.Enabled = false;
                btnAddUpdate.Enabled = true;
                btnAddUpdateCondition.Enabled = true;
                sqlConditionGetData = sqlConditionGetData2;
            }
            DG_网关信息.DataSource = SQLHelper.Query(sqlGetData).Tables[0]; 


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

            cb.SelectedIndex = 0;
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

       

        //private void btnQuery_Click(object sender, EventArgs e)
        //{
        //    string str = sqlGetData;

        //    ListItem ltb1 = (ListItem)cboDeviceType.SelectedItem;
        //    ListItem ltg1 = (ListItem)cboDeviceModel.SelectedItem;
        //    //ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

        //    if (ltb1.Key!="-1")
        //    {
        //        str = str + " and c.id=" + ltb1.Key.ToString();
        //    }
        //    if (ltg1.Key != "-1")
        //    {
        //        str = str + " and b.id=" + ltg1.Key.ToString();
        //    }
        //    //if (ltn1.Key != "-1")
        //    //{
        //    //    str = str + " and a.id=" + ltn1.Key.ToString();
        //    //}
        //    DataTable dt = SQLHelper.Query(str).Tables[0];
        //    DG_网关信息.DataSource = dt;
        //}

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

            gbValueConditon.Enabled = false;


            //string buttonText = DG_网关信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改" || buttonText == "复制")
            {
                String sql;
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                lblId.Text = id;
                DModleMappinglid = id;
                lblDeviceModelMappingCalculateId.Text = "";
                gbValueConditon.Enabled = true;
                if (isMapping)
                {
                    sql = "select * from [dbo].[Device_Mapping] where id=" + id;
                }
                else
                {
                    sql = "select * from [dbo].[DeviceModel_Mapping] where id=" + id;
                }
                
                DataTable dtDeviceModel = SQLHelper.Query(sql).Tables[0];

                txtValueName.Text = dtDeviceModel.Rows[0]["ValueName"].ToString();

                

                cboIDeviceType.SelectedValue = dtDeviceModel.Rows[0]["DeviceTypeid"].ToString();
                NBDigit.Value =  int.Parse(  dtDeviceModel.Rows[0]["DIGITS"].ToString());
                txtUnit.Text =   dtDeviceModel.Rows[0]["Unit"].ToString();
                cboIDeviceModel.SelectedValue = dtDeviceModel.Rows[0]["Modelid"].ToString();
                txtRemark.Text = dtDeviceModel.Rows[0]["Remark"].ToString();



                chkAPP.Checked = false;
                chkGraf.Checked = false;

                if (dtDeviceModel.Rows[0]["AppShow"].ToString() == "1")
                {
                    chkAPP.Checked = true;
                }
                if (dtDeviceModel.Rows[0]["GrafanaShow"].ToString() == "1")
                {
                    chkGraf.Checked = true;
                }
                if (isMapping)
                {
                    DataTable dt2 = SQLHelper.Query("select * from [dbo].[Device_Mappings] where DModleMappinglid =" + DModleMappinglid).Tables[0];
                    dg_值条件.DataSource = dt2;

                    if (dtDeviceModel.Rows[0]["isCalculate"].ToString() == "1")
                    {
                        rbCalculate.Checked = true;
                        rbRawData.Checked = false;
                        LBLDeviceModelMappingId.Text = id;
                        DataTable dt = SQLHelper.Query("SELECT * FROM Device_Mapping_Calculate WHERE DeviceModelMappingId =" + LBLDeviceModelMappingId.Text).Tables[0];
                        dgCalculate.DataSource = dt;
                    }
                    else
                    {
                        rbCalculate.Checked = false;
                        rbRawData.Checked = true;
                        if (dtDeviceModel.Rows[0]["Formwoksid"].ToString() != "")
                        {

                            foreach (var item in cboCollectData1.Items)
                            {
                                ListItem lt1 = (ListItem)item;
                                if (lt1.Key == (dtDeviceModel.Rows[0]["Formwoksid"].ToString()))
                                {
                                    cboCollectData1.SelectedItem = item;
                                }
                            }

                            //cboCollectData1.SelectedValue = int.Parse(dtDeviceModel.Rows[0]["Formwoksid"].ToString());

                        }
                        else
                        {
                            cboCollectData1.Text = "All";
                        }
                    }
                }
                else
                {


                    DataTable dt2 = SQLHelper.Query("select * from [dbo].[DeviceModel_Mapping2] where DModleMappinglid =" + DModleMappinglid).Tables[0];
                    dg_值条件.DataSource = dt2;

                    if (dtDeviceModel.Rows[0]["isCalculate"].ToString() == "1")
                    {
                        rbCalculate.Checked = true;
                        rbRawData.Checked = false;
                        LBLDeviceModelMappingId.Text = id;
                        DataTable dt = SQLHelper.Query("SELECT * FROM DeviceModel_Mapping_Calculate WHERE DeviceModelMappingId =" + LBLDeviceModelMappingId.Text).Tables[0];
                        dgCalculate.DataSource = dt;
                    }
                    else
                    {
                        rbCalculate.Checked = false;
                        rbRawData.Checked = true;
                        if (dtDeviceModel.Rows[0]["Formwoksid"].ToString() != "")
                        {

                            foreach (var item in cboCollectData1.Items)
                            {
                                ListItem lt1 = (ListItem)item;
                                if (lt1.Key == (dtDeviceModel.Rows[0]["Formwoksid"].ToString()))
                                {
                                    cboCollectData1.SelectedItem = item;
                                }
                            }

                            //cboCollectData1.SelectedValue = int.Parse(dtDeviceModel.Rows[0]["Formwoksid"].ToString());

                        }
                        else
                        {
                            cboCollectData1.Text = "All";
                        }
                    }

                }

              

                if (buttonText == "复制")
                {
                    lblId.Text = "0";
                }

            }
            if (buttonText == "删除")
            {
                if (isMapping)
                {


                    id = this.DG_网关信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                    String name = this.DG_网关信息.Rows[e.RowIndex].Cells[5].Value.ToString();
                    if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        String sql;
                        sql = "Delete [Device_Mapping] where id=" + id;
                        SQLHelper.ExecuteSql(sql);

                        sql = "Delete [Device_Mappings] where DModleMappinglid=" + id;
                        SQLHelper.ExecuteSql(sql);

                        sql = "Delete [Device_Mapping_Calculate] where DeviceModelMappingId=" + id;
                        SQLHelper.ExecuteSql(sql);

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
                }
                else
                {
                    MessageBox.Show("设备自定义后可以删除");
                }
            }
            if (buttonText == "值映射" )
            {
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[4].Value.ToString();
                Form fm = new S_值映射(id);
                fm.StartPosition = FormStartPosition.CenterScreen;
                fm.ShowDialog();

            }
           
        }

      
        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";



            cboIDeviceModel.SelectedIndex = 0;
            cboIDeviceType.SelectedIndex = 0;
            NBDigit.Value = 0;
            txtValueName.Text = "";
            txtUnit.Text = "";
            txtRemark.Text = "";

            rbRawData.Checked = true;
            chkAPP.Checked = false;
            chkGraf.Checked = false;

            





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

                    btnClear_Click(null, null);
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

                    btnClear_Click(null, null);
                }            
            }
           
        }



        private void InsertData()
        {
            String sql = "INSERT INTO[dbo].[DeviceModel_Mapping]([Modelid],[Name],[DeviceTypeId],[SourceDataId],[ValueName],[ValueId],[Digits],[Script],[Unit],[Remark],[AppShow],[GrafanaShow],isCalculate,Formwoksid)";
            sql = sql + " Select '" + cboIDeviceModel.SelectedValue + "','" + txtValueName.Text + "','" + cboIDeviceType.SelectedValue + "','','" + txtValueName.Text + "','','"  + NBDigit.Value.ToString() + "','','" + txtUnit.Text + "','"+txtRemark.Text+"'";

            if (chkAPP.Checked)
            {
                sql = sql + ",'1'";
            }
            else
            {
                sql = sql + ",'0'";
            }
            if (chkGraf.Checked)
            {
                sql = sql + ",'1'";
            }
            else
            {
                sql = sql + ",'0'";
            }
            if (rbCalculate.Checked)
            {
                sql = sql + ",'1',''";
            }
            else
            {
                sql = sql + ",'0','" + cboCollectData1.SelectedValue + "'";
            }

            




        }



        private void DeviceModelToDevice(String modelid,String Deviceid)
        {
            Boolean strReturn = false;
            String sql = "";

            if (isMapping==false)
            {
                sql = "INSERT INTO [dbo].[Device_Mapping]([Deviceid],[Modelid],[Name],[DeviceTypeId],[SourceDataId],[ValueName],[ValueId],[Digits],[Script],[Unit],[Remark],[AppShow],[GrafanaShow],[isCalculate],[Formwoksid]) select  " + Deviceid + ", [Modelid],[Name],[DeviceTypeId],[SourceDataId],[ValueName],[ValueId],[Digits],[Script],[Unit],[Remark],[AppShow],[GrafanaShow],[isCalculate],[Formwoksid] from    [dbo].[DeviceModel_Mapping] where modelid=" + modelid;

                SQLHelper.ExecuteSql(sql);

                sql = @"INSERT INTO [dbo].[Device_Mappings]
([Deviceid],[DModleMappinglid],[Name],[Condition],[CompareValue],[Script])
select c.[Deviceid],c.id [DModleMappinglid],a.[Name],a.[Condition],a.[CompareValue],a.[Script] from  [dbo].[DeviceModel_Mapping2] a inner join [DeviceModel_Mapping] b on a.DModleMappinglid=b.ID
inner join [Device_Mapping] c on b.name=c.name and b.Modelid=c.Modelid WHERE C.Deviceid="+Deviceid+" AND C.Modelid="+modelid;

                SQLHelper.ExecuteSql(sql);
                isMapping = true;

               
                
            }
           
        }

        private void UpateData(string id)
        {
            String sql = "";
            sql = sql + " UPDATE[dbo].[Device_Mapping]";
            sql = sql + " SET [Name] = '" + txtValueName.Text + "'";
            sql = sql + "  ,[ValueName] = '" + txtValueName.Text + "'";
            sql = sql + "  ,[Digits] = '" + NBDigit.Value.ToString() + "'";
            sql = sql + "  ,[Unit]= '" + txtUnit.Text + "'";
            sql = sql + "  ,[Remark]= '" + txtRemark.Text + "'";
            if (chkAPP.Checked)
            {
                sql = sql + "  ,[AppShow]= '1'";
            }
            else
            {
                sql = sql + "  ,[AppShow]= '0'";
            }
            if (chkGraf.Checked)
            {
                sql = sql + "  ,[GrafanaShow]= '1'";
            }
            else
            {
                sql = sql + "  ,[GrafanaShow]= '0'";
            }
            if (rbCalculate.Checked)
            {

                sql = sql + ",isCalculate = 1";
                sql = sql + ",Formwoksid = ''";
            }
            else
            {
                sql = sql + ",isCalculate = 0";
                sql = sql + ",Formwoksid = '"+cboCollectData1.SelectedValue + "'";
            }

            sql = sql + " WHERE id=" + id;

            SQLHelper.ExecuteSql(sql);
        }


        private void InsertDataF1(string id)
        {
            String remark = cboCollectData2.Text + cboOperator.Text + cboCollectData3.Text;
            string sql = "INSERT INTO [dbo].[Device_Mapping_Calculate](DEVICEID,[DeviceModelMappingId],[RuleLeft],[Operator],[RuleRight],[Remark],[Rule])";
            sql = sql + " Select "+MDeviceid+",'" + id + "','" + cboCollectData2.Text + "','" + cboOperator.Text + "','" + cboCollectData3.Text + "','" + remark+"','"+cboRule.SelectedValue.ToString()+"'";
            SQLHelper.ExecuteSql(sql);
               
        }


        private void UpateDataF1(string id)
        {
            String sql = "";

            String remark = cboCollectData2.Text + cboOperator.Text + cboCollectData3.Text;
            sql = "UPDATE[dbo].[Device_Mapping_Calculate]";

            sql = sql + " SET[RuleLeft] ='" + cboCollectData2.Text + "'";
            sql = sql + ",[Remark] = '" + remark + "'";
            sql = sql + ",[Operator] = '" + cboOperator.Text.ToString() + "'";
            sql = sql + ",[RuleRight] =  '" + cboCollectData3.Text + "'";
            sql = sql + ",[Rule] =  '" + cboRule.SelectedValue.ToString() + "'";
            sql = sql + " Where id=" + id;

            SQLHelper.ExecuteSql(sql);

        }
       

        private bool CheckData()
        {

            if (cboIDeviceModel.Text == "")
            {
                MessageBox.Show("请输入品牌名称");
                return false;
            }
            if (cboIDeviceType.Text == "")
            {
                MessageBox.Show("请输入设备类型");
                return false;
            }
            if (txtValueName.Text == "")
            {
                MessageBox.Show("请输入选择内容");
                return false;
            }
            if (rbRawData.Checked)
            {
                if (cboCollectData1.Text =="")
                {
                    MessageBox.Show("请输入原始内容");
                    return false;
                }
            }
            else
            {
                //if (dgCalculate.Rows.Count==0)
                //{
                //    MessageBox.Show("请输入公式");
                //    return false;
                //}
            }

            return true;
        }

        private bool  CheckDataF1()
        {

            if (cboCollectData2.Text=="")
            {
                MessageBox.Show("请输入指令");

                return false;
            }
            if (cboCollectData3.Text == "")
            {
                MessageBox.Show("请输入指令");

                return false;
            }
           
            return true;
        }
       


        
      
        private void btnAddAndUpdate1_Click(object sender, EventArgs e)
        {
            if (lblDeviceModelMappingCalculateId.Text == "" || lblDeviceModelMappingCalculateId.Text == "0")
            {
                if (CheckDataF1())
                {

                    InsertDataF1(LBLDeviceModelMappingId.Text);

                    DataTable dtf1 = SQLHelper.Query("Select *  from [Device_Mapping_Calculate] where [DeviceModelMappingId]=" + LBLDeviceModelMappingId.Text).Tables[0];


                    dgCalculate.DataSource = dtf1;


                    cboCollectData1.SelectedIndex = 0;
                    cboCollectData3.SelectedIndex = 0;
                    cboOperator.SelectedIndex = 0;
                    MessageBox.Show("新增成功");
                }
            }
            else
            {
                if (CheckDataF1())
                {
                    UpateDataF1(lblDeviceModelMappingCalculateId.Text);

                    string sql = "Select * from [Device_Mapping_Calculate] where  DeviceModelMappingId=" + LBLDeviceModelMappingId.Text;
                    DataTable dtf1 = SQLHelper.Query(sql).Tables[0];

                    dgCalculate.DataSource = dtf1;
                    MessageBox.Show("更新成功");
                    cboCollectData1.SelectedIndex = 0;
                    cboCollectData3.SelectedIndex = 0;
                    cboOperator.SelectedIndex = 0;
                    lblDeviceModelMappingCalculateId.Text = "";
                   
                }
            }
        }


        private void C_设备品牌_显示_Load(object sender, EventArgs e)
        {
            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            DG_网关信息.DataSource = dt;


            iniDeviceType(cboIDeviceType);
            //iniDeviceType(cboDeviceType);


        }

       
        private void CboDeviceModel(ComboBox cb, ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;
            if (lt1  == null )
            {
                return; 
            }

            if (lt1.Key != "-1")
            {

                DataTable dt = SQLHelper.Query(" select id,name from [DeviceModel] where typeid =" + bcb.SelectedValue.ToString()).Tables[0];
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                }


            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
        }
        private void CboGetRule(ComboBox cb, ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;
            if (lt1 == null)
            {
                return;
            }

            if (lt1.Key != "-1")
            {

                DataTable dt = SQLHelper.Query(" select id,[Rule] as name from [DeviceType_SpecialRule] where typeid =" + bcb.SelectedValue.ToString()).Tables[0];
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                }


            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
        }
        //private void cboDeviceType_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    CboDeviceModel(cboDeviceModel, cboDeviceType);
        //}

        private void cboIDeviceType_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboDeviceModel(cboIDeviceModel, cboIDeviceType);
            CboGetRule(cboRule, cboIDeviceType);

        }

        private void cboIDeviceModel_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboCollectData(cboCollectData1, cboIDeviceModel);
            CboCollectData(cboCollectData2, cboIDeviceModel);
            CboCollectData(cboCollectData3, cboIDeviceModel);
            btnAllUpdate.Enabled = false;
            if (cboIDeviceModel.SelectedValue == null|| cboIDeviceModel.SelectedValue.ToString()=="-1")
            {

            }
            else
            {


                string id = cboIDeviceModel.SelectedValue.ToString();

                DataTable dt = SQLHelper.Query("select * from [dbo].[DeviceModel_Mapping] where Modelid= " + id).Tables[0];
                if (dt.Rows.Count > 0)
                {

                    btnAllUpdate.Enabled = false;
                }
                else
                {
                    btnAllUpdate.Enabled = true;
                }
            }

        }

        private void CboCollectData(ComboBox cb, ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;

            if (lt1 == null)
            {
                return;
            }
            if (lt1.Key != "-1")
            {

                DataTable dt = SQLHelper.Query(" select id,remark as name from Formworks where groupid=1 and modelid =" + bcb.SelectedValue.ToString()).Tables[0];
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                }


            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";

            cb.SelectedIndex = 0;
        }

        private void rbRawData_CheckedChanged(object sender, EventArgs e)
        {
            if (rbRawData.Checked)
            {
                gbCollectData.Visible = true;
                gbCalculate.Visible = false;
            }
            else
            {
                gbCollectData.Visible = false;
                if (lblId.Text !="" && lblId.Text != "0"  )
                {
                    gbCalculate.Visible = true;
                }
            }
        }

        private void rbCalculate_CheckedChanged(object sender, EventArgs e)
        {
            if (rbRawData.Checked)
            {
                gbCollectData.Visible = true;
                gbCalculate.Visible = false;
            }
            else
            {
                gbCollectData.Visible = false;
                if (lblId.Text != "" && lblId.Text != "0")
                {
                    gbCalculate.Visible = true;
                }
            }
        }

        private void dgCalculate_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dgCalculate_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex==-1)
            {
                return;
            }

            string buttonText = dgCalculate.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {
                String sql;
                id = this.dgCalculate.Rows[e.RowIndex].Cells[2].Value.ToString();
                if (isMapping)
                {
                    sql = "Select * from [Device_Mapping_Calculate] where id=" + id;
                }
                else
                {
                    sql = "Select * from [DeviceModel_Mapping_Calculate] where id=" + id;
                }
                
                DataTable dtf = SQLHelper.Query(sql).Tables[0];

                cboCollectData2.Text = dtf.Rows[0]["RuleLeft"].ToString();
                cboOperator.Text = dtf.Rows[0]["Operator"].ToString();
                cboCollectData3.Text = dtf.Rows[0]["RuleRight"].ToString();

                lblDeviceModelMappingCalculateId.Text = id;
            }
            if (buttonText == "删除")
            {
                id = this.dgCalculate.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.dgCalculate.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [Device_Mapping_Calculate] where id=" + id;
                    SQLHelper.ExecuteSql(sql);
                    MessageBox.Show("删除成功");

                    DataTable dt = SQLHelper.Query("SELECT * FROM Device_Mapping_Calculate WHERE DeviceModelMappingId =" + LBLDeviceModelMappingId.Text).Tables[0];
                    dgCalculate.DataSource = dt;
                }
            }
        }

        private void btnClearCondtion_Click(object sender, EventArgs e)
        {
            txtConditionName.Text = "";

            txtConditionValue.Text = "";

            txtConditionScript.Text = "";

            cboCondition.SelectedIndex = -1;
            lblCondtionId.Text = "0";

        }

        private void btnAddUpdateCondition_Click(object sender, EventArgs e)
        {

            if (lblCondtionId.Text == "" || lblCondtionId.Text == "0")
            {
                if (CheckConditionData())
                {

                    InsertConditionData();
                    MessageBox.Show("新增成功");
                    btnClearCondtion_Click(null, null);
                    DataTable dt = SQLHelper.Query(sqlConditionGetData + DModleMappinglid).Tables[0];
                    dg_值条件.DataSource = dt;
                    dg_值条件.Refresh();

                }
            }
            else
            {
                if (CheckConditionData())
                {
                    UpateConditionData(lblCondtionId.Text);
                    MessageBox.Show("更新成功");
                    btnClearCondtion_Click(null, null);
                    DataTable dt = SQLHelper.Query(sqlConditionGetData + DModleMappinglid).Tables[0];
                    dg_值条件.DataSource = dt;
                    dg_值条件.Refresh();
                }
            }
        }

        private void InsertConditionData()
        {
            String sql = "INSERT INTO [dbo].[Device_Mappings]([DModleMappinglid],[Name],[Condition],[CompareValue],[Script])";
            sql = sql + " Select '" + DModleMappinglid + "','" + txtConditionScript.Text + "','" + cboCondition.Text + "','" + txtConditionValue.Text + "','" + txtConditionScript.Text + "'";


            SQLHelper.ExecuteSql(sql);



        }




        private void UpateConditionData(string id)
        {
            String sql = "";

            sql = sql + " UPDATE[dbo].[Device_Mappings]";
            sql = sql + "  SET [Name] =  '" + txtConditionName.Text + "'";
            sql = sql + ",[Condition]=  '" + cboCondition.Text + "'";
            sql = sql + ",[CompareValue] =  '" + txtConditionValue.Text + "'";
            sql = sql + " ,[Script] = '" + txtConditionScript.Text + "'";



            sql = sql + " WHERE id=" + id;

            SQLHelper.ExecuteSql(sql);


        }


        private bool CheckConditionData()
        {

            if (txtConditionScript.Text == "")
            {
                MessageBox.Show("请输入显示内容");

                txtConditionName.Focus();
                return false;
            }
            if (cboCondition.Text == "")
            {
                MessageBox.Show("请选择 条件");

                return false;
            }
            if (txtConditionValue.Text == "")
            {
                MessageBox.Show("请输比较值");

                txtConditionValue.Focus();
                return false;
            }
            return true;
        }

        private void dg_值条件_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            if (e.RowIndex == -1|| e.ColumnIndex==-1)
            {
                return;
            }

            string buttonText = dg_值条件.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {


                String sql;
                id = this.dg_值条件.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblCondtionId.Text = id;
                if (isMapping)
                {
                    sql = "select * from [dbo].[Device_Mappings] where id= " + id;
                }
                else
                {
                    sql = "select * from [dbo].[DeviceModel_Mapping2] where id= " + id;
                }
               
                DataTable dtDMM = SQLHelper.Query(sql).Tables[0];

                txtConditionName.Text = dtDMM.Rows[0]["name"].ToString();

                txtConditionValue.Text = dtDMM.Rows[0]["CompareValue"].ToString();

                txtConditionScript.Text = dtDMM.Rows[0]["Script"].ToString();

                cboCondition.Text = dtDMM.Rows[0]["Condition"].ToString();



            }
            if (buttonText == "删除")
            {
                if (isMapping)
                {


                    id = this.dg_值条件.Rows[e.RowIndex].Cells[2].Value.ToString();
                    String name = this.dg_值条件.Rows[e.RowIndex].Cells[3].Value.ToString();
                    if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        String sql;
                        sql = "Delete Device_Mappings where id=" + id;
                        SQLHelper.ExecuteSql(sql);


                        MessageBox.Show("删除成功");

                        DataTable dt = SQLHelper.Query(sqlConditionGetData + DModleMappinglid).Tables[0];
                        dg_值条件.DataSource = dt;
                        dg_值条件.Refresh();
                    }
                }
                else
                {
                    MessageBox.Show("没有自定义不能删除");
                }
            }
        }

        private void btnAllUpdate_Click(object sender, EventArgs e)
        {
            string id = cboIDeviceModel.SelectedValue.ToString();

            String Sql = "INSERT INTO [dbo].[DeviceModel_Mapping]([Modelid],[Name],[DeviceTypeId],[SourceDataId],[ValueName],[ValueId],[Digits],[Script],[Unit],[Remark],[AppShow],[GrafanaShow],[isCalculate],[Formwoksid])";
                Sql = Sql + " Select a.id,b.Remark,typeid,'',b.remark,'',0,'','','',0,0,0,b.id from DeviceModel a inner join  Formworks b on a.id = b.modelid where a.id = "+id+" and b.GroupID = 1";
            SQLHelper.ExecuteSql(Sql);
            MessageBox.Show("新增成功");
            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            DG_网关信息.DataSource = dt;

            btnAllUpdate.Enabled = false;

        }

        private void D_设备品牌_显示_LocationChanged(object sender, EventArgs e)
        {

        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            String Sql = "EXEC uspDeviceModelToDevice " + MModelid + "," + MDeviceid;
            SQLHelper.ExecuteSql(Sql);

            isMapping = true;
            isMapping2 = true;
            sqlGetData = sqlGetData2 + " AND A.Modelid=" + MModelid + " AND a.Deviceid=" + MDeviceid;
            DG_网关信息.DataSource = SQLHelper.Query(sqlGetData).Tables[0];
            sqlConditionGetData = sqlConditionGetData2;
            btnReset.Enabled = false;
            btnAddUpdate.Enabled = true;
            btnAddUpdateCondition.Enabled = true;
        }
    }


}
