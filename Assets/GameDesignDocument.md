# HexPortal Odyssey - Game Design & Technical Documentation

## 1. 游戏概述 (Game Overview)
**HexPortal Odyssey** 是一款基于六边形网格的策略解谜游戏。玩家驾驶机体在六边形迷宫中穿梭，通过管理有限的燃料资源，巧妙利用传送门（Portal）机制进行空间跳跃，最终抵达终点。

核心体验围绕“路径规划”与“资源管理”展开，结合了跳棋式的跳跃机制与迷宫探索要素。

---

## 2. 游戏系统详解 (Game Systems)

### 2.1 地图与坐标系统 (Map & Coordinates)
*   **六边形网格**：采用“平顶”（Flat-topped）六边形布局。
*   **坐标系**：
    *   **Unity Cell 坐标**：基于 Unity Tilemap 的偏移坐标 (Offset Coordinates)，用于渲染和存储。
    *   **立方体坐标 (Cube Coordinates)**：用于逻辑运算（距离计算、对称点查找）。公式为 $(q, r, s)$，满足 $q + r + s = 0$。
*   **地块类型 (Tile Types)**：
    *   **Map (普通地面)**：可通行，消耗 1 燃料。
    *   **Portal (传送门)**：不可停留，但可作为跳跃的中介点。
    *   **Stone (障碍)**：不可通行，阻挡视线和移动。
    *   **Start (起点)**：玩家出生点。
    *   **Final (终点)**：通关目标。
    *   **Fuel (补给站)**：存档点（Checkpoint），到达时补充 +3 燃料。

### 2.2 移动与跳跃机制 (Movement & Jump)
*   **基础移动**：点击相邻的 **Map/Start/Fuel/Final** 地块，消耗 1 燃料。
*   **传送门跳跃 (Portal Jump)**：
    *   **对称规则**：玩家可以跳过 **Portal** 地块，到达关于 Portal 中心对称的另一侧地块。
    *   **中点检测**：系统计算起点与终点的几何中点，若中点严格落在 Portal 地块中心（允许微小误差），则允许跳跃。
    *   **距离无限制**：只要满足对称性且中点为 Portal，跳跃距离不限（如 1->5, 1->7 均可）。
    *   **消耗**：跳跃同样只消耗 1 燃料，是节省燃料的关键策略。

### 2.3 资源与回溯系统 (Resource & Rewind)
*   **燃料 (Fuel)**：核心资源。每一步（移动或跳跃）消耗 1 点。归零则任务失败。
*   **存档点 (Checkpoint)**：
    *   玩家经过 **Fuel** 地块时，系统自动记录当前位置和**当前剩余燃料**。
    *   **燃料补充**：Fuel 地块提供一次性 +3 燃料奖励。
*   **回溯 (Rewind)**：
    *   按下 **R 键**，玩家瞬间传送回上一个 Checkpoint。
    *   **状态重置**：位置回到 Checkpoint，燃料恢复为到达该点时的数值（时光倒流）。
*   **重开 (Restart)**：
    *   游戏结束（胜利或燃料耗尽）后，按下 **R 键** 将完全重置关卡（回到起点，燃料恢复初始值）。

### 2.4 摄像机系统 (Camera System)
*   **开场运镜**：游戏开始时，摄像机先聚焦于 **Final** 地块（展示目标），停留 2 秒后平滑飞回 **Player** 位置。
*   **平滑跟随**：在游戏过程中，摄像机以阻尼效果（Smooth Damping）实时跟随玩家移动。

---

## 3. 技术实现详解 (Technical Implementation)

本章节详细拆解核心脚本的职责、算法与实现逻辑。

### 3.1 PlayerController.cs (玩家控制器)
**职责**：处理输入、移动逻辑、跳跃判定、燃料消耗、回溯功能。

*   **输入处理 (`HandleInput`)**：
    *   检测鼠标左键点击，将屏幕坐标转换为世界坐标，再转换为 Tilemap 的 Cell 坐标。
    *   调用 `LevelManager.GetTileType` 确认点击目标是否合法（非 Stone/Portal）。
*   **移动核心算法 (`TryMove`)**：
    *   **距离比率检测**：计算 `(起点到终点的世界距离) / (标准格大小)` 的比值 `distRatio`。
    *   **邻居判定**：若 `distRatio` 在 `[0.85, 1.15]` 之间，视为相邻移动。
    *   **跳跃判定 (关键)**：
        1.  计算起点与终点的**几何中点** `midPoint`。
        2.  获取中点所在的 Tile 类型，必须为 **Portal**。
        3.  **对称性校验**：计算 `midPoint` 与该 Portal Tile 中心点的距离 `midOffset`。若 `midOffset` 小于容差（Tile大小的 10%），则认定为合法的中心对称跳跃。
        4.  允许跳跃，调用 `MoveTo`。
