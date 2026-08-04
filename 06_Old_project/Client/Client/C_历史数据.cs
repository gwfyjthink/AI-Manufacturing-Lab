using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

using System.IO;
using System.Data.SqlClient;
using System.Diagnostics;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;


namespace Client
{

    public partial class C_历史数据 : Form
    {

        private int byModbus = 1;// 1 是modbus  0 是No Modbus

        private string pdeviceid = "";
        private string pTypeid = "";
        private string pModelid = "";
        private DataTable dtDNModbus=null;
        private string Datasource = "";

        DataTable dtQueryResult;

        public C_历史数据()
        {
            InitializeComponent();


        }

        public C_历史数据(String deviceid)
        {
            InitializeComponent();

            pdeviceid = deviceid;
            String sql = "Select * from DEVICES where id = " + deviceid;
            DataTable dt = SQLHelper.Query(sql).Tables[0];


            pTypeid = dt.Rows[0]["TypeID"].ToString();

            pModelid = dt.Rows[0]["Modelid"].ToString();

            string sql2 = @"select DataSource,d.Name,a.code, a.modelid,a.Nodeid from devices a inner join nodes b on a.nodeid = b.id inner join [dbo].[Gateway] c on b.gatewayid = c.id

inner join [DeviceType] d on a.typeid=d.id
where a.id = " + deviceid;

            DataTable dt2 = SQLHelper.Query(sql2).Tables[0];

            Datasource = dt2.Rows[0]["DataSource"].ToString();
            //if (pTypeid ==0)
            //{
            //    chListBox.Items.Add("温度");

            //}
            //if (pTypeid == 1)
            //{
            //    chListBox.Items.Add("温度");
            //    chListBox.Items.Add("湿度");

            //}
            //if (pTypeid == 2)
            //{
            //    chListBox.Items.Add("压力");
            //}
            if (Datasource=="快鸽")
            {
                sql = "select * from [dbo].[DeviceModel_Mapping] where deviceTypeid = " + pTypeid + " and modelid=" + pModelid;
                dtDNModbus = SQLHelper.Query(sql).Tables[0];
                List<ListItem> lt = new List<ListItem>();



                if (dtDNModbus.Rows.Count > 0)
                {
                    byModbus = 1;

                    for (int i = 0; i < dtDNModbus.Rows.Count; i++)
                    {
                        chListBox.Items.Add(dtDNModbus.Rows[i]["ValueName"].ToString());//  lt.Add(new ListItem(dtDNModbus.Rows[i]["id"].ToString(), dtDNModbus.Rows[i]["FormworksRemark"].ToString()));
                    }

                }
                else
                {
                    if (pTypeid =="0")
                    {//温度
                        chListBox.Items.Add("温度");
                    }
                    if (pTypeid == "1")
                    {//温湿度
                        chListBox.Items.Add("温度");
                        chListBox.Items.Add("湿度");
                    }
                    if (pTypeid == "2")
                    {//压力
                        chListBox.Items.Add("压力");
                    }
                    if (pTypeid == "3")
                    {//压力
                        chListBox.Items.Add("电流");
                        chListBox.Items.Add("功率");
                    }
                    //sql = "Select * from DeviceType_NOModbus where deviceTypeid = " + dt.Rows[0]["TypeID"].ToString();
                    //dtDNModbus = SQLHelper.Query(sql).Tables[0];
                    //for (int i = 0; i < dtDNModbus.Rows.Count; i++)
                    //{
                    //    chListBox.Items.Add(dtDNModbus.Rows[i]["Name"].ToString());// lt.Add(new ListItem(dtDNModbus.Rows[i]["id"].ToString(), dtDNModbus.Rows[i]["Name"].ToString()));
                    //}
                    byModbus = 0;
                }
            }
           

            //cboItem.DataSource = lt;
            //cboItem.DisplayMember = "Value";
            //cboItem.ValueMember = "Key";
            //cboItem.SelectedIndex = 0;

        }


