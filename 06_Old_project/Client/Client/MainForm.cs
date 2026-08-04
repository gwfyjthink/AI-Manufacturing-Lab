using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Client
{
    public partial class MainForm : Form
    {

        Form c_节点 = new C_节点();
        Form c_网关 = new C_网关();
        Form c_设备品牌 = new C_设备品牌();
        Form c_设备品牌2 = new C_设备品牌_V2();
        Form c_设备品牌_显示 = new C_设备品牌_显示();
        Form c_设备 = new C_设备();

        Form c_区域 = new C_区域();

        Form e_设备_数据 = new E_设备_数据();

        Form c_APP显示条 = new C_APP显示条();

        Form c_App区域和设备 = new C_App区域和设备();

        Form c_APP_设备显示 = new C_APP_设备显示();

        Form e_设备_资料 = new E_设备_资料();

        public MainForm()
        {
            InitializeComponent();

            WebAPIHelp.GetFunction("/api/ESC/GetEnergyType");
        }

        private void 节点ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_节点.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_节点.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_节点);  // 添加到 Panel中
            c_节点.Show();     // 显

        }

        private void MainForm_SizeChanged(object sender, EventArgs e)
        {
            panel1.Location = new Point(10, 40);
            panel1.Width = this.Width - 20;

            panel1.Height = this.Height - 50;

        }

        private void 网关ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_网关.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_网关.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_网关);  // 添加到 Panel中
            c_网关.Show();     // 显
        }

        private void 设备品牌ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_设备品牌.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_设备品牌.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_设备品牌);  // 添加到 Panel中
            c_设备品牌.Show();     // 显
        }

        private void 设备ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_设备.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_设备.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_设备);  // 添加到 Panel中
            c_设备.Show();     // 显
        }

        private void 处理资料ToolStripMenuItem_Click(object sender, EventArgs e)
        {
          
        }

        private void 设备品牌读取控制ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_设备品牌2.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_设备品牌2.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_设备品牌2);  // 添加到 Panel中
            c_设备品牌2.Show();     // 显
        }

        private void 设备品牌显示ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_设备品牌_显示.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_设备品牌_显示.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_设备品牌_显示);  // 添加到 Panel中
            c_设备品牌_显示.Show();     // 显
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

            this.Text = this.Text+" " + Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

        private void 处理资料ToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Form fm = new C_资料处理();
            fm.StartPosition = FormStartPosition.CenterScreen;
            fm.ShowDialog();
        }

        private void 资料下载ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            e_设备_数据.FormBorderStyle = FormBorderStyle.None; // 无边框
            e_设备_数据.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(e_设备_数据);  // 添加到 Panel中
            e_设备_数据.Show();     // 显
        }

        private void app区域ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_区域.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_区域.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_区域);  // 添加到 Panel中
            c_区域.Show();     // 显
        }

        private void app标签显示ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_APP显示条.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_APP显示条.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_APP显示条);  // 添加到 Panel中
            c_APP显示条.Show();     // 显
        }

        private void app标签区域ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_App区域和设备.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_App区域和设备.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_App区域和设备);  // 添加到 Panel中
            c_App区域和设备.Show();     // 显
        }

        private void aPP设备显示ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            c_APP_设备显示.FormBorderStyle = FormBorderStyle.None; // 无边框
            c_APP_设备显示.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(c_APP_设备显示);  // 添加到 Panel中
            c_APP_设备显示.Show();     //
        }

        private void 资料处理ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            e_设备_资料.FormBorderStyle = FormBorderStyle.None; // 无边框
            e_设备_资料.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(e_设备_资料);  // 添加到 Panel中
            e_设备_资料.Show();     //
        }
    }
}
