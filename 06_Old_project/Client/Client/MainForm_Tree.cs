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
    public partial class MainForm_Tree : Form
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

        Form e_设备_数据_电量 = new E_设备_数据_电量();


        public MainForm_Tree()
        {
            InitializeComponent();
        }

        private void MainForm_Tree_Load(object sender, EventArgs e)
        {
            treeView1.ExpandAll();
        }

        private void treeView1_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)  //单击鼠标左键才响应
            {
                if (e.Node.Name== "Gateway")
                {
                    ShowForm(c_网关, "进行配置网关");
                    return;
                }
                if (e.Node.Name == "Node")
                {
                    ShowForm(c_节点, "进行配置节点");
                    return;
                }
                if (e.Node.Name == "Device")
                {
                    ShowForm(c_设备, "进行配置设备");
                    return;
                }

                if (e.Node.Name == "Device_Reading")
                {
                    ShowForm(c_设备品牌2, "进行设置——设备品牌_读取控制");
                    return;
                }
                if (e.Node.Name == "Device_Show")
                {
                    ShowForm(c_设备品牌_显示, "进行设置——设备品牌_显示");
                    return;
                }

                if (e.Node.Name == "APP_Config_Tab")
                {
                    ShowForm(c_APP显示条, "进行APP配置——1 APP 标签"); 
                    return;
                }

                if (e.Node.Name == "APP_Config_Area")
                {
                    ShowForm(c_区域, "进行APP配置——2 APP 区域");
                    return;
                }

                if (e.Node.Name == "APP_Config_Tab_Area")
                {
                    ShowForm(c_App区域和设备, "进行APP配置——3 APP 标签区域");
                    return;
                }
                if (e.Node.Name == "APP_Config_DeviceShow")
                {
                    ShowForm(c_APP_设备显示, "进行APP配置——4 APP 设备显示");
                    return;
                }

                if (e.Node.Name == "Other_GetData")
                {
                    ShowForm(e_设备_资料, "Other——资料拉取");
                    return;
                }//Other_Power
                if (e.Node.Name == "Other_Power")
                {
                    ShowForm(e_设备_数据_电量, "Other——数据_电量");
                    return;
                }//Other_Power
            }
        }
        private void ShowForm( Form form,String Message )
        {
            lblTitle.Text = Message;
            panel1.Controls.Clear();
            form.FormBorderStyle = FormBorderStyle.None; // 无边框
            form.TopLevel = false; // 不是最顶层窗体
            panel1.Controls.Add(form);  // 添加到 Panel中
            form.Show();     // 显
        }

        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {

        }
    }
}