        private void Init_Chart()
        {
            //#region chart1  
            //chart1.Series[0].IsValueShownAsLabel = true;//让点集0在图像上显示数值
            //chart1.Series[0].SmartLabelStyle.Enabled = true;
            //chart1.Series[0].XValueType = ChartValueType.DateTime;//坐标轴type改为时间
            //chart1.Series[0].ChartType= SeriesChartType.Spline;

            //chart1.Series[0].IsValueShownAsLabel = false;
            ////chart1.Series[0].MarkerColor = Color.Yellow;
            //chart1.Series[0].MarkerStyle = MarkerStyle.Star4;
            //////去掉滚动条的按钮
            ////chart1.ChartAreas[0].AxisX.ScrollBar.ButtonStyle = ScrollBarButtonStyles.None;
            ////chart1.ChartAreas[0].AxisX.ScrollBar.IsPositionedInside = false;
            ////chart1.ChartAreas[0].AxisX.ScrollBar.Size = 20;
            ////chart1.ChartAreas[0].AxisX.ScaleView.MinSizeType = DateTimeIntervalType.Minutes;
            ////chart1.ChartAreas[0].AxisX.ScaleView.SizeType = DateTimeIntervalType.Minutes;
            ////chart1.ChartAreas[0].AxisX.ScaleView.Size = 60;
            ////chart1.ChartAreas[0].AxisX.ScaleView.MinSize = 60;
            ////chart1.ChartAreas[0].AxisX.ScaleView.SmallScrollMinSize = 2;
            ////chart1.ChartAreas[0].AxisX.ScaleView.SmallScrollMinSizeType = DateTimeIntervalType.Minutes;

            ////这个interval可以用来修改显示间隔

            //chart1.ChartAreas[0].AxisX.LabelStyle.Format = "HH:mm:ss";         //毫秒格式： hh:mm:ss.fff ，后面几个f则保留几位毫秒小数，此时要注意轴的最大值和最小值不要差太大
            //chart1.ChartAreas[0].AxisX.LabelStyle.IntervalType = DateTimeIntervalType.Minutes;
            //chart1.ChartAreas[0].AxisX.LabelStyle.Interval = 60;               //坐标值间隔200 ms
            //chart1.ChartAreas[0].AxisX.LabelStyle.IsEndLabelVisible = false;   //防止X轴坐标跳跃
            //chart1.ChartAreas[0].AxisX.MajorGrid.IntervalType = DateTimeIntervalType.Minutes;
            //chart1.ChartAreas[0].AxisX.MajorGrid.Interval = 60;

            //chart1.ChartAreas[0].AxisX.Interval = DateTime.Parse("00:00:01").Second;
            //chart1.ChartAreas[0].AxisX.TitleAlignment = StringAlignment.Near;
            //chart1.ChartAreas[0].AxisX.MajorGrid.Enabled = true;
            //chart1.ChartAreas[0].AxisX.MajorGrid.LineWidth = 1;
            //chart1.ChartAreas[0].AxisX.MajorGrid.LineColor = Color.LightGray;
            ////显示格式为时:分:秒
            //chart1.ChartAreas[0].AxisX.LabelStyle.Format = "HH:mm:ss";
            //chart1.ChartAreas[0].AxisY.IntervalAutoMode = IntervalAutoMode.VariableCount;
            //chart1.ChartAreas[0].AxisY.MajorGrid.LineColor = Color.LightGray;
            //#endregion

            //设置滚动轴
            chart1.ChartAreas[0].AxisX.ScrollBar.ButtonStyle = ScrollBarButtonStyles.All;//滚动轴上的按钮全显示
            chart1.ChartAreas[0].AxisX.ScrollBar.IsPositionedInside = true;//滚动轴显示位置，x轴下面还是图外面
            chart1.ChartAreas[0].AxisX.ScrollBar.Size = 20;
            //设置显示区域类型为秒
            chart1.ChartAreas[0].AxisX.ScaleView.MinSizeType = DateTimeIntervalType.Minutes;
            chart1.ChartAreas[0].AxisX.ScaleView.SizeType = DateTimeIntervalType.Minutes;
            chart1.ChartAreas[0].AxisX.ScaleView.SmallScrollMinSizeType = DateTimeIntervalType.Minutes;
            chart1.ChartAreas[0].AxisX.IntervalType = DateTimeIntervalType.Minutes;

            chart1.ChartAreas[0].AxisX.ScaleView.Size = 20;
            chart1.ChartAreas[0].AxisX.ScaleView.MinSize = 15;
            chart1.ChartAreas[0].AxisX.ScaleView.SmallScrollMinSize = 1;
            chart1.ChartAreas[0].AxisX.Interval = 5;//这个interval可以用来修改显示间隔，因为上面设置单位为秒，这里间隔为0.5秒
            chart1.ChartAreas[0].AxisX.ScaleView.Size = 25;//设置显示区域x轴的长度，5s
            chart1.ChartAreas[0].AxisX.TitleAlignment = StringAlignment.Near;
            chart1.ChartAreas[0].AxisX.MajorGrid.Enabled = true;
            chart1.ChartAreas[0].AxisX.MajorGrid.LineWidth = 1;
            chart1.ChartAreas[0].AxisX.MajorGrid.LineColor = Color.LightGray;

            chart1.ChartAreas[0].AxisX.LabelStyle.Format = "MM-dd HH:mm"; //x轴时间显示格式为时:分:秒
            chart1.ChartAreas[0].AxisY.IntervalAutoMode = IntervalAutoMode.VariableCount;
            chart1.ChartAreas[0].AxisY.MajorGrid.LineColor = Color.LightGray;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            //让滚动条滚动到最新位置
            //this.chart1.ChartAreas[0].AxisX.ScaleView.Scroll(ScrollType.Last);
            //string now = DateTime.Now.ToLongTimeString();
            ////转换time的格式用于输出
            //DateTime time = DateTime.Parse(now);
            ////在点集0(serials[0])中加入新的点XY
            ////TIP:如果你使用数组存放要绘制的点,每次绘图从上一次绘制结束的位置开始即可
            ////不需要每次画图都从第一个点开始绘制
            ////this.chart1.Series[0].Points.AddXY(time, DateTime.Now.Second);
        }

        
        private void C_历史数据_Load(object sender, EventArgs e)
        {

            dtpEnd.Value=DateTime.Now;

            dtpBegin.Value=DateTime.Now.AddHours(-24);
        }


