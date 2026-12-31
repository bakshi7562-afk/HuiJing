# 绘境源码导航

在 Windows 上运行 `build10.cmd` 即可构建桌面程序。第一次编译前请保留完整目录，构建脚本会把 Python 模块与必要的资源文件嵌入 EXE。

| 想了解的功能 | 从这些文件开始 |
| --- | --- |
| 主界面与本机路径 | `Studio10.cs`、`Hub10.cs`、`Device20.cs` |
| 角色参考与身份定位 | `Features54.cs`、`Profile55.cs` |
| 蒙版与手腕修整 | `Mask84.cs`、`selective29.py` |
| 本地执行与多次采样 | `local10.py`、`multipass27.py` |
| 细化方向与保护区 | `Style35.cs`、`style35.py` |
| 回归检查 | `regression24.py` 与仓库根目录的 `Verify-Huijing.cmd` |

[使用指南](Guide10.txt) · [本地部署](../docs/SETUP.md) · [返回项目首页](../README.md)
