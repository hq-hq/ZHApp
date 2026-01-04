using CommunityToolkit.Mvvm.ComponentModel;
using Masuit.Tools.Hardware;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using ZHApp.Helpers;
using ZHApp.Models;
using Menu = ZHApp.Models.Menu;

namespace ZHApp.ViewModels
{
   public partial class ShellViewModel: ObservableObject
    {
        public ShellViewModel() 
        {
            InitData();
            // 确保数据库表存在
            //InitializeDatabase();
        }

        private void InitData()
        {
            if (false)
            {
                // 建库
                //SqlSugarHelper.Db.DbMaintenance.CreateDatabase();
                // 建表
                //SqlSugarHelper.Db.CodeFirst.InitTables<FaultCode>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<User>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<Devices>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<DeviceRealtimeHistory>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<DeviceStatusHistory>();


                //SqlSugarHelper.Db.CodeFirst.InitTables<DeviceThresholds>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<RemoteGuidance>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<DeviceAlarmHistory>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<RemoteGuidance>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<FaultCode>();
                //SqlSugarHelper.Db.CodeFirst.InitTables<GuidanceMedia>();
            }
            if (false)
            {
                var menuList = new List<Menu>();
                menuList.Add(new Menu()
                {
                    MenuName = "首页",
                    Icon = "Home",
                    View = "IndexView",
                    Sort = 1,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "设备总控",
                    Icon = "Devices",
                    View = "DeviceView",
                    Sort = 2,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "配方管理",
                    Icon = "AirFilter",
                    View = "FormulaView",
                    Sort = 3,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "参数管理",
                    Icon = "AlphabetCBoxOutline",
                    View = "ParamsView",
                    Sort = 4,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "数据查询",
                    Icon = "DataUsage",
                    View = "DataQueryView",
                    Sort = 5,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "数据趋势",
                    Icon = "ChartFinance",
                    View = "ChartView",
                    Sort = 6,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "报表管理",
                    Icon = "FileReport",
                    View = "ReportView",
                    Sort = 7,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "日志管理",
                    Icon = "NotebookOutline",
                    View = "LogView",
                    Sort = 8,
                });
                menuList.Add(new Menu()
                {
                    MenuName = "用户管理",
                    Icon = "UserMultipleOutline",
                    View = "UserView",
                    Sort = 9,
                });

                SqlSugarHelper.Db.Insertable(menuList).ExecuteCommand();
            }

            if (false)
            {
                var userList = new List<User>();
                userList.Add(new User()
                {
                    UserName = "root",
                    Password = "root",
                    Role = 0
                   
                });
                userList.Add(new User()
                {
                    UserName = "oper",
                    Password = "oper",
                    Role = 1
                });
          

                SqlSugarHelper.Db.Insertable(userList).ExecuteCommand();
            }

         
        }


        private void InitializeDatabase()
        {
            try
            {
                var db = SqlSugarHelper.Db;

                // 创建表
                db.CodeFirst.InitTables<RemoteGuidance, GuidanceStep>();

                // 添加示例指导（如果不存在）
                if (!db.Queryable<RemoteGuidance>().Any())
                {
                    AddSampleGuidances(db);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"初始化数据库失败: {ex.Message}");
            }
        }

