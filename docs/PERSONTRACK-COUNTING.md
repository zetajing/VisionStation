# PersonTrack 进出计数原理

本文说明 `PersonTrack.Core` 中第一版计数、区域和行程的实际规则，便于现场调试时对照状态。

## 1. 坐标与脚底点

所有坐标是原始视频像素。`BoundingBox.FootPoint` 是检测框底部中心：

```text
foot_x = box.X + box.Width / 2
foot_y = box.Y + box.Height
```

区域和计数线都使用这个点，不使用检测框中心。

## 2. 单线双向计数

配置：`DoorConfig.CountMode = SingleLine`，`InnerLine` 为计数线两个端点 A、B。

- 默认内侧（进入侧）= 有向线 A→B 的**左侧**。在屏幕坐标（Y 向下）中，A→B 从左向右时左侧是线上方，
  即“从下往上穿越为进入”，与设计文档示例一致。
- 勾选 `IsDirectionReversed` 交换进入/离开。
- 脚底点从外侧跨到内侧 → `Enter`；从内侧跨到外侧 → `Exit`。
- 沿着线横向移动、靠近线未越过、在防抖带内轻微抖动 → 不计数。
- 从计数线端点外绕过去 → 不计数（求交后检查交点是否在线段范围内）。

## 3. 双线进出计数

配置：`CountMode = DoubleLine`，`InnerLine`（内侧线）、`OuterLine`（外侧线）。

几何内侧由两条线确定：

- 内侧线的内侧 = 远离外侧线中点的一侧；
- 外侧线的内侧 = 包含内侧线中点的一侧；
- 两条线相交、距离太近或重合会在 `DoorConfig.Validate()` 明确拒绝。
- 默认：**从内向外依次穿过内线、外线 = 离开**；从外向内依次穿过外线、内线 = 进入。
- `IsDirectionReversed` 只交换最终的进入/离开业务含义，不改变几何内外侧。

### 状态机步序（每人每门一份）

| 数值 | 状态 | 含义 |
|---:|---|---|
| 0 | Idle | 等待穿越 |
| 10 | CrossedInnerLine | 已从内向外穿过内侧线 |
| 20 | CrossedOuterLine | 已从外向内穿过外侧线 |
| 30 | ExitConfirmed | 确认离开（瞬时状态，随即进入 50） |
| 40 | EnterConfirmed | 确认进入（瞬时状态，随即进入 50） |
| 50 | WaitingForReset | 等待人员离开边界带，重新允许计数 |
| 90 | Uncertain | 超时或追踪丢失，待复核，不计数 |

主要转换：

- `Idle` + 内线 内→外 → `10`；`10` + 外线 内→外 → 确认 `Exit` → `50`。
- `Idle` + 外线 外→内 → `20`；`20` + 内线 外→内 → 确认 `Enter` → `50`。
- `10` + 内线 外→内（原路返回）→ `Idle`，不计数；`20` + 外线 内→外 → `Idle`，不计数。
- `10`/`20` 超过 `CrossingTimeoutMs` → `90`，写 `DoorReview`（原因“双线穿越超时，待复核”）。
- 追踪丢失时仍在 `10`/`20` → `90`，写 `DoorReview`（原因“追踪丢失，穿越未完成”）。
- `50`/`90` → 脚底点离开边界带后回到 `Idle`。

### 防抖与边界重置

- 稳定侧：脚底点到线的带符号距离绝对值 > `LineDebounceDistancePx`（默认 8px）才更新稳定侧；
  在 ±8px 带内保持上一次稳定侧，避免线附近抖动重复计数。
- 边界重置：确认一次计数后进入 `50`，直到脚底点到线的距离 ≥ `BoundaryResetDistancePx`（默认 24px，
  双线要求同时满足两条线且在同一侧）才回到 `Idle`。
- 因此在 `WaitingForReset` 阶段反向穿越不会立即再计数；离开边界带后反向完整穿越才重新计数。

### 同一帧穿过两条线

一帧内脚底点从前一位置移动到当前位置，可能同时跨两条线。程序按运动线段与两条线的实际交点参数排序，
依次送入状态机；例如从内向外同帧跨两线：内线（先）→ 10，外线（后）→ 确认 Exit。

