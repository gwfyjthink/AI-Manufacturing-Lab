using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration.Install;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ServiceManageForm
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }


        string serviceFilePath = Application.StartupPath + "\\DealDataForKuaigeService.exe";
        string serviceName = "DealDataForKuaigeService";
        //事件：安装服务
        private void btn_install_Click(object sender, EventArgs e)
        {
            serviceFilePath = rtb_app.Text;
            serviceName = tb_service.Text;
            try
            {
                if (this.IsServiceExisted(serviceName))
                    this.UninstallService(serviceFilePath);
                this.InstallService(serviceFilePath);
                MessageBox.Show("服务安装成功！");
            }
            catch (Exception ex)
            {
                MessageBox.Show("请先关闭服务管理窗口，然后重新删除、安装服务项！", ex.Message);
            }
        }

        //事件：启动服务
        private void btn_start_Click(object sender, EventArgs e)
        {
            serviceName = tb_service.Text;
            if (this.IsServiceExisted(serviceName))
            {
                this.ServiceStart(serviceName);
                MessageBox.Show("服务启动成功！");
            }
        }

        //事件：停止服务
        private void btn_stop_Click(object sender, EventArgs e)
        {
            serviceName = tb_service.Text;
            if (this.IsServiceExisted(serviceName))
            {
                this.ServiceStop(serviceName);
                MessageBox.Show("服务停止成功！");
            }
        }

        //事件：卸载服务
        private void btn_uninstall_Click(object sender, EventArgs e)
        {
            serviceFilePath = rtb_app.Text;
            serviceName = tb_service.Text;
            if (this.IsServiceExisted(serviceName))
            {
                try
                {
                    this.ServiceStop(serviceName);
                    this.UninstallService(serviceFilePath);
                    MessageBox.Show("服务卸载成功！");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("请先关闭服务管理窗口，然后重新删除、安装服务项！", ex.Message);
                }
            }
        }

        //判断服务是否存在
        private bool IsServiceExisted(string serviceName)
        {
            ServiceController[] services = ServiceController.GetServices();
            foreach (ServiceController sc in services)
            {
                if (sc.ServiceName.ToLower() == serviceName.ToLower())
                {
                    return true;
                }
            }
            return false;
        }

        //安装服务
        private void InstallService(string serviceFilePath)
        {
            using (AssemblyInstaller installer = new AssemblyInstaller())
            {
                installer.UseNewContext = true;
                installer.Path = serviceFilePath;
                IDictionary savedState = new Hashtable();
                installer.Install(savedState);
                installer.Commit(savedState);
            }
        }

        //卸载服务
        private void UninstallService(string serviceFilePath)
        {
            using (AssemblyInstaller installer = new AssemblyInstaller())
            {
                installer.UseNewContext = true;
                installer.Path = serviceFilePath;
                IDictionary savedState = new Hashtable();
                installer.Uninstall(savedState);
            }
        }
        //启动服务
        private void ServiceStart(string serviceName)
        {
            using (ServiceController control = new ServiceController(serviceName))
            {
                if (control.Status == ServiceControllerStatus.Stopped)
                {
                    control.Start();
                }
            }
        }

        //停止服务
        private void ServiceStop(string serviceName)
        {
            using (ServiceController control = new ServiceController(serviceName))
            {
                if (control.Status == ServiceControllerStatus.Running)
                {
                    control.Stop();
                }
            }
        }

      

        private void l_install_LinkClicked(object sender, System.Windows.Forms.LinkLabelLinkClickedEventArgs e)
        {

            string app = Application.StartupPath + "\\instsrv.exe";

            Process.Start(app, tb_service.Text + " " + rtb_app.Text);
        }

        private void ll_uninstall_LinkClicked(object sender, System.Windows.Forms.LinkLabelLinkClickedEventArgs e)
        {
            string app = Application.StartupPath + "\\instsrv.exe";
            Process.Start(app, tb_service.Text + " REMOVE");
        }

        private void Form1_Load_1(object sender, EventArgs e)
        {
            rtb_app.Text = Application.StartupPath + "\\DealDataForKuaigeService.exe";
            tb_service.Text = "DealDataForKuaigeService";
        }
    }
}