        private void AddSampleGuidances(SqlSugarScope db)
        {
            // 示例1：日常检查指导
            var dailyCheck = new RemoteGuidance
            {
                DeviceNum = "ZH001", // 示例设备编号
                GuidanceType = "日常检查",
                Title = "修井机每日启动前检查",
                Scenario = "每天早上开工前，对修井机进行例行检查",
                SafetyWarning = "检查前确保设备已断电，佩戴安全帽和防护手套",
                RequiredTools = "万用表、手电筒、扳手",
                CreatedBy = "系统管理员"
            };

            var dailyCheckId = db.Insertable(dailyCheck).ExecuteReturnIdentity();

            // 添加步骤
            var dailySteps = new List<GuidanceStep>
        {
            new GuidanceStep
            {
                GuidanceId = dailyCheckId,
                StepNumber = 1,
                StepTitle = "外观检查",
                Instruction = "围绕修井机走一圈，检查设备外观是否有明显损坏、漏油、漏水现象",
                OperationLocation = "设备四周",
                OperationTarget = "设备外观",
                OperationMethod = "查看",
                ExpectedResult = "外观完好，无漏油漏水",
                Notes = "特别注意液压管路连接处"
            },
            new GuidanceStep
            {
                GuidanceId = dailyCheckId,
                StepNumber = 2,
                StepTitle = "检查电源电压",
                Instruction = "使用万用表测量电源输入端电压，确保在380V±5%范围内",
                OperationLocation = "配电箱",
                OperationTarget = "电压表",
                OperationMethod = "测量",
                ExpectedResult = "电压在361V-399V之间",
                Notes = "如电压异常，请勿启动设备"
            },
            new GuidanceStep
            {
                GuidanceId = dailyCheckId,
                StepNumber = 3,
                StepTitle = "检查液压油位",
                Instruction = "查看液压油箱油位计，确保油位在上下刻度线之间",
                OperationLocation = "液压油箱",
                OperationTarget = "油位计",
                OperationMethod = "查看",
                ExpectedResult = "油位在正常范围内",
                Notes = "如油位不足，添加相同型号液压油"
            },
            new GuidanceStep
            {
                GuidanceId = dailyCheckId,
                StepNumber = 4,
                StepTitle = "检查刹车系统",
                Instruction = "按下刹车测试按钮，确认刹车指示灯亮起",
                OperationLocation = "操作台",
                OperationTarget = "刹车测试按钮",
                OperationMethod = "按下",
                ExpectedResult = "刹车指示灯正常亮起",
                Notes = "如指示灯不亮，立即上报维修",
                IsCritical = true
            }
        };

            db.Insertable(dailySteps).ExecuteCommand();

            // 示例2：故障处理指导
            var faultGuide = new RemoteGuidance
            {
                DeviceNum = "ZH001",
                GuidanceType = "故障处理",
                Title = "大钩无法升降故障处理",
                Scenario = "操作大钩升降时，发现大钩无动作",
                SafetyWarning = "处理前切断电源，悬挂维修中警示牌",
                RequiredTools = "万用表、螺丝刀、扳手",
                CreatedBy = "系统管理员"
            };

            var faultId = db.Insertable(faultGuide).ExecuteReturnIdentity();

            var faultSteps = new List<GuidanceStep>
        {
            new GuidanceStep
            {
                GuidanceId = faultId,
                StepNumber = 1,
                StepTitle = "检查电源",
                Instruction = "确认总电源开关是否打开，检查急停按钮是否被按下",
                OperationLocation = "配电箱",
                OperationTarget = "电源开关、急停按钮",
                OperationMethod = "查看、复位",
                ExpectedResult = "电源正常，急停按钮复位",
                Notes = "首先排除最简单的可能性"
            },
            new GuidanceStep
            {
                GuidanceId = faultId,
                StepNumber = 2,
                StepTitle = "检查电机",
                Instruction = "听电机是否有异常声音，触摸电机外壳判断温度",
                OperationLocation = "电机",
                OperationTarget = "电机",
                OperationMethod = "听、触摸",
                ExpectedResult = "电机运行声音正常，温度正常",
                Notes = "注意安全，避免直接接触旋转部件"
            },
            new GuidanceStep
            {
                GuidanceId = faultId,
                StepNumber = 3,
                StepTitle = "检查液压系统",
                Instruction = "查看液压压力表，确认压力是否在正常工作范围(15-20MPa)",
                OperationLocation = "液压站",
                OperationTarget = "压力表",
                OperationMethod = "查看",
                ExpectedResult = "压力在正常范围内",
                Notes = "如压力异常，检查溢流阀设置",
                IsCritical = true
            }
        };

            db.Insertable(faultSteps).ExecuteCommand();
        }
    }
}

