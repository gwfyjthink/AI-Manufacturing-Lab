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

namespace Client
{
    public partial class C_节点 : Form
    {

        private string sqlGetData = "SELECT a.id, a.name,a.code,a.source,b.Name as GatewayName,CASE WHEN a.status='1' then '正常'else'异常'end as Status,a.Remark FROM [dbo].[Nodes] a inner join [dbo].[Gateway] b on a.gatewayid = b.id inner join  Building c on b.BuildingID=c.ID where (c.Code!='SL' and len(a.Code)>= 11)"; 
        public C_节点()
        {
            InitializeComponent();

            DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            DG_节点信息.DataSource = dt;
            CboBuildingInfo(cboBuilding);
            CboBuildingInfo(cboIBuilding);
            ListNodeType();
            AddMN(cboMNType1);
            AddMN(cboMNType2);
            AddMN(cboMNType3);
            AddMN(cboMNType4);
            AddMN(cboMNType5);
            AddMN(cboMNType6);

            iniDeviceType(cboEqupmentType1);
            iniDeviceType(cboEqupmentType2);
            iniDeviceType(cboEqupmentType3);
            iniDeviceType(cboEqupmentType4);
            iniDeviceType(cboEqupmentType5);
            iniDeviceType(cboEqupmentType6);
            iniDeviceType(cboEqupmentType7);
            iniDeviceType(cboEqupmentType8);

            IniSwitchModel(cboKaiguanType1);
            IniSwitchModel(cboKaiguanType2);
            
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

            cboIBuilding.Text = cboBuilding.Text;
        }

        private void cboGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboNodesInfo(cboNodes,cboGateWay);

            cboIGateWay.Text = cboGateWay.Text;

        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboBuilding.SelectedItem;
            ListItem ltg1 = (ListItem)cboGateWay.SelectedItem;
            ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

            if (ltb1.Key!="-1")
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
            DataTable dt = SQLHelper.Query(str).Tables[0];
            DG_节点信息.DataSource = dt;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }



        private void ListNodeType()
        {

            DataTable dt = SQLHelper.Query(" select id,name from [NodesType] ").Tables[0];


            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            }

