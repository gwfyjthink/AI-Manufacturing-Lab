
namespace ServiceManageForm
{
    partial class Form1
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.ll_uninstall = new System.Windows.Forms.LinkLabel();
            this.l_install = new System.Windows.Forms.LinkLabel();
            this.rtb_app = new System.Windows.Forms.RichTextBox();
            this.tb_service = new System.Windows.Forms.TextBox();
            this.btn_uninstall = new System.Windows.Forms.Button();
            this.btn_stop = new System.Windows.Forms.Button();
            this.btn_start = new System.Windows.Forms.Button();
            this.btn_install = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // ll_uninstall
            // 
            this.ll_uninstall.AutoSize = true;
            this.ll_uninstall.Location = new System.Drawing.Point(192, 133);
            this.ll_uninstall.Name = "ll_uninstall";
            this.ll_uninstall.Size = new System.Drawing.Size(59, 12);
            this.ll_uninstall.TabIndex = 10;
            this.ll_uninstall.TabStop = true;
            this.ll_uninstall.Text = "uninstall";
            // 
            // l_install
            // 
            this.l_install.AutoSize = true;
            this.l_install.Location = new System.Drawing.Point(112, 133);
            this.l_install.Name = "l_install";
            this.l_install.Size = new System.Drawing.Size(47, 12);
            this.l_install.TabIndex = 11;
            this.l_install.TabStop = true;
            this.l_install.Text = "Install";
            // 
            // rtb_app
            // 
            this.rtb_app.Location = new System.Drawing.Point(91, 44);
            this.rtb_app.Name = "rtb_app";
            this.rtb_app.Size = new System.Drawing.Size(461, 79);
            this.rtb_app.TabIndex = 9;
            this.rtb_app.Text = "";
            // 
            // tb_service
            // 
            this.tb_service.Location = new System.Drawing.Point(93, 13);
            this.tb_service.Name = "tb_service";
            this.tb_service.Size = new System.Drawing.Size(218, 21);
            this.tb_service.TabIndex = 8;
            // 
            // btn_uninstall
            // 
            this.btn_uninstall.Location = new System.Drawing.Point(12, 100);
            this.btn_uninstall.Name = "btn_uninstall";
            this.btn_uninstall.Size = new System.Drawing.Size(75, 23);
            this.btn_uninstall.TabIndex = 4;
            this.btn_uninstall.Text = "uninstall";
            this.btn_uninstall.UseVisualStyleBackColor = true;
            this.btn_uninstall.Click += new System.EventHandler(this.btn_uninstall_Click);
            // 
            // btn_stop
            // 
            this.btn_stop.Location = new System.Drawing.Point(12, 71);
            this.btn_stop.Name = "btn_stop";
            this.btn_stop.Size = new System.Drawing.Size(75, 23);
            this.btn_stop.TabIndex = 5;
            this.btn_stop.Text = "stop";
            this.btn_stop.UseVisualStyleBackColor = true;
            this.btn_stop.Click += new System.EventHandler(this.btn_stop_Click);
            // 
            // btn_start
            // 
            this.btn_start.Location = new System.Drawing.Point(12, 42);
            this.btn_start.Name = "btn_start";
            this.btn_start.Size = new System.Drawing.Size(75, 23);
            this.btn_start.TabIndex = 6;
            this.btn_start.Text = "start";
            this.btn_start.UseVisualStyleBackColor = true;
            this.btn_start.Click += new System.EventHandler(this.btn_start_Click);
            // 
            // btn_install
            // 
            this.btn_install.Location = new System.Drawing.Point(12, 13);
            this.btn_install.Name = "btn_install";
            this.btn_install.Size = new System.Drawing.Size(75, 23);
            this.btn_install.TabIndex = 7;
            this.btn_install.Text = "install";
            this.btn_install.UseVisualStyleBackColor = true;
            this.btn_install.Click += new System.EventHandler(this.btn_install_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Controls.Add(this.ll_uninstall);
            this.Controls.Add(this.l_install);
            this.Controls.Add(this.rtb_app);
            this.Controls.Add(this.tb_service);
            this.Controls.Add(this.btn_uninstall);
            this.Controls.Add(this.btn_stop);
            this.Controls.Add(this.btn_start);
            this.Controls.Add(this.btn_install);
            this.Name = "Form1";
            this.Text = "Form1";
            this.Load += new System.EventHandler(this.Form1_Load_1);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.LinkLabel ll_uninstall;
        private System.Windows.Forms.LinkLabel l_install;
        private System.Windows.Forms.RichTextBox rtb_app;
        private System.Windows.Forms.TextBox tb_service;
        private System.Windows.Forms.Button btn_uninstall;
        private System.Windows.Forms.Button btn_stop;
        private System.Windows.Forms.Button btn_start;
        private System.Windows.Forms.Button btn_install;
    }
}

