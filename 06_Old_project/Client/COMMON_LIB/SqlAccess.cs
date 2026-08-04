using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using MySql.Data.MySqlClient;

namespace COMLIB
{
    public class SqlAccess
    {
       
        /// <summary>
        /// 连接字符串
        /// </summary>
        //public static readonly string connectionStr1 = new MySQLConnectionString("localhost", "HQJQServer", "root", "111111").AsString;
        //conn.Open();

        //以下两行很重要，不然中文显示为乱码

        // MySQLCommand commn = new MySQLCommand("set names gb2312", conn);

        //commn.ExecuteNonQuery();

        public SqlAccess()
        {

        }
        private string connectionStr;
        public void SetConnectionStr(string server, string port,string database, string login, string pass)
        {
            //connectionStr =Data Source= myServerAddress;Initial Catalog = myDataBase;User Id = myUsername;Password = myPassword;;
            //connectionStr = string.Format("Data Source={0};User Id={1};Password={2};Initial Catalog ={3};", server, login, pass, database);
            MySqlConnectionStringBuilder s = new MySqlConnectionStringBuilder();
            s.Server = server;
            s.Port = uint.Parse(port);
            s.Database = database;
            s.UserID = login;
            s.Password = pass;
            s.CharacterSet = "utf8";
            connectionStr = s.ConnectionString;
            
        }

        public bool IsConnected()
        {
            bool isCon = false;

            System.Data.SqlClient.SqlConnection conn = new SqlConnection(connectionStr);
            try
            {
                conn.Open();
                isCon = true;
            }
            catch
            {
                isCon = false;
            }
            finally
            {
                conn.Close();
            }

            return isCon;
        }


        /// <summary>
        /// 获取DataTable
        /// </summary>
        /// <param name="cmdText">sql语句</param>
        /// <returns>根据sql语句选出的DataTable</returns>
        public DataTable GetDataTable(string cmdText)
        {
            return GetDataTable(connectionStr, CommandType.Text, cmdText, null);
        }

        /// <summary>
        /// 获取DataTable
        /// </summary>
        /// <param name="connectionString">连接字符串</param>
        /// <param name="cmdType">命令类型</param>
        /// <param name="cmdText">命令</param>
        /// <param name="commandParameters">命令参数</param>
        /// <returns>根据命令选出的DataTable</returns>
        public DataTable GetDataTable(string connectionString, CommandType cmdType, string cmdText, params SqlParameter[] commandParameters)
        {
            MySqlCommand cmd = new MySqlCommand("set names gb2312");
            
            DataTable dt = new DataTable();    
           
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                PrepareCommand(cmd, conn, null, cmdType, cmdText, commandParameters);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.MissingSchemaAction = MissingSchemaAction.AddWithKey;
                adapter.Fill(dt);
                conn.Close();
                return dt;
            }
        }

        /// <summary>
        /// 获取DataSet
        /// </summary>
        /// <param name="cmdText">sql语句</param>
        /// <returns>根据命令选出的DataSet</returns>
        public DataSet GetDataSet(string cmdText)
        {
            return GetDataSet(connectionStr, CommandType.Text, cmdText, null);
        }

