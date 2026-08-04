using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Configuration;
using System.Xml;
using System.Collections;

namespace COMLIB
{
    public class SettingManager
    {

        /// <summary>
        /// 处理XML的配置文件
        /// </summary>


        private static XmlDocument xmlDoc;
        private static string xmlFile;
        public static string XmlFile
        {
            set { xmlFile = value; }
            get { return xmlFile; }
        }
        private static string _appconfig = null;

        /// <summary>
        /// 获取或设置需要配置或读取的App.Config的文件名，若赋值为空（或未曾赋值）则下次读取该属性将取得调用方的EXE的默认config，否则返回上次设置的值。
        /// </summary>
        public static string AppConfig
        {
            get
            {
                if (string.IsNullOrEmpty(_appconfig))
                {
                    string appconfig = System.Environment.CommandLine.ToLower();
                    bool blStart = appconfig.StartsWith("\"");
                    appconfig = appconfig.Substring(blStart ? 1 : 0);
                    int idx = appconfig.IndexOf(".vshost.exe" + (blStart ? "\" " : " "));
                    if (idx == -1)
                        idx = appconfig.IndexOf(".exe" + (blStart ? "\" " : " "));
                    if (idx == -1)
                    {
                        throw new Exception("Can't get exe file path from the command line in environment.");
                    }
                    else
                        appconfig = appconfig.Substring(0, idx) + ".exe.config";
                    _appconfig = appconfig;
                }
                return _appconfig;
            }
            set
            {
                _appconfig = value;
            }
        }
        public SettingManager()
        {
        }

        public SettingManager(string xml)
        {
            xmlDoc = new XmlDocument();
            xmlDoc.Load(xml);
            XmlFile = xml;
        }
        /// <summary>
        /// 取到Setting中的某节的内容如：<Service></Service><DBServer></DBServer>
        /// </summary>
        /// <param name="tagName">可以同时传入多个小节名字如：Service;DBServer</param>
        /// <returns></returns>
        public static Hashtable GetSetting(string tagName)
        {
            string[] tags;
            if (xmlDoc == null)
            {
                xmlDoc = new XmlDocument();
                xmlDoc.Load(AppDomain.CurrentDomain.BaseDirectory + xmlFile);
            }

            Hashtable setting = new Hashtable();
            if (tagName.IndexOf(';') > 0)
            {
                tags = tagName.Split(';');
            }
            else
            {
                tags = new string[1];
                tags[0] = tagName;
            }
            foreach (string tag in tags)
            {
                XmlNodeList list = xmlDoc.GetElementsByTagName(tag);

                foreach (XmlNode node in list[0].ChildNodes)
                {
                    if (node is XmlComment)
                        continue;

                    setting.Add(node.Name, node.InnerText);
                }
            }
            return setting;
        }
        public static Hashtable GetSettingTL(string tagName)
        {
            string[] tags;
            if (xmlDoc == null)
            {
                xmlDoc = new XmlDocument();
                xmlDoc.Load(AppDomain.CurrentDomain.BaseDirectory + xmlFile);
            }

            Hashtable setting = new Hashtable();
            if (tagName.IndexOf(';') > 0)
            {
                tags = tagName.Split(';');
            }
            else
            {
                tags = new string[1];
                tags[0] = tagName;
            }
            int index = 0;
            foreach (string tag in tags)
            {
                XmlNodeList list = xmlDoc.GetElementsByTagName(tag);

                foreach (XmlNode node in list[0].ChildNodes)
                {
                    if (node is XmlComment)
                        continue;

                    setting.Add(node.Name + index++.ToString(), node.InnerText);
                }
            }
            return setting;
        }
        
        public static bool SetSetting(string tagName, string nodeName, string nodeText)
        {
            string[] tags;
            if (xmlDoc == null)
            {
                xmlDoc = new XmlDocument();
                xmlDoc.Load(AppDomain.CurrentDomain.BaseDirectory + xmlFile);
            }


            if (tagName.IndexOf(';') > 0)
            {
                tags = tagName.Split(';');
            }
            else
            {
                tags = new string[1];
                tags[0] = tagName;
            }
            foreach (string tag in tags)
            {
                XmlNodeList list = xmlDoc.GetElementsByTagName(tag);

                foreach (XmlNode node in list[0].ChildNodes)
                {
                    if (node is XmlComment)
                        continue;

                    if (node.Name == nodeName)
                    {
                        node.InnerText = nodeText;

                    }
                }
            }

            xmlDoc.Save(AppDomain.CurrentDomain.BaseDirectory + XmlFile);
            return true;
        }
        public static Hashtable GetAppSetting(string tagName)
        {
            string[] tags;
            Hashtable setting = new Hashtable();
            if (tagName.IndexOf(';') > 0)
            {
                tags = tagName.Split(';');
            }
            else
            {
                tags = new string[1];
                tags[0] = tagName;
            }
            foreach (string tag in tags)
            {
                string tagKey, tagValue;
                tagKey = tag.Substring(0, tag.IndexOf('='));
                tagValue = tag.Substring(tag.IndexOf('=') + 1);
                setting.Add(tagKey, tagValue);
            }
            return setting;
        }

