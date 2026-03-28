# PersistKit 架构说明

本文档用于说明 PersistKit 当前的核心设计边界，帮助后续扩展时保持结构稳定。

---

## 1. 总体数据流

```text
Save/Load API
  -> PersistKit Session State
  -> SaveDocument / SaveEntry
  -> Serializer / IDataNode
  -> Formatter
  -> Storage
```

### 保存流程

```text
PersistKit.Save(key, value)
  -> 进入待提交集合
PersistKit.SaveAll()
  -> ApplyPendingChanges()
  -> SaveDocumentMapper.ToNode()
  -> IFormatter.Serialize(...)
  -> IStorage.Write(...)
```

### 读取流程

```text
PersistKit.Load(key)
  -> EnsureInit()
  -> IStorage.Read(...)
  -> IFormatter.Deserialize(...)
  -> SaveDocumentMapper.FromNode(...)
  -> 从 SaveEntry 中找到目标 key
  -> DefaultSerializer 反序列化为对象
```

---

## 2. 为什么要有 SaveDocument

PersistKit 不直接把“对象树”当成整份存档，而是先构造成文档模型：

- `SaveDocument`
- `SaveEntry`
- `SaveMeta`
- `SaveEntryMeta`
- `SavePayload`

这样做的原因是：

- 让单个 `key` 成为明确 entry
- 让删除、恢复、修订号、引用模式元数据有地方安放
- 让后续扩展索引、迁移、压缩、调试更容易

如果只有 `IDataNode`，那么对象图和存档管理语义会混在一起。

---

## 3. IDataNode 的职责

`IDataNode` 只负责表达对象图结构，不负责表达“存档管理语义”。

当前节点类型：

- `ValueNode`
- `ObjectNode`
- `ArrayNode`
- `RefNode`

也就是说：

- `SaveDocument / SaveEntry` 负责“这是哪个存档单元”
- `IDataNode` 负责“这个对象长什么样”

这是 PersistKit 现在最重要的边界之一。

---

## 4. 引用策略层

PersistKit 目前支持三种引用模式：

- `Off`
- `Auto`
- `Force`

它们通过 `IReferenceStrategy` 接口接入，而不是直接写死在 `ReflectionHandler` 中。

### Off

- 尽量全部 inline
- 不主动使用引用表
- 循环引用时报错

### Auto

- 先分析对象图
- 对重复引用或循环结构做自动跟踪

### Force

- 所有引用类型统一进入引用表

这样做的意义是：

- 引用模式成为显式策略
- 可以全局配置，也可以单次 entry override
- 写入和读取都能围绕策略保持一致

---

## 5. 生命周期模型

PersistKit 当前已经把 entry 的运行时状态显式化：

- `Missing`
- `Persisted`
- `Deleted`
- `PendingCreate`
- `PendingUpdate`
- `PendingDelete`
- `PendingRestore`

这套状态机主要解决：

- `Save` 后未提交又 `Delete` 怎么处理
- `Delete` 后又 `Save` 是恢复还是更新
- `Exists / GetKeys / TryLoad` 在当前 session 里该怎么看

删除被拆成两层：

- `Delete + SaveAll`
  - 逻辑删除

- `Compact`
  - 物理移除 deleted entry

---

## 6. Formatter 与 Storage 的边界

### Formatter

职责：

- 将 `IDataNode` 转为持久化格式
- 将持久化内容还原为 `IDataNode`

当前格式：

- `JsonFormatter`
- `XmlFormatter`
- `BinaryFormatter`

现在 formatter 接口已经升级为字节协议：

```csharp
byte[] Serialize(IDataNode node, Encoding encoding);
IDataNode Deserialize(byte[] data, Encoding encoding);
```

这让 Binary 不必再额外包字符串壳。

### Storage

职责：

- 只负责按 path/key 读写字节

当前实现：

- `FileStorage`
- `MemoryStorage`
- `PlayerPrefsStorage`

也就是说：

- Formatter 决定“字节长什么样”
- Storage 决定“字节存哪”

---

## 7. Provider Registry 的意义

`PersistKitProviderRegistry` 是现在扩展点的核心入口。

它统一注册和创建：

- `IStorage`
- `IFormatter`
- `IReferenceStrategy`

这样就不需要把 provider 选择逻辑散落在：

- `PersistKit`
- `EnumConverter`
- Editor 工具

这个 registry 是 PersistKit 后续扩展成开源框架的关键基础设施之一。

---

## 8. Editor Window 设计思路

Editor Window 现在采用多页面结构，而不是把所有按钮塞在一个滚动面板里。

当前页面：

- `Overview`
- `Configuration`
- `Providers`
- `Runtime`

这样做的目的是：

- 让“配置”“状态”“能力”“运行时操作”分区明确
- 给后续加入：
  - entry 预览
  - debug inspector
  - provider 详情
  - migration 工具
  留出自然扩展空间

---

## 9. 当前最需要继续完善的点

从架构上看，PersistKit 已经搭好了主骨架。  
接下来最值得投入的方向是：

### 序列化控制层

- 字段过滤
- 特性支持
- 自定义类型处理
- Unity 特殊对象边界

### Binary 协议深化

- 格式头
- 版本头
- 更严格的类型编码
- 校验信息

### 测试体系

- 单元测试
- 回归测试
- 不同格式和存储后端的对照测试

### 编辑器调试能力

- 存档内容可视化
- entry 列表
- 删除态和 revision 可视化
- 当前 provider 更细粒度的诊断信息

