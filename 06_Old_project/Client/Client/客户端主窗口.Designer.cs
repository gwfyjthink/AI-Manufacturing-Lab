namespace Client
{
    partial class 客户端主窗口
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
            this.components = new System.ComponentModel.Container();
            this.客户端主窗口_Tab控件 = new System.Windows.Forms.TabControl();
            this.Tab_功能页 = new System.Windows.Forms.TabPage();
            this.客户端主窗口_功能_暂停服务按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_自动呼叫按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_延后按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_完成办理按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_开始办理按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_重复呼叫按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_下一位按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_功能_状态提示组合框 = new System.Windows.Forms.GroupBox();
            this.客户端主窗口_功能_员工标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_等候人数数字标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_等候人数标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_当前叫号信息标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_业务状态提示标签 = new System.Windows.Forms.Label();
            this.Tab_已呼叫页 = new System.Windows.Forms.TabPage();
            this.客户端主窗口_已呼叫列表 = new System.Windows.Forms.ListView();
            this.已呼叫列表_排队序号 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.已呼叫列表_姓名 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.已呼叫列表_唯一ID = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.已呼叫列表_排队时间 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.已呼叫列表_来源 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.已呼叫列表_服务人员 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.Tab_等候列表页 = new System.Windows.Forms.TabPage();
            this.客户端主窗口_等候列表_过滤输入框 = new System.Windows.Forms.TextBox();
            this.客户端主窗口_等候列表_呼叫按钮 = new System.Windows.Forms.Button();
            this.客户端主窗口_等候列表_呼叫输入框 = new System.Windows.Forms.TextBox();
            this.客户端主窗口_等候列表_过滤标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_等候列表_等候列表 = new System.Windows.Forms.ListView();
            this.等候列表_排队序号 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.等候列表_姓名 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.等候列表_唯一ID = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.等候列表_排队时间 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.等候列表_来源 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.Tab控件图片列表 = new System.Windows.Forms.ImageList(this.components);
            this.客户端主窗口_功能_当前叫号序号标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_当前叫号姓名标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_功能_当前叫号代码标签 = new System.Windows.Forms.Label();
            this.客户端主窗口_Tab控件.SuspendLayout();
            this.Tab_功能页.SuspendLayout();
            this.客户端主窗口_功能_状态提示组合框.SuspendLayout();
            this.Tab_已呼叫页.SuspendLayout();
            this.Tab_等候列表页.SuspendLayout();
            this.SuspendLayout();
            // 
            // 客户端主窗口_Tab控件
            // 
            this.客户端主窗口_Tab控件.Controls.Add(this.Tab_功能页);
            this.客户端主窗口_Tab控件.Controls.Add(this.Tab_已呼叫页);
            this.客户端主窗口_Tab控件.Controls.Add(this.Tab_等候列表页);
            this.客户端主窗口_Tab控件.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_Tab控件.ItemSize = new System.Drawing.Size(48, 20);
            this.客户端主窗口_Tab控件.Location = new System.Drawing.Point(12, 12);
            this.客户端主窗口_Tab控件.Name = "客户端主窗口_Tab控件";
            this.客户端主窗口_Tab控件.SelectedIndex = 0;
            this.客户端主窗口_Tab控件.Size = new System.Drawing.Size(375, 484);
            this.客户端主窗口_Tab控件.TabIndex = 0;
            this.客户端主窗口_Tab控件.SelectedIndexChanged += new System.EventHandler(this.客户端主窗口_Tab控件_SelectedIndexChanged);
            // 
            // Tab_功能页
            // 
            this.Tab_功能页.BackColor = System.Drawing.Color.LightGray;
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_暂停服务按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_自动呼叫按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_延后按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_完成办理按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_开始办理按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_重复呼叫按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_下一位按钮);
            this.Tab_功能页.Controls.Add(this.客户端主窗口_功能_状态提示组合框);
            this.Tab_功能页.Location = new System.Drawing.Point(4, 24);
            this.Tab_功能页.Name = "Tab_功能页";
            this.Tab_功能页.Padding = new System.Windows.Forms.Padding(3);
            this.Tab_功能页.Size = new System.Drawing.Size(367, 456);
            this.Tab_功能页.TabIndex = 0;
            this.Tab_功能页.Text = "功能";
            // 
            // 客户端主窗口_功能_暂停服务按钮
            // 
            this.客户端主窗口_功能_暂停服务按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_暂停服务按钮.Location = new System.Drawing.Point(224, 369);
            this.客户端主窗口_功能_暂停服务按钮.Name = "客户端主窗口_功能_暂停服务按钮";
            this.客户端主窗口_功能_暂停服务按钮.Size = new System.Drawing.Size(128, 50);
            this.客户端主窗口_功能_暂停服务按钮.TabIndex = 7;
            this.客户端主窗口_功能_暂停服务按钮.Text = "暂停服务(&P)";
            this.客户端主窗口_功能_暂停服务按钮.UseVisualStyleBackColor = true;
            // 
            // 客户端主窗口_功能_自动呼叫按钮
            // 
            this.客户端主窗口_功能_自动呼叫按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_自动呼叫按钮.Location = new System.Drawing.Point(224, 315);
            this.客户端主窗口_功能_自动呼叫按钮.Name = "客户端主窗口_功能_自动呼叫按钮";
            this.客户端主窗口_功能_自动呼叫按钮.Size = new System.Drawing.Size(128, 50);
            this.客户端主窗口_功能_自动呼叫按钮.TabIndex = 6;
            this.客户端主窗口_功能_自动呼叫按钮.Text = "自动呼叫(&D)";
            this.客户端主窗口_功能_自动呼叫按钮.UseVisualStyleBackColor = true;
            // 
            // 客户端主窗口_功能_延后按钮
            // 
            this.客户端主窗口_功能_延后按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_延后按钮.Location = new System.Drawing.Point(224, 261);
            this.客户端主窗口_功能_延后按钮.Name = "客户端主窗口_功能_延后按钮";
            this.客户端主窗口_功能_延后按钮.Size = new System.Drawing.Size(128, 50);
            this.客户端主窗口_功能_延后按钮.TabIndex = 5;
            this.客户端主窗口_功能_延后按钮.Text = "延后(&Y)";
            this.客户端主窗口_功能_延后按钮.UseVisualStyleBackColor = true;
            // 
            // 客户端主窗口_功能_完成办理按钮
            // 
            this.客户端主窗口_功能_完成办理按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_完成办理按钮.Location = new System.Drawing.Point(224, 207);
            this.客户端主窗口_功能_完成办理按钮.Name = "客户端主窗口_功能_完成办理按钮";
            this.客户端主窗口_功能_完成办理按钮.Size = new System.Drawing.Size(128, 50);
            this.客户端主窗口_功能_完成办理按钮.TabIndex = 4;
            this.客户端主窗口_功能_完成办理按钮.Text = "完成办理(&C)";
            this.客户端主窗口_功能_完成办理按钮.UseVisualStyleBackColor = true;
            this.客户端主窗口_功能_完成办理按钮.Click += new System.EventHandler(this.客户端主窗口_功能_完成办理按钮_Click);
            // 
            // 客户端主窗口_功能_开始办理按钮
            // 
            this.客户端主窗口_功能_开始办理按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_开始办理按钮.Location = new System.Drawing.Point(224, 153);
            this.客户端主窗口_功能_开始办理按钮.Name = "客户端主窗口_功能_开始办理按钮";
            this.客户端主窗口_功能_开始办理按钮.Size = new System.Drawing.Size(128, 50);
            this.客户端主窗口_功能_开始办理按钮.TabIndex = 3;
            this.客户端主窗口_功能_开始办理按钮.Text = "开始办理(&B)";
            this.客户端主窗口_功能_开始办理按钮.UseVisualStyleBackColor = true;
            this.客户端主窗口_功能_开始办理按钮.Click += new System.EventHandler(this.客户端主窗口_功能_开始办理按钮_Click);
            // 
            // 客户端主窗口_功能_重复呼叫按钮
            // 
            this.客户端主窗口_功能_重复呼叫按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_重复呼叫按钮.Location = new System.Drawing.Point(224, 97);
            this.客户端主窗口_功能_重复呼叫按钮.Name = "客户端主窗口_功能_重复呼叫按钮";
            this.客户端主窗口_功能_重复呼叫按钮.Size = new System.Drawing.Size(128, 44);
            this.客户端主窗口_功能_重复呼叫按钮.TabIndex = 2;
            this.客户端主窗口_功能_重复呼叫按钮.Text = "重复呼叫(&R)";
            this.客户端主窗口_功能_重复呼叫按钮.UseVisualStyleBackColor = true;
            // 
            // 客户端主窗口_功能_下一位按钮
            // 
            this.客户端主窗口_功能_下一位按钮.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_下一位按钮.Location = new System.Drawing.Point(224, 18);
            this.客户端主窗口_功能_下一位按钮.Name = "客户端主窗口_功能_下一位按钮";
            this.客户端主窗口_功能_下一位按钮.Size = new System.Drawing.Size(128, 73);
            this.客户端主窗口_功能_下一位按钮.TabIndex = 1;
            this.客户端主窗口_功能_下一位按钮.Text = "下一位(&N)";
            this.客户端主窗口_功能_下一位按钮.UseVisualStyleBackColor = true;
            this.客户端主窗口_功能_下一位按钮.Click += new System.EventHandler(this.客户端主窗口_功能_下一位按钮_Click);
            // 
            // 客户端主窗口_功能_状态提示组合框
            // 
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_当前叫号代码标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_当前叫号姓名标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_当前叫号序号标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_员工标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_等候人数数字标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_等候人数标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_当前叫号信息标签);
            this.客户端主窗口_功能_状态提示组合框.Controls.Add(this.客户端主窗口_功能_业务状态提示标签);
            this.客户端主窗口_功能_状态提示组合框.Location = new System.Drawing.Point(17, 18);
            this.客户端主窗口_功能_状态提示组合框.Name = "客户端主窗口_功能_状态提示组合框";
            this.客户端主窗口_功能_状态提示组合框.Size = new System.Drawing.Size(197, 401);
            this.客户端主窗口_功能_状态提示组合框.TabIndex = 0;
            this.客户端主窗口_功能_状态提示组合框.TabStop = false;
            this.客户端主窗口_功能_状态提示组合框.Text = "状态提示";
            // 
            // 客户端主窗口_功能_员工标签
            // 
            this.客户端主窗口_功能_员工标签.AutoSize = true;
            this.客户端主窗口_功能_员工标签.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_员工标签.ForeColor = System.Drawing.SystemColors.ControlDarkDark;
            this.客户端主窗口_功能_员工标签.Location = new System.Drawing.Point(15, 369);
            this.客户端主窗口_功能_员工标签.Name = "客户端主窗口_功能_员工标签";
            this.客户端主窗口_功能_员工标签.Size = new System.Drawing.Size(42, 14);
            this.客户端主窗口_功能_员工标签.TabIndex = 4;
            this.客户端主窗口_功能_员工标签.Text = "员工:";
            // 
            // 客户端主窗口_功能_等候人数数字标签
            // 
            this.客户端主窗口_功能_等候人数数字标签.AutoSize = true;
            this.客户端主窗口_功能_等候人数数字标签.Font = new System.Drawing.Font("微软雅黑", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_等候人数数字标签.ForeColor = System.Drawing.SystemColors.HotTrack;
            this.客户端主窗口_功能_等候人数数字标签.Location = new System.Drawing.Point(97, 328);
            this.客户端主窗口_功能_等候人数数字标签.Name = "客户端主窗口_功能_等候人数数字标签";
            this.客户端主窗口_功能_等候人数数字标签.Size = new System.Drawing.Size(19, 21);
            this.客户端主窗口_功能_等候人数数字标签.TabIndex = 3;
            this.客户端主窗口_功能_等候人数数字标签.Text = "0";
            // 
            // 客户端主窗口_功能_等候人数标签
            // 
            this.客户端主窗口_功能_等候人数标签.AutoSize = true;
            this.客户端主窗口_功能_等候人数标签.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_等候人数标签.Location = new System.Drawing.Point(18, 333);
            this.客户端主窗口_功能_等候人数标签.Name = "客户端主窗口_功能_等候人数标签";
            this.客户端主窗口_功能_等候人数标签.Size = new System.Drawing.Size(63, 14);
            this.客户端主窗口_功能_等候人数标签.TabIndex = 2;
            this.客户端主窗口_功能_等候人数标签.Text = "等候人数";
            // 
            // 客户端主窗口_功能_当前叫号信息标签
            // 
            this.客户端主窗口_功能_当前叫号信息标签.AutoSize = true;
            this.客户端主窗口_功能_当前叫号信息标签.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_当前叫号信息标签.Location = new System.Drawing.Point(15, 153);
            this.客户端主窗口_功能_当前叫号信息标签.Name = "客户端主窗口_功能_当前叫号信息标签";
            this.客户端主窗口_功能_当前叫号信息标签.Size = new System.Drawing.Size(98, 14);
            this.客户端主窗口_功能_当前叫号信息标签.TabIndex = 1;
            this.客户端主窗口_功能_当前叫号信息标签.Text = "当前叫号信息:";
            // 
            // 客户端主窗口_功能_业务状态提示标签
            // 
            this.客户端主窗口_功能_业务状态提示标签.AutoSize = true;
            this.客户端主窗口_功能_业务状态提示标签.Font = new System.Drawing.Font("微软雅黑", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_业务状态提示标签.ForeColor = System.Drawing.SystemColors.HotTrack;
            this.客户端主窗口_功能_业务状态提示标签.Location = new System.Drawing.Point(14, 30);
            this.客户端主窗口_功能_业务状态提示标签.Name = "客户端主窗口_功能_业务状态提示标签";
            this.客户端主窗口_功能_业务状态提示标签.Size = new System.Drawing.Size(0, 21);
            this.客户端主窗口_功能_业务状态提示标签.TabIndex = 0;
            // 
            // Tab_已呼叫页
            // 
            this.Tab_已呼叫页.BackColor = System.Drawing.Color.LightGray;
            this.Tab_已呼叫页.Controls.Add(this.客户端主窗口_已呼叫列表);
            this.Tab_已呼叫页.Location = new System.Drawing.Point(4, 24);
            this.Tab_已呼叫页.Name = "Tab_已呼叫页";
            this.Tab_已呼叫页.Padding = new System.Windows.Forms.Padding(3);
            this.Tab_已呼叫页.Size = new System.Drawing.Size(367, 456);
            this.Tab_已呼叫页.TabIndex = 1;
            this.Tab_已呼叫页.Text = "已呼叫";
            // 
            // 客户端主窗口_已呼叫列表
            // 
            this.客户端主窗口_已呼叫列表.BackColor = System.Drawing.Color.White;
            this.客户端主窗口_已呼叫列表.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.已呼叫列表_排队序号,
            this.已呼叫列表_姓名,
            this.已呼叫列表_唯一ID,
            this.已呼叫列表_排队时间,
            this.已呼叫列表_来源,
            this.已呼叫列表_服务人员});
            this.客户端主窗口_已呼叫列表.Location = new System.Drawing.Point(0, 0);
            this.客户端主窗口_已呼叫列表.Name = "客户端主窗口_已呼叫列表";
            this.客户端主窗口_已呼叫列表.Size = new System.Drawing.Size(367, 453);
            this.客户端主窗口_已呼叫列表.TabIndex = 2;
            this.客户端主窗口_已呼叫列表.UseCompatibleStateImageBehavior = false;
            this.客户端主窗口_已呼叫列表.View = System.Windows.Forms.View.Details;
            // 
            // 已呼叫列表_排队序号
            // 
            this.已呼叫列表_排队序号.Text = "排队序号";
            this.已呼叫列表_排队序号.Width = 80;
            // 
            // 已呼叫列表_姓名
            // 
            this.已呼叫列表_姓名.Text = "姓名";
            this.已呼叫列表_姓名.Width = 100;
            // 
            // 已呼叫列表_唯一ID
            // 
            this.已呼叫列表_唯一ID.Text = "唯一ID";
            this.已呼叫列表_唯一ID.Width = 80;
            // 
            // 已呼叫列表_排队时间
            // 
            this.已呼叫列表_排队时间.Text = "排队时间";
            this.已呼叫列表_排队时间.Width = 100;
            // 
            // 已呼叫列表_来源
            // 
            this.已呼叫列表_来源.Text = "来源";
            this.已呼叫列表_来源.Width = 80;
            // 
            // 已呼叫列表_服务人员
            // 
            this.已呼叫列表_服务人员.Text = "服务人员";
            this.已呼叫列表_服务人员.Width = 80;
            // 
            // Tab_等候列表页
            // 
            this.Tab_等候列表页.AutoScroll = true;
            this.Tab_等候列表页.BackColor = System.Drawing.Color.LightGray;
            this.Tab_等候列表页.Controls.Add(this.客户端主窗口_等候列表_过滤输入框);
            this.Tab_等候列表页.Controls.Add(this.客户端主窗口_等候列表_呼叫按钮);
            this.Tab_等候列表页.Controls.Add(this.客户端主窗口_等候列表_呼叫输入框);
            this.Tab_等候列表页.Controls.Add(this.客户端主窗口_等候列表_过滤标签);
            this.Tab_等候列表页.Controls.Add(this.客户端主窗口_等候列表_等候列表);
            this.Tab_等候列表页.Location = new System.Drawing.Point(4, 24);
            this.Tab_等候列表页.Name = "Tab_等候列表页";
            this.Tab_等候列表页.Size = new System.Drawing.Size(367, 456);
            this.Tab_等候列表页.TabIndex = 2;
            this.Tab_等候列表页.Text = "等候列表";
            // 
            // 客户端主窗口_等候列表_过滤输入框
            // 
            this.客户端主窗口_等候列表_过滤输入框.Location = new System.Drawing.Point(89, 3);
            this.客户端主窗口_等候列表_过滤输入框.Multiline = true;
            this.客户端主窗口_等候列表_过滤输入框.Name = "客户端主窗口_等候列表_过滤输入框";
            this.客户端主窗口_等候列表_过滤输入框.Size = new System.Drawing.Size(275, 37);
            this.客户端主窗口_等候列表_过滤输入框.TabIndex = 6;
            // 
            // 客户端主窗口_等候列表_呼叫按钮
            // 
            this.客户端主窗口_等候列表_呼叫按钮.Location = new System.Drawing.Point(0, 406);
            this.客户端主窗口_等候列表_呼叫按钮.Name = "客户端主窗口_等候列表_呼叫按钮";
            this.客户端主窗口_等候列表_呼叫按钮.Size = new System.Drawing.Size(364, 47);
            this.客户端主窗口_等候列表_呼叫按钮.TabIndex = 5;
            this.客户端主窗口_等候列表_呼叫按钮.Text = "呼叫/完成(&C)";
            this.客户端主窗口_等候列表_呼叫按钮.UseVisualStyleBackColor = true;
            // 
            // 客户端主窗口_等候列表_呼叫输入框
            // 
            this.客户端主窗口_等候列表_呼叫输入框.Location = new System.Drawing.Point(3, 363);
            this.客户端主窗口_等候列表_呼叫输入框.Multiline = true;
            this.客户端主窗口_等候列表_呼叫输入框.Name = "客户端主窗口_等候列表_呼叫输入框";
            this.客户端主窗口_等候列表_呼叫输入框.Size = new System.Drawing.Size(361, 37);
            this.客户端主窗口_等候列表_呼叫输入框.TabIndex = 4;
            // 
            // 客户端主窗口_等候列表_过滤标签
            // 
            this.客户端主窗口_等候列表_过滤标签.AutoSize = true;
            this.客户端主窗口_等候列表_过滤标签.Location = new System.Drawing.Point(48, 16);
            this.客户端主窗口_等候列表_过滤标签.Name = "客户端主窗口_等候列表_过滤标签";
            this.客户端主窗口_等候列表_过滤标签.Size = new System.Drawing.Size(35, 14);
            this.客户端主窗口_等候列表_过滤标签.TabIndex = 3;
            this.客户端主窗口_等候列表_过滤标签.Text = "过滤";
            // 
            // 客户端主窗口_等候列表_等候列表
            // 
            this.客户端主窗口_等候列表_等候列表.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.等候列表_排队序号,
            this.等候列表_姓名,
            this.等候列表_唯一ID,
            this.等候列表_排队时间,
            this.等候列表_来源});
            this.客户端主窗口_等候列表_等候列表.Location = new System.Drawing.Point(0, 46);
            this.客户端主窗口_等候列表_等候列表.Name = "客户端主窗口_等候列表_等候列表";
            this.客户端主窗口_等候列表_等候列表.Size = new System.Drawing.Size(364, 311);
            this.客户端主窗口_等候列表_等候列表.TabIndex = 1;
            this.客户端主窗口_等候列表_等候列表.UseCompatibleStateImageBehavior = false;
            this.客户端主窗口_等候列表_等候列表.View = System.Windows.Forms.View.Details;
            // 
            // 等候列表_排队序号
            // 
            this.等候列表_排队序号.Text = "排队序号";
            this.等候列表_排队序号.Width = 80;
            // 
            // 等候列表_姓名
            // 
            this.等候列表_姓名.Text = "姓名";
            this.等候列表_姓名.Width = 100;
            // 
            // 等候列表_唯一ID
            // 
            this.等候列表_唯一ID.Text = "唯一ID";
            this.等候列表_唯一ID.Width = 80;
            // 
            // 等候列表_排队时间
            // 
            this.等候列表_排队时间.Text = "排队时间";
            this.等候列表_排队时间.Width = 120;
            // 
            // 等候列表_来源
            // 
            this.等候列表_来源.Text = "来源";
            this.等候列表_来源.Width = 100;
            // 
            // Tab控件图片列表
            // 
            this.Tab控件图片列表.ColorDepth = System.Windows.Forms.ColorDepth.Depth8Bit;
            this.Tab控件图片列表.ImageSize = new System.Drawing.Size(16, 16);
            this.Tab控件图片列表.TransparentColor = System.Drawing.Color.Transparent;
            // 
            // 客户端主窗口_功能_当前叫号序号标签
            // 
            this.客户端主窗口_功能_当前叫号序号标签.AutoSize = true;
            this.客户端主窗口_功能_当前叫号序号标签.Font = new System.Drawing.Font("宋体", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_当前叫号序号标签.ForeColor = System.Drawing.Color.OrangeRed;
            this.客户端主窗口_功能_当前叫号序号标签.Location = new System.Drawing.Point(18, 189);
            this.客户端主窗口_功能_当前叫号序号标签.Name = "客户端主窗口_功能_当前叫号序号标签";
            this.客户端主窗口_功能_当前叫号序号标签.Size = new System.Drawing.Size(19, 19);
            this.客户端主窗口_功能_当前叫号序号标签.TabIndex = 5;
            this.客户端主窗口_功能_当前叫号序号标签.Text = "-";
            // 
            // 客户端主窗口_功能_当前叫号姓名标签
            // 
            this.客户端主窗口_功能_当前叫号姓名标签.AutoSize = true;
            this.客户端主窗口_功能_当前叫号姓名标签.Font = new System.Drawing.Font("宋体", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_当前叫号姓名标签.ForeColor = System.Drawing.Color.Sienna;
            this.客户端主窗口_功能_当前叫号姓名标签.Location = new System.Drawing.Point(18, 219);
            this.客户端主窗口_功能_当前叫号姓名标签.Name = "客户端主窗口_功能_当前叫号姓名标签";
            this.客户端主窗口_功能_当前叫号姓名标签.Size = new System.Drawing.Size(19, 19);
            this.客户端主窗口_功能_当前叫号姓名标签.TabIndex = 6;
            this.客户端主窗口_功能_当前叫号姓名标签.Text = "-";
            // 
            // 客户端主窗口_功能_当前叫号代码标签
            // 
            this.客户端主窗口_功能_当前叫号代码标签.AutoSize = true;
            this.客户端主窗口_功能_当前叫号代码标签.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.客户端主窗口_功能_当前叫号代码标签.ForeColor = System.Drawing.Color.Sienna;
            this.客户端主窗口_功能_当前叫号代码标签.Location = new System.Drawing.Point(20, 246);
            this.客户端主窗口_功能_当前叫号代码标签.Name = "客户端主窗口_功能_当前叫号代码标签";
            this.客户端主窗口_功能_当前叫号代码标签.Size = new System.Drawing.Size(14, 14);
            this.客户端主窗口_功能_当前叫号代码标签.TabIndex = 7;
            this.客户端主窗口_功能_当前叫号代码标签.Text = "-";
            // 
            // 客户端主窗口
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(392, 508);
            this.Controls.Add(this.客户端主窗口_Tab控件);
            this.Name = "客户端主窗口";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "排队叫号客户端";
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.客户端主窗口_FormClosed);
            this.Load += new System.EventHandler(this.客户端主窗口_Load);
            this.客户端主窗口_Tab控件.ResumeLayout(false);
            this.Tab_功能页.ResumeLayout(false);
            this.客户端主窗口_功能_状态提示组合框.ResumeLayout(false);
            this.客户端主窗口_功能_状态提示组合框.PerformLayout();
            this.Tab_已呼叫页.ResumeLayout(false);
            this.Tab_等候列表页.ResumeLayout(false);
            this.Tab_等候列表页.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl 客户端主窗口_Tab控件;
        private System.Windows.Forms.TabPage Tab_功能页;
        private System.Windows.Forms.TabPage Tab_已呼叫页;
        private System.Windows.Forms.TabPage Tab_等候列表页;
        private System.Windows.Forms.ImageList Tab控件图片列表;
        private System.Windows.Forms.GroupBox 客户端主窗口_功能_状态提示组合框;
        private System.Windows.Forms.Button 客户端主窗口_功能_自动呼叫按钮;
        private System.Windows.Forms.Button 客户端主窗口_功能_延后按钮;
        private System.Windows.Forms.Button 客户端主窗口_功能_完成办理按钮;
        private System.Windows.Forms.Button 客户端主窗口_功能_开始办理按钮;
        private System.Windows.Forms.Button 客户端主窗口_功能_重复呼叫按钮;
        private System.Windows.Forms.Button 客户端主窗口_功能_下一位按钮;
        private System.Windows.Forms.Label 客户端主窗口_功能_当前叫号信息标签;
        private System.Windows.Forms.Label 客户端主窗口_功能_业务状态提示标签;
        private System.Windows.Forms.Label 客户端主窗口_功能_等候人数标签;
        private System.Windows.Forms.Label 客户端主窗口_功能_等候人数数字标签;
        private System.Windows.Forms.ListView 客户端主窗口_等候列表_等候列表;
        private System.Windows.Forms.ColumnHeader 等候列表_排队序号;
        private System.Windows.Forms.ColumnHeader 等候列表_姓名;
        private System.Windows.Forms.ColumnHeader 等候列表_唯一ID;
        private System.Windows.Forms.ColumnHeader 等候列表_排队时间;
        private System.Windows.Forms.ListView 客户端主窗口_已呼叫列表;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_排队序号;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_姓名;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_唯一ID;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_排队时间;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_来源;
        private System.Windows.Forms.ColumnHeader 已呼叫列表_服务人员;
        private System.Windows.Forms.ColumnHeader 等候列表_来源;
        private System.Windows.Forms.Label 客户端主窗口_等候列表_过滤标签;
        private System.Windows.Forms.Button 客户端主窗口_等候列表_呼叫按钮;
        private System.Windows.Forms.TextBox 客户端主窗口_等候列表_呼叫输入框;
        private System.Windows.Forms.TextBox 客户端主窗口_等候列表_过滤输入框;
        private System.Windows.Forms.Label 客户端主窗口_功能_员工标签;
        private System.Windows.Forms.Button 客户端主窗口_功能_暂停服务按钮;
        private System.Windows.Forms.Label 客户端主窗口_功能_当前叫号代码标签;
        private System.Windows.Forms.Label 客户端主窗口_功能_当前叫号姓名标签;
        private System.Windows.Forms.Label 客户端主窗口_功能_当前叫号序号标签;
    }
}

