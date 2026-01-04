//引入nuget包
@CommunityToolkit.Mvvm
@Microsoft.Extensions.DependencyInjection
@MaterialDesignThemes
@MaterialDesignThemes.MahApps
@Masuit.Tools.Core
@Microsoft.Extensions.Configuration
@Microsoft.Extensions.Configuration.Json
@Microsoft.Extensions.Configuration.Binder
@Microsoft.Extensions.Option
@SqlSugarCore
@NLog.Extensions.Logging

-- 1. 设备报警历史表（必须）
CREATE TABLE IF NOT EXISTS DeviceAlarmHistory (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    DeviceNum VARCHAR(50) NOT NULL,
    AlarmCode VARCHAR(20) NOT NULL,
    AlarmMessage VARCHAR(500),
    AlarmLevel INT DEFAULT 0 COMMENT '0:正常 1:警告 2:严重',
    StartTime DATETIME NOT NULL,
    EndTime DATETIME COMMENT '报警结束时间，NULL表示仍然活跃',
    Status VARCHAR(20) DEFAULT 'ACTIVE' COMMENT 'ACTIVE:活跃 ACKNOWLEDGED:已确认 RESOLVED:已解决',
    AcknowledgedBy VARCHAR(50) COMMENT '确认人员',
    AcknowledgedTime DATETIME COMMENT '确认时间',
    ResolvedBy VARCHAR(50) COMMENT '解决人员',
    ResolvedTime DATETIME COMMENT '解决时间',
    ResolutionNotes TEXT COMMENT '解决说明',
    CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdateTime DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    INDEX idx_device_num (DeviceNum),
    INDEX idx_start_time (StartTime),
    INDEX idx_status (Status),
    INDEX idx_device_status (DeviceNum, Status)
) COMMENT='设备报警历史记录表';

-- 2. 设备参数阈值表（建议）
CREATE TABLE IF NOT EXISTS DeviceThresholds (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    DeviceType VARCHAR(50) NOT NULL DEFAULT '修井机',
    ParameterCode VARCHAR(50) NOT NULL COMMENT '参数代码：wind_speed, hook_height, hook_load等',
    ParameterName VARCHAR(100) NOT NULL COMMENT '参数名称',
    MinValue DECIMAL(10,2) COMMENT '安全下限（严重报警）',
    MaxValue DECIMAL(10,2) COMMENT '安全上限（严重报警）',
    WarningMin DECIMAL(10,2) COMMENT '警告下限',
    WarningMax DECIMAL(10,2) COMMENT '警告上限',
    NormalMin DECIMAL(10,2) COMMENT '正常范围下限',
    NormalMax DECIMAL(10,2) COMMENT '正常范围上限',
    Unit VARCHAR(20) COMMENT '单位',
    Description VARCHAR(200),
    IsEnabled BOOLEAN DEFAULT TRUE COMMENT '是否启用',
    CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdateTime DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    INDEX idx_param_code (ParameterCode),
    INDEX idx_device_type (DeviceType)
) COMMENT='设备参数阈值配置表';

-- 3. 维护指导表扩展字段（建议）
ALTER TABLE RemoteGuidance 
ADD COLUMN IF NOT EXISTS Category VARCHAR(50) DEFAULT '日常' COMMENT '分类：机械、电气、液压、日常、安全',
ADD COLUMN IF NOT EXISTS EstimatedTime INT DEFAULT 30 COMMENT '预计耗时（分钟）',
ADD COLUMN IF NOT EXISTS DifficultyLevel VARCHAR(20) DEFAULT '中等' COMMENT '难度：简单、中等、复杂',
ADD COLUMN IF NOT EXISTS RelatedFaultCodes VARCHAR(500) COMMENT '关联故障代码，逗号分隔',
ADD COLUMN IF NOT EXISTS ApplicableModels VARCHAR(200) COMMENT '适用机型',
ADD COLUMN IF NOT EXISTS ToolsRequired TEXT COMMENT '所需工具';

