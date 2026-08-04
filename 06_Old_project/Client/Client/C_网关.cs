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
    public partial class C_网关 : Form
    {

        private string sqlGetData = "SELECT a.id, a.name as Gateway,a.code,c.Name as Building,CASE WHEN a.status='1' then '正常'else'异常'end as Status,a.Remark FROM [dbo].[Gateway] a inner join  Building c on a.BuildingID=c.ID  where (c.Code!='SL' and len(a.Code)= 11)"; 
        public C_网关()
        {
            InitializeComponent();

            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            DG_网关信息.DataSource = dt;
            CboBuildingInfo(cboBuilding);
            CboBuildingInfo(cboIBuilding);
            iniIGateWay();
            iniDataSource();

            //btnClear_Click(null, null);
            //ListNodeType();
            //AddMN(cboMNType1);
            //AddMN(cboMNType2);
            //AddMN(cboMNType3);
            //AddMN(cboMNType4);
            //iniDeviceType(cboEqupmentType1);
            //iniDeviceType(cboEqupmentType2);
            //iniDeviceType(cboEqupmentType3);
            //iniDeviceType(cboEqupmentType4);

            //IniSwitchModel(cboKaiguanType1);
            //IniSwitchModel(cboKaiguanType2);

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

        private void CboGatewayInfo(ComboBox cb,ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;
            

            if (lt1.Key != "-1" )
            {
           
                DataTable dt = SQLHelper.Query(" select id,name from Gateway where BuildingID ="+ bcb.SelectedValue.ToString()).Tables[0];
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

        private void cboBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboGatewayInfo(cboGateWay,cboBuilding);
        }

        private void cboGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {
            //CboNodesInfo(cboNodes,cboGateWay);
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboBuilding.SelectedItem;
            ListItem ltg1 = (ListItem)cboGateWay.SelectedItem;
            //ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

            if (ltb1.Key!="-1")
            {
                str = str + " and c.id=" + ltb1.Key.ToString();
            }
            if (ltg1.Key != "-1")
            {
                str = str + " and a.id=" + ltg1.Key.ToString();
            }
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

        private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {

            txtGatewaySN.Text = cboIGateWay.Text;
            //ListItem lt = (ListItem)cboIGateWay.SelectedItem;
            //if (lt is null)
            //{
            //    return;
            //}
            //DataTable dt = SQLHelper.Query("select * from [dbo].[Gateway] where id="+lt.Key).Tables[0];

            //String strNodes;

            ////cboNodeSN.Items.Clear();
            //if (dt.Rows.Count>0)
            //{
            //    txtGateWaySN.Text = dt.Rows[0]["Code"].ToString();
            //    strNodes = dt.Rows[0]["DefaultSN"].ToString();
            //    String[] lNodes = strNodes.Split(',');
            //    String sql = "select Code from nodes where code in (";
            //    foreach (var item in lNodes)
            //    {
            //        sql = sql + "'" + item + "',";
            //    }
            //    sql = sql + "'')";

            //    DataTable dt2 = SQLHelper.Query(sql).Tables[0];

            //    List<ListItem> lts = new List<ListItem>();

            //    foreach (var item in lNodes)
            //    {
            //        bool isExists = false;
            //        for (int i = 0; i < dt2.Rows.Count; i++)
            //        {
            //            if (dt2.Rows[i]["Code"].ToString()== item)
            //            {
            //                isExists = true;
            //            }
            //        }
            //        if (isExists==false)
            //        {
            //            lts.Add(new ListItem(item, item));
            //        }
            //    }
            //    cboNodeSN.DataSource = lts;
            //    cboNodeSN.DisplayMember = "Value";
            //    cboNodeSN.ValueMember = "Key";
            //}
        }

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

        private void iniDeviceType(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from DeviceType ").Tables[0];


            //List<ListItem> lt = new List<ListItem>();

            //lt.Add(new ListItem("-1", "ALL"));

            //for (int i = 0; i < dt.Rows.Count; i++)
            //{
            //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            //}

            cb.DataSource = dt;
            cb.DisplayMember = "Name";
            cb.ValueMember = "id";

            //cb.SelectedIndex = 0;
            //CboGatewayInfo(-1);

        }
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

            string buttonText = DG_网关信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {


                String sql;
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblId.Text = id;
                sql = "Select * from Gateway where id=" + id;
                DataTable dtGateWay = SQLHelper.Query(sql).Tables[0];

                sql = "Select * from building where id=" + dtGateWay.Rows[0]["BuildingId"].ToString();
                DataTable dtBuilding = SQLHelper.Query(sql).Tables[0];

                txtGatewaySN.Text = dtGateWay.Rows[0]["Code"].ToString();
                txtGateWay.Text = dtGateWay.Rows[0]["Name"].ToString();

                cboIBuilding.SelectedValue = dtBuilding.Rows[0]["id"].ToString();

                cboIGateWay.SelectedValue = id;

                if (dtGateWay.Rows[0]["Status"].ToString() == "1")
                {
                    rbStart.Checked = true;
                }
                else
                {
                    rbEnd.Checked = true;
                }

                txtRemark.Text = dtGateWay.Rows[0]["Remark"].ToString();
                string[] lt = dtGateWay.Rows[0]["defaultSn"].ToString().Split(',');

                lstNodesNo.Items.Clear();
                foreach (var item in lt)
                {
                    lstNodesNo.Items.Add(item);
                }
                if (dtGateWay.Rows[0]["SIM"].ToString().Trim()!="")
                {
                    cboType.Text = "SIM";
                    txtSIM.Text = dtGateWay.Rows[0]["SIM"].ToString().Trim();
                }
                else
                {
                    cboType.Text = "RG45";
                }
                cboChannel.Text = dtGateWay.Rows[0]["Route"].ToString().Trim();
                cboDataSource.Text = dtGateWay.Rows[0]["DataSource"].ToString().Trim();
                txtTimeout.Text = dtGateWay.Rows[0]["Timeout"].ToString().Trim();

                btnAddUpdate.Text = "修改";
                btnAddUpdate.Visible = true;

            }
            if (buttonText == "删除")
            {
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.DG_网关信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String Content = "";
                    Content = "{";

                  

                    Content = Content + "\"id\": [";
                    
                    Content = Content + id + "],";
                  
                    Content = Content + "}";

                    String retString = WebAPIHelp.PostFunction("/api/ESC/DeleteGateway", Content);
                    JObject jo = JObject.Parse(retString);
                    MessageBox.Show(jo["message"].ToString());
                }
                btnAddUpdate_Click(null, null);
            }
        }

      
        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";



            txtGateWay.Text ="";
            txtGatewaySN.Text = "";


            cboIBuilding.SelectedIndex = 0;

            cboIGateWay.SelectedIndex = -1;

            rbStart.Checked = true;
            
            txtRemark.Text = "";
            txtNodesSn.Text = "";
            lstNodesNo.Items.Clear();
            cboType.SelectedIndex = -1;
            txtSIM.Text = "";
            
            cboChannel.SelectedIndex =-1;
            cboDataSource.Text = "";
            txtTimeout.Text = "";

            btnAddUpdate.Text = "新增";
            btnAddUpdate.Visible = true;
           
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
            String Content = "";
            Content = "{";

            Content = Content + "\"id\": " + lblId.Text + ",";
            Content = Content + "\"name\":\"" + txtGateWay.Text + "\",";
            Content = Content + "\"code\":\"" + txtGatewaySN.Text + "\",";
            Content = Content + "\"model\":\"\",";
            if (cboType.Text=="SIM")
            {
                Content = Content + "\"sim\":\"" + txtSIM.Text + "\",";
                Content = Content + "\"rg45\":\"\",";
            }
            else
            {
                Content = Content + "\"sim\":\"\",";
                Content = Content + "\"rg45\":\"\",";
            }
            Content = Content + "\"picUrl\":\"\",";
            if (rbStart.Checked)
            {
                Content = Content + "\"status\": 1,";
            }
            else
            {
                Content = Content + "\"status\": 0,";
            }
            Content = Content + "\"route\":\"" + cboChannel.Text + "\",";
            Content = Content + "\"power\":\"\",";
            Content = Content + "\"rate\":\"\",";

            Content = Content + "\"timeOut\":\"" + txtTimeout.Text.ToString() + "\",";

            Content = Content + "\"encryptKey\":\"\",";
            Content = Content + "\"remark\":\"" + txtRemark.Text.ToString() + "\",";

            Content = Content + "\"buildingId\":\"" + cboIBuilding.SelectedValue.ToString() + "\",";
            Content = Content + "\"buildingName\":\"" + cboIBuilding.Text.ToString() + "\",";
            Content = Content + "\"report_cfg\":\"\",";
            Content = Content + "\"ctrl_cfg\":\"\",";
            Content = Content + "\"channel\":\"\","; 

            Content = Content + "\"dataSource\":\"" + cboDataSource.Text.ToString() + "\",";

            String defaultSN = "";
            String defaultSNArry = "";

            Content = Content + "\"defaultSnArray\": [";
            foreach (var item in lstNodesNo.Items)
            {
                if (item.ToString().Length > 0)
                {
                    defaultSN = defaultSN + item + ",";
                    defaultSNArry = defaultSNArry + "\"" + item + "\",";
                }
            }
            if (defaultSN.Length>0)
            {
                defaultSNArry = defaultSNArry.Substring(0, defaultSNArry.Length - 2)+"\"";
                defaultSN = defaultSN.Substring(0, defaultSN.Length - 1);
            }
            Content = Content+ defaultSNArry + "],";
            Content = Content + "\"defaultSn\":\"" + defaultSN + "\"";
            Content = Content + "}";

            String retString = WebAPIHelp.PostFunction("/api/ESC/AddOrEditGateway", Content);
            JObject jo = JObject.Parse(retString);
            MessageBox.Show(jo["message"].ToString());
        }

        


        private void iniIGateWay()
        {

            DataTable dtDB = SQLHelper.Query("select * from Gateway where len(code)=11 ").Tables[0];
            Boolean bl = true;

            cboIGateWay.Items.Clear();
            String retString = WebAPIHelp.GetFunction("/api/ESC/Api_GetGatewayList");
            JObject jo = JObject.Parse(retString);
            DataTable dt = JsonConvert.DeserializeObject<DataTable>(jo["data"].ToString());

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                bl = true;
                for (int j = 0; j < dtDB.Rows.Count; j++)
                {
                    if (dt.Rows[i]["gw_sn"].ToString() == dtDB.Rows[j]["Code"].ToString())
                    {
                        bl = false;
                    }
                }
                if (bl)
                {
                    cboIGateWay.Items.Add(dt.Rows[i]["gw_sn"].ToString());
                }

                
            };


        }

        private void iniDataSource()
        {

            DataTable dt = SQLHelper.Query(" select id,name from DataSource ").Tables[0];


            //List<ListItem> lt = new List<ListItem>();

            //lt.Add(new ListItem("-1", "ALL"));

            //for (int i = 0; i < dt.Rows.Count; i++)
            //{
            //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            //}

            cboDataSource.DataSource = dt;
            cboDataSource.DisplayMember = "Name";
            cboDataSource.ValueMember = "id";

            cboDataSource.SelectedIndex = -1;

        }

        private void txtNodesSn_KeyPress(object sender, KeyPressEventArgs e)
        {
            
            if (e.KeyChar == '\r')
            {
                if (txtNodesSn.Text.Length !=11)
            {
                MessageBox.Show("长度必须为11位");
                return;
            }
                bool iFlag = true;
                foreach (var item in lstNodesNo.Items)
                {
                    if (txtNodesSn.Text == item.ToString())
                    {
                        iFlag = false;
                    }
                }
                if (iFlag)
                {
                    lstNodesNo.Items.Add(txtNodesSn.Text);
                }
                txtNodesSn.Text = "";
                    
            }
        }

        private void cboType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboType.Text=="SIM")
            {
                txtSIM.Text = "";
                txtSIM.Enabled = true;
            }
            else
            {
                txtSIM.Text = "";
                txtSIM.Enabled = false;
            }
        }

        private void lstNodesNo_DoubleClick(object sender, EventArgs e)
        {
            int selIndex = this.lstNodesNo.SelectedIndex;
            //未选择项目
            if (selIndex == -1) return;
            this.lstNodesNo.Items.RemoveAt(selIndex);
            //项目数
            if (this.lstNodesNo.Items.Count > 0)
            {
                this.lstNodesNo.SelectedIndex = selIndex == 0 ? 0 : selIndex - 1;
            }
        }
    }


}