### 采样点回溯

稳定侧翻转时，程序在最近 30 个采样点中从后向前找到真正发生带符号距离符号变化的一对相邻点，
用这对点的运动线段与计数线求交，再用交点在线段上的参数确认是否落在计数线范围内。
这样人员先沿平行方向走远、再穿线时，不会因为旧锚点与当前点的连线交点落在线段外而漏计。

### 调试快照

`DoorCounter.GetSnapshot(track, now)` 返回 `DoorStateSnapshot`：当前步序、`HasCrossedInnerLine`、
`HasCrossedOuterLine`、`ElapsedSinceStateChangeMs`、当前/上次脚底坐标、内外侧状态、上次确认方向。
对应设计文档里的 PLC 式步序调试信息。

## 4. 多边形区域计数

配置：`AreaConfig.Polygon`，至少 3 个点，`Validate()` 检查面积 > 1px²。

- 点在多边形内判定使用射线法，边界点按区域内处理（0.5px 容差）。
- 候选状态需连续保持 `AreaConfirmMs`（默认 300ms）才确认 Enter/Exit，中途反复则取消候选。
- **首次看到人员**时若在区域内：只初始化 `IsInside=true`，不生成虚假 Enter 事件；之后离开仍会生成 Exit。
- 离开事件带 `DwellMs`（确认 Enter 到确认 Exit 的毫秒差，初始就在区域内的人员从首次见到开始算）。
- 追踪丢失时只清空“候选状态”，已确认的所在区域保持不变（不直接判离开）。
- `CountCurrentTracks()` 给出当前每个区域已确认在区域内的人数（当前检测到的人数）。

## 5. 行程与流向

`JourneyAnalyzer` 使用同一 TrackId 的区域事件：

- 离开区域 → 建立 `Moving` 行程（From = 该区域，LeaveTime，LeaveEventId）；
- 随后进入另一个区域 → `Completed`，填 To/ArriveTime/DurationMs/EnterEventId；
- 随后回到原区域 → `Returned`；
- 追踪丢失 → 尚未到达的行程 `Interrupted`（To 为空 → 流向表“未知”）；
- 没有离开事件就进入区域 → 来源为“未知”的 Completed 行程；
- 仍处于移动中 → `Moving`。

`GetFlowMatrixAsync` 按来源/目标区域汇总行程条数（通行人次，不是去重人数）。
跨摄像头/跨 Session 的行程关联不在第一版范围。

## 6. 区域人数估算与校正

```text
区域估算人数 = 最近一次校正后的 ResultCount + 之后进入人次 - 之后离开人次
```

- 无校正记录时基线为 0；校正时记录 `InitialCount`（基线）、`DeltaCount`（变化量）、`ResultCount`、操作人、原因。
- `OccupancyEstimate.IsNegative` 为 true 表示结果为负，**不直接改成 0**，界面提示人工核对。
- 当前画面人数与区域检测人数来自引擎快照，不参与上面公式。
- “人次”与“独立人数”的区别：同一个人多次进出会计多次；没有身份识别时不能承诺全天去重。

## 7. 可调参数（默认值）

| 参数 | 默认 | 说明 |
|---|---:|---|
| DetectionConfidence | 0.35 | 低于此置信度的检测结果忽略 |
| AnalysisFps | 15 | Python 抽帧目标分析帧率 |
| TrailLength | 60 | 每人轨迹最多保留点数 |
| LineDebounceDistancePx | 8 | 位置防抖带，像素 |
| BoundaryResetDistancePx | 24 | 计数后离开边界带的距离，必须大于防抖距离 |
| AreaConfirmMs | 300 | 区域进入/离开确认时间 |
| CrossingTimeoutMs | 5000 | 双线半程超时（门级配置，默认取此值） |
| TrackLostTimeoutMs | 1000 | 连续未见超过此时间才判丢失 |
| TrajectorySaveIntervalMs | 200 | 轨迹点保存抽样间隔 |
| VideoConnectTimeoutMs | 5000 | 视频连接超时（配置项，Python 侧 OpenCV 超时参数） |
| ReconnectInitialDelayMs | 3000 | 重连初始间隔（配置项） |

参数保存在数据目录 `settings.json`，可在“系统设置”页修改。

