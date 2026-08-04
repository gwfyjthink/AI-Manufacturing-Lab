using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Client
{
    public partial class D_值映射 : Form
    {
        private int type = -1; //1 Modbus  0 No Modbus  -1 初始化
        private string sqlModelGetData = @"select a.id, b.Name, a.name as '序号', a.valuename as '值类型', a.digits as '小数位', a.Script as '脚本', a.unit as '单位',case when appshow = '1' then '显示'else '不显示' end  as 'APP显示',case when grafanaShow = '1' then '显示'else '不显示' end  as '图表显示' from[dbo].[DeviceModel_Mapping] a inner join DeviceModel b on a.modelid= b.ID where b.ID= ";
        private string sqlDeviceGetData = @"select a.id, b.Name, a.name as '序号', a.valuename as '值类型', a.digits as '小数位', a.Script as '脚本', a.unit as '单位',case when appshow = '1' then '显示'else '不显示' end  as 'APP显示',case when grafanaShow = '1' then '显示'else '不显示' end  as '图表显示' from[dbo].[Device_Mapping] a inner join DeviceModel b on a.modelid= b.ID where b.ID= ";

        private string sqlModelConditionGetData = @"SELECT [ID],[Name],[Condition],[CompareValue],[Script] FROM [dbo].[DeviceModel_Mapping2]  Where DModleMappinglid = ";
        private string sqlDeviceConditionGetData = @"SELECT [ID],[Name],[Condition],[CompareValue],[Script] FROM [dbo].[Device_Mappings]  Where deviceid = ";

        private string pModelid = "";
        private string pDeviceid = "";
        private string TypeID = "";
        private string DModleMappinglid = "";

        private int byDevice = 1;// 1 表示Device 设备的值映射.  2 表示DeviceModel 的值映射
        public D_值映射()
        {
            InitializeComponent();
        }
        public D_值映射(String Modelid,String deviceId)
        {
            InitializeComponent();

            pModelid = Modelid;
            pDeviceid = deviceId;


            sqlModelGetData = sqlModelGetData + Modelid;
            sqlDeviceGetData = sqlDeviceGetData + Modelid;

            DataTable DeviceGetData = SQLHelper.Query(sqlDeviceGetData).Tables[0];
            if (DeviceGetData.Rows.Count>0)
            {
                byDevice = 1;

            }
            else
            {
                DeviceGetData = SQLHelper.Query(sqlModelGetData).Tables[0];
                byDevice = 2;
            }

            DG_节点信息.DataSource = DeviceGetData;

            DataTable dt = SQLHelper.Query("Select * from [DeviceModel] where id= "+Modelid).Tables[0];
            TypeID = dt.Rows[0]["TypeID"].ToString();

            dt = SQLHelper.Query("select * from [dbo].[DeviceType_Modbus] where DeviceTypeId= " + TypeID+" and groupid=1 order by sortid").Tables[0];
            if (dt.Rows.Count>0)
            {
                cboValueType.DataSource = dt;
                cboValueType.DisplayMember = "FormworksRemark";
                cboValueType.ValueMember = "id";
                cboValueType.SelectedIndex = -1;
                type = 1;
            }
            else
            {
                dt = SQLHelper.Query("select * from [dbo].[DeviceType_NOModbus] where DeviceTypeId= " + TypeID + "  order by sortid").Tables[0];
                cboValueType.DataSource = dt;
                cboValueType.DisplayMember = "Name";
                cboValueType.ValueMember = "id";
                cboValueType.SelectedIndex = -1;
                type = 2;
            }

        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtSortid.Text = "";
            txtMappingValue.Text = "";
            txtValueType.Text = "";
            cboValueType.SelectedIndex = -1;
            chkAPP.Checked = false;
            chkGraf.Checked = false;
            NBDigit.Value = 0;
            lblId.Text = "0";

        }

        private void DG_节点信息_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex == -1|| e.ColumnIndex==-1)
            {
                return;
            }
            string buttonText = DG_节点信息.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
           // gbValueConditon.Visible = false;
            if (buttonText == "修改")
            {


                String sql;
                id = this.DG_节点信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (byDevice==1)
                {
                    lblId.Text = id;
                }
                sql = "select * from [dbo].[DeviceModel_Mapping] where id= " + id;
                DataTable dtDMM= SQLHelper.Query(sql).Tables[0];


                txtSortid.Text = dtDMM.Rows[0]["name"].ToString();
                cboValueType.SelectedValue = dtDMM.Rows[0]["ValueId"].ToString();

                txtMappingValue.Text = dtDMM.Rows[0]["SourceDataId"].ToString();

                NBDigit.Value = int.Parse( dtDMM.Rows[0]["Digits"].ToString());

                txtValueType.Text = dtDMM.Rows[0]["Unit"].ToString();

                if (dtDMM.Rows[0]["AppShow"].ToString()=="1")
                {
                    chkAPP.Checked = true;
                }
                else
                {
                    chkAPP.Checked = false;
                }
                if (dtDMM.Rows[0]["GrafanaShow"].ToString() == "1")
                {
                    chkGraf.Checked = true;
                }
                else
                {
                    chkGraf.Checked = false;
                }

               

            }
            if (buttonText == "删除")
            {
                id = this.DG_节点信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                String name = this.DG_节点信息.Rows[e.RowIndex].Cells[4].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete [DeviceModel_Mapping] where id=" + id;
                    SQLHelper.ExecuteSql(sql);

                    sql = "Delete [DeviceModel_Mapping2] where DModleMappinglid=" + id;
                    SQLHelper.ExecuteSql(sql);
                    MessageBox.Show("删除成功");
                    DataTable dt;
                    if (byDevice == 1)
                    {
                        dt = SQLHelper.Query(sqlDeviceGetData).Tables[0];
                    }
                    else
                    {
                        dt = SQLHelper.Query(sqlModelGetData).Tables[0];
                    }
                    DG_节点信息.DataSource = dt;
                    DG_节点信息.Refresh();
                }
            }
            if (buttonText == "值条件")
            {
                // gbValueConditon.Visible = true;
                id = this.DG_节点信息.Rows[e.RowIndex].Cells[3].Value.ToString();
                btnClearCondtion_Click(null, null);
                DModleMappinglid = id;
                DataTable dt;
                if (byDevice == 1)
                {
                    dt = SQLHelper.Query(sqlDeviceConditionGetData + DModleMappinglid).Tables[0];
                }
                else
                {
                    dt = SQLHelper.Query(sqlModelConditionGetData + DModleMappinglid).Tables[0];
                }
                
                dg_值条件.DataSource = dt;
                dg_值条件.Refresh();
            }
        }

        private void InsertData()
        {
            String sql = "INSERT INTO[dbo].[Device_Mapping](Deviceid,[Modelid],[Name],[DeviceTypeId],[SourceDataId],[ValueName],[ValueId],[Digits],[Script],[Unit],[Remark],[AppShow],[GrafanaShow])";
            sql = sql + " Select  '" + pDeviceid+"','" + pModelid + "','" + txtSortid.Text + "','" + TypeID + "','" + txtMappingValue.Text + "','" + cboValueType.Text + "','" + cboValueType.SelectedValue.ToString() + "','" + NBDigit.Value.ToString() + "','','" + txtValueType.Text + "',''";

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
            SQLHelper.ExecuteSql(sql);

            byDevice = 1;

        }




        private void UpateData(string id)
        {
            String sql = "";
            sql = sql + " UPDATE[dbo].[Device_Mapping]";
            sql = sql + " SET [Name] = '" + txtSortid.Text + "'";
            sql = sql + "  ,[SourceDataId]  = '" + txtMappingValue.Text + "'";
            sql = sql + "  ,[ValueName] = '" + cboValueType.Text + "'";
            sql = sql + "  ,[ValueId] = '" + cboValueType.SelectedValue + "'";
            sql = sql + "  ,[Digits] = '" + NBDigit.Value.ToString() + "'";
            
            sql = sql + "  ,[Unit]= '" + txtValueType.Text + "'";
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
     

            sql = sql + " WHERE id=" + id;

            SQLHelper.ExecuteSql(sql);


            

        }


        private bool CheckData()
        {

            if (txtSortid.Text == "")
            {
                MessageBox.Show("请输入序号");

                txtSortid.Focus();
                return false;
            }
            if (int.Parse(cboValueType.SelectedValue.ToString()) < 1)
            {
                MessageBox.Show("请选择值名称");

                return false;
            }
           
            return true;
        }

        private void btnAddUpdate_Click(object sender, EventArgs e)
        {
            if (lblId.Text == "" || lblId.Text == "0")
            {
                if (CheckData())
                {

                    InsertData();
                    MessageBox.Show("新增成功");
                    DataTable dt = SQLHelper.Query(sqlDeviceGetData).Tables[0];
                    DG_节点信息.DataSource = dt;
                }
            }
            else
            {
                if (CheckData())
                {
                    UpateData(lblId.Text);
                    MessageBox.Show("更新成功");
                    DataTable dt = SQLHelper.Query(sqlDeviceGetData).Tables[0];
                    DG_节点信息.DataSource = dt;
                }
            }
        }

        private void dg_值条件_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string buttonText = dg_值条件.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString();

            String id;
            if (buttonText == "修改")
            {


                String sql;
                id = this.dg_值条件.Rows[e.RowIndex].Cells[2].Value.ToString();
                lblCondtionId.Text = id;
                sql = "select * from [dbo].[Device_Mappings] where id= " + id;
                DataTable dtDMM = SQLHelper.Query(sql).Tables[0];

                txtConditionName.Text = dtDMM.Rows[0]["name"].ToString();

                txtConditionValue.Text = dtDMM.Rows[0]["CompareValue"].ToString();

                txtConditionScript.Text = dtDMM.Rows[0]["Script"].ToString();

                cboCondition.Text = dtDMM.Rows[0]["Condition"].ToString();

                

            }
            if (buttonText == "删除")
            {
                id = this.dg_值条件.Rows[e.RowIndex].Cells[2].Value.ToString();
                String name = this.dg_值条件.Rows[e.RowIndex].Cells[3].Value.ToString();
                if (MessageBox.Show("确定要删除[" + name + "]", "删除", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    String sql;
                    sql = "Delete DeviceModel_Mapping2 where id=" + id;
                    SQLHelper.ExecuteSql(sql);


                    MessageBox.Show("删除成功");
                    DataTable dt;
                    if (byDevice == 1)
                    {
                        dt = SQLHelper.Query(sqlDeviceConditionGetData + DModleMappinglid).Tables[0];
                    }
                    else
                    {
                        dt = SQLHelper.Query(sqlModelConditionGetData + DModleMappinglid).Tables[0];
                    }

                    dg_值条件.DataSource = dt;
                    dg_值条件.Refresh();
                }
            }
        }

        private void btnClearCondtion_Click(object sender, EventArgs e)
        {
            txtConditionName.Text = "";

            txtConditionValue.Text = "";

            txtConditionScript.Text ="";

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

                    DataTable dt = SQLHelper.Query(sqlDeviceConditionGetData + pDeviceid).Tables[0];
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
                    DataTable dt = SQLHelper.Query(sqlDeviceConditionGetData + pDeviceid).Tables[0];
                    dg_值条件.DataSource = dt;
                    dg_值条件.Refresh();
                }
            }
        }

        private void InsertConditionData()
        {
            String sql = "INSERT INTO [dbo].[Device_Mappings](Deviceid,[DModleMappinglid],[Name],[Condition],[CompareValue],[Script])";
            sql = sql + " Select  '" + pDeviceid + "','" + DModleMappinglid + "','" + txtConditionName.Text + "','" + cboCondition.Text + "','" + txtConditionValue.Text + "','" + txtConditionScript.Text + "'";

           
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

            if (txtConditionName.Text == "")
            {
                MessageBox.Show("请输入序号");

                txtConditionName.Focus();
                return false;
            }
            if (cboCondition.Text=="")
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
    }
}
