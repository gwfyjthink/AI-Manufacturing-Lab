using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Client
{

    public class C_用户
    {
        //public List<C_单位> attachObjectEx = new List<C_单位>();
        public string code;
    }

    public class C_单位列表
    {
        public List<C_单位> attachObjectEx = new List<C_单位>();
		public string code;
    }
    public class C_单位
	{
        public int id;
        public string code;
        public string name;
        public string address;
        public string tel;
        public string post;
        public string master_codes;
        public int sort_index;
        public bool enabled;
        public string web_host;
        public string wechat_account;
        public string appointment_notice;
        public string enqueue_notice;
    }

    public class C_部门列表
    {
        public List<C_部门> attachObjectEx = new List<C_部门>();
        public string code;
    }
    public class C_部门
    {
        public int id;
        public string code;
        public string name;
        public string alias_name;
        public string company_code;
        public int sort_index;
        public int number_of_personnel;
        public string master_names;
        public string master_telephones;

        public string description; 
        public bool queue_flag;
        public string evaluator_logo;

    
        public string evaluate_items;
        public string employee_fields;
        public string evaluator_background;
        public string evaluator_suspend_background;


        public int evaluator_timeout;
        public string recording_action_code;
        public string bookable;
        public bool party_member_model_flag;
        public string womencivilization_code;
        public string slogan;
        public List<C_业务组> groups = new List<C_业务组>();

    }
    public class C_业务组
    {
        public int id;
        public string code;
        public string name;
        public string alias_name;
        public string prefix;
        
        public int minimum_sequence;
        public int maximum_sequence;
        public int max_waiting_of_realtime;
        public int wait_timeout_minute;
        public int service_timeout_minute;

        public string report_file;
        public int number_of_copies;
        public int priority_weights;

        public string voice_formula;
        public string dept_code;
        public int average_service_minute;        
        public string keywords;
        public string area_code;
        public string description;
        public string group_type_codes;

        public int waiting_count;
        public int queuing_count;

        public bool enabled;
        public bool bookable;
        public bool queueable;
        public int sequence_length;
        public int sort_index;
        public int readly_quantity;
        public bool predistribution_counter;
    }

    public class C_窗口列表
    {
        public List<C_窗口> attachObjectEx = new List<C_窗口>();
        public string code;
    }
    public class C_窗口
    {
        public int id;
        public string code;
        public string name;
        public string alias_name;
        public int client_id;      
        public string client_address;
        public int led_id;
        public string evaluator_address;
        public string group_codes;
        public string display_formula;
        public string dept_code;
        public bool online_flag;
        public string status_code;
        public string last_login_time;
        public string evaluator_emp_code;
        public bool enabled;
        public bool multigroup_flag;
        public bool free_appraise;
        public string keywords;
        public string default_employee_code;
        public bool comet_flag;
        public bool evaluator_enabled;
        public string evaluator_home;
        public string led_outofservice_text;

        public string led_welcome_text;
        public string processing_formula;
        public string f1_function_code;

        public string f2_function_code;
        public string f3_function_code;
        public string wizard_icon;

        public string layout_code;
        public string client_layout_code;
        public string evaluator_layout_code;

        public bool front_flag;
        public int standby_quantity;
        public string cctv_server_ip;

        public int cctv_channel;
        public string cctv_username;
        public string cctv_password;
      
        public string last_active_time;
        public string displayer_address;
        public string default_group_codes;
        public bool actived;
    }

    public class C_等候人数
    {
        public int attachObject = 0;
        public string code;
    }
    public class C_员工
    {
        public C_员工信息 attachObjectEx = new C_员工信息();
        public string code;
    }
    public class C_员工信息
    {
        public int id;
        public string code;
        public string name;
        
    }
    public class C_已呼叫列表
    {
        public List<C_已呼叫信息> attachObjectEx = new List<C_已呼叫信息>();
        public string code;
    }
    public class C_已呼叫信息
    {
        public int id;
        public string code;
        public string full_sequence;
        public string name;
        public string creation_time;
        public string source;

    }
    public class C_等候者列表
    {
        public List<C_等候者信息> attachObjectEx = new List<C_等候者信息>();
        public string code;
    }
    public class C_等候者信息
    {
        public int id;
        public string code;
        public string full_sequence;
        public string name;
        public string creation_time;
        public string source;
    }
    public class C_排队队列列表
    {
        public List<C_队列信息> attachObjectEx = new List<C_队列信息>();
        public string code;
    }
    public class C_队列信息
    {
        public int id;
        public string code;
        public string name;

    }
}
