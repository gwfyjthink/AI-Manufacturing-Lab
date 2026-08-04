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
    public partial class C_App区域和设备 : Form
    {

        private string sqlGetData = @"
        SELECT a.id,f.name as 'APP',d.name as area,c.Name as Building FROM [dbo].[CustAreas] a inner join  Customer c on a.CustID=c.ID 
inner join areasinfo d on a.areasid=d.id

inner join [App_DeviceType] f on a.DeviceTypeID =f.id

 where 1=1 

"; 
        public C_App区域和设备()
        {
            InitializeComponent();

            DataTable dt = SQLHelper.Query(sqlGetData+ " order by c.name, f.Name, d.name").Tables[0];
            DG_网关信息.DataSource = dt;

            CboBuildingInfo(cboICustomer);
            CboBuildingInfo(cboCustomer);

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));

            //for (int i = 0; i < dt.Rows.Count; i++)
            //{
            //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
            //}
            cboArea.DataSource = lt;
            cboArea.DisplayMember = "Value";
            cboArea.ValueMember = "Key";
            cboArea.SelectedIndex = 0;

            cboIAppDeviceType.DataSource = lt;
            cboIAppDeviceType.DisplayMember = "Value";
            cboIAppDeviceType.ValueMember = "Key";
            cboIAppDeviceType.SelectedIndex = 0;


            cboAppDeviceType.DataSource = lt;
            cboAppDeviceType.DisplayMember = "Value";
            cboAppDeviceType.ValueMember = "Key";
            cboAppDeviceType.SelectedIndex = 0;

           

        }


       

        private void CboBuildingInfo(ComboBox cb)
        {
            DataTable dt = SQLHelper.Query(" select id,name from Customer ").Tables[0];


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

        private void cboAppDeviceTypeList(ComboBox cb,ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;
            

            if (lt1.Key != "-1" )
            {
           
                DataTable dt = SQLHelper.Query(" select id,name from [App_DeviceType] where CustId =" + bcb.SelectedValue.ToString()).Tables[0];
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

        private void CboAreaList(ComboBox cb, ComboBox gcb)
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
                    DataTable dt = SQLHelper.Query(" select id,name from  [AreasInfo] where CustId = " + gcb.SelectedValue.ToString()).Tables[0];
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


        private void LstAreaList(ListBox cb,ComboBox gcb)
        {
            cb.DataSource = null;


            List<ListItem> lt = new List<ListItem>();

            //lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)gcb.SelectedItem;
            if (lt1 is null)
            {
                return;
            }
            else
            {
                if (lt1.Key != "-1")
                {
                    DataTable dt = SQLHelper.Query(" select id,name from  [AreasInfo] where CustId = " + gcb.SelectedValue.ToString()).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
                    }
                }
            }
            cb.DataSource = lt;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";
            //cb.SelectedIndex = 0;
        }

        private void cboBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            cboAppDeviceTypeList(cboAppDeviceType,cboCustomer);
            CboAreaList(cboArea, cboCustomer);
            cboICustomer.SelectedIndex = cboCustomer.SelectedIndex;

        }

        private void cboGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {
            //CboNodesInfo(cboNodes,cboGateWay);
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboCustomer.SelectedItem;
            ListItem ltg1 = (ListItem)cboAppDeviceType.SelectedItem;
            ListItem ltg2 = (ListItem)cboArea.SelectedItem;
            //ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

            if (ltb1.Key!="-1")
            {
                str = str + " and c.id=" + ltb1.Key.ToString();
            }
            if (ltg1.Key != "-1")
            {
                str = str + " and f.id=" + ltg1.Key.ToString();
            }
            if (ltg2.Key != "-1")
            {
                str = str + " and d.id=" + ltg2.Key.ToString();
            }
            //if (ltn1.Key != "-1")
            //{
            //    str = str + " and a.id=" + ltn1.Key.ToString();
            //}
            DataTable dt = SQLHelper.Query(str+ " order by c.name, f.Name, d.name").Tables[0];
            DG_网关信息.DataSource = dt;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }



       

        private void cboIBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            cboAppDeviceTypeList(cboIAppDeviceType, cboICustomer);

            LstAreaList( lstAreas, cboICustomer);
        }

        private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {

           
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
                sql = "Select * from [CustAreas] where id=" + id;
                DataTable dtCustAreas = SQLHelper.Query(sql).Tables[0];


                sql = "Select * from [CustAreas] where CustID=" + dtCustAreas.Rows[0]["CustID"].ToString()+ " And DeviceTypeId=" + dtCustAreas.Rows[0]["DeviceTypeId"].ToString();
                DataTable dtCustAreasArea = SQLHelper.Query(sql).Tables[0];

                cboICustomer.SelectedValue = dtCustAreas.Rows[0]["CustID"].ToString();

                cboIAppDeviceType.SelectedValue = dtCustAreas.Rows[0]["DeviceTypeId"].ToString(); ;

                //if (dtGateWay.Rows[0]["Status"].ToString() == "1")
                //{
                //    rbStart.Checked = true;
                //}
                //else
                //{
                //    rbEnd.Checked = true;
                //}

                //txtRemark.Text = dtGateWay.Rows[0]["Remark"].ToString();
                //string[] lt = dtGateWay.Rows[0]["defaultSn"].ToString().Split(',');

                //lstAreas.Items.Clear();
                for (int i = 0; i < dtCustAreasArea.Rows.Count; i++)
                {
                    for (int J = 0; J < lstAreas.Items.Count; J++)
                    {
                        ListItem lt = (ListItem)lstAreas.Items[J];
                        if (lt.Key == dtCustAreasArea.Rows[i]["Areasid"].ToString())
                        {
                            lstAreas.SelectedItems.Add(lstAreas.Items[J]);
                        }
                    }
                    //foreach (var item in lstAreas.Items)
                    //{
                    //    ListItem lt = (ListItem)item;
                    //    if (lt.Key == dtCustAreasArea.Rows[i]["Areasid"].ToString())
                    //    {
                    //        lstAreas.SelectedItems.Add(item);
                    //    }
                    //}
                }
               

                btnAddUpdate.Text = "修改";
                btnAddUpdate.Visible = true;

            }
            if (buttonText == "删除")
            {
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[1].Value.ToString();
                String name = this.DG_网关信息.Rows[e.RowIndex].Cells[2].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [CustAreas] where id=" + id;
                    SQLHelper.ExecuteSql(sql);

                   
                    MessageBox.Show("删除成功");

                    btnQuery_Click(null, null);
                    //DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
                    //DG_网关信息.DataSource = dt;
                }
               // btnAddUpdate_Click(null, null);
            }
        }

      
        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";



          


            cboICustomer.SelectedIndex = 0;

            cboIAppDeviceType.SelectedIndex = -1;



            lstAreas.DataSource = null;//.Clear();
            //cboType.SelectedIndex = -1;
            //txtSIM.Text = "";
            
            //cboChannel.SelectedIndex =-1;
            //cboDataSource.Text = "";
            //txtTimeout.Text = "";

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
            if (lblId.Text == "" || lblId.Text == "0")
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
            btnQuery_Click(null, null);
        }


        private bool CheckData()
        {

            if (cboICustomer.Text.ToString() == "ALL")
            {
                MessageBox.Show("请选择客户");
                return false;
            }
            if (cboIAppDeviceType.Text.ToString() == "ALL")
            {
                MessageBox.Show("请选择App标签");
                return false;
            }
            if (lstAreas.SelectedItems.Count==0)
            {
                MessageBox.Show("请选择区域");
                return false;
            }

            return true;
        }

        private void InsertData()
        {
            String sql = "";

            foreach (var item in lstAreas.SelectedItems)
            {
                ListItem lt = (ListItem)item;
                
                sql = sql + " INSERT INTO[dbo].[CustAreas]([Name],[AreasID],[CustID],[DeviceTypeID])";
                sql = sql + " Select '" + lt.Value + "','" + lt.Key + "','" + cboICustomer.SelectedValue + "','" + cboIAppDeviceType.SelectedValue + "'; ";
            }

            //String sql = "INSERT INTO [dbo].[AreasInfo]([Name],[CustID])";
            //sql = sql + " Select '" + txtGateWay.Text + "','" + cboIBuilding.SelectedValue + "'";

            SQLHelper.ExecuteSql(sql);

        }

        private void UpateData(string id)
        {
            //String sql = "";
            //sql = sql + " UPDATE[dbo].[AreasInfo]";
            //sql = sql + " SET [Name] = '" + txtGateWay.Text + "'";


            //sql = sql + " WHERE id=" + id;

            //SQLHelper.ExecuteSql(sql);
        }

        private void iniIGateWay()
        {

            DataTable dtDB = SQLHelper.Query("select * from Gateway where len(code)=11 ").Tables[0];
            Boolean bl = true;

            cboIAppDeviceType.Items.Clear();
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
                    cboIAppDeviceType.Items.Add(dt.Rows[i]["gw_sn"].ToString());
                }

                
            };


        }

        //private void iniDataSource()
        //{

        //    DataTable dt = SQLHelper.Query(" select id,name from DataSource ").Tables[0];


        //    //List<ListItem> lt = new List<ListItem>();

        //    //lt.Add(new ListItem("-1", "ALL"));

        //    //for (int i = 0; i < dt.Rows.Count; i++)
        //    //{
        //    //    lt.Add(new ListItem(dt.Rows[i][0].ToString(), dt.Rows[i][1].ToString()));
        //    //}

        //    cboDataSource.DataSource = dt;
        //    cboDataSource.DisplayMember = "Name";
        //    cboDataSource.ValueMember = "id";

        //    cboDataSource.SelectedIndex = -1;

        //}

        //private void txtNodesSn_KeyPress(object sender, KeyPressEventArgs e)
        //{
            
        //    if (e.KeyChar == '\r')
        //    {
        //        if (txtNodesSn.Text.Length !=11)
        //    {
        //        MessageBox.Show("长度必须为11位");
        //        return;
        //    }
        //        bool iFlag = true;
        //        foreach (var item in lstAreas.Items)
        //        {
        //            if (txtNodesSn.Text == item.ToString())
        //            {
        //                iFlag = false;
        //            }
        //        }
        //        if (iFlag)
        //        {
        //            lstAreas.Items.Add(txtNodesSn.Text);
        //        }
        //        txtNodesSn.Text = "";
                    
        //    }
        //}

        //private void cboType_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    if (cboType.Text=="SIM")
        //    {
        //        txtSIM.Text = "";
        //        txtSIM.Enabled = true;
        //    }
        //    else
        //    {
        //        txtSIM.Text = "";
        //        txtSIM.Enabled = false;
        //    }
        //}

        private void lstNodesNo_DoubleClick(object sender, EventArgs e)
        {
            int selIndex = this.lstAreas.SelectedIndex;
            //未选择项目
            if (selIndex == -1) return;
            this.lstAreas.Items.RemoveAt(selIndex);
            //项目数
            if (this.lstAreas.Items.Count > 0)
            {
                this.lstAreas.SelectedIndex = selIndex == 0 ? 0 : selIndex - 1;
            }
        }
    }


}