        public static void EncryptConnectString(string connName,string providerName)
        {
            string encrypStr = Encodebase64(System.Text.Encoding.Default.HeaderName, SettingManager.GetConnectionStringsConfig(connName));
            SettingManager.UpdateConnectionStringsConfig(connName, encrypStr, providerName,true);
        }

        public static string DecryptConnectString(string connName)
        {
            string connStr ="";
            connStr = SettingManager.Decodebase64(System.Text.Encoding.Default.HeaderName,GetConnectionStringsConfig(connName));
            return connStr;
        }

        public static bool GetConnectionStringsProtectedStatus(string connectionName)
        {
            bool isProtected = ConfigurationManager.ConnectionStrings[connectionName].LockItem;
            return isProtected;
        }

        ///<summary>
        ///依据连接串名字connectionName返回数据连接字符串
        ///</summary>
        ///<param name="connectionName"></param>
        ///<returns></returns>
        public static string GetConnectionStringsConfig(string connectionName)
        {
            string connectionString =
                    ConfigurationManager.ConnectionStrings[connectionName].ConnectionString.ToString();
            Console.WriteLine(connectionString);
            return connectionString;
        }       
        ///<summary>
        ///更新连接字符串
        ///</summary>
        ///<param name="newName">连接字符串名称</param>
        ///<param name="newConString">连接字符串内容</param>
        ///<param name="newProviderName">数据提供程序名称</param>
        public static void UpdateConnectionStringsConfig(string newName, string newConString, string newProviderName,bool lockItem)
        {
            bool isModified = false;    //记录该连接串是否已经存在
            //如果要更改的连接串已经存在
            if (ConfigurationManager.ConnectionStrings[newName] != null)
            {
                isModified = true;
            }
            //新建一个连接字符串实例
            ConnectionStringSettings mySettings =
                new ConnectionStringSettings(newName, newConString, newProviderName);

            // 打开可执行的配置文件*.exe.config
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
               // ConfigurationManager.OpenExeConfiguration(AppConfig);
            // 如果连接串已存在，首先删除它
            if (isModified)
            {
                config.ConnectionStrings.ConnectionStrings.Remove(newName);
            }
            // 将新的连接串添加到配置文件中.
            config.ConnectionStrings.ConnectionStrings.Add(mySettings);
            config.ConnectionStrings.ConnectionStrings.LockItem = lockItem;
            // 保存对配置文件所作的更改
            config.Save();
            //config.SaveAs(AppConfig);
            // 强制重新载入配置文件的ConnectionStrings配置节
            ConfigurationManager.RefreshSection("connectionStrings");
        }

        ///<summary>
        ///返回＊.exe.config文件中appSettings配置节的value项
        ///</summary>
        ///<param name="strKey"></param>
        ///<returns></returns>
        public static string GetAppConfig(string strKey)
        {
            foreach (string key in ConfigurationManager.AppSettings)
            {
                if (key == strKey)
                {
                    return ConfigurationManager.AppSettings[strKey];
                }
            }
            return null;
        }
        ///<summary>
        ///在＊.exe.config文件中appSettings配置节增加一对键、值对
        ///</summary>
        ///<param name="newKey"></param>
        ///<param name="newValue"></param>
        public static void UpdateAppConfig(string newKey, string newValue)
        {
            bool isModified = false;
            foreach (string key in ConfigurationManager.AppSettings)
            {
                if (key == newKey)
                {
                    isModified = true;
                }
            }

            // Open App.Config of executable
            Configuration config =
                ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            // You need to remove the old settings object before you can replace it
            if (isModified)
            {
                config.AppSettings.Settings.Remove(newKey);
            }
            // Add an Application Setting.
            config.AppSettings.Settings.Add(newKey, newValue);
            // Save the changes in App.config file.
            config.Save(ConfigurationSaveMode.Modified);
            // Force a reload of a changed section.
            ConfigurationManager.RefreshSection("appSettings");
        }

