using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using System.Collections;

namespace COMLIB
{
    public class SettingLoader
    {
        public string RunningFolder
        { 
            get
            {
                return AppDomain.CurrentDomain.BaseDirectory;
            }
        }

        private XmlDocument xmlDoc;

        public  SettingLoader(string xml)
        {
            xmlDoc = new XmlDocument();
            xmlDoc.Load(RunningFolder + xml);
        }
        /// <summary>
        /// 取到Setting中的某节的内容如：<Service></Service><DBServer></DBServer>
        /// </summary>
        /// <param name="tagName">可以同时传入多个小节名字如：Service;DBServer</param>
        /// <returns></returns>
        public Hashtable GetSetting(string tagName)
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

    }
}
