# 猫咖第 1 天

打开：菜单 `Cat Cafe > Day 1 > Open Day 1 Scene`，点 Play。场景是 `CoffeeShopFinal` 的副本，原场景没有改。
数值都在 `EconomyConfig.asset`（菜单 `Edit Numbers`）。

## 在编辑器里用键盘玩

先点一下 Game 窗口。一开始控制的是整个身体。

| 键 | 作用 |
| --- | --- |
| W A S D / Q E | 移动 / 下降、上升 |
| 方向键，或按住鼠标右键拖 | 转向 |
| `]` 按一次 | 改为控制右手（再按一次会变成手势模式，不要连按） |
| Tab | 在“身体”和“右手”之间切换 |
| 按住 G | 抓住东西，松开就放下 |
| T | 扳机：点射线指着的按钮 |
| F1 | 把平板固定在眼前，再按收起（只在编辑器里有） |
| R | 手回到默认位置 |

平板上的按钮也可以直接用鼠标左键点。头显里不用 F1：把左手掌心转向脸，平板就会出现。

## Guests

The six guests and their animations come from the [Microsoft Rocketbox Avatar Library](https://github.com/microsoft/Microsoft-Rocketbox) (MIT, see `People/LICENSE-Microsoft-Rocketbox.md`). Textures were reduced and converted for HDRP. `Editor/PeopleImporter.cs` sets how they are imported and `Editor/PeopleBuilder.cs` builds their materials, animators and prefabs.
