using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections;
using COMLIB;
using System.Threading;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using System.IO;

using System.Net.Http;
using System.Net.Http.Headers;

using System.Web.Script.Serialization;
using System.Xml;
using Newtonsoft.Json;


namespace Client
{
    public partial class 客户端主窗口 : Form
    {
        #region 变量
        private SettingManager m_SettingLoader;
        public Hashtable m_排队服务器信息;
        public Hashtable m_FTP服务器信息;
        public FtpWeb m_FTP服务器;
        private VideoCapture m_摄像头录制;
        private Image<Bgr, byte> m_图像;
        private VideoWriter m_视频流写入;
        public string m_当前视频文件名;
        public string m_排队服务器IP = "";
        public string m_排队服务器用户名 = "";
        public string m_排队服务器密码 = "";

        public string m_单位编号 = "";
        public string m_部门编号 = "";
        public string m_窗口编号 = "";
        public C_已呼叫列表 l_已呼叫列表信息;


        #endregion
        public 客户端主窗口()
        {
            InitializeComponent();
            f_初始化配置参数();
            f_初始化日志();
            f_初始化摄像头();
            f_初始化FTP服务器();
            f_初始化主窗口界面();
        }
        public bool f_初始化摄像头()
        {
            try
            {
                m_摄像头录制 = new Emgu.CV.VideoCapture();
                m_图像 = new Image<Bgr, byte>(m_摄像头录制.Width, m_摄像头录制.Height);
                m_摄像头录制.ImageGrabbed += Cap_ImageGrabbed;
                m_摄像头录制.SetCaptureProperty(CapProp.Fps, 0);

                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("f_初始化摄像头错误:" + ex.Message, MsgLevel.Error);
                return false;
            }
        }
        public bool f_初始化FTP服务器()
        {
            try
            {
                m_FTP服务器 = new FtpWeb(m_FTP服务器信息["IP"].ToString(), "", m_FTP服务器信息["User"].ToString(), m_FTP服务器信息["Password"].ToString());


                return true;
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("f_初始化FTP服务器错误:" + ex.Message, MsgLevel.Error);
                return false;
            }
        }
        private void Cap_ImageGrabbed(object sender, EventArgs e)
        {
            try
            {
                if (m_视频流写入 == null)
                {
                    return;
                }
                m_摄像头录制.Retrieve(m_图像, 0);
                m_视频流写入.Write(m_图像.Mat);
            }
            catch
            {

            }

        }

        private void f_初始化日志()
        {
            Log.Instance.LogDirectory = "D:\\ClientLog\\";
            Log.Instance.FileNamePrefix = "log";
            Log.Instance.CurrentMsgType = MsgLevel.Infor;
            Log.Instance.logFileSplit = LogFileSplit.Daily;
            Log.Instance.MaxFileSize = 5;

        }
        private void f_初始化配置参数()
        {
            m_SettingLoader = new SettingManager("config.xml");
            m_排队服务器信息 = SettingManager.GetSetting("QueueServer");
            m_FTP服务器信息 = SettingManager.GetSetting("FtpServer");
            m_排队服务器IP = m_排队服务器信息["IP"].ToString();
            m_排队服务器用户名 = m_排队服务器信息["User"].ToString();
            m_排队服务器密码 = m_排队服务器信息["Password"].ToString();

            m_单位编号 = m_排队服务器信息["UnitCode"].ToString();
            m_部门编号 = m_排队服务器信息["DepartmentCode"].ToString();
            m_窗口编号 = m_排队服务器信息["WindowCode"].ToString();

        }
        bool f_初始化主窗口界面()
        {
            f_初始化状态提示信息();
            f_初始化等候人数();
            f_初始化员工信息();
            
            f_初始化已呼叫列表();
            f_初始化等候者列表();
            f_初始化当前叫号信息();
            return true;
        }
        bool f_初始化当前叫号信息()
        {

            客户端主窗口_功能_当前叫号序号标签.Text += l_已呼叫列表信息.attachObjectEx[0].full_sequence;
            客户端主窗口_功能_当前叫号姓名标签.Text += l_已呼叫列表信息.attachObjectEx[0].name;
            客户端主窗口_功能_当前叫号代码标签.Text += l_已呼叫列表信息.attachObjectEx[0].code;
            return true;        
        }

        private void 客户端主窗口_Load(object sender, EventArgs e)
        {
          
        }
        public void 退出客户端主窗口()
        {
            System.Environment.Exit(0);

        }

        private void 客户端主窗口_功能_下一位按钮_Click(object sender, EventArgs e)
        {

           
        }

        private void 客户端主窗口_FormClosed(object sender, FormClosedEventArgs e)
        {
            
            System.Environment.Exit(0);
        }

        private void 客户端主窗口_功能_开始办理按钮_Click(object sender, EventArgs e)
        {
            try
            {
                m_当前视频文件名 = DateTime.Now.ToString("yyyyMMdd-hhmmss") + ".mp4";
                m_视频流写入 = new VideoWriter(m_当前视频文件名, VideoWriter.Fourcc('M', 'P', '4', '2'), 30, new Size(m_摄像头录制.Width, m_摄像头录制.Height), true);
                m_摄像头录制.Start();
            }
            catch
            {
            
            }
        }
        private void 客户端主窗口_功能_完成办理按钮_Click(object sender, EventArgs e)
        {
            try
            {
                m_摄像头录制.Stop();
                if (m_视频流写入 != null)
                {
                    m_视频流写入.Dispose();
                    m_视频流写入 = null;
                    //上传视频
                    ThreadPool.QueueUserWorkItem(new WaitCallback(f_上传视频), m_当前视频文件名);
                }
            }
            catch
            {
            
            }
        }