            cboNodesType.DataSource = lt;
            cboNodesType.DisplayMember = "Value";
            cboNodesType.ValueMember = "Key";
            cboNodesType.SelectedIndex = 0;

        }

        private void cboIBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboGatewayInfo(cboIGateWay, cboIBuilding);
        }

        private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {


            ListItem lt = (ListItem)cboIGateWay.SelectedItem;
            if (lt is null)
            {
                return;
            }
            DataTable dt = SQLHelper.Query("select * from [dbo].[Gateway] where id="+lt.Key).Tables[0];

            String strNodes;

            //cboNodeSN.Items.Clear();
            if (dt.Rows.Count>0)
            {
                txtGateWaySN.Text = dt.Rows[0]["Code"].ToString();
                strNodes = dt.Rows[0]["DefaultSN"].ToString();
                String[] lNodes = strNodes.Split(',');
                String sql = "select Code from nodes where code in (";
                foreach (var item in lNodes)
                {
                    sql = sql + "'" + item + "',";
                }
                sql = sql + "'')";

                DataTable dt2 = SQLHelper.Query(sql).Tables[0];

                List<ListItem> lts = new List<ListItem>();

                foreach (var item in lNodes)
                {
                    bool isExists = false;
                    for (int i = 0; i < dt2.Rows.Count; i++)
                    {
                        if (dt2.Rows[i]["Code"].ToString()== item)
                        {
                            isExists = true;
                        }
                    }
                    if (isExists==false)
                    {
                        lts.Add(new ListItem(item, item));
                    }
                }
                cboNodeSN.DataSource = lts;
                cboNodeSN.DisplayMember = "Value";
                cboNodeSN.ValueMember = "Key";
            }
        }

        private void cboSource_SelectedIndexChanged(object sender, EventArgs e)
        {
            cboControlItems.Text = "";
            cboControlItems.Items.Clear();
            gbHasSource.Visible = false;
            if (cboSource.Text=="有源")
            {
              
                cboControlItems.Items.Add("模拟量");
                cboControlItems.Items.Add("开关量");
                cboControlItems.Items.Add("modbus");
                cboControlItems.Items.Add("模拟量, modbus");
                cboControlItems.Items.Add("开关量,modbus");
                gbHasSource.Visible = true;
            }
            if (cboSource.Text == "无源")
            {
               
                cboControlItems.Items.Add("温度");
                cboControlItems.Items.Add("温湿度");
                cboControlItems.Items.Add("压力");
                gbHasSource.Visible = false;
            }
        }

        private void cboControlItems_SelectedIndexChanged(object sender, EventArgs e)
        {
            gbModbus.Visible = false;
            lblrelay.Visible = false;
            txtrelay.Visible = false;
            gbMNL.Visible = false;
            gbModus.Visible = false;
            gbKaiguan.Visible = false;
            gbMNL.Visible = false;
            gbModus.Visible = false;
            gbKaiguan.Visible = true;
            lblrelay.Visible = false;
            txtrelay.Visible = false;
            gbMNL.Visible = false;
            gbModus.Visible = true;
            gbKaiguan.Visible = false;
            gbModbus.Visible = false;
            gbMNL.Visible = false;
            gbModus.Visible = false;
            gbKaiguan.Visible = false;
            gbModbus.Visible = false;
            lblrelay.Visible = false;
            txtrelay.Visible = false;

            if (cboControlItems.Text == "模拟量")
            {
                gbMNL.Visible = true;
                gbModus.Visible = false;
                gbKaiguan.Visible = false;

            }
            if (cboControlItems.Text == "开关量")
            {
                gbMNL.Visible = false;
                gbModus.Visible = false;
                gbKaiguan.Visible = true;
                lblrelay.Visible = true;
                txtrelay.Visible = false;
            }
            if (cboControlItems.Text == "modbus")
            {
                gbMNL.Visible = false;
                gbModus.Visible = true;
                gbKaiguan.Visible = false;
                gbModbus.Visible = true;
            }
            if (cboControlItems.Text == "模拟量, modbus")
            {
                gbMNL.Visible = true;
                gbModus.Visible = true;
                gbKaiguan.Visible = false;
                gbModbus.Visible = true;
            }
            if (cboControlItems.Text == "开关量,modbus")
            {
                gbMNL.Visible = false;
                gbModus.Visible = true;
                gbKaiguan.Visible = true;
                gbModbus.Visible = true;
                lblrelay.Visible = true;
                txtrelay.Visible = false;
            }
        }

        private void AddMN( ComboBox cb)
        {
            cb.Items.Add("4-20mA");
            cb.Items.Add("0-10V");

        }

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

        private void cboEqupmentType1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType1.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand1, cboEqupmentType1.SelectedValue.ToString());
        }

        private void cboEqupmentType2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType2.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand2, cboEqupmentType2.SelectedValue.ToString());
        }

        private void cboEqupmentType3_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType3.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand3, cboEqupmentType3.SelectedValue.ToString());
        }

        private void cboEqupmentType4_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType4.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand4, cboEqupmentType4.SelectedValue.ToString());
        }

        private void DG_节点信息_CellClick(object sender, DataGridViewCellEventArgs e)
        {


            if (e.RowIndex==-1)
            {
                return;
            }

            string buttonText = DG_节点信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {


                btnAddUpdate.Visible = true;

                btnAddUpdate.Text = "修改";

                String sql;
                id = this.DG_节点信息.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblId.Text = id;
                sql = "select * from [dbo].[Nodes] where id= " + id;
                DataTable dtNodes = SQLHelper.Query(sql).Tables[0];

                sql = "Select * from Gateway where id=" + dtNodes.Rows[0]["GateWayId"].ToString();
                DataTable dtGateWay = SQLHelper.Query(sql).Tables[0];

                sql = "Select * from building where id=" + dtGateWay.Rows[0]["BuildingId"].ToString();
                DataTable dtBuilding = SQLHelper.Query(sql).Tables[0];

                txtNodes.Text = dtNodes.Rows[0]["Name"].ToString();

                cboNodesType.SelectedValue = dtNodes.Rows[0]["TypeId"].ToString();

                cboIBuilding.SelectedValue = dtBuilding.Rows[0]["id"].ToString();

                cboIGateWay.SelectedValue = dtNodes.Rows[0]["GateWayId"].ToString();
                cboNodeSN.Text = dtNodes.Rows[0]["Code"].ToString();
                if (dtNodes.Rows[0]["Status"].ToString() == "1")
                {
                    rbStart.Checked = true;
                }
                else
                {
                    rbEnd.Checked = true;
                }
                cboSource.Text = dtNodes.Rows[0]["Source"].ToString();
                cboControlItems.Text = dtNodes.Rows[0]["Items"].ToString();

                txtRemark.Text = dtNodes.Rows[0]["Remark"].ToString();

                if (dtNodes.Rows[0]["Source"].ToString() == "有源")
                {
                    txtBotelv.Text = dtNodes.Rows[0]["mb_cfg_baudrate"].ToString();
                    txtCheck.Text = dtNodes.Rows[0]["mb_cfg_parity_check"].ToString();
                    txtStop.Text = dtNodes.Rows[0]["mb_cfg_stop_bit"].ToString();
                    textBox1.Text = dtNodes.Rows[0]["mb_cfg_data_bit"].ToString();
                    txtCFGTimeout.Text = dtNodes.Rows[0]["mb_cfg_overtime"].ToString();
                    txtrelay.Text = dtNodes.Rows[0]["relay_param_cfg"].ToString();

                    txtTimeout.Text = dtNodes.Rows[0]["TimeOut"].ToString();


                    if (dtNodes.Rows[0]["Items"].ToString().Contains("modbus"))
                    {
                        sql = "select * from [dbo].[NodeModbus] where nodeid= " + id;
                        DataTable dtModbus = SQLHelper.Query(sql).Tables[0];
                        for (int i = 0; i < dtModbus.Rows.Count; i++)
                        {
                            if (i == 0)
                            {
                                lblModus1.Text = dtModbus.Rows[i]["id"].ToString();
                                txtSlavieID1.Text = dtModbus.Rows[i]["SlavieID"].ToString();
                                cboEqupmentType1.SelectedValue = dtModbus.Rows[i]["DeviceType"].ToString();
                                cboEqupmentBrand1.SelectedValue = dtModbus.Rows[i]["DeviceModel"].ToString();

                            }
                            if (i == 1)
                            {
                                lblModus2.Text = dtModbus.Rows[i]["id"].ToString();
                                txtSlavieID2.Text = dtModbus.Rows[i]["SlavieID"].ToString();
                                cboEqupmentType2.SelectedValue = dtModbus.Rows[i]["DeviceType"].ToString();
                                cboEqupmentBrand2.SelectedValue = dtModbus.Rows[i]["DeviceModel"].ToString();

                            }
                            if (i == 2)
                            {
                                lblModus3.Text = dtModbus.Rows[i]["id"].ToString();
                                txtSlavieID3.Text = dtModbus.Rows[i]["SlavieID"].ToString();
                                cboEqupmentType3.SelectedValue = dtModbus.Rows[i]["DeviceType"].ToString();
                                cboEqupmentBrand3.SelectedValue = dtModbus.Rows[i]["DeviceModel"].ToString();

                            }
                            if (i == 3)
                            {
                                lblModus4.Text = dtModbus.Rows[i]["id"].ToString();
                                txtSlavieID4.Text = dtModbus.Rows[i]["SlavieID"].ToString();
                                cboEqupmentType4.SelectedValue = dtModbus.Rows[i]["DeviceType"].ToString();
                                cboEqupmentBrand4.SelectedValue = dtModbus.Rows[i]["DeviceModel"].ToString();

                            }
                        }

                    }
                    if (dtNodes.Rows[0]["Items"].ToString().Contains("模拟量"))
                    {
                        sql = "select ltrim(rtrim(str(Lower*1)))+'-'+ltrim(rtrim(str(Upper*1))) as N1,  * from [dbo].[NodeItemValues] where nodeid= " + id;
                        DataTable dtModule = SQLHelper.Query(sql).Tables[0];
                        for (int i = 0; i < dtModule.Rows.Count; i++)
                        {
                            String MNType = dtModule.Rows[i]["N1"].ToString();
                            if (MNType.Substring(0, 1) == "4")
                            {
                                MNType = MNType + "mA";
                            }
                            else
                            {
                                MNType = MNType + "V";
                            }  

                            if (i == 0)
                            {
                                cboMNType1.Text = MNType;
                                NMNUp1.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown1.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit1.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                            if (i == 1)
                            {
                                cboMNType2.Text = MNType;
                                NMNUp2.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown2.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit2.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                            if (i == 2)
                            {
                                cboMNType3.Text = MNType;
                                NMNUp3.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown3.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit3.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                            if (i == 3)
                            {
                                cboMNType4.Text = MNType;
                                NMNUp4.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown4.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit4.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                            if (i == 4)
                            {
                                cboMNType5.Text = MNType;
                                NMNUp5.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown5.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit5.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                            if (i == 6)
                            {
                                cboMNType6.Text = MNType;
                                NMNUp6.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMin"].ToString().Split('.')[0]);
                                NMNDown6.Value = Convert.ToInt32(dtModule.Rows[i]["RangeMax"].ToString().Split('.')[0]);
                                txtAudit6.Text = (dtModule.Rows[i]["MC"].ToString());

                            }
                        }

                    }
                    if (dtNodes.Rows[0]["Items"].ToString().Contains("开关量"))
                    {
                        sql = "select  * from [dbo].[NodeItemValues_Switch] where nodeid= " + id;
                        DataTable dtModuleSwitch = SQLHelper.Query(sql).Tables[0];
                        for (int i = 0; i < dtModuleSwitch.Rows.Count; i++)
                        {
                            if (i == 0)
                            {
                                lblKaiguan1.Text = dtModuleSwitch.Rows[i]["id"].ToString();
                                cboKaiguanType1.SelectedText = dtModuleSwitch.Rows[i]["ModelName"].ToString();
                               

                            }
                            if (i == 1)
                            {
                                lblKaiguan2.Text = dtModuleSwitch.Rows[i]["id"].ToString();
                                cboKaiguanType2.SelectedText = dtModuleSwitch.Rows[i]["ModelName"].ToString();


                            }

                        }

                    }
                }


            }
            if (buttonText == "删除")
            {
                id = this.DG_节点信息.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.DG_节点信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String Content = "";
                    Content = "{";



                    Content = Content + "\"id\": [";

                    Content = Content + id + "],";

                    Content = Content + "}";
                    String retString = WebAPIHelp.PostFunction("/api/ESC/DeleteNodes", Content);
                    JObject jo = JObject.Parse(retString);
                    MessageBox.Show(jo["message"].ToString());
                }
                btnAddUpdate_Click(null, null);
            }
        }

        private void cboSource_SelectedValueChanged(object sender, EventArgs e)
        {
            cboControlItems.Text = "";
            cboControlItems.Items.Clear();
            if (cboSource.Text == "有源")
            {

                cboControlItems.Items.Add("模拟量");
                cboControlItems.Items.Add("开关量");
                cboControlItems.Items.Add("modbus");
                cboControlItems.Items.Add("模拟量, modbus");
                cboControlItems.Items.Add("开关量,modbus");
            }
            if (cboSource.Text == "无源")
            {

                cboControlItems.Items.Add("温度");
                cboControlItems.Items.Add("温湿度");
                cboControlItems.Items.Add("压力");
            }
        }

        private void cboControlItems_SelectedValueChanged(object sender, EventArgs e)
        {
            if (cboControlItems.Text == "模拟量")
            {
                gbMNL.Visible = true;
                gbModus.Visible = false;
                gbKaiguan.Visible = false;
                return;

            }
            if (cboControlItems.Text == "开关量")
            {
                gbMNL.Visible = false;
                gbModus.Visible = false;
                gbKaiguan.Visible = true;
                return;
            }
            if (cboControlItems.Text == "modbus")
            {
                gbMNL.Visible = false;
                gbModus.Visible = true;
                gbKaiguan.Visible = false;
                return;
            }
            if (cboControlItems.Text == "模拟量, modbus")
            {
                gbMNL.Visible = true;
                gbModus.Visible = true;
                gbKaiguan.Visible = false;
                return;
            }
            if (cboControlItems.Text == "开关量,modbus")
            {
                gbMNL.Visible = false;
                gbModus.Visible = true;
                gbKaiguan.Visible = true;
                return;
            }
            gbMNL.Visible = false;
            gbModus.Visible = false;
            gbKaiguan.Visible = false;
        }

        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";

            txtNodes.Text = "";

            cboNodesType.SelectedIndex = 0;
            txtGateWaySN.Text = "";
            //cboIBuilding.SelectedIndex = 0;

            cboIBuilding.Text = cboBuilding.Text;

            cboIGateWay.Text = cboGateWay.Text;

            //cboIGateWay.SelectedIndex = 0;
           
            if (cboNodeSN.Items.Count > 0)
            {
                cboNodeSN.SelectedIndex = 0;
            };
            cboNodeSN.Text = "";
          
            rbStart.Checked = true;
           
            cboSource.Text = "";
            cboControlItems.Text = "";
            txtSlavieID1.Text ="";
            cboEqupmentType1.SelectedIndex =0;
            cboEqupmentBrand1.Text = "";
            txtSlavieID2.Text = "";
            cboEqupmentType2.SelectedIndex = 0;
            cboEqupmentBrand2.Text = "";
            txtSlavieID3.Text = "";
            cboEqupmentType3.SelectedIndex = 0;
            cboEqupmentBrand3.Text = "";
            txtSlavieID4.Text = "";
            cboEqupmentType4.SelectedIndex = 0;
            cboEqupmentBrand4.Text = "";

            cboMNType1.Text = "";
            NMNUp1.Value = 0;
            NMNDown1.Value = 0;
            txtAudit1.Text = "";
            cboMNType2.Text = "";
            NMNUp2.Value = 0;
            NMNDown2.Value = 0;
            txtAudit2.Text = "";
            cboMNType3.Text = "";
            NMNUp3.Value = 0;
            NMNDown3.Value = 0;
            txtAudit3.Text = "";
            cboMNType4.Text = "";
            NMNUp4.Value = 0;
            NMNDown4.Value = 0;
            txtAudit4.Text = "";

            cboMNType5.Text = "";
            NMNUp5.Value = 0;
            NMNDown5.Value = 0;
            txtAudit5.Text = "";

            cboMNType6.Text = "";
            NMNUp6.Value = 0;
            NMNDown6.Value = 0;
            txtAudit6.Text = "";

            lblMN1.Text = "0";
            lblMN2.Text = "0";
            lblMN3.Text = "0";
            lblMN4.Text = "0";
            lblMN5.Text = "0";
            lblMN6.Text = "0";

            txtBotelv.Text = "115200";
            txtCheck.Text = "0";
            txtStop.Text = "1";
            textBox1.Text = "8";
            txtCFGTimeout.Text = "1000";
            txtrelay.Text ="3";

            txtRemark.Text = "";

            cboKaiguanType1.SelectedIndex = -1;
            cboKaiguanType2.SelectedIndex = -1;
            cboKaiguanType1.Text = "";
            cboKaiguanType2.Text = "";
            lblKaiguan1.Text = "0";
            lblKaiguan2.Text = "0";

            lblModus1.Text = "0";
            lblModus2.Text = "0";
            lblModus3.Text = "0";
            lblModus4.Text = "0";

            cboSource_SelectedIndexChanged(null, null);
            cboControlItems_SelectedIndexChanged(null, null);

            btnAddUpdate.Visible = true;

            btnAddUpdate.Text = "新增";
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
            Content = Content+"\"listNodesConfig\": [],";

            Content = Content + "\"listNodesItemValues_mnl\": [";
            if (cboControlItems.Text.Contains("模拟量"))
            {
               
                if (txtAudit1.Text!="")
                {
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblMN1.Text + ",";
                    Content = Content + "\"name\":\"模拟量1\",";
                    Content = Content + "\"lower\":\""+ cboMNType1.Text.ToString().Substring(0,4).Split('-')[0] +"\",";
                    Content = Content + "\"upper\":\"" + cboMNType1.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp1.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown1.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit1.Text.ToString() + "\"";
                    Content = Content + " }";
                }
                if (txtAudit2.Text != "")
                {
                    if (txtAudit1.Text != "")
                    { Content = Content + ","; };
                    Content = Content + "{";
                    Content = Content + "\"id\": " + lblMN2.Text + ",";
                    Content = Content + "\"name\":\"模拟量2\",";
                    Content = Content + "\"lower\":\"" + cboMNType2.Text.ToString().Substring(0, 4).Split('-')[0] + "\",";
                    Content = Content + "\"upper\":\"" + cboMNType2.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp2.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown2.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit2.Text.ToString() + "\"";
                    Content = Content + " }";
                }
                if (txtAudit3.Text != "")
                {
                    if (txtAudit1.Text != ""|| txtAudit2.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblMN3.Text + ",";
                    Content = Content + "\"name\":\"模拟量3\",";
                    Content = Content + "\"lower\":\"" + cboMNType3.Text.ToString().Substring(0, 4).Split('-')[0] + "\",";
                    Content = Content + "\"upper\":\"" + cboMNType3.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp3.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown3.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit3.Text.ToString() + "\"";
                    Content = Content + " }";
                }
                if (txtAudit4.Text != "")
                {
                    if (txtAudit1.Text != "" || txtAudit2.Text != "" || txtAudit3.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblMN4.Text + ",";
                    Content = Content + "\"name\":\"模拟量4\",";
                    Content = Content + "\"lower\":\"" + cboMNType4.Text.ToString().Substring(0, 4).Split('-')[0] + "\",";
                    Content = Content + "\"upper\":\"" + cboMNType4.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp4.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown4.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit4.Text.ToString() + "\"";
                    Content = Content + " }";
                }

                if (txtAudit5.Text != "")
                {
                    if (txtAudit1.Text != "" || txtAudit2.Text != "" || txtAudit3.Text != "" || txtAudit4.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblMN5.Text + ",";
                    Content = Content + "\"name\":\"模拟量5\",";
                    Content = Content + "\"lower\":\"" + cboMNType5.Text.ToString().Substring(0, 4).Split('-')[0] + "\",";
                    Content = Content + "\"upper\":\"" + cboMNType5.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp5.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown5.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit5.Text.ToString() + "\"";
                    Content = Content + " }";
                }

                if (txtAudit6.Text != "")
                {
                    if (txtAudit1.Text != "" || txtAudit2.Text != "" || txtAudit3.Text != "" || txtAudit4.Text != "" || txtAudit5.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblMN6.Text + ",";
                    Content = Content + "\"name\":\"模拟量6\",";
                    Content = Content + "\"lower\":\"" + cboMNType6.Text.ToString().Substring(0, 4).Split('-')[0] + "\",";
                    Content = Content + "\"upper\":\"" + cboMNType6.Text.ToString().Substring(0, 4).Split('-')[1] + "\",";
                    Content = Content + "\"rangeMin\":\"" + NMNUp6.Value.ToString() + "\",";
                    Content = Content + "\"rangeMax\":\"" + NMNDown6.Value.ToString() + "\",";
                    Content = Content + "\"mc\":\"" + txtAudit6.Text.ToString() + "\"";
                    Content = Content + " }";
                }

            }
            Content = Content + "],";
            Content = Content + "\"listNodesItemValues_kgl\": [";
            if (cboControlItems.Text.Contains("开关量"))
            {
                if (cboKaiguanType1.Text!="")
                {
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblKaiguan1.Text + ",";
                    Content = Content + "\"name\":\"开关量1\",";
                    Content = Content + "\"modelName\":\"" + cboKaiguanType1.Text.ToString() +"\"";
                    Content = Content + " }";
                }
                if (cboKaiguanType2.Text != "")
                {
                    if (cboKaiguanType2.Text != "" )
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblKaiguan2.Text + ",";
                    Content = Content + "\"name\":\"开关量2\",";
                    Content = Content + "\"modelName\":\"" + cboKaiguanType2.Text.ToString() + "\"";
                    Content = Content + " }";
                }
            }
            Content = Content + "],";
            Content = Content + "\"listNodesModbus\": [";
            if (cboControlItems.Text.Contains("modbus"))
            {
                if (txtSlavieID1.Text != "")
                {
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus1.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID1.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand1.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType1.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand1.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID2.Text != "")
                {

                    if (txtSlavieID1.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus2.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID2.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand2.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType2.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand2.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID3.Text != "")
                {

                    if (txtSlavieID1.Text != ""|| txtSlavieID2.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus3.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID3.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand3.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType3.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand3.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID4.Text != "")
                {

                    if (txtSlavieID1.Text != "" || txtSlavieID2.Text != "" || txtSlavieID3.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus4.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID4.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand4.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType4.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand4.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID5.Text != "")
                {

                    if (txtSlavieID1.Text != "" || txtSlavieID2.Text != "" || txtSlavieID3.Text != "" || txtSlavieID4.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus5.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID5.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand5.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType5.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand5.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID6.Text != "")
                {

                    if (txtSlavieID1.Text != "" || txtSlavieID2.Text != "" || txtSlavieID3.Text != "" || txtSlavieID4.Text != "" || txtSlavieID5.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus6.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID6.Text.ToString() + "\",";
                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand6.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType6.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand6.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID7.Text != "")
                {

                    if (txtSlavieID1.Text != "" || txtSlavieID2.Text != "" || txtSlavieID3.Text != "" || txtSlavieID4.Text != "" || txtSlavieID5.Text != "" || txtSlavieID6.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus7.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID7.Text.ToString() + "\",";

                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand7.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType7.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand7.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
                if (txtSlavieID8.Text != "")
                {

                    if (txtSlavieID1.Text != "" || txtSlavieID2.Text != "" || txtSlavieID3.Text != "" || txtSlavieID4.Text != "" || txtSlavieID5.Text != "" || txtSlavieID6.Text != "" || txtSlavieID7.Text != "")
                    { Content = Content + ","; };
                    Content = Content + " {";
                    Content = Content + "\"id\": " + lblModus8.Text + ",";
                    Content = Content + "\"slavieId\":\"" + txtSlavieID8.Text.ToString() + "\",";

                    Content = Content + "\"deviceModel\":\"" + cboEqupmentBrand8.SelectedValue.ToString() + "\",";
                    Content = Content + "\"deviceType\":\"" + cboEqupmentType8.SelectedValue.ToString() + "\",";
                    Content = Content + "\"formwork\":\"" + getFormwokrs(cboEqupmentBrand8.SelectedValue.ToString()) + "\"";
                    Content = Content + " }";
                }
            }
            Content = Content + "],";
            Content = Content + "\"id\": " + lblId.Text + ",";
            Content = Content + "\"name\":\"" + txtNodes.Text + "\",";
            Content = Content + "\"code\":\"" + cboNodeSN.Text + "\",";
            Content = Content + "\"typeId\": " + cboNodesType.SelectedValue+ ",";
            Content = Content + "\"picUrl\":\"\",";
            if (rbStart.Checked)
            {
                Content = Content + "\"status\": 1,";
            }
            else
            {
                Content = Content + "\"status\": 0,";
            }
            Content = Content + "\"power\":\"\",";
            Content = Content + "\"rate\":\"\",";
            Content = Content + "\"rs485\":\"\",";

            Content = Content + "\"timeOut\":\"" + txtTimeout.Text.ToString() + "\",";
            Content = Content + "\"para\":\"\",";
            Content = Content + "\"remark\":\"" + txtRemark.Text.ToString() + "\",";
            Content = Content + "\"gatewayId\":\"" + cboIGateWay.SelectedValue.ToString() + "\",";
            Content = Content + "\"gwsn\":\"" + txtGateWaySN.Text.ToString() + "\",";
            Content = Content + "\"gatewayName\":\"" + cboIGateWay.Text.ToString() + "\",";
            Content = Content + "\"buildingName\":\"" + cboIBuilding.Text.ToString() + "\",";
            Content = Content + "\"formula\":\"\",";
            Content = Content + "\"source\":\"" + cboSource.Text.ToString() + "\",";
            Content = Content + "\"items\":\"" + cboControlItems.Text.ToString() + "\",";
            Content = Content + "\"deviceId\":\"\",";
            Content = Content + "\"mb_cfg_baudrate\":\"" + txtBotelv.Text.ToString() + "\",";
            Content = Content + "\"mb_cfg_parity_check\":\" " + txtCheck.Text.ToString() + "\",";
            Content = Content + "\"mb_cfg_stop_bit\":\"" + txtStop.Text.ToString() + "\",";
            Content = Content + "\"mb_cfg_data_bit\":\"" + textBox1.Text.ToString() + "\",";
            Content = Content + "\"mb_cfg_overtime\":\"" + txtCFGTimeout.Text.ToString() + "\",";
            Content = Content + "\"relay_param_cfg\":\"" + txtrelay.Text.ToString() + "\"";
            Content = Content + "}";

            String retString = WebAPIHelp.PostFunction("/api/ESC/AddOrEditNodes", Content);
            JObject jo = JObject.Parse(retString);
            MessageBox.Show(jo["message"].ToString());

            btnQuery_Click(null, null);

        }

        private void cboEqupmentType5_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType5.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand5, cboEqupmentType5.SelectedValue.ToString());
        }

        private void cboEqupmentType6_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType6.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand6, cboEqupmentType6.SelectedValue.ToString());
        }

        private void cboEqupmentType7_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType7.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand7, cboEqupmentType7.SelectedValue.ToString());
        }

        private void cboEqupmentType8_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboEqupmentType8.SelectedValue.ToString() == "System.Data.DataRowView") return;
            IniDeviceModel(cboEqupmentBrand8, cboEqupmentType8.SelectedValue.ToString());
        }
    }


   
}
