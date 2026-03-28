# PersistKit

PersistKit 是一个面向 Unity 的可扩展存档框架。  
它的目标不是只做“把对象写进文件”，而是逐步演进成一个具备文档模型、引用策略、生命周期管理、多格式、多存储后端与编辑器工具的存档系统。

当前项目的设计方向，比较接近：

- `ES3` 一类的易用型 Unity 存档工具
- 同时保留更强的可扩展性，方便后续接入自定义格式、存储后端、迁移、调试工具

---

## 1. 当前特性

### 核心能力

- 支持按 `key` 保存、读取、删除、查询
- 支持同步与异步 API
- 支持逻辑删除与物理清理分离
- 支持 entry 级别的生命周期管理
- 支持 legacy 数据格式兼容读取

### 三种引用模式

- `Off`
  - 尽量以内联方式保存对象图
  - 不主动建立引用表
  - 遇到循环引用时会明确报错，而不是栈溢出

- `Auto`
  - 自动分析对象图
  - 当对象出现重复引用或循环引用时自动进入引用表
  - 普通唯一对象尽量保持 inline

- `Force`
  - 对引用类型统一建立引用表
  - 更适合复杂对象图、共享引用和循环结构

### 多格式支持

- `Json`
- `Xml`
- `Binary`

### 多存储后端

- `File`
- `Memory`
- `PlayerPrefs`

### 编辑器支持

- 提供 `PersistKitWindow`
- 目前已支持：
  - 多页面面板
  - 配置查看与编辑
  - Provider 状态查看
  - 运行时工具操作
  - 当前存储目标与能力摘要查看

---

## 2. 项目定位

PersistKit 是一个已经具备清晰骨架的框架雏形。

现在它已经完成了这些关键拆分：

- 文档层与对象序列化层分离
- 引用策略层与反射序列化层分离
- API 层、格式层、存储层、策略层具备明确边界

---

## 3. 目录概览

主要代码位于：

- [Assets/PersistKit/Core](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core)
- [Assets/PersistKit/Serialization](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Serialization)
- [Assets/PersistKit/ReferenceStrategy](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/ReferenceStrategy)
- [Assets/PersistKit/Formatter](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Formatter)
- [Assets/PersistKit/Storage](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Storage)
- [Assets/PersistKit/Settings](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Settings)
- [Assets/PersistKit/Editor](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Editor)

### Core

核心入口与文档模型：

- [PersistKit.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/PersistKit.cs)
- [SaveDocument.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/SaveDocument.cs)
- [SaveDocumentMapper.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/SaveDocumentMapper.cs)
- [EntryState.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/EntryState.cs)
- [SaveOptions.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/SaveOptions.cs)

### Serialization / Types

对象图序列化、反序列化与类型处理：

- [DefaultSerializer.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Serialization/DefaultSerializer.cs)
- [SerializeContext.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Serialization/SerializeContext.cs)
- [ReflectionType.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Types/ReflectionType.cs)

### ReferenceStrategy

引用策略实现：

- [IReferenceStrategy.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/ReferenceStrategy/IReferenceStrategy.cs)
- [OffReferenceStrategy.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/ReferenceStrategy/OffReferenceStrategy.cs)
- [AutoReferenceStrategy.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/ReferenceStrategy/AutoReferenceStrategy.cs)
- [ForceReferenceStrategy.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/ReferenceStrategy/ForceReferenceStrategy.cs)

### Formatter

节点树与落地格式转换：

- [IFormatter.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Formatter/IFormatter.cs)
- [JsonFormatter.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Formatter/JsonFormatter.cs)
- [XmlFormatter.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Formatter/XmlFormatter.cs)
- [BinaryFormatter.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Formatter/BinaryFormatter.cs)

### Storage

底层字节读写：

- [IStorage.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Storage/IStorage.cs)
- [FileStorage.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Storage/FileStorage.cs)
- [MemoryStorage.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Storage/MemoryStorage.cs)
- [PlayerPrefsStorage.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Storage/PlayerPrefsStorage.cs)

### Settings / Editor

- [PersistKitSettings.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Settings/PersistKitSettings.cs)
- [PersistKitProviderRegistry.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Settings/PersistKitProviderRegistry.cs)
- [PersistKitWindow.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Editor/PersistKitWindow.cs)

---

## 4. 快速开始

### 4.1 设置资源

PersistKit 会通过 [PersistKitSettingsRuntime.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Settings/PersistKitSettingsRuntime.cs) 加载 `Resources/PersistKitSettings.asset`。

在编辑器下，如果资源不存在，会自动创建。

### 4.2 最简单的使用方式