-- 4. 操作员日志表（可选）
CREATE TABLE IF NOT EXISTS OperatorLogs (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    UserName VARCHAR(50) NOT NULL,
    UserRole VARCHAR(50) COMMENT '用户角色',
    ActionType VARCHAR(50) NOT NULL COMMENT '操作类型',
    ActionTarget VARCHAR(100) COMMENT '操作目标',
    ActionDetails TEXT COMMENT '操作详情',
    ActionResult VARCHAR(50) DEFAULT 'SUCCESS' COMMENT '操作结果',
    ErrorMessage TEXT COMMENT '错误信息',
    IpAddress VARCHAR(50),
    UserAgent VARCHAR(200) COMMENT '用户代理',
    Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_user_name (UserName),
    INDEX idx_action_type (ActionType),
    INDEX idx_timestamp (Timestamp)
) COMMENT='操作员操作日志表';

-- 5. 初始化修井机阈值数据
INSERT INTO DeviceThresholds 
(DeviceType, ParameterCode, ParameterName, MinValue, MaxValue, WarningMin, WarningMax, NormalMin, NormalMax, Unit, Description)
VALUES
('修井机', 'wind_speed', '风速', 0, 20, 0, 15, 0, 12, 'm/s', '工作风速范围'),
('修井机', 'hook_height', '大钩高度', 0, 50, 0, 45, 0, 40, 'm', '大钩工作高度'),
('修井机', 'hook_load', '大钩负载', 0, 100, 0, 90, 0, 80, 't', '大钩额定负载'),
('修井机', 'hook_speed', '大钩速度', 0, 2, 0, 1.8, 0, 1.5, 'm/s', '大钩升降速度'),
('修井机', 'network_voltage', '网电电压', 360, 420, 370, 410, 380, 400, 'V', '工作电压范围'),
('修井机', 'power_consumption', '用电量', 0, 1000, 0, 900, 0, 800, 'kWh', '小时用电量');

// DeviceAlarmHistory.cs
[SugarTable("DeviceAlarmHistory")]
public class DeviceAlarmHistory : EntityBase
{
    [SugarColumn(Length = 50, IsNullable = false)]
    public string DeviceNum { get; set; }
    
    [SugarColumn(Length = 20, IsNullable = false)]
    public string AlarmCode { get; set; }
    
    [SugarColumn(Length = 500)]
    public string AlarmMessage { get; set; }
    
    public int AlarmLevel { get; set; }
    
    [SugarColumn(IsNullable = false)]
    public DateTime StartTime { get; set; }
    
    public DateTime? EndTime { get; set; }
    
    [SugarColumn(Length = 20)]
    public string Status { get; set; } = "ACTIVE";
    
    [SugarColumn(Length = 50)]
    public string AcknowledgedBy { get; set; }
    
    public DateTime? AcknowledgedTime { get; set; }
    
    [SugarColumn(Length = 50)]
    public string ResolvedBy { get; set; }
    
    public DateTime? ResolvedTime { get; set; }
    
    public string ResolutionNotes { get; set; }
}

// DeviceThresholds.cs
[SugarTable("DeviceThresholds")]
public class DeviceThresholds : EntityBase
{
    [SugarColumn(Length = 50, IsNullable = false)]
    public string DeviceType { get; set; } = "修井机";
    
    [SugarColumn(Length = 50, IsNullable = false)]
    public string ParameterCode { get; set; }
    
    [SugarColumn(Length = 100, IsNullable = false)]
    public string ParameterName { get; set; }
    
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public decimal? WarningMin { get; set; }
    public decimal? WarningMax { get; set; }
    public decimal? NormalMin { get; set; }
    public decimal? NormalMax { get; set; }
    
    [SugarColumn(Length = 20)]
    public string Unit { get; set; }
    
    [SugarColumn(Length = 200)]
    public string Description { get; set; }
    
    public bool IsEnabled { get; set; } = true;
}

-- 维护指导分类（针对机、电、液）
ALTER TABLE RemoteGuidance ADD COLUMN Category VARCHAR(50) DEFAULT '日常';
-- 机械、电气、液压、日常、安全

-- 预计耗时（分钟）- 帮助排程
ALTER TABLE RemoteGuidance ADD COLUMN EstimatedTime INT DEFAULT 30;

-- 难度等级
ALTER TABLE RemoteGuidance ADD COLUMN DifficultyLevel VARCHAR(20) DEFAULT '中等';
-- 简单、中等、复杂

-- 关联的故障代码（多对多关系，可以通过中间表实现）
ALTER TABLE RemoteGuidance ADD COLUMN RelatedFaultCodes VARCHAR(500);
-- 存储多个故障代码，如 "E001,E002,E003"



