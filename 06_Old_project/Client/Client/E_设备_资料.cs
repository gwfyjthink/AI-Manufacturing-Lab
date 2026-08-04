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

using System.Data.SqlClient;
using System.Diagnostics;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Client
{
    public partial class E_设备_资料 : Form
    {
        private SettingManager m_SettingLoader;
        private Hashtable m_htApiInfo;
        private string sqlGetData = @"SELECT xx.deviceid as id,ass.name as 'AreaName',dbo.[GetAppLabel](xx.appdevicetypeid) as 'AppLabel' , AA.Code, AA.Name,AA.Remark,aa.lastdatadate as '最新更新时间', REPLACE(REPLACE(aa.LastData,'{',''),'}','') as '最新数据',
case when ee22.ModName is null then isnull(ee2.ModName,'') else ee22.ModName+'/'+ee2.ModName end as '能耗',
dd.Name as '设备品牌', A.Name AS '节点名称', b.Name as '网关名称',c.Name as '楼宇' 
 FROM Devices AA INNER JOIN[dbo].[Nodes] a ON AA.NodeID=A.ID inner join[dbo].[Gateway] b on a.gatewayid = b.id inner join Building c on b.BuildingID=c.ID

left JOIN[DeviceModel] dd on aa.ModelID=dd.ID
left join EnergyType2 ee2 on  aa.EnergyID= ee2.ModID left join EnergyType2 ee22 on ee22.parentid = ee22.ModID
inner join yuanyi.dbo.SHILIAN_DEVICE_LIST   xx on ltrim(rtrim(str(AA.id)))= ltrim(rtrim(str(xx.deviceid)))
left join areasinfo ass on xx.areasid = ass.id
where 1=1 

";


        public delegate void CheckBoxClickedHandler(bool state);
        public class DataGridViewCheckBoxHeaderCellEventArgs : EventArgs
        {
            bool _bChecked;
            public DataGridViewCheckBoxHeaderCellEventArgs(bool bChecked)
            {
                _bChecked = bChecked;
            }
            public bool Checked
            {
                get { return _bChecked; }
            }
        }
        class DatagridViewCheckBoxHeaderCell : DataGridViewColumnHeaderCell
        {
            Point checkBoxLocation;
            Size checkBoxSize;
            bool _checked = false;
            Point _cellLocation = new Point();
            System.Windows.Forms.VisualStyles.CheckBoxState _cbState =
                System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal;
            public event CheckBoxClickedHandler OnCheckBoxClicked;

            public DatagridViewCheckBoxHeaderCell()
            {
            }

            protected override void Paint(System.Drawing.Graphics graphics,
                System.Drawing.Rectangle clipBounds,
                System.Drawing.Rectangle cellBounds,
                int rowIndex,
                DataGridViewElementStates dataGridViewElementState,
                object value,
                object formattedValue,
                string errorText,
                DataGridViewCellStyle cellStyle,
                DataGridViewAdvancedBorderStyle advancedBorderStyle,
                DataGridViewPaintParts paintParts)
            {
                base.Paint(graphics, clipBounds, cellBounds, rowIndex,
                    dataGridViewElementState, value,
                    formattedValue, errorText, cellStyle,
                    advancedBorderStyle, paintParts);
                Point p = new Point();
                Size s = CheckBoxRenderer.GetGlyphSize(graphics,
                System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal);
                p.X = cellBounds.Location.X +
                    (cellBounds.Width / 2) - (s.Width / 2);
                p.Y = cellBounds.Location.Y +
                    (cellBounds.Height / 2) - (s.Height / 2);
                _cellLocation = cellBounds.Location;
                checkBoxLocation = p;
                checkBoxSize = s;
                if (_checked)
                    _cbState = System.Windows.Forms.VisualStyles.
                        CheckBoxState.CheckedNormal;
                else
                    _cbState = System.Windows.Forms.VisualStyles.
                        CheckBoxState.UncheckedNormal;
                CheckBoxRenderer.DrawCheckBox
                (graphics, checkBoxLocation, _cbState);
            }

            protected override void OnMouseClick(DataGridViewCellMouseEventArgs e)
            {
                Point p = new Point(e.X + _cellLocation.X, e.Y + _cellLocation.Y);
                if (p.X >= checkBoxLocation.X && p.X <=
                    checkBoxLocation.X + checkBoxSize.Width
                && p.Y >= checkBoxLocation.Y && p.Y <=
                    checkBoxLocation.Y + checkBoxSize.Height)
                {
                    _checked = !_checked;
                    if (OnCheckBoxClicked != null)
                    {
                        OnCheckBoxClicked(_checked);
                        this.DataGridView.InvalidateCell(this);
                    }

                }
                base.OnMouseClick(e);
            }
        }


        private void cbHeader_OnCheckBoxClicked(bool state)
        {
            //这一句很重要结束编辑状态
            DG_节点信息.EndEdit();
            DG_节点信息.Rows.OfType<DataGridViewRow>().ToList().ForEach(t => t.Cells[0].Value = state);
        }
        private void InitColumnInfo()
        {
            int index = 0;

            DataGridViewCheckBoxColumn colCB = new DataGridViewCheckBoxColumn();
            DatagridViewCheckBoxHeaderCell cbHeader = new DatagridViewCheckBoxHeaderCell();
            colCB.HeaderCell = cbHeader;
            colCB.HeaderText = "全选";
            cbHeader.OnCheckBoxClicked += new CheckBoxClickedHandler(cbHeader_OnCheckBoxClicked);
            DG_节点信息.Columns.Insert(index, colCB);


          
        }
        public E_设备_资料()
        {
            InitializeComponent();


            //DataTable dt = SQLHelper.Query(sqlGetData).Tables[0];
            //DG_节点信息.DataSource = dt;
            CboBuildingInfo(cboBuilding);
            //CboCustomerInfo(cboICustomer);
            //ListNodeType();
            InitColumnInfo();
            iniDeviceType(cboDeviceType);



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

        private void CboCustomerInfo(ComboBox cb)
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

        private void cboAppDeviceTypeList(ComboBox cb, ComboBox bcb)
        {
            cb.DataSource = null;

            List<ListItem> lt = new List<ListItem>();

            lt.Add(new ListItem("-1", "ALL"));


            ListItem lt1 = (ListItem)bcb.SelectedItem;


            if (lt1.Key != "-1")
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
                    DataTable dt = SQLHelper.Query(" select * from Devices  where Nodeid = " + Ncb.SelectedValue.ToString()).Tables[0];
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

           


            //ListItem lt1 = (ListItem)cboBuilding.SelectedItem;
            //if (!(lt1 is null))
            //{



            //    if (lt1.Key != "-1")
            //    {

            //        DataTable dt = SQLHelper.Query(" select top 1 b.id from building a inner join customer b on a.customerid = b.id  where a.id=" + cboBuilding.SelectedValue.ToString()).Tables[0];
            //        cboICustomer.SelectedValue = dt.Rows[0][0].ToString();

            //    }
            //}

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

            ListItem ltdt = (ListItem)cboDeviceType.SelectedItem;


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
            if (ltdt.Key != "-1")
            {
                str = str + " and aa.typeid=" + ltdt.Key.ToString();
            }

            DataTable dt = SQLHelper.Query(str).Tables[0];
            DG_节点信息.DataSource = dt;

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }





        private void DG_节点信息_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            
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



        //    cboIArea.SelectedIndex = -1;
          
        //    //chkAPP.Checked = false; 
        //    btnUpdateArea.Visible = true;

        //    btnUpdateApp.Visible = true;
        //    //btnUpdateArea.Text = "新增";
        //}



        //private void btnAddUpdate_Click(object sender, EventArgs e)
        //{

        //    if (CheckDataArea())
        //    {

        //        //InsertData();
        //        UpateDataArea();


        //        MessageBox.Show("更新成功");
        //        btnQuery_Click(null, null);
        //    }
        
        //}

        private void cboNodes_SelectedIndexChanged(object sender, EventArgs e)
        {
            CboDeviceInfo(cboDevice, cboNodes);
        }

       

      

        //private void UpateDataArea()
        //{

        //    String Areaid = cboIArea.SelectedValue.ToString();
        //    String sql = "";
        //    for (int i = 0; i < DG_节点信息.RowCount; i++)
        //    {
        //        DataGridViewCheckBoxCell ck = (DataGridViewCheckBoxCell)DG_节点信息.Rows[i].Cells[0];

        //        if (Convert.ToBoolean(ck.Value))
        //        {
        //            string id = DG_节点信息.Rows[i].Cells[1].Value.ToString();
        //            sql = sql + "   UPDATE yuanyi.dbo.SHILIAN_DEVICE_LIST set areasid="+ Areaid + " where id="+id+" ;" ;
        //            //MessageBox.Show(dgInfo.Rows[i].Cells[1].Value.ToString());
        //        }
        //    }
        

        //    SQLHelper.ExecuteSql(sql);

        //}
        //private void UpateDataApp()
        //{
        //    String Appid = "";

        //    foreach (var item in lstApp.SelectedItems)
        //    {
        //        ListItem lt = (ListItem)item;
        //        Appid = Appid + lt.Key + ",";

        //    }
        //    if (Appid.Length>0)
        //    {
        //        Appid = Appid.Substring(0, Appid.Length - 1);
        //    }

        //    String sql = "";
        //    for (int i = 0; i < DG_节点信息.RowCount; i++)
        //    {
        //        DataGridViewCheckBoxCell ck = (DataGridViewCheckBoxCell)DG_节点信息.Rows[i].Cells[0];

        //        if (Convert.ToBoolean(ck.Value))
        //        {
        //            string id = DG_节点信息.Rows[i].Cells[1].Value.ToString();
        //            sql = sql + "   UPDATE yuanyi.dbo.SHILIAN_DEVICE_LIST set Appdevicetypeid='" + Appid + "' where id=" + id + " ;";
        //            //MessageBox.Show(dgInfo.Rows[i].Cells[1].Value.ToString());
        //        }
        //    }


        //    SQLHelper.ExecuteSql(sql);

        //}


     


       
        private void C_设备_Load(object sender, EventArgs e)
        {
           
        }

        private void cboIGateWay_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void cboIBuilding_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

 

        private void button4_Click(object sender, EventArgs e)
        {
            String sql = "";
            String fileName = DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xls";
            for (int i = 0; i < DG_节点信息.RowCount; i++)
            {
                DataGridViewCheckBoxCell ck = (DataGridViewCheckBoxCell)DG_节点信息.Rows[i].Cells[0];

                if (Convert.ToBoolean(ck.Value))
                {
                    string id = DG_节点信息.Rows[i].Cells[1].Value.ToString();
                    sql = sql +  id + ",";
                    //MessageBox.Show(dgInfo.Rows[i].Cells[1].Value.ToString());
                }
            }
            if (sql.Length>0)
            {
                sql = sql.Substring(0, sql.Length - 1);

                sql = "uspGetHisDataByDevice '" + dateTimePicker1.Value + "','"+ dateTimePicker2 .Value+ "','"+ sql + "'";

                DataTable dtQueryResult = SQLHelper.Query(sql).Tables[0];
                ExportDataToExcel(dtQueryResult, fileName);
            }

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
