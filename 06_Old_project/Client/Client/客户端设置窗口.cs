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
    public partial class 客户端设置窗口 : Form
    {
        客户端主窗口 F_主窗口;
        C_单位列表 m_单位列表;
        C_部门列表 m_部门列表;
        C_窗口列表 m_窗口列表;
        string m_排队服务器IP = "";
        string m_排队服务器用户名 = "";
        string m_排队服务器密码 = "";
        string m_单位编号 = "";
        string m_部门编号 = "";
        string m_窗口编号 = "";
        public 客户端设置窗口()
        {
            InitializeComponent();
          
        }
        private void 客户端设置窗口_Load(object sender, EventArgs e)
        {
            F_主窗口 = (客户端主窗口)this.Owner;
            m_排队服务器IP = F_主窗口.m_排队服务器信息["IP"].ToString();
            m_排队服务器用户名 = F_主窗口.m_排队服务器信息["User"].ToString();
            m_排队服务器密码 = F_主窗口.m_排队服务器信息["Password"].ToString();
            f_初始化单位列表();
            f_初始化设置界面();
            
        }
        bool f_初始化设置界面()
        {
            try
            {              
                
                客户端设置窗口_所属单位选择框.Text = F_主窗口.m_排队服务器信息["Unit"].ToString();
                客户端设置窗口_所属部门选择框.Text = F_主窗口.m_排队服务器信息["Department"].ToString();
                客户端设置窗口_所属窗口选择框.Text = F_主窗口.m_排队服务器信息["Window"].ToString();

                客户端设置窗口_排队服务器输入框.Text = m_排队服务器IP;
                客户端设置窗口_用户名输入框.Text = m_排队服务器用户名;
                客户端设置窗口_密码输入框.Text = m_排队服务器密码;
                
                客户端设置窗口_轮训间隔数值.Text = F_主窗口.m_排队服务器信息["TrainingInterval"].ToString();
                客户端设置窗口_呼叫间隔数值.Text = F_主窗口.m_排队服务器信息["CallInterval"].ToString(); 

                string l_自动登录 = F_主窗口.m_排队服务器信息["AutoLogin"].ToString();
                if (l_自动登录 == "true")
                {
                    客户端设置窗口_自动登录选中.Checked = true;
                }
                else
                {
                    客户端设置窗口_自动登录选中.Checked = false;
                }
                        
                return true;
            }
            catch(Exception ex)
            {
                Log.Instance.LogWrite("f_初始化设置界面错误:"+ex.Message, MsgLevel.Error);
                return false;
            }
        }
        bool f_初始化单位列表()
        {
            try
            {
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/GetCompanys";
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_单位列表_XML = new XmlDocument();
                    l_单位列表_XML.LoadXml(t.Result);
                    m_单位列表 = Deserialize<C_单位列表>(l_单位列表_XML.InnerText);
                    客户端设置窗口_所属单位选择框.Items.Clear();
                    foreach (C_单位 l_单位 in m_单位列表.attachObjectEx)
                    {
                        客户端设置窗口_所属单位选择框.Items.Add(l_单位.name);
                    }
                    客户端设置窗口_所属单位选择框.SelectedIndex = 0;
                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("初始化单位列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("初始化单位列表错误,错误内容:" + ex.Message, MsgLevel.Error);
                return false;
            }
        }
        bool f_获取单位所属部门列表(string i_单位编号)
        {  

            try
            {
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/GetDepts?companyCode=" + i_单位编号;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_部门列表_XML = new XmlDocument();
                    l_部门列表_XML.LoadXml(t.Result);
                    m_部门列表 = Deserialize<C_部门列表>(l_部门列表_XML.InnerText);
                    客户端设置窗口_所属部门选择框.Items.Clear();
                    foreach (C_部门 l_部门 in m_部门列表.attachObjectEx)
                    {
                        客户端设置窗口_所属部门选择框.Items.Add(l_部门.name);
                    }
                    客户端设置窗口_所属部门选择框.SelectedIndex = 0;                    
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

        bool f_获取部门所属窗口列表(string i_部门编号)
        {
            try
            {
                HttpClient httpClient = new HttpClient();
                string url = m_排队服务器IP + "/service/queue.asmx/GetCountersByDept?deptCode=" + i_部门编号;
                HttpResponseMessage response;
                response = httpClient.GetAsync(url).Result;
                if (response.IsSuccessStatusCode)
                {
                    Task<string> t = response.Content.ReadAsStringAsync();
                    XmlDocument l_窗口列表_XML = new XmlDocument();
                    l_窗口列表_XML.LoadXml(t.Result);
                    m_窗口列表 = Deserialize<C_窗口列表>(l_窗口列表_XML.InnerText);
                    客户端设置窗口_所属窗口选择框.Items.Clear();
                    foreach (C_窗口 l_窗口 in m_窗口列表.attachObjectEx)
                    {
                        客户端设置窗口_所属窗口选择框.Items.Add(l_窗口.name);
                    }
                    客户端设置窗口_所属窗口选择框.SelectedIndex = 0;
                    return true;
                }
                else
                {
                    Log.Instance.LogWrite("获取窗口列表-response.IsSuccessStatusCode=false", MsgLevel.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Instance.LogWrite("获取窗口列表错误, 错误内容:" + ex.Message, MsgLevel.Error);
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
      
        private void 客户端设置窗口_所属部门选择框_SelectedIndexChanged(object sender, EventArgs e)
        {
           
            f_获取窗口列表();
           
        }
        private void f_获取窗口列表()
        {
            m_部门编号 = m_部门列表.attachObjectEx[客户端设置窗口_所属部门选择框.SelectedIndex].code;
            f_获取部门所属窗口列表(m_部门编号);
        }
        private void 客户端设置窗口_所属单位选择框_SelectedIndexChanged(object sender, EventArgs e)
        {
            m_单位编号 = m_单位列表.attachObjectEx[客户端设置窗口_所属单位选择框.SelectedIndex].code;
            f_获取单位所属部门列表(m_单位编号);
        }

        private void 客户端设置窗口_取消按钮_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void 客户端设置窗口_保存按钮_Click(object sender, EventArgs e)
        {
            try
            {
                if (客户端设置窗口_自动登录选中.Checked == true)
                {

                    SettingManager.SetSetting("QueueServer", "AutoLogin", "true");

                }
                else
                {
                    SettingManager.SetSetting("QueueServer", "AutoLogin", "false");
                }

                SettingManager.SetSetting("QueueServer", "TrainingInterval", 客户端设置窗口_轮训间隔数值.Text);
                SettingManager.SetSetting("QueueServer", "CallInterval", 客户端设置窗口_呼叫间隔数值.Text);
                SettingManager.SetSetting("QueueServer", "Unit", 客户端设置窗口_所属单位选择框.Text);
                SettingManager.SetSetting("QueueServer", "UnitCode", m_单位编号);
                SettingManager.SetSetting("QueueServer", "Department", 客户端设置窗口_所属部门选择框.Text);
                SettingManager.SetSetting("QueueServer", "DepartmentCode", m_部门编号);
                SettingManager.SetSetting("QueueServer", "Window", 客户端设置窗口_所属窗口选择框.Text);
                SettingManager.SetSetting("QueueServer", "WindowCode", m_窗口编号);
            }
            catch(Exception ex)
            {
                Log.Instance.LogWrite("客户端设置窗口_保存按钮错误:" + ex.Message, MsgLevel.Error);
            }
        }

        private void 客户端设置窗口_所属窗口选择框_SelectedIndexChanged(object sender, EventArgs e)
        {
            m_窗口编号 = m_窗口列表.attachObjectEx[客户端设置窗口_所属窗口选择框.SelectedIndex].code;
        }
    }
}
