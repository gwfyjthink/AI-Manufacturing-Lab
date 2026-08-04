
namespace Client
{
    partial class C_APP_设备显示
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
            this.DG_节点信息 = new System.Windows.Forms.DataGridView();
            this.btnQuery = new System.Windows.Forms.Button();
            this.cboBuilding = new System.Windows.Forms.ComboBox();
            this.cboGateWay = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.cboNodes = new System.Windows.Forms.ComboBox();
            this.btnClear = new System.Windows.Forms.Button();
            this.btnUpdateArea = new System.Windows.Forms.Button();
            this.label57 = new System.Windows.Forms.Label();
            this.cboDevice = new System.Windows.Forms.ComboBox();
            this.label12 = new System.Windows.Forms.Label();
            this.lstApp = new System.Windows.Forms.ListBox();
            this.cboIArea = new System.Windows.Forms.ComboBox();
            this.cboICustomer = new System.Windows.Forms.ComboBox();
            this.label6 = new System.Windows.Forms.Label();
            this.label9 = new System.Windows.Forms.Label();
            this.btnUpdateApp = new System.Windows.Forms.Button();
            this.label4 = new System.Windows.Forms.Label();
            this.cboDeviceType = new System.Windows.Forms.ComboBox();
            ((System.ComponentModel.ISupportInitialize)(this.DG_节点信息)).BeginInit();
            this.SuspendLayout();
            // 
            // DG_节点信息
            // 
            this.DG_节点信息.AllowUserToAddRows = false;
            this.DG_节点信息.AllowUserToDeleteRows = false;
            this.DG_节点信息.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.DG_节点信息.Location = new System.Drawing.Point(12, 103);
            this.DG_节点信息.Name = "DG_节点信息";
            this.DG_节点信息.RowHeadersWidth = 51;
            this.DG_节点信息.RowTemplate.Height = 23;
            this.DG_节点信息.Size = new System.Drawing.Size(899, 290);
            this.DG_节点信息.TabIndex = 0;
            this.DG_节点信息.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DG_节点信息_CellClick);
            this.DG_节点信息.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DG_节点信息_CellContentClick);
            // 
            // btnQuery
            // 
            this.btnQuery.Location = new System.Drawing.Point(787, 13);
            this.btnQuery.Name = "btnQuery";
            this.btnQuery.Size = new System.Drawing.Size(75, 23);
            this.btnQuery.TabIndex = 1;
            this.btnQuery.Text = "查询";
            this.btnQuery.UseVisualStyleBackColor = true;
            this.btnQuery.Click += new System.EventHandler(this.btnQuery_Click);
            // 
            // cboBuilding
            // 
            this.cboBuilding.FormattingEnabled = true;
            this.cboBuilding.Location = new System.Drawing.Point(70, 13);
            this.cboBuilding.Name = "cboBuilding";
            this.cboBuilding.Size = new System.Drawing.Size(223, 20);
            this.cboBuilding.TabIndex = 2;
            this.cboBuilding.SelectedIndexChanged += new System.EventHandler(this.cboBuilding_SelectedIndexChanged);
            // 
            // cboGateWay
            // 
            this.cboGateWay.FormattingEnabled = true;
            this.cboGateWay.Location = new System.Drawing.Point(343, 13);
            this.cboGateWay.Name = "cboGateWay";
            this.cboGateWay.Size = new System.Drawing.Size(240, 20);
            this.cboGateWay.TabIndex = 3;
            this.cboGateWay.SelectedIndexChanged += new System.EventHandler(this.cboGateWay_SelectedIndexChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(35, 13);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(29, 12);
            this.label1.TabIndex = 4;
            this.label1.Text = "楼宇";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(299, 13);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(29, 12);
            this.label2.TabIndex = 5;
            this.label2.Text = "网关";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(35, 65);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(29, 12);
            this.label3.TabIndex = 7;
            this.label3.Text = "节点";
            // 
            // cboNodes
            // 
            this.cboNodes.FormattingEnabled = true;
            this.cboNodes.Location = new System.Drawing.Point(70, 66);
            this.cboNodes.Name = "cboNodes";
            this.cboNodes.Size = new System.Drawing.Size(223, 20);
            this.cboNodes.TabIndex = 6;
            this.cboNodes.SelectedIndexChanged += new System.EventHandler(this.cboNodes_SelectedIndexChanged);
            // 
            // btnClear
            // 
            this.btnClear.Location = new System.Drawing.Point(407, 399);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(75, 23);
            this.btnClear.TabIndex = 16;
            this.btnClear.Text = "初始化";
            this.btnClear.UseVisualStyleBackColor = true;
            this.btnClear.Click += new System.EventHandler(this.btnClear_Click);
            // 
            // btnUpdateArea
            // 
            this.btnUpdateArea.Location = new System.Drawing.Point(285, 453);
            this.btnUpdateArea.Name = "btnUpdateArea";
            this.btnUpdateArea.Size = new System.Drawing.Size(75, 23);
            this.btnUpdateArea.TabIndex = 34;
            this.btnUpdateArea.Text = "更新区域";
            this.btnUpdateArea.UseVisualStyleBackColor = true;
            this.btnUpdateArea.Visible = false;
            this.btnUpdateArea.Click += new System.EventHandler(this.btnAddUpdate_Click);
            // 
            // label57
            // 
            this.label57.AutoSize = true;
            this.label57.Location = new System.Drawing.Point(308, 65);
            this.label57.Name = "label57";
            this.label57.Size = new System.Drawing.Size(29, 12);
            this.label57.TabIndex = 39;
            this.label57.Text = "设备";
            // 
            // cboDevice
            // 
            this.cboDevice.FormattingEnabled = true;
            this.cboDevice.Location = new System.Drawing.Point(343, 66);
            this.cboDevice.Name = "cboDevice";
            this.cboDevice.Size = new System.Drawing.Size(243, 20);
            this.cboDevice.TabIndex = 38;
            // 
            // label12
            // 
            this.label12.AutoSize = true;
            this.label12.Location = new System.Drawing.Point(13, 457);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(29, 12);
            this.label12.TabIndex = 56;
            this.label12.Text = "区域";
            // 
            // lstApp
            // 
            this.lstApp.FormattingEnabled = true;
            this.lstApp.ItemHeight = 12;
            this.lstApp.Location = new System.Drawing.Point(487, 453);
            this.lstApp.MultiColumn = true;
            this.lstApp.Name = "lstApp";
            this.lstApp.SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended;
            this.lstApp.Size = new System.Drawing.Size(151, 100);
            this.lstApp.TabIndex = 55;
            // 
            // cboIArea
            // 
            this.cboIArea.FormattingEnabled = true;
            this.cboIArea.Location = new System.Drawing.Point(84, 453);
            this.cboIArea.Name = "cboIArea";
            this.cboIArea.Size = new System.Drawing.Size(150, 20);
            this.cboIArea.TabIndex = 54;
            this.cboIArea.SelectedIndexChanged += new System.EventHandler(this.cboIArea_SelectedIndexChanged);
            // 
            // cboICustomer
            // 
            this.cboICustomer.FormattingEnabled = true;
            this.cboICustomer.Location = new System.Drawing.Point(83, 419);
            this.cboICustomer.Name = "cboICustomer";
            this.cboICustomer.Size = new System.Drawing.Size(150, 20);
            this.cboICustomer.TabIndex = 53;
            this.cboICustomer.SelectedIndexChanged += new System.EventHandler(this.cboICustomer_SelectedIndexChanged);
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(418, 456);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(53, 12);
            this.label6.TabIndex = 52;
            this.label6.Text = "APP 标签";
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(12, 422);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(29, 12);
            this.label9.TabIndex = 51;
            this.label9.Text = "客户";
            // 
            // btnUpdateApp
            // 
            this.btnUpdateApp.Location = new System.Drawing.Point(670, 453);
            this.btnUpdateApp.Name = "btnUpdateApp";
            this.btnUpdateApp.Size = new System.Drawing.Size(108, 23);
            this.btnUpdateApp.TabIndex = 57;
            this.btnUpdateApp.Text = "更新APP 标签";
            this.btnUpdateApp.UseVisualStyleBackColor = true;
            this.btnUpdateApp.Visible = false;
            this.btnUpdateApp.Click += new System.EventHandler(this.btnUpdateApp_Click);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(650, 68);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(53, 12);
            this.label4.TabIndex = 59;
            this.label4.Text = "设备类型";
            // 
            // cboDeviceType
            // 
            this.cboDeviceType.FormattingEnabled = true;
            this.cboDeviceType.Location = new System.Drawing.Point(709, 65);
            this.cboDeviceType.Name = "cboDeviceType";
            this.cboDeviceType.Size = new System.Drawing.Size(202, 20);
            this.cboDeviceType.TabIndex = 58;
            // 
            // C_APP_设备显示
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.ClientSize = new System.Drawing.Size(1083, 654);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.cboDeviceType);
            this.Controls.Add(this.btnUpdateApp);
            this.Controls.Add(this.label12);
            this.Controls.Add(this.lstApp);
            this.Controls.Add(this.cboIArea);
            this.Controls.Add(this.cboICustomer);
            this.Controls.Add(this.label6);
            this.Controls.Add(this.label9);
            this.Controls.Add(this.label57);
            this.Controls.Add(this.cboDevice);
            this.Controls.Add(this.btnUpdateArea);
            this.Controls.Add(this.btnClear);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.cboNodes);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.cboGateWay);
            this.Controls.Add(this.cboBuilding);
            this.Controls.Add(this.btnQuery);
            this.Controls.Add(this.DG_节点信息);
            this.Name = "C_APP_设备显示";
            this.Text = "C_节点";
            this.Load += new System.EventHandler(this.C_设备_Load);
            ((System.ComponentModel.ISupportInitialize)(this.DG_节点信息)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView DG_节点信息;
        private System.Windows.Forms.Button btnQuery;
        private System.Windows.Forms.ComboBox cboBuilding;
        private System.Windows.Forms.ComboBox cboGateWay;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox cboNodes;
        private System.Windows.Forms.Button btnClear;
        private System.Windows.Forms.Button btnUpdateArea;
        private System.Windows.Forms.Label label57;
        private System.Windows.Forms.ComboBox cboDevice;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.ListBox lstApp;
        private System.Windows.Forms.ComboBox cboIArea;
        private System.Windows.Forms.ComboBox cboICustomer;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Button btnUpdateApp;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cboDeviceType;
    }
}