        void f_上传视频(object i_视频文件)
        {
            Thread.Sleep(100);
            string l_视频文件路径 = m_当前视频文件名;
            string l_压缩文件路径 = System.IO.Directory.GetCurrentDirectory();
            string l_压缩文件名 = m_当前视频文件名 + ".zip";
            RARClass.RAR(l_视频文件路径, l_压缩文件路径, l_压缩文件名, "");

            bool l_是否上传成功 = m_FTP服务器.Upload(l_压缩文件名);
            if (l_是否上传成功)
            {
                File.Delete(m_当前视频文件名);
                File.Delete(l_压缩文件名);
            }
            else
            {

                Log.Instance.LogWrite("f_上传视频失败:" + i_视频文件, MsgLevel.Error);
            }
        }


        /////////////////////////////////////////////////////////
        bool f_初始化等候人数()
        {
            try
            {
                string m_员工编号 = "";
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/Query?counterCode=" + m_窗口编号+ "&empCode=" + m_员工编号;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_等候人数_XML = new XmlDocument();
                    l_等候人数_XML.LoadXml(t.Result);
                    C_等候人数 l_等候人数 = Deserialize<C_等候人数>(l_等候人数_XML.InnerText);
                   
                    客户端主窗口_功能_等候人数数字标签.Text = l_等候人数.attachObject.ToString();

                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取部门列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取部门列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }

        }
        bool f_初始化员工信息()
        {
            try
            {             
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/GetEmployeeByCounterCode?counterCode=" + m_窗口编号;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_员工_XML = new XmlDocument();
                    l_员工_XML.LoadXml(t.Result);
                    C_员工 l_员工信息 = Deserialize<C_员工>(l_员工_XML.InnerText);

                    客户端主窗口_功能_员工标签.Text = "员工:" + l_员工信息.attachObjectEx.name;


                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取部门列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取部门列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }

        }
        bool f_初始化状态提示信息()
        {
            try
            {
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/GetBookableGroups?deptCode=" + m_部门编号;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_排队队列_XML = new XmlDocument();
                    l_排队队列_XML.LoadXml(t.Result);
                    C_排队队列列表 l_排队队列信息 = Deserialize<C_排队队列列表>(l_排队队列_XML.InnerText);
                    foreach (C_队列信息 l_队列信息 in l_排队队列信息.attachObjectEx)
                    {
                        客户端主窗口_功能_业务状态提示标签.Text += l_队列信息.name + "\n";

                    }
                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取部门列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取部门列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }

        }
        bool f_初始化已呼叫列表()
        {
            try
            { 
                string l_队列编号 = "";
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/QueryCalledList?deptCodes=" + m_部门编号 + "&groupCode=" + l_队列编号; ;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_已呼叫列表_XML = new XmlDocument();
                    l_已呼叫列表_XML.LoadXml(t.Result);
                    l_已呼叫列表信息 = Deserialize<C_已呼叫列表>(l_已呼叫列表_XML.InnerText);
                    if (l_已呼叫列表信息.attachObjectEx.Count == 0)
                    {
                        return true;
                    }
                    ListViewItem item = new ListViewItem();                 
                    item.Text = l_已呼叫列表信息.attachObjectEx[0].full_sequence;
                    item.SubItems.Add(l_已呼叫列表信息.attachObjectEx[0].name);
                    item.SubItems.Add(l_已呼叫列表信息.attachObjectEx[0].id.ToString());
                    item.SubItems.Add(l_已呼叫列表信息.attachObjectEx[0].creation_time);
                    item.SubItems.Add(l_已呼叫列表信息.attachObjectEx[0].source);
                    客户端主窗口_已呼叫列表.Items.Add(item);
                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取部门列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取部门列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }

        }
        bool f_初始化等候者列表()
        {
            try
            {
                string l_队列编号 = "";
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/QueryProcessingList?deptCodes=" + m_部门编号 + "&groupCode=" + l_队列编号; ;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_等候者列表_XML = new XmlDocument();
                    l_等候者列表_XML.LoadXml(t.Result);
                    C_等候者列表 l_等候者列表信息 = Deserialize<C_等候者列表>(l_等候者列表_XML.InnerText);
                    //int l_排队序号 = 1;
                    foreach (C_等候者信息 l_等候者 in l_等候者列表信息.attachObjectEx)
                    {
                        ListViewItem item = new ListViewItem();
                        //item.Text = l_排队序号++.ToString();
                        item.Text = l_等候者.full_sequence;
                        item.SubItems.Add(l_等候者.name);
                        item.SubItems.Add(l_等候者.id.ToString());
                        item.SubItems.Add(l_等候者.creation_time);
                        item.SubItems.Add(l_等候者.source);                        
                        客户端主窗口_等候列表_等候列表.Items.Add(item);

                    }
                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取部门列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取部门列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }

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

        private void 客户端主窗口_Tab控件_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}
