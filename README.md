# 遗迹寻宝 · RelicQuest

一款用 Unity 制作的俯视角回合制解谜游戏。扮演探险者林澈，在五座遗迹中点亮石印、避开石像守卫，找到宝箱。整张地图从入口就能看清，你可以随时停下来想下一步。

[**下载 Windows 64 位试玩包**](https://github.com/wuzongjun256-blip/RelicQuest/releases/download/v1.2.0/RelicQuest-v1.2.0-Windows-x64.zip) · [版本说明](https://github.com/wuzongjun256-blip/RelicQuest/releases/tag/v1.2.0)

下载 `RelicQuest-v1.2.0-Windows-x64.zip`。完整解压后，运行 `Windows/RelicQuest_v1_2.exe`，保留同目录中的文件和文件夹。无需安装 Unity。

![遗迹寻宝主菜单](Images/menu.png)

## 第一次进入遗迹

在主菜单按 **1** 进入第一关。先找出石板和石门，再观察守卫的橙色巡逻路线。红框表示它下一步要去的位置。路被挡住时可以按 **空格** 原地等一回合，等守卫走开再通过。

岔路上的徽记可以收集，也可以跳过。拾取尘瓶后会自动显示附近的线索。想挑战更少步数时，可以回到选关页查看最佳成绩。

| 关卡 | 地图 | 要解决的问题 |
| --- | --- | --- |
| 01 静谧回廊 | 12 × 12 | 踩亮石板后，什么时候可以穿过巡逻线？ |
| 02 回声石庭 | 14 × 14 | 等守卫转弯，还是沿南侧外廊绕行？ |
| 03 双印密室 | 16 × 16 | 怎样安排两枚石印的点亮顺序，少走回头路？ |
| 04 日月回廊 | 18 × 18 | 何时切换昼夜，才能借传送阵穿过两类门？ |
| 05 沉眠圣殿 | 20 × 20 | 怎样将石块推上承重板，再踩准地刺的安全节拍？ |

| 选择关卡 | 机关图解 |
| :---: | :---: |
| ![五关选择](Images/levels.png) | ![机关图解](Images/guide.png) |
| **第四关 · 月夜中的传送阵** | **第五关 · 推石压板** |
| ![日月回廊](Images/moon.png) | ![沉眠圣殿](Images/puzzle.png) |

## 键盘操作

| 按键 | 操作 |
| --- | --- |
| 方向键 / WASD | 移动一格，长按连续移动 |
| 空格 | 原地等待一回合 |
| E | 使用回声罗盘，提示接下来至多三步 |
| Z / R | 撤销上一步 / 重新开始本关 |
| H / Tab | 查看寻宝手记 / 在关卡中开关信息栏 |
| F | 收起信息栏后，让窗口贴合地图，仅限 Windows 独立版 |
| Esc / M | 暂停 / 开关声音 |
| 1 至 5 | 在主菜单直接进入对应关卡 |

## 用 Unity 打开源码

1. 克隆仓库或下载并解压源码。在 Unity Hub 中添加同时包含 `Assets`、`Packages`、`ProjectSettings` 的目录。
2. 使用 **Unity 2022.3.62f3c1** 打开工程，等待首次资源导入完成。
3. 双击 [RelicQuest.unity](Assets/Scenes/RelicQuest.unity)，点击 Play，在 Game 窗口中操作。
4. 如需自行构建 Windows 版，安装对应的 Windows 构建支持，在编辑器菜单选择 **Relic Quest → Build Windows x64**。输出位于 `Build/Windows/`。

五关共用一个场景。[RelicLevels.cs](Assets/Scripts/RelicLevels.cs) 定义地图和巡逻路线，[RelicBoard.cs](Assets/Scripts/RelicBoard.cs) 处理移动与机关，[RelicCompass.cs](Assets/Scripts/RelicCompass.cs) 推演可行路线。地图符号、机关规则及其他脚本的职责见[工程说明](工程说明.txt)。