        /*
 5.加密配置文件
 此节代码参照Dariush Tasdighi所著文章《Encrypt and Decrypt of ConnectionString in app.config and/or web.config!》，原文载于http://www.codeproject.com/useritems/Configuration_File.asp。
 请注意：(1)要使用以下的代码访问app.config文件，除添加引用System.Configuration外，还必须在项目添加对System.Configuration.dll的引用; (2)以下示例代码中的DPAPI提供程序为“DataProtectionConfigurationProvider”，这是一种基于机器名和当前用户密码的加密方式。如果计划在多台服务器（Web 场合）上使用相同的加密配置文件，则只有通过 RSAProtectedConfigurationProvider 才能导出加密密钥，并将其导入其他服务器。(3)加密后的配置文件不需要解密即可用上述方法直接读取。
 5.1 加密connectionStrings配置节
         * \*/
        ///<summary>
        ///加密配置文件中的ConnectionString节
        ///</summary>
        ///<param name="protect">true为加密，false为解密</param>
        private static void ConnectionStringProtection(string pathName, bool protect)
        {
            //取得当前程序的执行路径
            //string pathName = Application.ExecutablePath;
            // 定义Dpapi提供程序的名称.
            string strProvider = "DataProtectionConfigurationProvider";

            System.Configuration.Configuration oConfiguration = null;
            System.Configuration.ConnectionStringsSection oSection = null;

            try
            {
                // 打开配置文件，并取得connectionStrings配置节.
                oConfiguration =
                        System.Configuration.ConfigurationManager.OpenExeConfiguration(pathName);

                if (oConfiguration != null)
                {
                    bool blnChanged = false;
                    oSection = oConfiguration.GetSection("connectionStrings") as
                        System.Configuration.ConnectionStringsSection;

                    if (oSection != null)
                    {
                        if ((!(oSection.ElementInformation.IsLocked)) && (!(oSection.SectionInformation.IsLocked)))
                        {
                            if (protect)
                            {
                                if (!(oSection.SectionInformation.IsProtected))
                                {
                                    blnChanged = true;
                                    // 加密connectionStrings配置节.
                                    oSection.SectionInformation.ProtectSection(strProvider);
                                }
                            }
                            else
                            {
                                if (oSection.SectionInformation.IsProtected)
                                {
                                    blnChanged = true;
                                    // 解密connectionStrings配置节.
                                    oSection.SectionInformation.UnprotectSection();
                                }
                            }
                        }

                        if (blnChanged)
                        {
                            // 如果connectionStrings配置节被更改，则强制保存它.
                            oSection.SectionInformation.ForceSave = true;
                            // 保存对connectionStrings配置节的更改.
                            oConfiguration.Save();
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                throw (ex);
            }
            finally
            {
            }
        }
        ///<summary>
        ///加密配置文件中的AppSettings配置节
        ///</summary>
        ///<param name="protect">true为加密，false为解密</param>
        private static void AppSettingProtection(string pathName, bool protect)
        {
            //取得当前程序的执行路径
            //string pathName = Application.ExecutablePath;
            // Define the Dpapi provider name.
            string strProvider = "DataProtectionConfigurationProvider";

            System.Configuration.Configuration oConfiguration = null;
            System.Configuration.AppSettingsSection oSection = null;

            try
            {
                // Open the configuration file and retrieve the connectionStrings section.
                oConfiguration =
                    System.Configuration.ConfigurationManager.OpenExeConfiguration(pathName);

                if (oConfiguration != null)
                {
                    bool blnChanged = false;
                    oSection = oConfiguration.GetSection("appSettings") as
                        System.Configuration.AppSettingsSection;

                    if (oSection != null)
                    {
                        if ((!(oSection.ElementInformation.IsLocked)) &&
                             (!(oSection.SectionInformation.IsLocked)))
                        {
                            if (protect)
                            {
                                if (!(oSection.SectionInformation.IsProtected))
                                {
                                    blnChanged = true;
                                    // Encrypt the section.
                                    oSection.SectionInformation.ProtectSection(strProvider);
                                }
                            }
                            else
                            {
                                if (oSection.SectionInformation.IsProtected)
                                {
                                    blnChanged = true;
                                    // Remove encryption.
                                    oSection.SectionInformation.UnprotectSection();
                                }
                            }
                        }

                        if (blnChanged)
                        {
                            // Indicates whether the associated configuration section will be saved even   
                            // if it has not been modified.
                            oSection.SectionInformation.ForceSave = true;
                            // Save the current configuration.
                            oConfiguration.Save();
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                throw (ex);
            }
            finally
            {
            }
        }


        private static string Encodebase64(string code_type, string code)
        {
            string encode = "";
            byte[] bytes = Encoding.GetEncoding(code_type).GetBytes(code);
            try
            {
                encode = Convert.ToBase64String(bytes);

            }
            catch
            {
                encode = code;
            }

            return encode;
        }

        private static string Decodebase64(string code_type, string code)
        {
            string decode = "";
            byte[] bytes = Convert.FromBase64String(code);
            try
            {
                decode = Encoding.GetEncoding(code_type).GetString(bytes);
            }
            catch
            {
                decode = code;
            }
            return decode;
        }



    }
}
