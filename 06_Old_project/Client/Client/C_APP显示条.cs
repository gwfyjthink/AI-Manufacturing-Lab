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
    public partial class C_APP显示条 : Form
    {

        private string sqlGetData = "SELECT a.id, a.name as Title,c.Name as Building FROM [dbo].[App_DeviceType] a inner join  Customer c on a.CustID=c.ID  where 1=1 "; 
        public C_APP显示条()
        {
            InitializeComponent();

            DataTable dt = SQLHelper.Query(sqlGetData+" order by c.id").Tables[0];
            DG_网关信息.DataSource = dt;

            CboBuildingInfo(cboIBuilding);
            CboBuildingInfo(cboBuilding);
           // iniIGateWay();
            //iniDataSource();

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

        

        private void btnQuery_Click(object sender, EventArgs e)
        {
            string str = sqlGetData;

            ListItem ltb1 = (ListItem)cboBuilding.SelectedItem;
            //ListItem ltn1 = (ListItem)cboNodes.SelectedItem;

            if (ltb1.Key!="-1")
            {
                str = str + " and c.id=" + ltb1.Key.ToString();
            }
            //if (ltg1.Key != "-1")
            //{
            //    str = str + " and a.id=" + ltg1.Key.ToString();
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
                id = this.DG_网关信息.Rows[e.RowIndex].Cells[1].Value.ToString();
                lblId.Text = id;
                sql = "Select * from [App_DeviceType] where id=" + id;
                DataTable dtGateWay = SQLHelper.Query(sql).Tables[0];

                sql = "Select * from Customer where id=" + dtGateWay.Rows[0]["CustId"].ToString();
                DataTable dtBuilding = SQLHelper.Query(sql).Tables[0];

                txtGateWay.Text = dtGateWay.Rows[0]["Name"].ToString();

                cboIBuilding.SelectedValue = dtBuilding.Rows[0]["id"].ToString();

               

                btnAddUpdate.Text = "修改";
                btnAddUpdate.Visible = true;

            }
            //if (buttonText == "删除")
            //{
            //    id = this.DG_网关信息.Rows[e.RowIndex].Cells[2].Value.ToString();
            //    String name = this.DG_网关信息.Rows[e.RowIndex].Cells[3].Value.ToString();
            //    if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
            //    {
            //        String Content = "";
            //        Content = "{";

                  

            //        Content = Content + "\"id\": [";
                    
            //        Content = Content + id + "],";
                  
            //        Content = Content + "}";

            //        String retString = WebAPIHelp.PostFunction("/api/ESC/DeleteGateway", Content);
            //        JObject jo = JObject.Parse(retString);
            //        MessageBox.Show(jo["message"].ToString());
            //    }
            //    btnAddUpdate_Click(null, null);
            //}
        }

      
        private void btnClear_Click(object sender, EventArgs e)
        {

           
            lblId.Text = "0";



            txtGateWay.Text ="";
            //txtGatewaySN.Text = "";


            //cboIBuilding.SelectedIndex = 0;

            //cboIGateWay.SelectedIndex = -1;

            //rbStart.Checked = true;
            
            

            btnAddUpdate.Text = "新增";
            btnAddUpdate.Visible = true;
           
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

            if (txtGateWay.Text == "")
            {
                MessageBox.Show("请输入区域");
                return false;
            }
            

            return true;
        }

        private void InsertData()
        {
            String sql = "INSERT INTO [dbo].[App_DeviceType]([Name],[CustID],Typeid)";
            sql = sql + " Select '" +  txtGateWay.Text + "','" + cboIBuilding.SelectedValue + "',-1; update [dbo].[App_DeviceType] set typeid =id  where typeid=-1";

            SQLHelper.ExecuteSql(sql);

        }

        private void UpateData(string id)
        {
            String sql = "";
            sql = sql + " UPDATE[dbo].[App_DeviceType]";
            sql = sql + " SET [Name] = '" + txtGateWay.Text + "'";
          

            sql = sql + " WHERE id=" + id;

            SQLHelper.ExecuteSql(sql);
        }

        private void cboBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {
            cboIBuilding.SelectedIndex = cboBuilding.SelectedIndex;
        }
    }


}