        public DataSet GetDataSet(string connectionString, CommandType cmdType, string cmdText, params SqlParameter[] commandParameters)
        {
            MySqlCommand cmd = new MySqlCommand("set names gb2312");
            DataSet ds = new DataSet();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                PrepareCommand(cmd, conn, null, cmdType, cmdText, commandParameters);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(ds);
                conn.Close();
                return ds;
            }
        }

        public int ExecuteNonQuery(string cmdText)
        {
            return ExecuteNonQuery(connectionStr, CommandType.Text, cmdText, null);
        }

        public int ExecuteNonQuery(string connectionString, CommandType cmdType, string cmdText, params SqlParameter[] commandParameters)
        {
            MySqlCommand cmd = new MySqlCommand("set names gb2312");
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                PrepareCommand(cmd, conn, null, cmdType, cmdText, commandParameters);
                int val = cmd.ExecuteNonQuery();
                cmd.Parameters.Clear();
                conn.Close();
                return val;
            }

        }

        public int ExecuteNonQuery(MySqlConnection connection, CommandType cmdType, string cmdText, params SqlParameter[] commandParameters)
        {
            MySqlCommand cmd = new MySqlCommand();
            PrepareCommand(cmd, connection, null, cmdType, cmdText, commandParameters);
            int val = cmd.ExecuteNonQuery();
            cmd.Parameters.Clear();

            return val;
        }


        /// <summary>
        /// Prepare a command for execution
        /// </summary>
        /// <param name="cmd">SqlCommand object</param>
        /// <param name="conn">SqlConnection object</param>
        /// <param name="trans">SqlTransaction object</param>
        /// <param name="cmdType">Cmd type e.g. stored procedure or text</param>
        /// <param name="cmdText">Command text, e.g. Select * from Products</param>
        /// <param name="cmdParms">SqlParameters to use in the command</param>
        private void PrepareCommand(MySqlCommand cmd, MySqlConnection conn, MySqlTransaction trans, CommandType cmdType, string cmdText, SqlParameter[] cmdParms)
        {

            try
            {
                if (conn.State != ConnectionState.Open)
                    conn.Open();

                cmd.Connection = conn;
                cmd.CommandText = cmdText;

                if (trans != null)
                    cmd.Transaction = trans;

                cmd.CommandType = cmdType;

                if (cmdParms != null)
                {
                    foreach (SqlParameter parm in cmdParms)
                        cmd.Parameters.Add(parm);
                }
            }
            catch (Exception ex)
            {

                throw (ex);
            }
        }

        /// <summary>
        ///大批量数据插入,返回成功插入行数
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <param name="table">数据表</param>
        /// <returns>返回成功插入行数</returns>
        public int BatchInsert(DataTable dt,string table)
        {               
            if (dt.Rows.Count == 0) return 0;
            int insertCount = 0;
            string tmpPath = Path.GetTempFileName();
            string csv = DataTableToCsv(dt);
            File.WriteAllText(tmpPath, csv);
            using (MySqlConnection conn = new MySqlConnection(connectionStr))
            {
                MySqlTransaction tran = null;
                try
                {
                    conn.Open();
                    tran = conn.BeginTransaction();
                    MySqlBulkLoader bulk = new MySqlBulkLoader(conn)
                    {
                        FieldTerminator = ",",
                        FieldQuotationCharacter = '"',
                        EscapeCharacter = '"',
                        LineTerminator = "\r\n",
                        FileName = tmpPath,
                        NumberOfLinesToSkip = 0,
                        TableName = table,
                    };                    

                    bulk.Columns.AddRange(dt.Columns.Cast<DataColumn>().Select(colum => colum.ColumnName).ToList().ToArray());
                    insertCount = bulk.Load();
                    tran.Commit();
                    conn.Close();
                }
                catch (MySqlException ex)
                {
                    if (tran != null)
                    {                        
                        tran.Rollback();
                    }
                    if (conn != null)
                    {
                        conn.Close();
                    }
                    throw ex;
                }
            }         
            File.Delete(tmpPath);
            return insertCount;
        }

        /// <summary>
        ///将DataTable转换为标准的CSV
        /// </summary>
        /// <param name="table">数据表</param>
        /// <returns>返回标准的CSV</returns>
        private static string DataTableToCsv(DataTable table)
        {
            //以半角逗号（即,）作分隔符，列为空也要表达其存在。
            //列内容如存在半角逗号（即,）则用半角引号（即""）将该字段值包含起来。
            //列内容如存在半角引号（即"）则应替换成半角双引号（""）转义，并用半角引号（即""）将该字段值包含起来。
            StringBuilder sb = new StringBuilder();
            DataColumn colum;
            foreach (DataRow row in table.Rows)
            {
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    colum = table.Columns[i];
                    if (i != 0) sb.Append(",");
                    if (colum.DataType == typeof(string) && row[colum].ToString().Contains(","))
                    {
                        sb.Append("\"" + row[colum].ToString().Replace("\"", "\"\"") + "\"");
                    }
                    else sb.Append(row[colum].ToString());
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