        private void button1_Click(object sender, EventArgs e)
        {

            
            Init_Chart();//初始化chart组件有关属性
            //timer1.Interval = 1000;//timer1用来更新图像,每秒增加一个点
            //timer1.Start();//窗口初始化完成即开始绘制

            DataTable dt = SQLHelper.Query("select * from YuanYi.[dbo].[SHILIAN_CAL_0_WENDU] where deviceId='2753536' and cdt>=dateadd(hour,-24,getdate()) order by cdt ").Tables[0];



            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DateTime time = DateTime.Parse(dt.Rows[i]["cdt"].ToString());
                this.chart1.Series[0].Points.AddXY(time, double.Parse(dt.Rows[i]["temperature"].ToString()).ToString("0.0"));
            }
        }

        private void chart1_MouseMove(object sender, MouseEventArgs e)
        {
        }

        private void chart1_GetToolTipText(object sender, ToolTipEventArgs e)
        {
            if (e.HitTestResult.ChartElementType == ChartElementType.DataPoint)
            {
                int i = e.HitTestResult.PointIndex;
                DataPoint dp = e.HitTestResult.Series.Points[i];
                DateTime dt = DateTime.FromOADate(dp.XValue);//将double的xvalue转换为datetime形式

                //分别显示x轴和y轴的数值，其中{1:F2},表示显示的是float类型，精确到小数点后2位。  
                e.Text = string.Format("时间:{0};数值:{1:F2} ", dt, dp.YValues[0]);
            }  
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            dtQueryResult = SQLHelper.Query("exec uspGetHistoryDataChart '" + pdeviceid+"','"+dtpBegin.Value.ToString()+"','"+dtpEnd.Value.ToString()+"','"+pTypeid+"','"+byModbus.ToString()+"'").Tables[0];

            DataTable dt2 = dtQueryResult.Copy();

            Dictionary<string, string> ShowItems = new Dictionary<string, string>();
            for (int i = 0; i < chListBox.Items.Count; i++)
            {
                if (chListBox.GetItemChecked(i))
                {
                    if (byModbus == 1)
                    {

                        var drs = dtDNModbus.Select("ValueName ='" + chListBox.Items[i].ToString() + "'");
                        ShowItems.Add(drs[0]["ValueName"].ToString(), drs[0]["Unit"].ToString());
                    }
                    else
                    {
                        ;
                        ShowItems.Add(chListBox.Items[i].ToString(), "");
                    }

                }

            }
         
            String strWhere="";


            if (int.Parse(pTypeid) > 2)
            {


                foreach (var item in ShowItems)
                {
                    if (strWhere.Length == 0)
                    {
                        strWhere = strWhere + "  name <>'" + item.Key + "'";
                    }
                    else
                    {
                        strWhere = strWhere + " and name <>'" + item.Key + "'";
                    }

                }
                DataRow[] dr = dtQueryResult.Select(strWhere);

                foreach (DataRow row in dr)
                {
                    dtQueryResult.Rows.Remove(row);
                };
            }
            dataGridView1.DataSource = dtQueryResult;
        }

