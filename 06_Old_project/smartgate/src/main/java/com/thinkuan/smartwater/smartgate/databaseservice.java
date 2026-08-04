package com.thinkuan.smartwater.smartgate;
import java.sql.*;
import java.text.SimpleDateFormat;

import org.eclipse.paho.client.mqttv3.MqttMessage;
public class databaseservice {
	 String JDBC_DRIVER = "com.mysql.jdbc.Driver";  
     String DB_URL = "jdbc:mysql://localhost:3306/metrowater";
     String USER = "root";
     String PASS = "root";
	 Connection conn = null;
    public void closedb()
    {
    	
    }
	public void opendb() {
		// TODO Auto-generated method stub
		 
		System.out.println("test mysql");
		
	      Statement stmt = null;
	        try{
	            // 注册 JDBC 驱动
	            Class.forName(JDBC_DRIVER);
	        
	            // 打开链接
	            System.out.println("连接数据库...");
	            conn = DriverManager.getConnection(DB_URL,USER,PASS);
	        
	      
	        }catch(SQLException se){
	            // 处理 JDBC 错误
	            se.printStackTrace();
	        }catch(Exception e){
	            // 处理 Class.forName 错误
	            e.printStackTrace();
	        }
	        
	        System.out.println("connect opened!");
	}
	public void SaveMsg(String topic, MqttMessage message)
	{
		// TODO Auto-generated method stub
		Date time = new Date(System.currentTimeMillis());
		SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss");
		String current = sdf.format(time);
		
		 String sql =  "INSERT INTO MqttMsgInput(topic,msg,tm)" +
				 		"VALUES('" + topic + "','" + message + "','" + current + "')";
 
		 System.out.println(sql);
	        try{
	            PreparedStatement ps = conn.prepareStatement(sql);            
	            int i = ps.executeUpdate();	   
	            System.out.println("添加成功！");
	        }catch(SQLException se){
	            // 处理 JDBC 错误
	            se.printStackTrace();
	        } 
	        System.out.println("inserted!");
	}

}
