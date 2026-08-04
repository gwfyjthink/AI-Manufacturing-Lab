namespace Client
{
    partial class 开关设备控制窗口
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
            this.设备值输入框 = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.设备sn输入框 = new System.Windows.Forms.TextBox();
            this.设备1sn = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // 设备值输入框
            // 
            this.设备值输入框.Location = new System.Drawing.Point(321, 74);
            this.设备值输入框.Margin = new System.Windows.Forms.Padding(4);
            this.设备值输入框.Name = "设备值输入框";
            this.设备值输入框.Size = new System.Drawing.Size(148, 25);
            this.设备值输入框.TabIndex = 9;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("微软雅黑", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label2.Location = new System.Drawing.Point(285, 72);
            this.label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(28, 24);
            this.label2.TabIndex = 8;
            this.label2.Text = "值";
            // 
            // 设备sn输入框
            // 
            this.设备sn输入框.Location = new System.Drawing.Point(107, 74);
            this.设备sn输入框.Margin = new System.Windows.Forms.Padding(4);
            this.设备sn输入框.Name = "设备sn输入框";
            this.设备sn输入框.Size = new System.Drawing.Size(148, 25);
            this.设备sn输入框.TabIndex = 7;
            // 
            // 设备1sn
            // 
            this.设备1sn.AutoSize = true;
            this.设备1sn.Font = new System.Drawing.Font("微软雅黑", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.设备1sn.Location = new System.Drawing.Point(34, 72);
            this.设备1sn.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.设备1sn.Name = "设备1sn";
            this.设备1sn.Size = new System.Drawing.Size(65, 24);
            this.设备1sn.TabIndex = 6;
            this.设备1sn.Text = "设备sn";
            // 
            // 开关设备控制窗口
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(624, 238);
            this.Controls.Add(this.设备值输入框);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.设备sn输入框);
            this.Controls.Add(this.设备1sn);
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "开关设备控制窗口";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "开关设备控制窗口";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox 设备值输入框;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox 设备sn输入框;
        private System.Windows.Forms.Label 设备1sn;
    }
}