        private void btnchart_Click(object sender, EventArgs e)
        {

            try
            {
                Init_Chart();


            Dictionary<string, string> ShowItems = new Dictionary<string, string>();
            for (int i = 0; i < chListBox.Items.Count; i++)
            {
                if (chListBox.GetItemChecked(i))
                {
                    if (byModbus == 1)
                    {

                        var drs = dtDNModbus.Select("ValueName ='" + chListBox.Items[i].ToString() + "'");
                        ShowItems.Add(drs[0]["ValueName"].ToString(), drs[0]["Unit"].ToString());
                    }
                    else
                    {;
                        ShowItems.Add(chListBox.Items[i].ToString(), "");
                    }
                    
                }

            }

            if (ShowItems.Count==0)
            {
                MessageBox.Show("请选择一个项目");
                return;
            }

            chart1.Series.Clear();

            

            DataTable dt = SQLHelper.Query("exec uspGetHistoryDataChart '" + pdeviceid + "','" + dtpBegin.Value.ToString() + "','" + dtpEnd.Value.ToString() + "','" + pTypeid + "','" + byModbus.ToString() + "'").Tables[0];

            //string[] items = cboItem.Text.ToString().Split(',');
            string columnName = "";
            foreach (var item in ShowItems)
            {
                Series series = new Series();
                series.IsValueShownAsLabel = true;//让点集0在图像上显示数值
                series.SmartLabelStyle.Enabled = true;
                series.XValueType = ChartValueType.DateTime;//坐标轴type改为时间
                series.ChartType = SeriesChartType.Spline;
                series.IsValueShownAsLabel = false;
                series.MarkerStyle = MarkerStyle.Star4;
                series.Name = item.Key;
                    if (Datasource == "快鸽")
                    {
                        if (byModbus == 1)
                        {
                            //for (int i = 0; i < dtDNModbus.Rows.Count; i++)
                            //{
                            //    if (dtDNModbus.Rows[i]["FormworksRemark"].ToString()== item)
                            //    {
                            //        columnName = dtDNModbus.Rows[i]["ColumnName"].ToString();
                            //    }
                            //}
                            columnName = item.Key;
                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                if (dt.Rows[i]["Name"].ToString() == item.Key)
                                {

                                    DateTime time = DateTime.Parse(dt.Rows[i]["CreateDate"].ToString());
                                    series.Points.AddXY(time, dt.Rows[i]["Value"].ToString().Replace(item.Value, ""));
                                }
                            }
                        }
                        else
                        {
                            if (pTypeid=="0")
                            {
                                for (int i = 0; i < dt.Rows.Count; i++)
                                {
                                    DateTime time = DateTime.Parse(dt.Rows[i]["CreateDate"].ToString());
                                    series.Points.AddXY(time, double.Parse(dt.Rows[i]["temperature"].ToString()).ToString("0.##"));
                                }
                            }
                            if (pTypeid == "1")
                            {
                                for (int i = 0; i < dt.Rows.Count; i++)
                                {
                                    DateTime time = DateTime.Parse(dt.Rows[i]["CreateDate"].ToString());

                                    if (item.Key == "温度")
                                    {
                                        series.Points.AddXY(time, double.Parse(dt.Rows[i]["temperature"].ToString()).ToString("0.##"));

                                    }
                                    else
                                    {
                                        series.Points.AddXY(time, double.Parse(dt.Rows[i]["humiture"].ToString()).ToString("0.##"));
                                    }
                                }
                            }
                            if (pTypeid == "2")
                            {
                                for (int i = 0; i < dt.Rows.Count; i++)
                                {
                                    DateTime time = DateTime.Parse(dt.Rows[i]["CreateDate"].ToString());
                                    series.Points.AddXY(time, double.Parse(dt.Rows[i]["pressure"].ToString()).ToString("0.##"));
                                }
                            }
                            if (pTypeid == "3")
                            {
                                for (int i = 0; i < dt.Rows.Count; i++)
                                {
                                    if (dt.Rows[i]["Name"].ToString() == item.Key)
                                    {
                                        DateTime time = DateTime.Parse(dt.Rows[i]["CreateDate"].ToString());
                                        if (item.Key == "电流")
                                        {

                                            series.Points.AddXY(time, dt.Rows[i]["Value"].ToString().Replace("A", ""));
                                        }
                                        else
                                        {
                                            series.Points.AddXY(time, dt.Rows[i]["Value"].ToString().Replace("KW", ""));
                                        }
                                    }
                                }
                            }
                        }
                        ////else
                        ////{
                        ////    for (int i = 0; i < dtDNModbus.Rows.Count; i++)
                        ////    {
                        ////        if (dtDNModbus.Rows[i]["Name"].ToString() == item.Key)
                        ////        {
                        ////            columnName = dtDNModbus.Rows[i]["ColumnName"].ToString();
                        ////        }
                        ////    }
                        ////    for (int i = 0; i < dt.Rows.Count; i++)
                        ////    {
                        ////        //if (dt.Rows[i]["Name"].ToString() == item.Key)
                        ////        {
                        ////            DateTime time = DateTime.Parse(dt.Rows[i]["cdt"].ToString());
                        ////            series.Points.AddXY(time, double.Parse(dt.Rows[i][columnName].ToString()).ToString("0.##"));
                        ////        }
                        ////    }
                        ////}
                    }

               

                chart1.Series.Add(series);
            }



                //chart1.ChartAreas[0].AxisX.LabelStyle.Format = "HH:mm:ss";         //毫秒格式： hh:mm:ss.fff ，后面几个f则保留几位毫秒小数，此时要注意轴的最大值和最小值不要差太大
                //chart1.ChartAreas[0].AxisX.LabelStyle.IntervalType = DateTimeIntervalType.Minutes;
                //chart1.ChartAreas[0].AxisX.LabelStyle.Interval = 60;               //坐标值间隔200 ms
                //chart1.ChartAreas[0].AxisX.LabelStyle.IsEndLabelVisible = false;   //防止X轴坐标跳跃
                //chart1.ChartAreas[0].AxisX.MajorGrid.IntervalType = DateTimeIntervalType.Minutes;
                //chart1.ChartAreas[0].AxisX.MajorGrid.Interval = 60;

                //chart1.ChartAreas[0].Area3DStyle.Enable3D = false;
                //chart1.ChartAreas[0].Area3DStyle.LightStyle = LightStyle.Realistic;
                //chart1.ChartAreas[0].BackColor = System.Drawing.Color.FromArgb(((System.Byte)(64)), ((System.Byte)(165)), ((System.Byte)(191)), ((System.Byte)(228)));
                //chart1.ChartAreas[0].CursorX.AutoScroll = true;
                //chart1.ChartAreas[0].AxisX.ScrollBar.Enabled = true;
                //chart1.ChartAreas[0].CursorX.IsUserEnabled = true;
                //chart1.ChartAreas[0].CursorX.IsUserSelectionEnabled = true;
                //chart1.ChartAreas[0].AxisX.ScaleView.Zoomable = true;
                //chart1.ChartAreas[0].AxisX.ScaleView.Position = 1;
                //chart1.ChartAreas[0].AxisX.ScaleView.Size = 10;
                //chart1.ChartAreas[0].AxisX.ScrollBar.ButtonColor = System.Drawing.Color.Silver;
                //chart1.ChartAreas[0].AxisX.ScrollBar.LineColor = System.Drawing.Color.Black;

            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            String fileName = DateTime.Now.ToString("yyyyMMddHHmmssffff") + ".xls";

            if (dtQueryResult is  null )
            {
                dtQueryResult = SQLHelper.Query("exec uspGetHistoryDataChart '" + pdeviceid + "','" + dtpBegin.Value.ToString() + "','" + dtpEnd.Value.ToString() + "','" + pTypeid + "','" + byModbus.ToString() + "'").Tables[0];
                ExportDataToExcel(dtQueryResult, fileName);
                
            }
            else
            {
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