*   **回溯逻辑 (`Respawn` / `RestartGame`)**：
    *   维护 `lastCheckpointPos` 和 `fuelAtCheckpoint` 变量。
    *   `Respawn`：读取这两个变量，强制设置玩家位置和 GameManager 的燃料值。
    *   `RestartGame`：重置所有状态至初始设置（调用 GameManager 重置燃料，自身重置位置到 Start）。

### 3.2 LevelManager.cs (关卡管理器)
**职责**：封装 Tilemap 操作，提供坐标转换和地块查询接口。

*   **Tilemap 封装**：
    *   `GetTileType(Vector3Int pos)`：根据 Tilemap 在该位置的 Tile 名字（如 "Map", "Portal"）返回 `TileType` 枚举。包含缓存机制以优化性能。
    *   `GetWorldPosition(Vector3Int pos)`：将 Grid 坐标转为世界坐标，用于移动和摄像机跟随。
*   **坐标转换**：
    *   `gridScale`：支持非标准大小的六边形网格，通过缩放因子调整坐标计算。
    *   提供 `GetStartTile()` 和 `GetFinalTile()` 遍历整个 Tilemap 寻找特殊地块位置。

### 3.3 GameManager.cs (游戏总管)
**职责**：管理全局状态（燃料、游戏胜负）、事件分发。

*   **燃料管理**：
    *   `currentFuel`：当前燃料值。
    *   `startFuel`：在 `Awake` 时记录 Inspector 设置的初始值，确保重开游戏时数值正确。
    *   `ConsumeFuel(int amount)`：扣除燃料，检查是否 <= 0。
    *   `AddFuel(int amount)`：增加燃料。
*   **事件系统**：
    *   `event Action<int> OnFuelChanged`：当燃料变化时触发。UI 系统订阅此事件，实现数据驱动的 UI 更新，解耦逻辑与表现。
*   **流程控制**：
    *   `RestartGame()`：重置燃料、GameOver 状态，通知 UI 隐藏结算面板。

### 3.4 CameraFollow.cs (摄像机跟随)
**职责**：控制摄像机位置，实现平滑移动和开场动画。

*   **开场协程 (`PlayIntroSequence`)**：
    *   `Start` 时启动协程。
    *   获取 `LevelManager.GetFinalTile()` 的位置。
    *   将摄像机瞬间移至终点，等待 2 秒 (`WaitForSeconds`)。
    *   设置标志位 `isIntroPlaying = false`，交还控制权给 `LateUpdate`。
*   **平滑跟随 (`LateUpdate`)**：
    *   使用 `Vector3.Lerp` 在当前位置和目标位置之间插值，实现阻尼跟随效果。
    *   保持固定的 Z 轴偏移 (`offset`)，确保摄像机不会穿模或丢失视野。

### 3.5 UIManager.cs (界面管理)
**职责**：显示 HUD 和结算界面。

*   **文本渲染**：使用 **TextMeshPro** (`TextMeshProUGUI`) 提供高质量文本显示。
*   **事件响应**：
    *   订阅 `GameManager.OnFuelChanged` 更新燃料显示。
    *   特殊处理：当游戏胜利时，忽略后续的燃料更新，强制显示 "COMPLETE"。

### 3.6 HexCoordinates.cs (核心数学库)
**职责**：处理六边形网格的数学运算。

*   **坐标转换**：
    *   `FromUnityCell`：将 Unity 的 Offset 坐标转换为 Cube 坐标 $(q, r, s)$。
    *   `ToUnityCell`：将 Cube 坐标转换回 Unity Offset 坐标。
*   **距离计算**：提供基于 Cube 坐标的曼哈顿距离计算公式 `(abs(qa - qb) + abs(ra - rb) + abs(sa - sb)) / 2`。

---

## 4. 开发日志与版本控制 (Dev Log)

### 当前版本状态
*   [x] 核心移动与碰撞检测完成。
*   [x] 传送门长距离对称跳跃实装。
*   [x] 燃料系统与 UI 显示完成。
*   [x] Checkpoint 回溯与重开功能完成。
*   [x] 摄像机开场运镜与平滑跟随完成。