```csharp
PersistKit.Core.PersistKit.Save("player", playerData);
PersistKit.Core.PersistKit.SaveAll();

var loaded = PersistKit.Core.PersistKit.Load<PlayerData>("player");
```

### 4.3 异步 API

```csharp
PersistKit.Core.PersistKit.Save("player", playerData);
await PersistKit.Core.PersistKit.SaveAllAsync();

var loaded = await PersistKit.Core.PersistKit.LoadAsync<PlayerData>("player");
```

### 4.4 删除与清理

```csharp
PersistKit.Core.PersistKit.Delete("player");
PersistKit.Core.PersistKit.SaveAll();   // 逻辑删除

PersistKit.Core.PersistKit.Compact();   // 物理移除 deleted entry
```

### 4.5 单次覆盖引用模式

```csharp
PersistKit.Core.PersistKit.Save("graph", graphData, new PersistKit.Core.SaveOptions
{
    ReferenceModeOverride = PersistKit.Settings.Options.ReferenceMode.Force
});
```

---

## 5. 当前公开 API

以 [PersistKit.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/PersistKit/Core/PersistKit.cs) 为准，目前主要包括：

- `Initialize()`
- `InitializeAsync()`
- `Save<T>()`
- `Load<T>()`
- `TryLoad<T>()`
- `LoadAsync<T>()`
- `TryLoadAsync<T>()`
- `Delete()`
- `Exists()`
- `GetKeys()`
- `GetEntryState()`
- `SaveAll()`
- `SaveAllAsync()`
- `Compact()`
- `CompactAsync()`
- `Reset()`

---

## 6. 当前架构说明

PersistKit 现在大体分为 6 层：

### 1. API 层

对外暴露简单入口：

- `Save`
- `Load`
- `Delete`
- `Compact`
- `Async APIs`

### 2. 文档层

将整份存档表示为：

- `SaveDocument`
- `SaveEntry`
- `SaveMeta`
- `SaveEntryMeta`
- `SavePayload`

这让“单个 key”变成真正的存档单元。

### 3. 对象图层

通过 `IDataNode` 表示对象图：

- `ValueNode`
- `ObjectNode`
- `ArrayNode`
- `RefNode`

### 4. 引用策略层

决定对象是否 inline、是否进入引用表：

- `Off`
- `Auto`
- `Force`

### 5. 格式层

把 `IDataNode` 转为实际落地格式：

- `Json`
- `Xml`
- `Binary`

### 6. 存储层

负责最终读写字节：

- `File`
- `Memory`
- `PlayerPrefs`

---

## 7. Editor Window

当前编辑器窗口入口：

- `Tools / PersistKit / Open Window`

窗口已拆分为多个页面：

- `Overview`
  - 当前管线摘要
  - 能力说明
  - 路径预览

- `Configuration`
  - 修改默认 formatter / storage / path / reference mode 等配置

- `Providers`
  - 查看当前选择是否已注册
  - 查看已注册的 formatter / storage / reference strategy 列表

- `Runtime`
  - `SaveAll`
  - `Compact`
  - `Reset`
  - `Reset And Reload`
  - 按当前存储后端提供清理操作

---

## 8. 测试与示例

当前有一个场景脚本：

- [TestScript.cs](D:/SourceCode/UnityProject/3D/PersistKit/Assets/TestScript.cs)

它覆盖了目前的大部分核心场景：

- `Off / Auto / Force`
- 单次 entry 覆盖引用模式
- 生命周期流转
- 逻辑删除与 `Compact`
- `MemoryStorage`
- `PlayerPrefsStorage`
- `XmlFormatter`
- `BinaryFormatter`
- 异步保存 / 读取 / 清理

这更偏“集成式验证脚本”，还不是完整测试框架。

---

## 9. 当前已知不足

虽然骨架已经搭起来了，但项目距离成熟还有差距，主要包括：

- `Auto` 模式还不是最终最精细实现
- 反射序列化的字段过滤、特性控制、自定义类型支持仍需强化
- 还没有正式的单元测试 / 回归测试体系
- Binary 协议还没有格式头、版本头、校验等更严谨设计
- 存储层还缺更多后端和更完整的原子写策略
- Editor Window 还缺存档内容预览、entry 调试、迁移工具等高级功能
- 项目文档还在持续补充中

---

## 10. 后续方向

后续建议优先级：

1. 完善序列化控制层
2. 建立测试体系
3. 深化 Binary 协议
4. 增强 Editor 调试和预览能力
5. 补更多 Provider 与文档

---

## 11. 补充文档

架构细节可见：

- [Docs/Architecture.md](D:/SourceCode/UnityProject/3D/PersistKit/Docs/Architecture.md)

