using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZHApp.Helpers
{
    public static class SqlSugarHelper
    {
        public static SqlSugarScope Db = new SqlSugarScope(new ConnectionConfig()
        {
            ConnectionString = "server=localhost;Database=zhapp;Uid=root;Pwd=root;AllowLoadLocalInfile=true",
            DbType = DbType.MySql,
            IsAutoCloseConnection = true
        },
       db => {

           db.Aop.OnLogExecuting = (sql, pars) =>
           {
               Console.WriteLine(UtilMethods.GetNativeSql(sql, pars));
           };
       });
    }
}