INSERT INTO FaultCodes (Code, Name, Description, Severity, Category, EquipmentType, Status) VALUES
('E001', '液压泵压力不足', '液压系统主泵输出压力低于额定值', '高', '液压', '修井机', '启用'),
('M002', '大钩升降卡滞', '大钩在升降过程中出现卡滞现象', '中', '机械', '修井机', '启用'),
('E003', '电机过热报警', '主驱动电机温度超过安全阈值', '高', '电气', '修井机', '启用'),
('H004', '液压油温过高', '液压系统油温超过85°C', '中', '液压', '修井机', '启用');

-- 为故障代码关联维护指导
UPDATE FaultCodes SET RelatedGuidanceId = 1 WHERE Code = 'E001';
UPDATE FaultCodes SET RelatedGuidanceId = 2 WHERE Code = 'M002';
UPDATE FaultCodes SET RelatedGuidanceId = 3 WHERE Code = 'E003';


-- 机械系统维护指导
INSERT INTO RemoteGuidance (DeviceNum, GuidanceType, Category, PrimaryCategory, Title, Scenario, HasVideo, HasImages) VALUES
('ZH001', '故障处理', '机械', '机械', '大钩升降系统卡滞处理', '大钩在升降过程中出现卡滞、异响现象', 1, 1),
('ZH001', '日常维护', '机械', '机械', '钢丝绳检查与维护', '定期检查大钩钢丝绳磨损情况', 0, 1);

-- 电气系统维护指导
INSERT INTO RemoteGuidance (DeviceNum, GuidanceType, Category, PrimaryCategory, Title, Scenario, HasVideo, HasImages) VALUES
('ZH001', '故障处理', '电气', '电气', '电机过热故障排除', '主驱动电机温度报警，需要紧急处理', 1, 1),
('ZH001', '预防维护', '电气', '电气', '电气控制系统检查', '定期检查PLC、传感器等电气元件', 0, 1);

-- 液压系统维护指导
INSERT INTO RemoteGuidance (DeviceNum, GuidanceType, Category, PrimaryCategory, Title, Scenario, HasVideo, HasImages) VALUES
('ZH001', '故障处理', '液压', '液压', '液压泵压力不足维修', '液压系统压力低于正常工作范围', 1, 1),
('ZH001', '日常维护', '液压', '液压', '液压油更换与过滤', '定期更换液压油和清洗滤芯', 1, 1);


-- 液压泵维修步骤
INSERT INTO GuidanceStep (GuidanceId, StepNumber, StepTitle, Instruction, OperationLocation, OperationTarget, OperationMethod, IsCritical) VALUES
(1, 1, '安全检查', '1. 切断设备总电源\n2. 释放液压系统压力\n3. 悬挂"维修中"警示牌', '操作台', '电源开关', '切断', 1),
(1, 2, '拆卸液压泵', '1. 拆卸液压泵进出口管路\n2. 拆除泵体固定螺栓\n3. 小心移出液压泵', '液压站', '液压泵', '拆卸', 0),
(1, 3, '检查泵体', '1. 检查泵体磨损情况\n2. 测量叶轮间隙\n3. 检查密封件', '工作台', '液压泵', '检查', 0),
(1, 4, '更换损坏部件', '1. 更换磨损的叶轮\n2. 更换老化密封圈\n3. 清洁泵体内部', '工作台', '液压泵部件', '更换', 0),
(1, 5, '重新安装测试', '1. 重新安装液压泵\n2. 连接所有管路\n3. 进行压力测试', '液压站', '液压泵', '安装测试', 1);



-- 视频指导
INSERT INTO GuidanceMedia (GuidanceId, StepId, MediaType, FileName, FilePath, Description, Duration) VALUES
(1, 0, 'video', '液压泵维修教程.mp4', '/videos/hydraulic_pump_repair.mp4', '液压泵完整维修过程视频', 600),
(1, 2, 'video', '泵体拆卸技巧.mp4', '/videos/pump_disassembly.mp4', '液压泵拆卸详细步骤', 180),
(1, 3, 'image', '泵体磨损图.jpg', '/images/pump_wear.jpg', '泵体磨损情况示意图', 0),
(1, 4, 'image', '密封件安装图.jpg', '/images/seal_installation.jpg', '密封件正确安装方法', 0);