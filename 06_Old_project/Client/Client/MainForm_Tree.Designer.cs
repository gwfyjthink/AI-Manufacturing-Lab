
namespace Client
{
    partial class MainForm_Tree
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.TreeNode treeNode1 = new System.Windows.Forms.TreeNode("网关");
            System.Windows.Forms.TreeNode treeNode2 = new System.Windows.Forms.TreeNode("节点");
            System.Windows.Forms.TreeNode treeNode3 = new System.Windows.Forms.TreeNode("设备");
            System.Windows.Forms.TreeNode treeNode4 = new System.Windows.Forms.TreeNode("配置", new System.Windows.Forms.TreeNode[] {
            treeNode1,
            treeNode2,
            treeNode3});
            System.Windows.Forms.TreeNode treeNode5 = new System.Windows.Forms.TreeNode("设备品牌_读取控制");
            System.Windows.Forms.TreeNode treeNode6 = new System.Windows.Forms.TreeNode("设备品牌_显示");
            System.Windows.Forms.TreeNode treeNode7 = new System.Windows.Forms.TreeNode("设置", new System.Windows.Forms.TreeNode[] {
            treeNode5,
            treeNode6});
            System.Windows.Forms.TreeNode treeNode8 = new System.Windows.Forms.TreeNode("1 APP 标签");
            System.Windows.Forms.TreeNode treeNode9 = new System.Windows.Forms.TreeNode("2 APP 区域");
            System.Windows.Forms.TreeNode treeNode10 = new System.Windows.Forms.TreeNode("3 APP 标签区域");
            System.Windows.Forms.TreeNode treeNode11 = new System.Windows.Forms.TreeNode("4 APP 设备显示");
            System.Windows.Forms.TreeNode treeNode12 = new System.Windows.Forms.TreeNode("APP_设置", new System.Windows.Forms.TreeNode[] {
            treeNode8,
            treeNode9,
            treeNode10,
            treeNode11});
            System.Windows.Forms.TreeNode treeNode13 = new System.Windows.Forms.TreeNode("数据资料拉取");
            System.Windows.Forms.TreeNode treeNode14 = new System.Windows.Forms.TreeNode("资料拉去电量");
            System.Windows.Forms.TreeNode treeNode15 = new System.Windows.Forms.TreeNode("其他", new System.Windows.Forms.TreeNode[] {
            treeNode13,
            treeNode14});
            System.Windows.Forms.TreeNode treeNode16 = new System.Windows.Forms.TreeNode(".", new System.Windows.Forms.TreeNode[] {
            treeNode4,
            treeNode7,
            treeNode12,
            treeNode15});
            this.treeView1 = new System.Windows.Forms.TreeView();
            this.panel1 = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // treeView1
            // 
            this.treeView1.Location = new System.Drawing.Point(0, 1);
            this.treeView1.Name = "treeView1";
            treeNode1.Name = "Gateway";
            treeNode1.Text = "网关";
            treeNode2.Name = "Node";
            treeNode2.Text = "节点";
            treeNode3.Name = "Device";
            treeNode3.Text = "设备";
            treeNode4.Name = "Config";
            treeNode4.Text = "配置";
            treeNode5.Name = "Device_Reading";
            treeNode5.Text = "设备品牌_读取控制";
            treeNode6.Name = "Device_Show";
            treeNode6.Text = "设备品牌_显示";
            treeNode7.Name = "Setting";
            treeNode7.Text = "设置";
            treeNode8.Name = "APP_Config_Tab";
            treeNode8.Text = "1 APP 标签";
            treeNode9.Name = "APP_Config_Area";
            treeNode9.Text = "2 APP 区域";
            treeNode10.Name = "APP_Config_Tab_Area";
            treeNode10.Text = "3 APP 标签区域";
            treeNode11.Name = "APP_Config_DeviceShow";
            treeNode11.Text = "4 APP 设备显示";
            treeNode12.Name = "APP_Config";
            treeNode12.Text = "APP_设置";
            treeNode13.Name = "Other_GetData";
            treeNode13.Text = "数据资料拉取";
            treeNode14.Name = "Other_Power";
            treeNode14.Text = "资料拉去电量";
            treeNode15.Name = "Other";
            treeNode15.Text = "其他";
            treeNode16.Name = ".";
            treeNode16.Text = ".";
            this.treeView1.Nodes.AddRange(new System.Windows.Forms.TreeNode[] {
            treeNode16});
            this.treeView1.Size = new System.Drawing.Size(157, 636);
            this.treeView1.TabIndex = 0;
            this.treeView1.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.treeView1_AfterSelect);
            this.treeView1.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.treeView1_NodeMouseClick);
            // 
            // panel1
            // 
            this.panel1.AutoScroll = true;
            this.panel1.Location = new System.Drawing.Point(163, 57);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1200, 580);
            this.panel1.TabIndex = 2;
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("宋体", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblTitle.Location = new System.Drawing.Point(164, 13);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(82, 24);
            this.lblTitle.TabIndex = 3;
            this.lblTitle.Text = "label1";
            // 
            // MainForm_Tree
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1340, 649);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.treeView1);
            this.Name = "MainForm_Tree";
            this.Text = "主界面";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load += new System.EventHandler(this.MainForm_Tree_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TreeView treeView1;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label lblTitle;
    }
}