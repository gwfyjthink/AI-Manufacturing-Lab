using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Http;
using System.Net.Http.Headers;
using System.IO;
using System.Web.Script.Serialization;
using System.Xml;
using Newtonsoft.Json;
using COMLIB;
namespace Client
{
    public partial class 客户端登录窗口 : Form
    {
        public bool m_是否验证成功 = false;
        public string m_排队服务器IP = "";
        string m_排队服务器用户名 = "";
        string m_排队服务器密码 = "";
        public 客户端登录窗口()
        {
            InitializeComponent();
        }

        private void 客户端登录窗口_设置按钮_Click(object sender, EventArgs e)
        {
            客户端设置窗口 F_客户端设置窗口 = new 客户端设置窗口();
            F_客户端设置窗口.Owner = this.Owner;
            F_客户端设置窗口.ShowDialog();


        }

        private void 客户端登录窗口_取消按钮_Click(object sender, EventArgs e)
        {
            客户端主窗口 F_主窗口;
            F_主窗口 = (客户端主窗口)this.Owner;
            F_主窗口.退出客户端主窗口();
        }

        private void 客户端登录窗口_FormClosed(object sender, FormClosedEventArgs e)
        {
            if(!m_是否验证成功)
            {
                客户端主窗口 F_主窗口;
                F_主窗口 = (客户端主窗口)this.Owner;
                F_主窗口.退出客户端主窗口();
            }
        }

        private void 客户端登录窗口_登录按钮_Click(object sender, EventArgs e)
        {
            string l_用户名 = 客户端登录窗口_用户名输入框.Text;
            string l_用户密码 = 客户端登录窗口_密码输入框.Text;
            m_是否验证成功 = Login(l_用户名, l_用户密码);
            if (m_是否验证成功)
            {
                this.Close();
            }
        }

        bool Login(string i_用户名, string i_密码,string i_客户端编号="")
        { 
            if (i_用户名 == "" || i_密码 == "")
            {
                MessageBox.Show("用户名或密码不能为空");
                return false;
            }
            try
            {
               
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/Login?counterCode="+ i_客户端编号 + "&empCode=" + i_用户名 + "&password=" + i_密码;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_用户_XML = new XmlDocument();
                    l_用户_XML.LoadXml(t.Result);
                    C_用户 l_用户 = Deserialize<C_用户>(l_用户_XML.InnerText);
                    if (l_用户.code == "-1")
                    {
                        MessageBox.Show("错误的用户名或密码,登录失败");
                        return false;
                    }
                    Log.Instance.LogWrite("登录成功-用户:" + i_用户名, MsgLevel.Infor);
                    return true;
                }
                else
                {
                    MessageBox.Show("用户登录请求无效");
                    Log.Instance.LogWrite("用户登录请求无效-用户:" + i_用户名, MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("用户登录-错误内容:" + ex.Message + "用户:" + i_用户名, MsgLevel.Error);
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

        private void 客户端登录窗口_Load(object sender, EventArgs e)
        {
            客户端主窗口 F_主窗口;
            F_主窗口 = (客户端主窗口)this.Owner;
            m_排队服务器IP = F_主窗口.m_排队服务器信息["IP"].ToString();
            m_排队服务器用户名 = F_主窗口.m_排队服务器信息["User"].ToString();
            m_排队服务器密码 = F_主窗口.m_排队服务器信息["Password"].ToString();
            string l_自动登录 = F_主窗口.m_排队服务器信息["AutoLogin"].ToString();
            if (l_自动登录 == "true")
            {
                m_是否验证成功 = Login(m_排队服务器用户名, m_排队服务器密码);
                if (m_是否验证成功)
                {
                    this.Close();
                }
            }
        }
    }
}
