# 在 Windows 上运行绘境

## 先确定要用哪些功能

| 用途 | 需要准备 |
| --- | --- |
| 词库、提示词编辑、方案管理 | Windows 桌面环境、.NET Framework 4.x、完整解压的程序包 |
| 本地出图 | 能正常生成图片的 ComfyUI、可用的 Python 与 PyTorch 环境、兼容底模 |
| 角色换角 | 与底模兼容的角色 LoRA 和触发词。轮廓控制需 SDXL Canny ControlNet |
| 自动选人、手部保护 | 人物分割与手部检测模型，以及能载入它们的本地依赖。缺少时可先手绘蒙版 |
| 深度解析与标签复核 | 分别准备所选视觉模型和 WD14 标签模型。WD14 需要 ONNX Runtime、模型及配套标签表 |
| KREA2 细化 | 对应模型、编码器、VAE 和所选编辑模式使用的节点。只跑 WAI 时可以跳过 |

本轮实测环境为 Windows 11 x64、RTX 4080 16 GB 和本地 ComfyUI。8 GB 显存可以先尝试节省模式和小图，尚未验证所有工作流都能在 8 GB 下完成。当前没有验证 macOS、Linux 或纯 CPU 绘图。

## 设置三个路径

1. 完整解压 Windows 程序包，双击 `Start-Huijing.cmd`。升级时解压到新目录，保留原版本。
2. 打开「模型与设置 → 设备与路径」。
3. 按下表核对三个位置，点「检测环境」。确认显卡、PyTorch 和模型清单后保存。

| 设置项 | 应当选择的位置 | 判断方法 |
| --- | --- | --- |
| 数据与模型目录 | ComfyUI 的数据根目录 | 里面有 `models`，不要直接选 `models` 文件夹 |
| ComfyUI 程序 | ComfyUI 的代码根目录 | 里面有 `main.py` 与 `comfy/sd.py` |
| Python 环境 | 实际运行 ComfyUI 的 `python.exe` | 常见位置为 `venv/Scripts/python.exe`、`.venv/Scripts/python.exe` 或便携版的 `python_embeded/python.exe` |

桌面版的数据目录可能和代码目录不同。程序内的默认路径只是起点，无需把现有安装移动到指定盘符。请仅选择自己信任的 Python 和 ComfyUI 安装。

## 首张图如何验证

先在自己的 ComfyUI 中跑通一张普通图。回到绘境，使用同一个底模，先把候选数设为 1，关闭加采、放大和风格细化。成功后再逐项增加功能。使用服务方式时连接本机 8188，或选择「自动连接或启动」。离线直绘 SDXL 与 KREA2 使用的运行方式不同。

以下文件名取自已有测试环境，供检查目录使用。请根据所用工作流准备有权使用的文件。不要把不兼容的模型改名顶替。

| 目录 | 实测或识别用文件 |
| --- | --- |
| `models/checkpoints/` | `waiIllustriousSDXL_v170.safetensors` |
| `models/loras/` | 自备的兼容角色 LoRA |
| `models/controlnet/` | `controlnet-canny-sdxl-1.0-fp16.safetensors` |
| `models/ultralytics/segm/` | `person_yolov8m-seg.pt` |
| `models/ultralytics/bbox/` | `hand_yolov8s.pt`、`face_yolov8m.pt` |
| `models/wd14/` | `model.onnx`、`selected_tags.csv` |

KREA2 细化涉及 `krea2_turbo_fp8_scaled.safetensors`、`qwen3vl_4b_fp8_scaled.safetensors`、`qwen_image_vae.safetensors`。姿势与参考编辑模式还可能分别用到 ComfyUI-Krea2-Ostris-Edit 或 comfyui-krea2edit。先核对当前模式的节点提示。

## 第一次给自己的角色建档

在「原图换角」中启用角色优先和动作优先，点「身份 · 训练词」，选择「绑定本地图」。使用目标角色的清晰单人参考图，按画面从左到右标记双眼，再标嘴部。涂选角、帽檐或局部发饰时，保留少量相连发丝，避开眼睛和背景。回到原图核对五官位置及红区。

「本机样例」只会匹配指定模型与本地历史图。公开版没有附带这些图片，普通用户直接绑定自己的素材即可。菲比专属配饰需额外匹配原有参考文件，普通绑定不会自动获得该样例的发夹与丝带。

## 常见问题

- **换角后背景动了。** 检查红区是否扫到了墙面、文字或桌面。选择严格保留，关闭「允许改墙面」，先看第一张候选图，再排查后续细化。
- **手套也被保留下来。** 手部保护锁住的是像素。要改变手套外观，需要缩小对应保护区并重新检查手指。
- **显存不足。** 关闭其他占用显存的任务，改为节省模式，降低分辨率并单张测试。
- **工作流重放不一致。** 绘境还会在本机做保护区回贴和局部合成。只重放 ComfyUI 工作流可能得到中间图。
- **如何管理设置。** 用户参数通常保存在 `%LOCALAPPDATA%\HuijingStudio`。旧版和新版可能共用设置，避免同时修改。反馈问题时不要上传整份配置或任务目录。

[返回项目介绍](../README.md) · [详细操作指南](../src/Guide10.txt)

