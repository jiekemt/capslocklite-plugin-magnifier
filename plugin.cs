// CapsLock Lite 屏幕放大镜插件
// 版本：1.9.6
// 适用：CapsLock Lite 1.3.0（插件契约 1）
// 许可：MIT（见分发包内 LICENSE）
//
// 1.9.6 的主要变化：
//   · 去掉换位的 250ms 回位窗口：躲开之后，光标一不再被右下落点压住就立刻切回右下，不再等
//     连续 250ms。回位变快、更跟手；不会因此在边界上打摆——进入躲开要求光标压进 6dip，
//     回位只要求“不再压住”，这一进一出的差值本身就是迟滞带，±2px 抖动穿不过去
//
// 1.9.5 的主要变化：
//   · 不再因为“镜片压住光标”而隐藏系统指针：1.9.2 那套自动隐藏（光标落进镜片矩形就换成空白
//     光标）在躲让动画途中会频繁触发，指针时隐时现，反而让人看不清现在指到哪。现在只有显式打开
//     “遮挡光标”选项时才隐藏指针，其它情况（包括镜片临时滑过光标）一律保留指针
//
// 1.9.4 的主要变化：
//   · 换位改成“躲一下再回来”：镜片默认停在光标右下；只有右下落点被安全区右下角顶住
//     （两个轴同时贴边，镜片被挤在角落）且这个落点确实压住了光标（压进 6dip 以上）时，
//     才躲到左上给光标腾位置。只看“被顶住”会在光标已跑到镜片外面时白跳一次
//   · 回位带 250ms 缓冲：躲开之后，一旦光标不再被右下落点压住，连续 250ms 都如此就立刻
//     切回右下；期间又被压住则计时清零，所以边界上下晃动不会来回翻
//   · 两个方向都走 30 帧（约 500ms）smootherstep 动画，途中仍然跟手
//   · “两个落点差不到 32dip 就不翻”的判据保留：光标跑到屏幕边、屏幕角时两个落点会被夹到
//     同一个角落，这种翻位只会抖一下
//
// 1.9.3 的主要变化（换位规则已被 1.9.4 取代，此处仅作记录）：
//   · 换位回到“两处循环”：镜片只有“光标右下”和“光标左上”两个落点。默认右下；只有镜片的
//     右下角被安全区右下角顶住时才翻到左上，翻过去就固定下来，直到左上角也被安全区左上角
//     顶住才翻回右下。翻一次走 30 帧（60fps 下约 500ms）smootherstep，途中仍跟手
//   · 换位闭锁：翻过一次后，必须等当前这个角先松开（不再被顶住）才允许下一次。两个角的判据
//     在中小镜片下互斥、不会重叠；大镜片（如特大 1080×680）下可能同时被顶住，这层闭锁防止
//     每 30 帧来回翻。
//   · 换位要“挪得动”才算：光标跑到安全区外（屏幕边、屏幕角）时，两个落点会被夹到同一个
//     角落，只差几个像素；这种翻位没有意义，还容易被 ±2px 抖动触发。现在要求两个落点
//     相差 32dip 以上才翻
//
// 1.9.2 的主要变化：
//   · 镜片压住光标时隐藏系统指针：指针箭头是系统画在窗口之上的，镜片盖不住它，于是镜片里会
//     同时出现箭头和十字准心，分不清哪个才是准确位置。现在只要光标落在镜片矩形内就把系统指针
//     藏起来，只留十字准心标位置（状态做了缓存，避免每帧重复替换系统光标）
//   · 原来的“遮挡光标”选项语义不变：仍会强制镜片居中盖住光标；隐藏指针不再是它的专利
//
// 1.9.1 的主要变化：
//   · 把 1.11.1 的跨屏滑行加回来：光标跨到另一台显示器（或分辨率、任务栏变动导致工作区变化）时，
//     窗口从当前实际位置滑到新屏的目标位置，30 帧（60fps 下约 500ms）smootherstep 起停无速度突变，
//     不再一步跳过去。滑动途中终点每帧重算，所以镜片仍然跟着光标，结束时正好落位、不会二次跳
//   · 明确一点：镜片允许盖住光标，不做任何“让位 / 换位”。光标被画面压住时靠十字准心定位，
//     1.9.0 固定右下角的摆放本身就不回避重合——摆到哪算哪，被安全区顶住就停在边界上
//
// 1.9.0 的主要变化：
//   · 去掉自动换位：镜片固定停在光标右下角，被安全区边界顶住就停在边界上，不再自己
//     翻到另一侧。换位点对使用者来说难以预期（尤其镜片很大时），收益远小于困惑；
//     安全区已经保证镜片不会贴到屏幕边缘，停在边界上就足够
//   · 随之删除换位状态机、smootherstep 缓动、ShouldFlip / ResolvePlacement /
//     PlacementOverflow / IsPlacementUsable / OffsetForSlot 等一批不再需要的代码
//
// 1.8.0 的主要变化：
//   · 换成“安全区”布局：镜片的活动范围改成工作区四边各内缩 10%，摆放判定、换位判据、
//     窗口夹取全部按这个矩形算，镜片永远不会贴到屏幕边缘，也就不会压住任务栏、
//     浏览器收藏栏或屏幕圆角。小屏装不下镜片时按镜片尺寸外扩后再与工作区相交
//   · 换位动画 15 帧（约 250ms）；镜片距离上限 500px → 1000px
//     （1.9.0 起换位动画连同换位一起移除，此条仅作历史记录）
//
// 1.7.0 的主要变化：
//   · 换位改成“指针越过准心才翻”：贴到屏幕边缘时不再立刻换位，先让镜片紧贴边缘
//     停住（窗口本来就按工作区夹取），指针继续朝边缘走、越过镜片中心的十字准心
//     之后才翻到另一侧。镜片越大越不容易误触，在中间上下移动也不会来回跳
//   · 跨过屏幕中线不再换位：镜片突然跳到另一边只会让人疑惑，那个“偏好更优角落”
//     的分支已整体关闭，ResolvePlacement 只在确实要换位时负责挑一个可用角落
//   · 换位动画 15 帧（约 250ms）并用 smootherstep，起停没有速度突变
//   · 镜片距离上限 500px → 1000px，可以把镜片放得更远
//
// 1.6.0 的主要变化：
//   · 画面实时：抓屏搬到独立后台线程，配三缓冲轮流写入。每一帧都是新画面，
//     视频、滚动、动画立刻跟上；CopyFromScreen 的 10–30ms 不再占用 UI 线程。
//     （1.5.0 的“超采样缓冲”只在镜片离开缓存区时才重抓，屏幕内容因此是静止的）
//   · 帧率：定时器 16ms → 8ms，配合 timeBeginPeriod(1) 与每帧立即 Update()，
//     实测 40fps → 60fps，鼠标移动不再“一步一顿”
//   · 任意倍率稳：绘制只锚定采样中心，源矩形带小数、目标矩形取整、Bilinear 采样，
//     与窗口取整位置完全解耦；旧的缓存相位补偿与锚点符号补偿一并删除
//   · 跟随光滑：改用纯指数低通，去掉“落后量超过上限就硬拽回来”的非线性夹取与
//     0.08 吸附，缓冲 0% 时也保留 10ms 基础阻尼，任何倍率下都没有速度突变
//   · 抓屏范围每帧按采样中心重算，四周留出余量抵消抓屏延迟
//   · 修掉"镜片把自己拍进画面"：WDA_EXCLUDEFROMCAPTURE 在句柄创建时设置会静默
//     失效（回读为 0x11 却不生效），于是镜片自身进入抓屏缓冲、画面随光标抖动。
//     改为抓屏线程每帧幂等重设 + 窗口可见后再确认一次
//   · 修掉"画面露在黑框外"：窗口 Region 只把 client 裁成镜片形状，画面却铺满整个
//     client，最外 1px 就落在黑框外面（看上去像边上镶了一圈白线）。现在黑框改成
//     "填充环"：0–3px 纯黑、3–5px 白色高光，画面从 5px 开始，不再用 SetClip 裁剪
//     （GDI+ 的裁剪是 1 位掩码，会把内沿切成硬台阶），内沿靠抗锯齿填充过渡
//
// 1.5.0 的主要变化：
//   · 每一档镜片尺寸都翻倍（小 480×320、中 640×420、大 840×540、特大 1080×680）
//   · 采样改为“超采样缓冲”：一次抓取比视口更大的范围，镜片在缓冲内移动时
//     只改绘制偏移，不再每帧重新抓屏。2×/3× 下采样网格不会逐帧跳 1px，
//     配合 Bicubic/Bilinear 的小数原点采样，画面更稳定
//   · 大镜片自动用 Bilinear，避免 60fps 下 GDI+ 重采样拖慢帧率
//   · 保留 1.4.3 的 GDI+ 修复与 1.4.2 的窗口取整补偿、低倍率阻尼
//
// 1.4.3 的主要变化：
//   · 修复 2×/3× 画面剧烈抖动：根因是 GDI+ 的 HighQualityBicubic /
//     HighQualityBilinear 在目标原点带小数时不做亚像素平移，而是“先反向漂移、
//     跨过 0.5 再猛跳约 1px”。改成 Bicubic 后按小数原点连续采样
//   · 保留 1.4.2 的窗口取整补偿与低倍率阻尼
//
// 1.4.2 的主要变化：
//   · 窗口位置只能按整数像素移动，旧版会把整幅画面带着 1px 跳；
//     现在把取整残差从绘制位置中补偿掉，画面在世界坐标里连续，
//     同时加大低倍率阻尼（8× 最高，2×/3× 也明显更稳）
//   · 新增“遮挡光标”开关：镜片居中盖住光标并隐藏系统指针，关闭镜片自动恢复
//
// 1.4.1 的主要变化：
//   · 镜片距离改为“镜片中心到光标的直线距离”：0 时中心与光标重合、镜片盖住光标；
//     数值增大时沿对角线远离，实际距离与滑块数值一致
//   · 镜片覆盖采样区时，在捕获瞬间临时把自身排除，关闭“捕获排除”也能保持实时画面
//
// 1.4.0 的主要变化：
//   · 缓冲强度、镜片距离、捕获排除加入设置页（数值滑块 / 开关）
//   · 默认缓冲加强；缓冲强度 0–100% 可调，0% 为不缓冲
//   · 放大倍数、镜片尺寸、形状、距离切换都带过渡，不再重置镜片位置
//   · 缩放本身也有过渡：捕获范围与绘制比例连续变化，不再瞬间跳变
//   · 贴边时采样范围整体留在屏幕内，倍数保持恒定
//   · 镜片换位保持 smoothstep 过渡与滞回；捕获排除可关闭
//
// 两个动作：
//   · 开关放大镜 —— 在鼠标旁显示 / 关闭镜片
//   · 循环变焦   —— 2× → 3× → … → 8× → 2× 循环；未打开时先打开镜片
//
// 镜片外观（倍数、尺寸、形状、平滑、十字准心）、缓冲、距离和捕获排除
// 在「插件 → 设置 → 放大镜」里调整，修改立即生效。配置写在插件自己的目录里：
//   plugins\com.capslocklite.magnifier\magnifier.ini
// 目录由宿主通过 IPluginHosted 提供，与插件源码放在一起；旧版本写在数据目录根下的
// magnifier.ini 会在第一次读取时被沿用。
//
// 只使用 C# 5 语法；只调用插件契约与 WinForms 公开 API。

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using CapsLockLite;

namespace CapsLockLite.Plugins.Magnifier
{
    /// <summary>插件入口：开关动作 + 循环变焦动作 + 自带设置页。</summary>
    public sealed class MagnifierPlugin : IPlugin, IPluginWithSettingsSchema,
        IPluginSettingsSchemaController, IPluginThemeAware, IPluginHosted
    {
        public MagnifierPlugin()
        {
            // 清理上次异常退出可能留下的空白光标，并确保宿主退出时恢复。
            CursorCover.Restore();
            Application.ApplicationExit += delegate
            {
                CursorCover.Restore();
                LensService.Shutdown();
            };
        }

        public string Id { get { return "com.capslocklite.magnifier"; } }
        public string Name { get { return "屏幕放大镜"; } }
        public string Version { get { return "1.9.6"; } }
        public string Author { get { return "CapsLock Lite 社区"; } }
        public string Description { get { return "跟随鼠标的放大镜镜片；倍数、尺寸、形状、缓冲与捕获选项在插件设置页调整。"; } }

        public IPluginAction[] CreateActions()
        {
            return new IPluginAction[]
            {
                new MagnifierToggleAction(),
                new MagnifierCycleAction()
            };
        }

        // ---- declarative host page (schema v2) ---------------------------
        // The host draws four grouped cards with segmented choices, sliders,
        // toggles and themed chrome. The plugin only owns validation + live config.
        public PluginSettingsSchema CreateSettingsSchema()
        {
            LensOptions o = LensService.Options;
            PluginSettingsSchema schema = new PluginSettingsSchema();
            schema.Title = "屏幕放大镜";
            schema.Description = "调整镜片里的画面、跟随手感与显示行为。控件由 CapsLockLite 按当前六套主题统一绘制；每项修改立即作用到正在使用的镜片，并自动保存到放大镜原有配置。";
            schema.UseHostStorage = false;

            PluginSettingsSection picture = new PluginSettingsSection();
            picture.Title = "画面";
            picture.Description = "决定镜片里看多大、镜片占多少画面，以及外轮廓的形状。";
            PluginSettingField zoom = new PluginSettingField { Key = "zoom", Label = "放大倍数", Description = "倍数越高越容易看清小字，一次看到的范围也越小。", Kind = PluginSettingKind.Choice, Editor = PluginSettingEditor.Dropdown, DefaultValue = o.Zoom.ToString(CultureInfo.InvariantCulture) };
            for (int z = 2; z <= 8; z++) zoom.Options.Add(new PluginSettingOption { Value = z.ToString(CultureInfo.InvariantCulture), Label = z.ToString(CultureInfo.InvariantCulture) + "×" });
            picture.Fields.Add(zoom);
            PluginSettingField size = new PluginSettingField { Key = "size", Label = "镜片尺寸", Description = "从小到特大四档；圆形会取该档较小的边长作为直径。", Kind = PluginSettingKind.Choice, Editor = PluginSettingEditor.Segmented, DefaultValue = o.SizeId.ToString(CultureInfo.InvariantCulture) };
            size.Options.Add(new PluginSettingOption { Value = "0", Label = "小" });
            size.Options.Add(new PluginSettingOption { Value = "1", Label = "中" });
            size.Options.Add(new PluginSettingOption { Value = "2", Label = "大" });
            size.Options.Add(new PluginSettingOption { Value = "3", Label = "特大" });
            picture.Fields.Add(size);
            PluginSettingField shape = new PluginSettingField { Key = "shape", Label = "镜片形状", Description = "圆角、直角矩形或圆形；只改变镜片轮廓，不改变放大内容。", Kind = PluginSettingKind.Choice, Editor = PluginSettingEditor.Segmented, DefaultValue = o.Shape.ToString(CultureInfo.InvariantCulture) };
            shape.Options.Add(new PluginSettingOption { Value = "0", Label = "圆角" });
            shape.Options.Add(new PluginSettingOption { Value = "1", Label = "矩形" });
            shape.Options.Add(new PluginSettingOption { Value = "2", Label = "圆形" });
            picture.Fields.Add(shape);
            schema.Sections.Add(picture);

            PluginSettingsSection quality = new PluginSettingsSection();
            quality.Title = "画质";
            quality.Description = "在清晰度和定位辅助之间取平衡。";
            quality.Fields.Add(new PluginSettingField { Key = "smooth", Label = "平滑放大", Description = "开启时用平滑重采样，缩小或非整数倍时边缘更柔和；关闭时保留更锐利的像素边缘。", Kind = PluginSettingKind.Toggle, DefaultValue = o.Smooth ? "1" : "0" });
            quality.Fields.Add(new PluginSettingField { Key = "crosshair", Label = "显示十字准心", Description = "在镜片内标出系统指针的真实位置；画面缓冲时准心与画面中心短暂分离属正常现象。", Kind = PluginSettingKind.Toggle, DefaultValue = o.Crosshair ? "1" : "0" });
            schema.Sections.Add(quality);

            PluginSettingsSection follow = new PluginSettingsSection();
            follow.Title = "跟随";
            follow.Description = "缓冲让镜片画面更稳定，距离决定镜片离开光标的程度。";
            follow.Fields.Add(new PluginSettingField { Key = "buffer", Label = "缓冲强度", Description = "数值越大，镜片画面跟随得越柔和、延迟感越明显；零接近即时跟随。", Kind = PluginSettingKind.Slider, Minimum = 0, Maximum = 100, Increment = 1, Unit = "%", DefaultValue = o.Buffer.ToString(CultureInfo.InvariantCulture) });
            follow.Fields.Add(new PluginSettingField { Key = "distance", Label = "镜片距离", Description = "镜片中心到光标的直线距离；零表示居中覆盖光标。下方单独开启“遮挡光标”时以它为优先。", Kind = PluginSettingKind.Slider, Minimum = 0, Maximum = LensOptions.MaxDistance, Increment = 10, Unit = "px", DefaultValue = o.Distance.ToString(CultureInfo.InvariantCulture) });
            schema.Sections.Add(follow);

            PluginSettingsSection behavior = new PluginSettingsSection();
            behavior.Title = "显示行为";
            behavior.Description = "控制放大镜与其他窗口、系统指针之间的关系。";
            behavior.Fields.Add(new PluginSettingField { Key = "excludecapture", Label = "捕获排除", Description = "开启后，其他程序截图或录屏时不会拍到放大镜；放大镜自己的实时采样仍会自动排除镜片。", Kind = PluginSettingKind.Toggle, DefaultValue = o.ExcludeCapture ? "1" : "0" });
            behavior.Fields.Add(new PluginSettingField { Key = "covercursor", Label = "遮挡光标", Description = "开启后镜片居中盖住光标并隐藏系统指针，优先于上方的镜片距离；关闭后按镜片距离跟随，并始终保留系统指针。", Kind = PluginSettingKind.Toggle, DefaultValue = o.CoverCursor ? "1" : "0" });
            schema.Sections.Add(behavior);
            return schema;
        }

        private static int ReadOption(string value, string label, int min, int max)
        {
            int parsed;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) || parsed < min || parsed > max)
                throw new ArgumentException(label + "不在可选范围内，修改已撤销。");
            return parsed;
        }
        private static bool ReadToggle(string value, string label)
        {
            if (value == "1") return true; if (value == "0") return false;
            throw new ArgumentException(label + "只能是开启或关闭，修改已撤销。");
        }

        /// <summary>Strict validation against the four groups. LensOptions itself clamps
        /// legacy INI values; live edits instead reject out-of-range input. Persist the
        /// existing INI before swapping runtime options so both roll back together.</summary>
        public string ApplySetting(string key, string value)
        {
            LensOptions o = LensService.Options;
            int zoom = o.Zoom, sizeId = o.SizeId, shape = o.Shape, buffer = o.Buffer, distance = o.Distance;
            bool smooth = o.Smooth, crosshair = o.Crosshair, exclude = o.ExcludeCapture, cover = o.CoverCursor;
            switch (key)
            {
                case "zoom": zoom = ReadOption(value, "放大倍数", 2, 8); break;
                case "size": sizeId = ReadOption(value, "镜片尺寸", 0, 3); break;
                case "shape": shape = ReadOption(value, "镜片形状", 0, 2); break;
                case "smooth": smooth = ReadToggle(value, "平滑放大"); break;
                case "crosshair": crosshair = ReadToggle(value, "显示十字准心"); break;
                case "buffer": buffer = ReadOption(value, "缓冲强度", 0, 100); break;
                case "distance": distance = ReadOption(value, "镜片距离", 0, LensOptions.MaxDistance); break;
                case "excludecapture": exclude = ReadToggle(value, "捕获排除"); break;
                case "covercursor": cover = ReadToggle(value, "遮挡光标"); break;
                default: throw new ArgumentException("未知的放大镜设置：" + key);
            }
            LensOptions candidate = new LensOptions(zoom, sizeId, shape, smooth, crosshair, buffer, distance, exclude, cover);
            string error;
            if (!LensService.TryApply(candidate, out error)) throw new IOException("保存放大镜配置失败，设置未应用：" + error);
            LensOptions applied = LensService.Options;
            switch (key)
            {
                case "zoom": return applied.Zoom.ToString(CultureInfo.InvariantCulture);
                case "size": return applied.SizeId.ToString(CultureInfo.InvariantCulture);
                case "shape": return applied.Shape.ToString(CultureInfo.InvariantCulture);
                case "smooth": return applied.Smooth ? "1" : "0";
                case "crosshair": return applied.Crosshair ? "1" : "0";
                case "buffer": return applied.Buffer.ToString(CultureInfo.InvariantCulture);
                case "distance": return applied.Distance.ToString(CultureInfo.InvariantCulture);
                case "excludecapture": return applied.ExcludeCapture ? "1" : "0";
                default: return applied.CoverCursor ? "1" : "0";
            }
        }

        public void RunSettingAction(string actionId)
        {
            throw new ArgumentException("放大镜没有可执行的动作：" + actionId);
        }

        /// <summary>Host theme/DPI changed: refresh overlay chrome immediately; the
        /// magnified screen content and crosshair contrast colours stay untouched.</summary>
        public void OnThemeChanged(PluginThemePalette palette)
        {
            LensService.UpdateAppearance(palette);
        }

        /// <summary>
        /// 宿主在加载时调用：把插件自己的目录（plugins\&lt;插件 Id&gt;）交过来，
        /// magnifier.ini 因此和 magnifier.cs 放在一起。
        /// </summary>
        public void Initialize(PluginHostInfo host)
        {
            LensOptions.DataDirectory = host == null ? null : host.DataDirectory;
            LensChrome.Use(host == null ? null : host.Theme);
        }
    }

    internal sealed class MagnifierToggleAction : IPluginAction
    {
        public string Id { get { return "toggle"; } }
        public string Category { get { return "放大镜"; } }
        public string Name { get { return "开关放大镜"; } }
        public string Description { get { return "在鼠标旁显示放大镜，再按一次关闭；样式在「插件 → 设置」里调整。"; } }
        public ActionParamKind ParamKind { get { return ActionParamKind.None; } }
        public string DefaultParam { get { return string.Empty; } }
        public bool Repeatable { get { return false; } }

        public void Execute(PluginContext context)
        {
            LensService.Toggle(context);
        }
    }

    internal sealed class MagnifierCycleAction : IPluginAction
    {
        private const int CycleIntervalMs = 160;
        private int _lastCycleTick;

        public string Id { get { return "zoom"; } }
        public string Category { get { return "放大镜"; } }
        public string Name { get { return "循环变焦"; } }
        public string Description { get { return "在 2×–8× 之间循环；未打开时先打开镜片。触发类型选「按住连发」可连续变焦。"; } }
        public ActionParamKind ParamKind { get { return ActionParamKind.None; } }
        public string DefaultParam { get { return string.Empty; } }
        public bool Repeatable { get { return true; } }

        public void Execute(PluginContext context)
        {
            if (context == null) return;

            // 只在镜片已经打开时限制连发速度：宿主的连发间隔约 40ms，
            // 离散的倍数切换如果不限速，会在一瞬间从 2× 冲到 8×。
            // 关闭状态下的第一次触发必须立即打开镜片，不能被上一次循环挡住。
            if (LensService.IsOpen)
            {
                int now = Environment.TickCount;
                int elapsed = unchecked(now - _lastCycleTick);
                if (_lastCycleTick != 0 && elapsed >= 0 && elapsed < CycleIntervalMs) return;
            }

            _lastCycleTick = Environment.TickCount;
            LensService.CycleZoom(context);
        }
    }

    // ------------------------------------------------------------------
    // 配置模型与持久化
    // ------------------------------------------------------------------

    internal sealed class LensOptions
    {
        private static readonly int[] PresetWidths = new int[] { 480, 640, 840, 1080 };
        private static readonly int[] PresetHeights = new int[] { 320, 420, 540, 680 };
        private static readonly string[] PresetNames = new string[] { "小", "中", "大", "特大" };
        private static readonly string[] ShapeNames = new string[] { "圆角", "矩形", "圆形" };

        public static readonly LensOptions Default = new LensOptions(4, 1, 0, true, true, 60, 300, true, false);

        public readonly int Zoom;
        public readonly int SizeId;
        public readonly int Shape;
        public readonly bool Smooth;
        public readonly bool Crosshair;

        /// <summary>画面跟随的缓冲强度，0–100；越大越柔和、越慢。</summary>
        public readonly int Buffer;

        /// <summary>镜片中心与光标的距离（DIP）上限，0 表示中心重合、镜片盖住光标。</summary>
        public const int MaxDistance = 1000;

        /// <summary>镜片中心与光标的距离（DIP），0–1000；0 表示中心重合、镜片盖住光标。</summary>
        public readonly int Distance;

        /// <summary>是否把镜片排除在屏幕捕获之外，避免截图 / 录屏拍到镜片自身。</summary>
        public readonly bool ExcludeCapture;

        /// <summary>是否遮挡光标：镜片居中盖住光标，并隐藏系统鼠标指针。</summary>
        public readonly bool CoverCursor;

        public LensOptions(int zoom, int sizeId, int shape, bool smooth, bool crosshair,
            int buffer, int distance, bool excludeCapture, bool coverCursor)
        {
            Zoom = ClampZoom(zoom);
            SizeId = Clamp(sizeId, 0, PresetWidths.Length - 1);
            Shape = Clamp(shape, 0, ShapeNames.Length - 1);
            Smooth = smooth;
            Crosshair = crosshair;
            Buffer = Clamp(buffer, 0, 100);
            Distance = Clamp(distance, 0, MaxDistance);
            ExcludeCapture = excludeCapture;
            CoverCursor = coverCursor;
        }

        public LensOptions WithZoom(int zoom)
        {
            return new LensOptions(zoom, SizeId, Shape, Smooth, Crosshair, Buffer,
                Distance, ExcludeCapture, CoverCursor);
        }

        public static int NextZoom(int zoom)
        {
            int current = ClampZoom(zoom);
            return current >= 8 ? 2 : current + 1;
        }

        public string Describe()
        {
            return Zoom.ToString(CultureInfo.InvariantCulture) + "× · "
                + PresetNames[SizeId] + " · " + ShapeNames[Shape];
        }

        /// <summary>镜片在屏幕上的物理像素尺寸；DPI 只影响显示大小，不影响放大倍数。</summary>
        public Size GetPixelSize(int dpi)
        {
            float scale = (dpi > 0 ? dpi : 96) / 96f;
            int width = (int)Math.Round(PresetWidths[SizeId] * scale);
            int height = (int)Math.Round(PresetHeights[SizeId] * scale);
            if (Shape == 2)
            {
                int side = Math.Min(width, height);
                width = side;
                height = side;
            }
            return new Size(Math.Max(64, width), Math.Max(64, height));
        }

        public static string SizeName(int id)
        {
            return PresetNames[Clamp(id, 0, PresetNames.Length - 1)];
        }

        public static string ShapeName(int shape)
        {
            return ShapeNames[Clamp(shape, 0, ShapeNames.Length - 1)];
        }

        public static int ClampZoom(int zoom)
        {
            return Clamp(zoom, 2, 8);
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        // ---- 文件 -------------------------------------------------------

        /// <summary>宿主给的插件目录（plugins\&lt;插件 Id&gt;）；为空时回退到旧位置。</summary>
        public static string DataDirectory;

        public static string SettingsPath()
        {
            return Path.Combine(SettingsDirectory(), "magnifier.ini");
        }

        public static string SettingsDirectory()
        {
            if (!string.IsNullOrEmpty(DataDirectory)) return DataDirectory;
            return LegacyDirectory();
        }

        /// <summary>旧版本使用的位置：宿主数据目录根下。</summary>
        private static string LegacyDirectory()
        {
            string explicitDir = Environment.GetEnvironmentVariable("CAPSLOCKLITE_DATA_DIR");
            if (!string.IsNullOrEmpty(explicitDir)) return explicitDir.Trim().Trim('"');

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!string.IsNullOrEmpty(appData))
            {
                string host = Path.Combine(appData, "CapsLockLite");
                if (Directory.Exists(host)) return host;
                try
                {
                    Directory.CreateDirectory(host);
                    return host;
                }
                catch
                {
                }
            }

            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            if (!string.IsNullOrEmpty(exeDir))
            {
                string fallback = Path.Combine(exeDir, "CapsLockLite-data");
                if (Directory.Exists(fallback)) return fallback;
            }

            return Path.Combine(Path.GetTempPath(), "CapsLockLite");
        }

        /// <summary>旧位置的 ini；新位置缺失时读一次，下次保存写到插件目录。</summary>
        private static string LegacySettingsPath()
        {
            if (string.IsNullOrEmpty(DataDirectory)) return "";
            try
            {
                string legacy = Path.Combine(LegacyDirectory(), "magnifier.ini");
                return string.Equals(legacy, SettingsPath(), StringComparison.OrdinalIgnoreCase)
                    ? "" : legacy;
            }
            catch
            {
                return "";
            }
        }

        public static LensOptions Load(out string error)
        {
            error = null;
            try
            {
                string path = SettingsPath();
                if (!File.Exists(path))
                {
                    // First run after the plugin moved into its own folder: read
                    // the old file once; the next save writes to the new place.
                    string legacy = LegacySettingsPath();
                    if (string.IsNullOrEmpty(legacy) || !File.Exists(legacy)) return Default;
                    path = legacy;
                }

                int zoom = Default.Zoom;
                int size = Default.SizeId;
                int shape = Default.Shape;
                bool smooth = Default.Smooth;
                bool crosshair = Default.Crosshair;
                int buffer = Default.Buffer;
                int distance = Default.Distance;
                bool hasDistance = false;
                int legacyGap = -1;
                bool excludeCapture = Default.ExcludeCapture;
                bool coverCursor = Default.CoverCursor;

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;

                    int equals = line.IndexOf('=');
                    if (equals <= 0) continue;

                    string key = line.Substring(0, equals).Trim().ToLowerInvariant();
                    string value = line.Substring(equals + 1).Trim();
                    if (key == "zoom") zoom = ParseInt(value, zoom);
                    else if (key == "size") size = ParseInt(value, size);
                    else if (key == "shape") shape = ParseInt(value, shape);
                    else if (key == "smooth") smooth = ParseBool(value, smooth);
                    else if (key == "crosshair") crosshair = ParseBool(value, crosshair);
                    else if (key == "buffer") buffer = ParseInt(value, buffer);
                    else if (key == "distance")
                    {
                        distance = ParseInt(value, distance);
                        hasDistance = true;
                    }
                    else if (key == "gap") legacyGap = ParseInt(value, legacyGap);
                    else if (key == "excludecapture") excludeCapture = ParseBool(value, excludeCapture);
                    else if (key == "covercursor") coverCursor = ParseBool(value, coverCursor);
                }

                // 1.4.x 的 gap 是“镜片与采样区的留白”；新版本改为“中心到光标的距离”，
                // 旧值直接沿用（0 仍然表示紧贴 / 居中），没有新键时用它兼容旧配置。
                if (!hasDistance && legacyGap >= 0) distance = legacyGap;

                return new LensOptions(zoom, size, shape, smooth, crosshair, buffer,
                    distance, excludeCapture, coverCursor);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return Default;
            }
        }

        public static bool Save(LensOptions options, out string error)
        {
            try
            {
                string path = SettingsPath();
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                StringBuilder builder = new StringBuilder();
                builder.AppendLine("# CapsLock Lite 屏幕放大镜设置");
                builder.AppendLine("# zoom 2-8；size 0-3（小/中/大/特大）；shape 0 圆角 / 1 矩形 / 2 圆形");
                builder.AppendLine("# buffer 0-100 画面跟随缓冲");
                builder.AppendLine("# distance 0-1000 弹簧静止长度（镜片中心到光标的距离；0 即居中盖住光标）");
                builder.AppendLine("# excludecapture 1 表示截图 / 录屏时不显示镜片");
                builder.AppendLine("# covercursor 1 表示镜片居中盖住光标并隐藏系统指针");
                builder.AppendLine("zoom=" + options.Zoom.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("size=" + options.SizeId.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("shape=" + options.Shape.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("smooth=" + (options.Smooth ? "1" : "0"));
                builder.AppendLine("crosshair=" + (options.Crosshair ? "1" : "0"));
                builder.AppendLine("buffer=" + options.Buffer.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("distance=" + options.Distance.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("excludecapture=" + (options.ExcludeCapture ? "1" : "0"));
                builder.AppendLine("covercursor=" + (options.CoverCursor ? "1" : "0"));

                File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static int ParseInt(string text, int fallback)
        {
            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return value;
            return fallback;
        }

        private static bool ParseBool(string text, bool fallback)
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            string value = text.Trim().ToLowerInvariant();
            if (value == "1" || value == "true" || value == "on" || value == "yes") return true;
            if (value == "0" || value == "false" || value == "off" || value == "no") return false;
            return fallback;
        }
    }

    // ------------------------------------------------------------------
    // 服务：配置、开关、错误处理
    // ------------------------------------------------------------------

    /// <summary>Host theme palette for the magnifier's own window chrome only.
    /// Captured pixels and the contrast crosshair are deliberately unchanged.</summary>
    internal static class LensChrome
    {
        private static PluginThemePalette _palette;
        public static void Use(PluginThemePalette palette) { if (palette != null) _palette = palette; }
        public static Color Frame { get { return _palette == null ? Color.FromArgb(20, 20, 20) : (_palette.IsDark ? _palette.Canvas : _palette.TextPrimary); } }
        public static Color Rim { get { return _palette == null ? Color.FromArgb(235, 255, 255, 255) : _palette.Accent; } }
        public static Color Empty { get { return _palette == null ? Color.FromArgb(28, 28, 28) : _palette.Layer; } }
    }

    internal static class LensService
    {
        private static readonly object Gate = new object();
        private static volatile LensOptions _options;
        private static LensForm _form;
        private static string _loadError;

        static LensService()
        {
            string error;
            _options = LensOptions.Load(out error);
            _loadError = error;
        }

        public static event EventHandler Changed;

        public static LensOptions Options
        {
            get { return _options; }
        }

        public static bool IsOpen
        {
            get
            {
                lock (Gate)
                {
                    return _form != null && !_form.IsDisposed;
                }
            }
        }

        public static void Toggle(PluginContext context)
        {
            if (context == null) return;
            ReportLoadError(context);

            lock (Gate)
            {
                if (_form != null && !_form.IsDisposed)
                {
                    LensForm form = _form;
                    _form = null;
                    try { form.Close(); }
                    catch { }
                    context.Report("放大镜已关闭");
                    return;
                }

                ShowCore(context);
            }
        }

        public static void CycleZoom(PluginContext context)
        {
            if (context == null) return;
            ReportLoadError(context);

            lock (Gate)
            {
                if (_form == null || _form.IsDisposed)
                {
                    // 未打开时先打开镜片；下一次触发才进入循环。
                    ShowCore(context);
                    return;
                }
            }

            int next = LensOptions.NextZoom(_options.Zoom);
            Apply(_options.WithZoom(next), context.Error);
            context.Report("放大倍数：" + next.ToString(CultureInfo.InvariantCulture) + "×");
        }

        /// <summary>Save first, then swap the live options: a failed INI write leaves
        /// both runtime and disk on the previous value and returns false with a reason.</summary>
        public static bool TryApply(LensOptions options, out string error)
        {
            error = null;
            if (options == null) { error = "配置为空"; return false; }
            if (!LensOptions.Save(options, out error)) return false;
            _options = options;
            EventHandler handler = Changed;
            if (handler != null)
            {
                try { handler(null, EventArgs.Empty); }
                catch { }
            }
            return true;
        }

        public static bool Apply(LensOptions options, Action<string> onError)
        {
            string error;
            bool saved = TryApply(options, out error);
            if (!saved && onError != null)
            {
                try { onError("保存放大镜设置失败：" + error); }
                catch { }
            }
            return saved;
        }

        public static void UpdateAppearance(PluginThemePalette palette)
        {
            LensChrome.Use(palette);
            LensForm form;
            lock (Gate) { form = _form; }
            if (form == null || form.IsDisposed) return;
            try
            {
                if (form.InvokeRequired) form.BeginInvoke((MethodInvoker)delegate { if (!form.IsDisposed) form.Invalidate(); });
                else form.Invalidate();
            }
            catch { }
        }

        public static void Shutdown()
        {
            LensForm form;
            lock (Gate)
            {
                form = _form;
                _form = null;
            }

            if (form == null) return;
            try { form.Close(); }
            catch { }
        }

        private static void ShowCore(PluginContext context)
        {
            LensForm form = null;
            try
            {
                form = new LensForm(context.Error);
                form.FormClosed += OnFormClosed;
                _form = form;
                form.Show();
                form.KeepOnTop();
                context.Report("放大镜已开启 · " + _options.Describe() + "（再按一次关闭）");
            }
            catch (Exception ex)
            {
                if (ReferenceEquals(_form, form)) _form = null;
                if (form != null)
                {
                    try { form.Dispose(); }
                    catch { }
                }
                context.Error("无法开启放大镜：" + ex.Message);
                context.Log(ex.ToString());
            }
        }

        private static void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            lock (Gate)
            {
                if (ReferenceEquals(_form, sender)) _form = null;
            }
        }

        private static void ReportLoadError(PluginContext context)
        {
            string error = _loadError;
            if (error == null) return;
            _loadError = null;
            try { context.Log("读取放大镜设置失败，已使用默认设置：" + error); }
            catch { }
        }
    }

    /// <summary>
    /// 用空白系统光标实现“遮挡光标”。SetSystemCursor 只替换光标外观，
    /// 不影响鼠标输入；关闭镜片或插件退出时用 SPI_SETCURSORS 恢复系统方案。
    /// </summary>
    internal static class CursorCover
    {
        private const uint SPI_SETCURSORS = 0x0057;

        private static readonly uint[] SystemCursorIds = new uint[]
        {
            32512, 32513, 32514, 32515, 32516, 32640, 32641, 32642,
            32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651
        };

        private static bool _hidden;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CreateCursor(IntPtr hInst, int xHotSpot, int yHotSpot,
            int nWidth, int nHeight, byte[] pvANDPlane, byte[] pvXORPlane);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyCursor(IntPtr hCursor);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam,
            IntPtr pvParam, uint fWinIni);

        public static bool Hidden
        {
            get { return _hidden; }
        }

        public static void Hide()
        {
            if (_hidden) return;

            bool any = false;
            byte[] andMask = new byte[] { 0xFF, 0xFF };
            byte[] xorMask = new byte[] { 0x00, 0x00 };
            for (int i = 0; i < SystemCursorIds.Length; i++)
            {
                IntPtr blank = CreateCursor(IntPtr.Zero, 0, 0, 1, 1, andMask, xorMask);
                if (blank == IntPtr.Zero) continue;

                if (SetSystemCursor(blank, SystemCursorIds[i]))
                {
                    any = true;
                }
                else
                {
                    try { DestroyCursor(blank); }
                    catch { }
                }
            }

            _hidden = any;
        }

        public static void Show()
        {
            if (!_hidden) return;
            _hidden = false;
            RestoreSystemCursors();
        }

        /// <summary>恢复系统光标方案；也用于清理上次异常退出留下的空白光标。</summary>
        public static void Restore()
        {
            _hidden = false;
            RestoreSystemCursors();
        }

        private static void RestoreSystemCursors()
        {
            try { SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0); }
            catch { }
        }
    }

    // ------------------------------------------------------------------
    // 镜片窗口
    // ------------------------------------------------------------------

    internal sealed class LensForm : Form
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private const uint LWA_ALPHA = 0x00000002;

        private const uint WDA_NONE = 0x00000000;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        // 8ms 的定时器配合 timeBeginPeriod(1) 才能稳定跑满 60fps；
        // 16ms 的 WinForms 定时器实测只有 40fps，画面会有明显的“一步一顿”。
        private const int FrameIntervalMs = 8;
        private const double SizeTransitionMs = 200.0;
        private const double ZoomTransitionMs = 240.0;
        private const double DistanceTransitionMs = 220.0;

        // 安全区：镜片只在“距屏幕边缘 10%”的范围里活动，贴边时停在安全区边界，
        // 不再紧贴屏幕边缘（浏览器收藏栏、任务栏、屏幕圆角都在这条线外面）。
        private const double SafeAreaRatio = 0.10;

        // 镜片窗口动画 30 帧（60fps 下约 500ms），smootherstep 起停无速度突变。换显示器、换位都用这一段。
        private const double RepositionDurationMs = 500.0;


        // 抓屏缓冲余量：视口四周多抓一圈，抵消“请求 → 抓取 → 上屏”这段延迟里
        // 采样中心继续移动的距离，绘制时就总能取到完整的一屏。
        private const int CapturePadBase = 96;
        private const double CapturePadRatio = 0.10;

        private const int FrameSlots = 4;

        // 窗口 Region 是把整个 client 裁成镜片形状的，画面本身必须停在黑框内侧，
        // 否则最外那一圈像素会落在黑框外面（看上去像镜片边上镶了一圈白线）。
        private const float FrameBorder = 3f;   // 黑框宽度
        private const float FrameRim = 2f;      // 黑框内侧的高光线宽度
        private const float FrameInset = FrameBorder + FrameRim;   // 画面从这里开始

        private static readonly IntPtr HwndTopmost = new IntPtr(-1);

        private static readonly Pen HaloPen = new Pen(Color.FromArgb(200, 0, 0, 0), 3f);
        private static readonly Pen CrossPen = new Pen(Color.FromArgb(255, 255, 255, 255), 1f);
        private static readonly SolidBrush CrossDot = new SolidBrush(Color.FromArgb(255, 255, 72, 72));
        // 黑框不再靠描边：整个镜片形状先填实心黑，填充带抗锯齿，最外一圈自然过渡到透明。
        // Frame, rim and empty-screen colours come from LensChrome (host named theme).

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey, byte alpha, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowDisplayAffinity(IntPtr hWnd, out uint affinity);

        // 逐像素 alpha 只能靠 UpdateLayeredWindow：窗口 Region 是 1 位掩码，
        // 无论怎么画，镜片外沿都会是一圈台阶。改用分层窗口后，边由 GDI+ 抗锯齿生成。
        private const int ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr hdcDst, IntPtr pptDst,
            ref NativeSize psize, IntPtr hdcSrc, IntPtr pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern uint TimeBeginPeriod(uint period);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern uint TimeEndPeriod(uint period);

        /// <summary>一块可复用的抓屏缓冲。只有后台抓屏线程会写它。</summary>
        private sealed class CaptureFrame
        {
            public Bitmap Bitmap;
            public Graphics Graphics;
            public Rectangle Rect;   // 位图左上角对应的屏幕矩形，位图可能比它大
            public bool HasData;
        }

        private readonly Action<string> _onError;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly Stopwatch _clock = new Stopwatch();

        // 抓屏线程与 UI 线程共享的帧池：抓屏线程只写“既不是最新帧、也不是正在绘制的帧”。
        private readonly object _frameLock = new object();
        private readonly CaptureFrame[] _frames = new CaptureFrame[FrameSlots];
        private readonly AutoResetEvent _captureSignal = new AutoResetEvent(false);
        private Thread _captureThread;
        private CaptureFrame _latest;
        private CaptureFrame _painting;
        private Rectangle _requestRect = Rectangle.Empty;
        private Rectangle _lensRect = Rectangle.Empty;
        private IntPtr _hwnd = IntPtr.Zero;
        private volatile bool _captureStop;
        private volatile int _captureFailures;

        private bool _periodRequested;
        private volatile bool _captureExcluded;
        private bool _captureExclusionRequested;

        // 跟随缓冲：镜片采样中心缓慢逼近鼠标，抑制逐像素跳动。
        private PointF _view;
        private bool _viewReady;
        private long _lastTickTicks;

        private Point _cursor;
        private Size _lastContent = Size.Empty;
        private int _lastShape = -1;
        private int _dpi = 96;
        private bool _closing;

        // 尺寸 / 缩放 / 留白都带过渡，设置变化时镜片不会瞬移。
        private bool _layoutReady;
        private SizeF _displayContent;
        private float _displayDistance;
        private float _zoomCurrent = 2f;

        private SizeF _contentFrom;
        private SizeF _contentTarget;
        private double _contentElapsed;
        private bool _contentAnimating;

        private float _distanceFrom;
        private float _distanceTarget;
        private double _distanceElapsed;
        private bool _distanceAnimating;

        private float _zoomFrom;
        private float _zoomTarget;
        private double _zoomElapsed;
        private bool _zoomAnimating;

        private Rectangle _windowRect = Rectangle.Empty;

        // 系统指针当前是否已被隐藏（只有“遮挡光标”选项打开时才会），用于避免每帧重复替换系统光标。
        private bool _cursorHidden;

        // 换显示器 / 改分辨率时的窗口滑行：从旧位置滑到新目标，避免瞬间跳过去。
        private Rectangle _animFrom = Rectangle.Empty;
        private double _animElapsed;
        private bool _animating;
        private string _screenDevice = string.Empty;
        private Rectangle _lastWorkArea = Rectangle.Empty;

        // 镜片默认停在光标右下。只有右下落点被安全区右下角顶住、且压住了光标时才躲到左上
        // （给光标腾位置）；躲开之后光标一不再被压住就立刻切回右下（1.9.6 起没有回位窗口期）。
        private bool _flipLeftTop;

        // 光标要压进右下落点这么深才算“被盖住”。太浅（刚碰到边）不算，避免 ±1px 抖动触发躲开
        private const int DodgeDepthDip = 6;

        // 换位要真的“挪得动”才算换位：光标跑到安全区外（屏幕边、屏幕角）时，两个落点会被
        // 夹到同一个角落，差几个像素。这种翻位除了抖一下没有意义，还容易被 ±2px 抖动触发。
        private const int FlipMinTravelDip = 32;

        public LensForm(Action<string> onError)
        {
            _onError = onError;
            _cursor = Cursor.Position;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            MinimizeBox = false;
            MaximizeBox = false;
            ControlBox = false;
            Text = "CapsLock Lite 放大镜";
            BackColor = Color.Black;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            for (int i = 0; i < _frames.Length; i++)
            {
                _frames[i] = new CaptureFrame();
            }

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = FrameIntervalMs;
            _timer.Tick += OnTick;
            _clock.Start();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_LAYERED | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _hwnd = Handle;
            // 分层窗口必须设成整体不透明，否则窗口内容不会显示。
            try { SetLayeredWindowAttributes(Handle, 0, 255, LWA_ALPHA); }
            catch { }
            ApplyCaptureExclusion(LensService.Options.ExcludeCapture);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 句柄创建时设置的捕获排除在 DWM 里可能还没注册，窗口真正可见后再确认一次。
            ApplyCaptureExclusion(LensService.Options.ExcludeCapture);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                // 系统默认定时器精度约 15.6ms，8ms 的 UI 定时器会被拖成 ~24ms 一跳。
                try
                {
                    TimeBeginPeriod(1);
                    _periodRequested = true;
                }
                catch { }

                StartCapture();
                UpdateFrame();
                _timer.Start();
                Invalidate();
            }
            catch (Exception ex)
            {
                StopWithError("无法初始化放大镜：" + ex.Message);
            }
        }

        public void KeepOnTop()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                SetWindowPos(Handle, HwndTopmost, 0, 0, 0, 0,
                    SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }
            catch { }
        }

        /// <summary>
        /// 按设置决定是否把镜片排除在屏幕捕获之外。排除后镜片滑过采样区域时，
        /// CopyFromScreen 取到的仍是下层桌面，不会把镜片自身拍进画面；
        /// 关闭后镜片会出现在截图 / 录屏里，重叠时退回“抓取瞬间临时排除”的策略。
        /// </summary>
        private void ApplyCaptureExclusion(bool enabled)
        {
            _captureExclusionRequested = enabled;
            _captureExcluded = false;
            if (!IsHandleCreated) return;

            try
            {
                if (!enabled)
                {
                    SetWindowDisplayAffinity(Handle, WDA_NONE);
                    return;
                }

                if (!SetWindowDisplayAffinity(Handle, WDA_EXCLUDEFROMCAPTURE)) return;

                uint affinity;
                if (GetWindowDisplayAffinity(Handle, out affinity) && affinity == WDA_EXCLUDEFROMCAPTURE)
                {
                    _captureExcluded = true;
                }
                else
                {
                    // 旧系统会把 0x11 当作 WDA_MONITOR，捕获时会变黑，必须撤掉。
                    SetWindowDisplayAffinity(Handle, WDA_NONE);
                }
            }
            catch { }
        }

        // --------------------------------------------------------------
        // 后台抓屏
        // --------------------------------------------------------------

        private void StartCapture()
        {
            if (_captureThread != null) return;

            _hwnd = Handle;
            _captureStop = false;
            _captureFailures = 0;
            _captureThread = new Thread(CaptureLoop);
            _captureThread.IsBackground = true;
            _captureThread.Name = "CapsLockLite.Magnifier.Capture";
            try { _captureThread.SetApartmentState(ApartmentState.MTA); }
            catch { }
            _captureThread.Start();
        }

        private void StopCapture()
        {
            _captureStop = true;
            try { _captureSignal.Set(); }
            catch { }

            Thread thread = _captureThread;
            _captureThread = null;
            if (thread == null) return;

            try { thread.Join(500); }
            catch { }
        }

        /// <summary>
        /// 抓屏线程：每收到一次请求就把“视口 + 余量”整块拷进一块空闲缓冲，然后发布。
        /// 屏幕上的变化因此每一帧都会进来（视频、滚动、动画都能实时跟上），
        /// 而且拷贝不在 UI 线程上，绘制不会被 CopyFromScreen 的 10–30ms 拖慢。
        /// </summary>
        private void CaptureLoop()
        {
            while (!_captureStop)
            {
                try
                {
                    _captureSignal.WaitOne(4);
                    if (_captureStop) return;

                    Rectangle request;
                    Rectangle lens;
                    lock (_frameLock)
                    {
                        request = _requestRect;
                        lens = _lensRect;
                    }
                    if (request.Width <= 0 || request.Height <= 0) continue;

                    CaptureFrame frame;
                    lock (_frameLock)
                    {
                        frame = FindWritableFrame();
                    }
                    if (frame == null) continue;

                    bool temporary = false;
                    try
                    {
                        // 镜片盖住采样区时（距离小、或遮挡光标），必须把镜片排除在本帧之外，
                        // 否则会把自身画面递归拍进缓冲。
                        // 注意：窗口刚创建时（OnHandleCreated）设置的排除在部分系统上不会立即在
                        // DWM 里生效，之后回读 affinity 仍然是 0x11，等于“看起来成功、实际没排除”。
                        // 所以这里每次抓屏前都重设一次（幂等），永久排除打开时不再恢复。
                        if (lens.Width > 0 && request.IntersectsWith(lens))
                        {
                            SetWindowDisplayAffinity(_hwnd, WDA_EXCLUDEFROMCAPTURE);
                            temporary = !_captureExcluded;
                        }

                        EnsureFrameBuffer(frame, request.Size);
                        frame.Graphics.CopyFromScreen(request.X, request.Y, 0, 0, request.Size,
                            CopyPixelOperation.SourceCopy);
                        frame.Rect = request;
                        frame.HasData = true;

                        lock (_frameLock)
                        {
                            _latest = frame;
                        }

                        _captureFailures = 0;
                    }
                    catch
                    {
                        frame.HasData = false;
                        _captureFailures = _captureFailures + 1;
                    }
                    finally
                    {
                        if (temporary)
                        {
                            try { SetWindowDisplayAffinity(_hwnd, WDA_NONE); }
                            catch { }
                        }
                    }
                }
                catch
                {
                    if (_captureStop) return;
                }
            }
        }

        private CaptureFrame FindWritableFrame()
        {
            // 调用方持有 _frameLock。
            for (int i = 0; i < _frames.Length; i++)
            {
                CaptureFrame frame = _frames[i];
                if (frame != null && frame != _latest && frame != _painting) return frame;
            }
            return null;
        }

        private static void EnsureFrameBuffer(CaptureFrame frame, Size size)
        {
            if (frame.Bitmap != null && frame.Bitmap.Width >= size.Width && frame.Bitmap.Height >= size.Height)
            {
                return;
            }

            if (frame.Graphics != null)
            {
                frame.Graphics.Dispose();
                frame.Graphics = null;
            }
            if (frame.Bitmap != null)
            {
                frame.Bitmap.Dispose();
                frame.Bitmap = null;
            }

            // 只增不减：尺寸过渡期间每帧的视口大小都在变，反复重分配会让抓屏线程卡顿。
            int width = Math.Max(64, size.Width);
            int height = Math.Max(64, size.Height);
            frame.Bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            frame.Graphics = Graphics.FromImage(frame.Bitmap);
        }

        private CaptureFrame AcquireFrame()
        {
            lock (_frameLock)
            {
                if (_latest == null || !_latest.HasData) return null;
                _painting = _latest;
                return _latest;
            }
        }

        private void ReleaseFrame()
        {
            lock (_frameLock)
            {
                _painting = null;
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_closing || IsDisposed) return;

            try
            {
                UpdateFrame();
                Invalidate();
                // 立刻把这一帧画出来：不调用 Update() 时 WinForms 会攒帧，
                // 60fps 的定时器只能换来 30–40fps 的实际画面。
                Update();
            }
            catch (Exception ex)
            {
                StopWithError("放大镜无法继续运行：" + ex.Message);
                return;
            }

            if (_captureFailures >= 8)
            {
                StopWithError("屏幕捕获连续失败，放大镜已停止。");
            }
        }

        /// <summary>每帧更新采样中心、镜片位置与形状。</summary>
        private void UpdateFrame()
        {
            if (!IsHandleCreated || IsDisposed) return;

            long now = _clock.ElapsedTicks;
            double dt = 1.0 / 60.0;
            if (_lastTickTicks != 0)
            {
                dt = (now - _lastTickTicks) / (double)Stopwatch.Frequency;
                if (dt <= 0.0) dt = 1.0 / 60.0;
                if (dt > 0.2) dt = 0.2;
            }
            _lastTickTicks = now;

            LensOptions options = LensService.Options;
            if (options.ExcludeCapture != _captureExclusionRequested)
            {
                ApplyCaptureExclusion(options.ExcludeCapture);
            }

            int dpi = ReadDpi();
            Point cursor = Cursor.Position;
            Screen screen = Screen.FromPoint(cursor);
            Rectangle work = screen.WorkingArea;
            if (work.Width <= 0 || work.Height <= 0) return;

            Size targetContent = options.GetPixelSize(dpi);
            if (targetContent.Width > work.Width) targetContent.Width = work.Width;
            if (targetContent.Height > work.Height) targetContent.Height = work.Height;
            float targetDistance = options.CoverCursor ? 0f : options.Distance;
            float targetZoom = options.Zoom;

            // 尺寸、缩放、距离各有一个过渡；设置变化时从当前值平滑过渡，
            // 不再把镜片位置重置回默认角落。
            if (!_layoutReady)
            {
                _displayContent = new SizeF(targetContent.Width, targetContent.Height);
                _displayDistance = targetDistance;
                _zoomCurrent = targetZoom;
                _contentFrom = _displayContent;
                _contentTarget = _displayContent;
                _contentAnimating = false;
                _distanceFrom = _displayDistance;
                _distanceTarget = _displayDistance;
                _distanceAnimating = false;
                _zoomFrom = _zoomCurrent;
                _zoomTarget = _zoomCurrent;
                _zoomAnimating = false;
                _layoutReady = true;
            }
            else
            {
                if (targetContent.Width != _contentTarget.Width
                    || targetContent.Height != _contentTarget.Height)
                {
                    _contentFrom = _displayContent;
                    _contentTarget = new SizeF(targetContent.Width, targetContent.Height);
                    _contentElapsed = 0.0;
                    _contentAnimating = true;
                }

                if (Math.Abs(targetDistance - _distanceTarget) > 0.01f)
                {
                    _distanceFrom = _displayDistance;
                    _distanceTarget = targetDistance;
                    _distanceElapsed = 0.0;
                    _distanceAnimating = true;
                }

                if (Math.Abs(targetZoom - _zoomTarget) > 0.001f)
                {
                    _zoomFrom = _zoomCurrent;
                    _zoomTarget = targetZoom;
                    _zoomElapsed = 0.0;
                    _zoomAnimating = true;
                }
            }

            AdvanceTransitions(dt);

            int contentWidth = Math.Max(1, (int)Math.Round(_displayContent.Width));
            int contentHeight = Math.Max(1, (int)Math.Round(_displayContent.Height));

            // 镜片的活动范围（安全区）：工作区四边各内缩 10%。摆放判定、换位判据、
            // 窗口夹取全部按这个矩形算，所以镜片永远不会越过这条线去贴屏幕边缘。
            Rectangle safe = SafeWorkArea(work, contentWidth, contentHeight);
            float zoom = _zoomCurrent > 0.05f ? _zoomCurrent : 0.05f;
            float viewWidth = contentWidth / zoom;
            float viewHeight = contentHeight / zoom;
            Rectangle virtualScreen = SystemInformation.VirtualScreen;

            // 1) 缓冲：采样中心缓动跟随鼠标。
            //    目标点被限制在“整个采样范围仍落在屏幕内”的区间里，
            //    所以贴边时画面不会被裁掉后拉伸，缩放比例保持恒定。
            float targetX = ViewAxis(cursor.X, viewWidth, virtualScreen.Left, virtualScreen.Right);
            float targetY = ViewAxis(cursor.Y, viewHeight, virtualScreen.Top, virtualScreen.Bottom);
            if (!_viewReady)
            {
                _view = new PointF(targetX, targetY);
                _viewReady = true;
            }
            else
            {
                FollowView(targetX, targetY, dt, options.Buffer, zoom);
            }

            // 摆放：镜片只有两个落点——“光标右下”（常态）和“光标左上”（躲开），
            // 两轴各偏一个距离分量（距离/√2）。右下角落被顶死、且这个落点压住了光标时，躲到左上
            // 给光标腾位置；光标一不再被压住就立刻切回右下。
            int distanceComponent = (int)Math.Round(
                ScaleDip((int)Math.Round(_displayDistance), dpi) / 1.4142135623730951);
            Point anchor = new Point((int)Math.Round(_view.X), (int)Math.Round(_view.Y));
            Rectangle target = OffsetTarget(anchor, _flipLeftTop ? -1 : 1,
                distanceComponent, contentWidth, contentHeight, safe);

            // 躲开的条件同时要求两件事：①右下落点在这两个轴上都顶死了（镜片被挤在安全区右下
            // 角落，没法再往右下走）；②光标被这个落点盖住了（盖进去 DodgeDepthDip 以上）。
            // 只看①会在光标已经跑到镜片外面时还白白跳一下，只看②会在还没到角落时乱躲。
            Rectangle home = OffsetTarget(anchor, 1,
                distanceComponent, contentWidth, contentHeight, safe);
            bool homePinned = home.Right >= safe.Right && home.Bottom >= safe.Bottom;
            int homeDepth = Math.Min(
                Math.Min(cursor.X - home.Left, home.Right - cursor.X),
                Math.Min(cursor.Y - home.Top, home.Bottom - cursor.Y));

            if (!_flipLeftTop)
            {
                if (homePinned && homeDepth >= ScaleDip(DodgeDepthDip, dpi) && !_animating)
                {
                    Rectangle alt = OffsetTarget(anchor, -1,
                        distanceComponent, contentWidth, contentHeight, safe);
                    int travel = Math.Abs(alt.X - target.X) + Math.Abs(alt.Y - target.Y);
                    if (travel >= ScaleDip(FlipMinTravelDip, dpi))
                    {
                        _flipLeftTop = true;
                        target = alt;
                        StartWindowAnimation();
                    }
                }
            }
            else
            {
                // 回位没有窗口期：光标只要不再被右下落点压住就立刻回去，躲让只在“非躲不可”时存在。
                // 迟滞来自进出的阈值差（进入要压进 DodgeDepthDip，退出只要求不再压住），
                // 所以贴边上下晃不会每帧来回翻。
                if (homeDepth < 0 && !_animating)
                {
                    int travel = Math.Abs(home.X - target.X) + Math.Abs(home.Y - target.Y);
                    if (travel >= ScaleDip(FlipMinTravelDip, dpi))
                    {
                        _flipLeftTop = false;
                        target = home;
                        StartWindowAnimation();
                    }
                }
            }

            // 换显示器（或改分辨率、任务栏变动）时，工作区和安全区一起换了，target 会一步
            // 跳到新屏上——这就是“跨屏时没有动画的跳变”。这里让窗口从当前实际位置滑过去：
            // 起点是上一帧真实的 _windowRect，终点是每帧重算的 target，所以途中镜片跟着光标、
            // 结束时正好落在正常位置上，不会二次跳。换位也走同一段动画。
            bool switched = _screenDevice.Length > 0
                && (screen.DeviceName != _screenDevice || work != _lastWorkArea);
            _screenDevice = screen.DeviceName;
            _lastWorkArea = work;
            if (switched) StartWindowAnimation();

            Rectangle window = target;
            if (_animating)
            {
                _animElapsed += dt * 1000.0;
                double progress = _animElapsed / RepositionDurationMs;
                if (progress >= 1.0)
                {
                    _animating = false;
                }
                else
                {
                    float eased = SmootherStep((float)progress);
                    window = new Rectangle(
                        (int)Math.Round(_animFrom.X + (target.X - _animFrom.X) * eased),
                        (int)Math.Round(_animFrom.Y + (target.Y - _animFrom.Y) * eased),
                        target.Width, target.Height);
                }
            }

            if (window != _windowRect)
            {
                try
                {
                    SetWindowPos(Handle, HwndTopmost, window.X, window.Y, window.Width, window.Height,
                        SWP_NOACTIVATE | SWP_NOOWNERZORDER);
                    _windowRect = window;
                }
                catch { }
            }

            Size displaySize = new Size(contentWidth, contentHeight);
            if (displaySize != _lastContent || options.Shape != _lastShape)
            {
                ApplyRegion(displaySize, options, dpi);
                _lastContent = displaySize;
                _lastShape = options.Shape;
            }

            // 3) 请求下一帧抓屏：整屏范围按当前采样中心取，四周留出余量。
            //    抓屏矩形每次都由 _view 重新算出，所以画面永远跟着屏幕内容实时更新；
            //    余量只用来吸收抓屏延迟，不需要更大的缓存。
            float left = _view.X - viewWidth / 2f;
            float top = _view.Y - viewHeight / 2f;
            int viewportX = (int)Math.Floor(left);
            int viewportY = (int)Math.Floor(top);
            int viewportW = Math.Max(1, (int)Math.Ceiling(left + viewWidth) - viewportX);
            int viewportH = Math.Max(1, (int)Math.Ceiling(top + viewHeight) - viewportY);
            Rectangle viewport = new Rectangle(viewportX, viewportY, viewportW, viewportH);

            int pad = CapturePadBase + (int)(Math.Max(viewWidth, viewHeight) * CapturePadRatio);
            Rectangle request = ExpandRect(viewport, pad, virtualScreen);

            lock (_frameLock)
            {
                _lensRect = window;
                _requestRect = request;
            }
            _captureSignal.Set();

            // 指针显示（1.9.5）：只有用户显式打开“遮挡光标”时才隐藏系统指针——那个选项就是
            // “让镜片居中盖住我、我只用十字准心定位”的语义。其余情况一律保留指针：指针是系统画在
            // 窗口之上的，本来也盖不住，随手藏起来只会让镜头滑过光标时指针忽隐忽现。
            if (options.CoverCursor != _cursorHidden)
            {
                if (options.CoverCursor) CursorCover.Hide();
                else CursorCover.Show();
                _cursorHidden = options.CoverCursor;
            }

            _cursor = cursor;
            _dpi = dpi;
        }

        /// <summary>推进尺寸 / 缩放 / 留白三个过渡。</summary>
        private void AdvanceTransitions(double dt)
        {
            double stepMs = dt * 1000.0;

            if (_contentAnimating)
            {
                _contentElapsed += stepMs;
                float progress = (float)Math.Min(1.0, _contentElapsed / SizeTransitionMs);
                if (progress >= 1f)
                {
                    _displayContent = _contentTarget;
                    _contentAnimating = false;
                }
                else
                {
                    float eased = SmoothStep(progress);
                    _displayContent = new SizeF(
                        _contentFrom.Width + (_contentTarget.Width - _contentFrom.Width) * eased,
                        _contentFrom.Height + (_contentTarget.Height - _contentFrom.Height) * eased);
                }
            }

            if (_distanceAnimating)
            {
                _distanceElapsed += stepMs;
                float progress = (float)Math.Min(1.0, _distanceElapsed / DistanceTransitionMs);
                if (progress >= 1f)
                {
                    _displayDistance = _distanceTarget;
                    _distanceAnimating = false;
                }
                else
                {
                    _displayDistance = _distanceFrom + (_distanceTarget - _distanceFrom) * SmoothStep(progress);
                }
            }

            if (_zoomAnimating)
            {
                _zoomElapsed += stepMs;
                float progress = (float)Math.Min(1.0, _zoomElapsed / ZoomTransitionMs);
                if (progress >= 1f)
                {
                    _zoomCurrent = _zoomTarget;
                    _zoomAnimating = false;
                }
                else
                {
                    _zoomCurrent = _zoomFrom + (_zoomTarget - _zoomFrom) * SmoothStep(progress);
                }
            }
        }

        /// <summary>
        /// 低通跟随：采样中心以指数方式逼近光标，缓冲强度越大时间常数越大。
        /// 这里只有纯指数插值——旧版本在落后量超过上限时会把画面硬“拽”回来，
        /// 那个非线性夹取在快速移动时会造成可见的速度突变，已经删掉。
        /// 指数插值本身连续可导，所以从 2× 到 8× 都不会出现画面突跳。
        /// 即使缓冲强度为 0，也保留 10ms 的基础时间常数，让 1px 的鼠标步进
        /// 平滑成几帧的滑行，而不是每帧整幅画面平移 1 个源像素。
        /// </summary>
        private void FollowView(float targetX, float targetY, double dt, int buffer, float zoom)
        {
            if (dt <= 0.0) return;

            double strength = buffer <= 0 ? 0.0 : buffer / 100.0;
            double tau = 0.010 + 0.002 * (zoom - 2.0)
                + strength * (0.060 + 0.008 * (zoom - 2.0));
            if (tau < 0.0005)
            {
                _view = new PointF(targetX, targetY);
                return;
            }

            float alpha = (float)(1.0 - Math.Exp(-dt / tau));
            _view = new PointF(
                _view.X + (targetX - _view.X) * alpha,
                _view.Y + (targetY - _view.Y) * alpha);
        }

        /// <summary>把采样中心限制在 [min+半个视口, max-半个视口]，保证视口完整落在屏幕内。</summary>
        private static float ViewAxis(float position, float viewSize, int min, int max)
        {
            float half = viewSize / 2f;
            if (viewSize >= (max - min)) return min + (max - min) / 2f;

            float low = min + half;
            float high = max - half;
            if (position < low) return low;
            if (position > high) return high;
            return position;
        }

        /// <summary>
        /// 镜片的活动范围：工作区四边各内缩 SafeAreaRatio（10%）。
        /// 镜片比安全区还大时（小屏 + 特大镜片），以安全区中心为准外扩到镜片尺寸后与工作区相交，
        /// 保证窗口不会把画面裁掉；工作区过小到算不出安全区时直接退回整个工作区。
        /// </summary>
        private static Rectangle SafeWorkArea(Rectangle work, int width, int height)
        {
            int insetX = (int)Math.Round(work.Width * SafeAreaRatio);
            int insetY = (int)Math.Round(work.Height * SafeAreaRatio);
            int safeWidth = work.Width - insetX * 2;
            int safeHeight = work.Height - insetY * 2;
            if (safeWidth <= 0 || safeHeight <= 0) return work;

            Rectangle safe = new Rectangle(work.Left + insetX, work.Top + insetY, safeWidth, safeHeight);
            if (safeWidth < width || safeHeight < height)
            {
                int grownWidth = Math.Max(safeWidth, width);
                int grownHeight = Math.Max(safeHeight, height);
                safe = new Rectangle(safe.Left + (safeWidth - grownWidth) / 2,
                    safe.Top + (safeHeight - grownHeight) / 2, grownWidth, grownHeight);
                safe = Rectangle.Intersect(safe, work);
                if (safe.Width <= 0 || safe.Height <= 0) return work;
            }
            return safe;
        }

        /// <summary>两轴各偏一个距离分量后夹进安全区；sign 为 +1 落在光标右下，-1 落在左上。</summary>
        private static Rectangle OffsetTarget(Point anchor, int sign, int component,
            int width, int height, Rectangle safe)
        {
            return ClampTo(new Rectangle(anchor.X + sign * component - width / 2,
                anchor.Y + sign * component - height / 2, width, height), safe);
        }

        /// <summary>从当前窗口位置开始一段 30 帧窗口动画；已在动画中或还没有首帧时不动。</summary>
        private void StartWindowAnimation()
        {
            if (_animating || _windowRect.Width <= 1 || _windowRect.Height <= 1) return;
            _animFrom = _windowRect;
            _animElapsed = 0.0;
            _animating = true;
        }

        private static Rectangle ClampTo(Rectangle rect, Rectangle bounds)
        {
            int width = Math.Min(rect.Width, bounds.Width);
            int height = Math.Min(rect.Height, bounds.Height);
            int x = rect.X;
            int y = rect.Y;

            if (x + width > bounds.Right) x = bounds.Right - width;
            if (y + height > bounds.Bottom) y = bounds.Bottom - height;
            if (x < bounds.Left) x = bounds.Left;
            if (y < bounds.Top) y = bounds.Top;

            return new Rectangle(x, y, width, height);
        }

        /// <summary>
        /// smootherstep：t³(6t²−15t+10)。两端一阶、二阶导数都为 0，起停没有可见的速度突变，
        /// 专用于跨屏滑行；缩放 / 尺寸 / 距离过渡仍用 smoothstep，保持原有手感。
        /// </summary>
        private static float SmootherStep(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        private static float SmoothStep(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        private void ApplyRegion(Size size, LensOptions options, int dpi)
        {
            Region old = Region;
            if (options.Shape == 1)
            {
                Region = null;
            }
            else
            {
                using (GraphicsPath path = CreateShape(new RectangleF(0f, 0f, size.Width, size.Height),
                    options.Shape, dpi))
                {
                    Region = new Region(path);
                }
            }

            if (old != null) old.Dispose();
        }

        private int ReadDpi()
        {
            try
            {
                if (IsHandleCreated)
                {
                    uint dpi = GetDpiForWindow(Handle);
                    if (dpi >= 48 && dpi <= 480) return (int)dpi;
                }
            }
            catch { }

            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IsHandleCreated ? Handle : IntPtr.Zero))
                {
                    return (int)Math.Round(graphics.DpiX);
                }
            }
            catch { }

            return 96;
        }

        // --------------------------------------------------------------
        // 绘制
        // --------------------------------------------------------------

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            RenderSurface(e.Graphics, ClientSize, false);
        }

        /// <summary>
        /// 把一帧画到 graphics 上：先填带抗锯齿的镜片形状（黑框本体），
        /// 再把画面裁到黑框内侧，最后压一条高光线。
        /// transparent = true 时背景清成全透明，供逐像素 alpha 的分层窗口使用。
        /// </summary>
        private void RenderSurface(Graphics graphics, Size content, bool transparent)
        {
            if (content.Width <= 0 || content.Height <= 0) return;

            LensOptions options = LensService.Options;
            float zoom = _zoomCurrent > 0.05f ? _zoomCurrent : 0.05f;
            float viewWidth = content.Width / zoom;
            float viewHeight = content.Height / zoom;
            float left = _view.X - viewWidth / 2f;
            float top = _view.Y - viewHeight / 2f;

            // 窗口只能按整数像素摆放，取整残差必须从源矩形里抵掉：每跨过半像素，
            // 窗口整体跳 1px，源矩形反向挪 1/zoom 个源像素，屏幕上的画面才是连续的。
            // 实测：不补偿时每跨半像素跳 0.98px，补偿后残差 0.006px（各倍率相同）。
            float anchorX = (float)Math.Round(_view.X);
            float anchorY = (float)Math.Round(_view.Y);
            float dx = _view.X - anchorX;
            float dy = _view.Y - anchorY;

            graphics.Clear(transparent ? Color.Transparent : BackColor);

            // 2) 画面铺满整个 client。这里刻意不用 SetClip：GDI+ 的裁剪是 1 位掩码，
            //    会把黑框内沿切成硬台阶。改由下面的环形黑框盖住外圈，内沿交给抗锯齿填充。
            CaptureFrame frame = AcquireFrame();
            try
            {
                if (frame == null)
                {
                    using (SolidBrush emptyBrush = new SolidBrush(LensChrome.Empty)) graphics.FillRectangle(emptyBrush, ClientRectangle);
                }
                else
                {
                    // 绘制只锚定 _view（采样中心的屏幕坐标），跟窗口放在哪里、
                    // 窗口被夹取了多少像素完全无关，所以换位/贴边时画面不会跳。
                    DrawMagnified(graphics, content, zoom, frame, left, top, viewWidth, viewHeight, dx, dy);
                }
            }
            finally
            {
                ReleaseFrame();
            }

            if (options.Crosshair) DrawCrosshair(graphics, content, zoom, left, top, dx, dy, options);

            DrawFrame(graphics, content, options);
        }

        /// <summary>
        /// 把捕获缓冲里“视口对应的那一小块”缩放上屏。
        /// 关键点：源矩形用小数坐标（亚像素平移），目标矩形是整数尺寸（缩放比恰好等于倍率），
        /// 配合 Bilinear + PixelOffsetMode.Half，画面平移是连续的——
        /// 2× 下连续移动 0.1 个源像素，实测边缘位移误差只有 0.002px。
        /// 不要换回 HighQualityBicubic / HighQualityBilinear：它们在目标原点带小数时
        /// 会先反向漂移、跨过 0.5 再猛跳约 1px，那正是旧版 2×/3× 抖动的根因。
        /// </summary>
        private static void DrawMagnified(Graphics graphics, Size content, float zoom, CaptureFrame frame,
            float left, float top, float viewWidth, float viewHeight, float dx, float dy)
        {
            Rectangle source = frame.Rect;
            if (source.Width <= 0 || source.Height <= 0) return;

            // dx/dy 是窗口取整残差（≤0.5px）：源矩形反向平移这么多，
            // 屏幕上看到的内容就与窗口被摆在哪一个整数像素无关。
            RectangleF src = new RectangleF(left - source.X - dx / zoom, top - source.Y - dy / zoom,
                viewWidth, viewHeight);
            RectangleF dst = new RectangleF(0f, 0f, content.Width, content.Height);

            // 抓屏延迟期间采样中心会继续移动，源矩形可能稍微探出缓冲；
            // 逐边裁掉并同步收窄目标矩形，宁可露出一条边，也不要拉伸整幅画面。
            if (src.X < 0f)
            {
                float cut = -src.X;
                src.X = 0f;
                src.Width -= cut;
                dst.X += cut * zoom;
                dst.Width -= cut * zoom;
            }
            if (src.Y < 0f)
            {
                float cut = -src.Y;
                src.Y = 0f;
                src.Height -= cut;
                dst.Y += cut * zoom;
                dst.Height -= cut * zoom;
            }
            if (src.X + src.Width > source.Width)
            {
                float cut = src.X + src.Width - source.Width;
                src.Width -= cut;
                dst.Width -= cut * zoom;
            }
            if (src.Y + src.Height > source.Height)
            {
                float cut = src.Y + src.Height - source.Height;
                src.Height -= cut;
                dst.Height -= cut * zoom;
            }

            if (src.Width <= 0.5f || src.Height <= 0.5f || dst.Width <= 1f || dst.Height <= 1f) return;

            GraphicsState state = graphics.Save();
            try
            {
                LensOptions options = LensService.Options;
                graphics.InterpolationMode = options.Smooth
                    ? InterpolationMode.Bilinear
                    : InterpolationMode.NearestNeighbor;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.DrawImage(frame.Bitmap, dst, src, GraphicsUnit.Pixel);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private static Rectangle ExpandRect(Rectangle rect, int margin, Rectangle bounds)
        {
            int left = Math.Max(bounds.Left, rect.Left - margin);
            int top = Math.Max(bounds.Top, rect.Top - margin);
            int right = Math.Min(bounds.Right, rect.Right + margin);
            int bottom = Math.Min(bounds.Bottom, rect.Bottom + margin);
            return new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
        }

        private void DrawCrosshair(Graphics graphics, Size content, float zoom, float left, float top,
            float dx, float dy, LensOptions options)
        {
            // 十字准心对应真实光标位置；缓冲会让画面短暂落后，所以运动时
            // 准心会偏离画面中心，这正是“当前真实光标在哪里”的提示。
            // 贴边时采样中心被夹在屏幕内，准心可能落到镜片外，这里夹在画内。
            float x = (_cursor.X + 0.5f - left) * zoom + dx;
            float y = (_cursor.Y + 0.5f - top) * zoom + dy;
            float edge = FrameInset + 2f;
            if (x < edge) x = edge;
            else if (x > content.Width - edge) x = content.Width - edge;
            if (y < edge) y = edge;
            else if (y > content.Height - edge) y = content.Height - edge;

            int arm = Math.Max(5, ScaleDip(9, _dpi));
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.None;

                graphics.DrawLine(HaloPen, x - arm, y, x - 3f, y);
                graphics.DrawLine(HaloPen, x + 3f, y, x + arm, y);
                graphics.DrawLine(HaloPen, x, y - arm, x, y - 3f);
                graphics.DrawLine(HaloPen, x, y + 3f, x, y + arm);

                graphics.DrawLine(CrossPen, x - arm, y, x - 3f, y);
                graphics.DrawLine(CrossPen, x + 3f, y, x + arm, y);
                graphics.DrawLine(CrossPen, x, y - arm, x, y - 3f);
                graphics.DrawLine(CrossPen, x, y + 3f, x, y + arm);

                int size = Math.Max(3, ScaleDip(2, _dpi));
                graphics.FillEllipse(CrossDot, x - size / 2f, y - size / 2f, size, size);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private void DrawFrame(Graphics graphics, Size content, LensOptions options)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                // 画面绘制阶段把 PixelOffsetMode 设成了 Half，如果留到这里，
                // 填充边界会整体偏移半个像素，黑框外沿就会多出半透明的灰边。
                graphics.PixelOffsetMode = PixelOffsetMode.None;

                // 两个环都用“路径相减 + 抗锯齿填充”画出来，而不是描边：
                // 描边的笔宽会随路径位置四舍五入，1px 线常常被摊成两行半透明灰。
                if (content.Width <= FrameInset * 2f + 4f || content.Height <= FrameInset * 2f + 4f) return;

                RectangleF outer = new RectangleF(0f, 0f, content.Width, content.Height);
                RectangleF rimOuter = new RectangleF(FrameBorder, FrameBorder,
                    content.Width - FrameBorder * 2f, content.Height - FrameBorder * 2f);
                RectangleF rimInner = new RectangleF(FrameInset, FrameInset,
                    content.Width - FrameInset * 2f, content.Height - FrameInset * 2f);

                // 1) 黑框：0..FrameBorder 这一圈
                using (GraphicsPath ring = CreateShape(outer, options.Shape, _dpi))
                using (GraphicsPath hole = CreateShape(rimOuter, options.Shape, _dpi))
                {
                    ring.FillMode = FillMode.Alternate;
                    ring.AddPath(hole, false);
                    using (SolidBrush frameBrush = new SolidBrush(LensChrome.Frame)) graphics.FillPath(frameBrush, ring);
                }

                // 2) 高光线（白）：FrameBorder..FrameInset 这一圈。放在黑框之后画，
                //    交界处由它的外沿抗锯齿过渡到黑框。
                using (GraphicsPath ring = CreateShape(rimOuter, options.Shape, _dpi))
                using (GraphicsPath hole = CreateShape(rimInner, options.Shape, _dpi))
                {
                    ring.FillMode = FillMode.Alternate;
                    ring.AddPath(hole, false);
                    using (SolidBrush rimBrush = new SolidBrush(LensChrome.Rim)) graphics.FillPath(rimBrush, ring);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private static GraphicsPath CreateShape(RectangleF bounds, int shape, int dpi)
        {
            if (shape == 2)
            {
                GraphicsPath ellipse = new GraphicsPath();
                ellipse.AddEllipse(bounds);
                return ellipse;
            }

            if (shape == 0)
            {
                float radius = 14f * (dpi > 0 ? dpi : 96) / 96f;
                return LensDraw.RoundedRect(bounds, radius);
            }

            GraphicsPath rectangle = new GraphicsPath();
            rectangle.AddRectangle(bounds);
            return rectangle;
        }

        private static int ScaleDip(int dip, int dpi)
        {
            return (int)Math.Round(dip * (dpi > 0 ? dpi : 96) / 96.0);
        }

        private void StopWithError(string message)
        {
            if (_closing) return;
            _closing = true;

            try { _timer.Stop(); }
            catch { }

            if (_onError != null)
            {
                try { _onError(message); }
                catch { }
            }

            try { Close(); }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            // 让点击穿透镜片，避免挡住下层窗口。
            if (m.Msg == 0x0084)
            {
                m.Result = (IntPtr)(-1);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CursorCover.Show();
                _closing = true;

                if (_timer != null)
                {
                    try { _timer.Stop(); }
                    catch { }
                    _timer.Dispose();
                }

                StopCapture();

                lock (_frameLock)
                {
                    for (int i = 0; i < _frames.Length; i++)
                    {
                        CaptureFrame frame = _frames[i];
                        if (frame == null) continue;
                        if (frame.Graphics != null)
                        {
                            try { frame.Graphics.Dispose(); }
                            catch { }
                            frame.Graphics = null;
                        }
                        if (frame.Bitmap != null)
                        {
                            try { frame.Bitmap.Dispose(); }
                            catch { }
                            frame.Bitmap = null;
                        }
                    }
                    _latest = null;
                    _painting = null;
                }

                try { _captureSignal.Close(); }
                catch { }

                if (_periodRequested)
                {
                    _periodRequested = false;
                    try { TimeEndPeriod(1); }
                    catch { }
                }
            }
            base.Dispose(disposing);
        }
    }

    // ------------------------------------------------------------------
    // 基础绘制
    // ------------------------------------------------------------------

    internal static class LensDraw
    {
        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float max = Math.Min(bounds.Width, bounds.Height) / 2f;
            radius = Math.Max(0f, Math.Min(radius, max));
            if (radius <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            float diameter = radius * 2f;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics graphics, RectangleF bounds, float radius, Color color)
        {
            using (GraphicsPath path = RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillPath(brush, path);
            }
        }

        public static void DrawRounded(Graphics graphics, RectangleF bounds, float radius, Color color, float width)
        {
            using (GraphicsPath path = RoundedRect(bounds, radius))
            using (Pen pen = new Pen(color, width))
            {
                graphics.DrawPath(pen, path);
            }
        }
    }

    // ------------------------------------------------------------------
    // 设置页配色
    // ------------------------------------------------------------------

    internal sealed class LensTheme
    {
        public readonly bool Dark;
        public readonly Color Background;
        public readonly Color Surface;
        public readonly Color SurfaceAlt;
        public readonly Color Stroke;
        public readonly Color TextPrimary;
        public readonly Color TextSecondary;
        public readonly Color Accent;
        public readonly Color OnAccent;
        public readonly int Dpi;

        public LensTheme(bool dark, Color accent, int dpi)
        {
            Dark = dark;
            Dpi = dpi > 0 ? dpi : 96;

            if (accent.IsEmpty) accent = Color.FromArgb(0, 120, 212);
            Accent = accent;
            int luminance = (accent.R * 299 + accent.G * 587 + accent.B * 114) / 1000;
            OnAccent = luminance > 165 ? Color.FromArgb(24, 24, 24) : Color.White;

            if (dark)
            {
                Background = Color.FromArgb(31, 31, 31);
                Surface = Color.FromArgb(44, 44, 44);
                SurfaceAlt = Color.FromArgb(58, 58, 58);
                Stroke = Color.FromArgb(66, 66, 66);
                TextPrimary = Color.FromArgb(245, 245, 245);
                TextSecondary = Color.FromArgb(162, 162, 162);
            }
            else
            {
                Background = Color.FromArgb(243, 243, 243);
                Surface = Color.FromArgb(255, 255, 255);
                SurfaceAlt = Color.FromArgb(246, 246, 246);
                Stroke = Color.FromArgb(226, 226, 226);
                TextPrimary = Color.FromArgb(26, 26, 26);
                TextSecondary = Color.FromArgb(96, 96, 96);
            }
        }

        public int Scale(int dip)
        {
            return (int)Math.Round(dip * Dpi / 96.0);
        }
    }

    // ------------------------------------------------------------------
    // 设置页自绘控件
    // ------------------------------------------------------------------

    internal sealed class LensCard : Panel
    {
        private readonly LensTheme _theme;
        private int _separatorY = -1;

        public LensCard(LensTheme theme)
        {
            _theme = theme;
            BackColor = theme.Surface;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public int SeparatorY
        {
            get { return _separatorY; }
            set { _separatorY = value; Invalidate(); }
        }

        public void ApplyRoundedRegion()
        {
            if (Width <= 0 || Height <= 0) return;

            Region old = Region;
            using (GraphicsPath path = LensDraw.RoundedRect(
                new RectangleF(0f, 0f, Width, Height), _theme.Scale(10)))
            {
                Region = new Region(path);
            }
            if (old != null) old.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (Width > 2 && Height > 2)
                {
                    using (GraphicsPath path = LensDraw.RoundedRect(
                        new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), _theme.Scale(10)))
                    using (Pen pen = new Pen(_theme.Stroke, 1f))
                    {
                        graphics.DrawPath(pen, path);
                    }
                }

                if (_separatorY > 0)
                {
                    using (Pen pen = new Pen(_theme.Stroke, 1f))
                    {
                        int inset = _theme.Scale(22);
                        graphics.DrawLine(pen, inset, _separatorY, Width - inset, _separatorY);
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }
    }

    internal sealed class LensSegment : Control
    {
        private readonly LensTheme _theme;
        private string[] _items = new string[0];
        private int _selected;
        private int _hover = -1;
        private int _pressed = -1;

        public LensSegment(LensTheme theme)
        {
            _theme = theme;
            BackColor = theme.Surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public event EventHandler SelectedIndexChanged;

        public int Count
        {
            get { return _items.Length; }
        }

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                int index = value;
                if (index < 0) index = 0;
                if (_items.Length > 0 && index >= _items.Length) index = _items.Length - 1;
                if (index == _selected) return;

                _selected = index;
                Invalidate();
                EventHandler handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetItems(string[] items)
        {
            _items = items == null ? new string[0] : items;
            if (_selected >= _items.Length) _selected = Math.Max(0, _items.Length - 1);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(_theme.Surface);

            if (Width <= 2 || Height <= 2) return;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                RectangleF track = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
                float radius = Math.Min(_theme.Scale(8), track.Height / 2f);
                LensDraw.FillRounded(graphics, track, radius, _theme.SurfaceAlt);
                LensDraw.DrawRounded(graphics, track, radius,
                    Focused ? _theme.Accent : _theme.Stroke, 1f);

                int count = _items.Length;
                if (count == 0) return;

                float inner = 2f;
                float segmentWidth = (track.Width - inner * 2f) / count;
                TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

                for (int i = 0; i < count; i++)
                {
                    RectangleF segment = new RectangleF(
                        track.X + inner + i * segmentWidth, track.Y + inner,
                        segmentWidth, track.Height - inner * 2f);

                    if (i == _selected)
                    {
                        float fillRadius = Math.Min(radius - 1f, segment.Height / 2f);
                        LensDraw.FillRounded(graphics, segment, fillRadius, _theme.Accent);
                    }
                    else if (i == _hover && Enabled)
                    {
                        LensDraw.FillRounded(graphics, segment, 5f,
                            Color.FromArgb(26, _theme.TextPrimary));
                    }

                    Rectangle textBounds = Rectangle.Round(segment);
                    Color textColor = i == _selected ? _theme.OnAccent : _theme.TextPrimary;
                    TextRenderer.DrawText(graphics, _items[i], Font, textBounds, textColor, flags);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = HitTest(e.Location);
            if (index != _hover)
            {
                _hover = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            _pressed = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            _pressed = HitTest(e.Location);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int index = HitTest(e.Location);
            if (index == _pressed && index >= 0) SelectedIndex = index;
            _pressed = -1;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left)
            {
                SelectedIndex = SelectedIndex - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                SelectedIndex = SelectedIndex + 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home)
            {
                SelectedIndex = 0;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End)
            {
                SelectedIndex = _items.Length - 1;
                e.Handled = true;
            }
        }

        private int HitTest(Point point)
        {
            if (_items.Length == 0 || Width <= 2) return -1;
            float inner = 2f;
            float trackWidth = Width - 2f;
            float segmentWidth = (trackWidth - inner * 2f) / _items.Length;
            if (segmentWidth <= 0) return -1;

            int index = (int)((point.X - 1f - inner) / segmentWidth);
            if (index < 0) index = 0;
            if (index >= _items.Length) index = _items.Length - 1;
            return index;
        }
    }

    internal sealed class LensToggle : Control
    {
        private readonly LensTheme _theme;
        private bool _checked;
        private bool _hover;

        public LensToggle(LensTheme theme)
        {
            _theme = theme;
            BackColor = theme.Surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(_theme.Surface);
            if (Width <= 4 || Height <= 4) return;

            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                RectangleF track = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
                float radius = track.Height / 2f;
                Color trackColor = _checked
                    ? _theme.Accent
                    : (_theme.Dark ? Color.FromArgb(84, 84, 84) : Color.FromArgb(205, 205, 205));
                LensDraw.FillRounded(graphics, track, radius, trackColor);

                if (Focused)
                {
                    LensDraw.DrawRounded(graphics, track, radius, _theme.Accent, 1.5f);
                }
                else if (_hover)
                {
                    LensDraw.DrawRounded(graphics, track, radius,
                        _theme.Dark ? Color.FromArgb(120, 120, 120) : Color.FromArgb(150, 150, 150), 1f);
                }

                float knob = track.Height - 4f;
                float knobX = _checked ? track.Right - knob - 2f : track.Left + 2f;
                float knobY = track.Top + 2f;

                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(36, 0, 0, 0)))
                {
                    graphics.FillEllipse(shadow, knobX, knobY + 1f, knob, knob);
                }
                using (SolidBrush fill = new SolidBrush(_checked ? Color.White : Color.FromArgb(245, 245, 245)))
                {
                    graphics.FillEllipse(fill, knobX, knobY, knob, knob);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Focus();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Checked = !Checked;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
    }

    internal sealed class LensSlider : Control
    {
        private readonly LensTheme _theme;
        private int _minimum;
        private int _maximum = 100;
        private int _value;
        private string _suffix = string.Empty;
        private bool _dragging;

        public LensSlider(LensTheme theme)
        {
            _theme = theme;
            BackColor = theme.Surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum) _maximum = _minimum;
                if (_value < _minimum) Value = _minimum;
                else Invalidate();
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_maximum < _minimum) _minimum = _maximum;
                if (_value > _maximum) Value = _maximum;
                else Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int next = Math.Max(_minimum, Math.Min(_maximum, value));
                if (next == _value) return;

                _value = next;
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public string Suffix
        {
            get { return _suffix; }
            set
            {
                _suffix = value == null ? string.Empty : value;
                Invalidate();
            }
        }

        private string ValueText
        {
            get { return _value.ToString(CultureInfo.InvariantCulture) + _suffix; }
        }

        private void GetTrackBounds(out int left, out int right, out int valueWidth)
        {
            string widest = _maximum.ToString(CultureInfo.InvariantCulture) + _suffix;
            valueWidth = TextRenderer.MeasureText(widest, Font).Width + _theme.Scale(6);
            if (valueWidth < _theme.Scale(40)) valueWidth = _theme.Scale(40);

            left = _theme.Scale(9);
            right = Width - valueWidth - _theme.Scale(10);
            if (right < left + _theme.Scale(32))
            {
                right = Math.Max(left + _theme.Scale(32), Width - _theme.Scale(10));
                valueWidth = Math.Max(_theme.Scale(24), Width - right);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(_theme.Surface);
            if (Width <= 8 || Height <= 8) return;

            int trackLeft;
            int trackRight;
            int valueWidth;
            GetTrackBounds(out trackLeft, out trackRight, out valueWidth);
            if (trackRight <= trackLeft) return;

            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                float centerY = Height / 2f;
                float thickness = Math.Max(4f, _theme.Scale(5));
                RectangleF track = new RectangleF(trackLeft, centerY - thickness / 2f,
                    trackRight - trackLeft, thickness);
                float radius = thickness / 2f;
                LensDraw.FillRounded(graphics, track, radius, _theme.SurfaceAlt);

                long range = _maximum - _minimum;
                float ratio = range <= 0 ? 0f : (_value - _minimum) / (float)range;
                float thumbX = trackLeft + ratio * (trackRight - trackLeft);
                float activeWidth = Math.Max(0f, thumbX - trackLeft);
                if (activeWidth > 0.5f)
                {
                    RectangleF active = new RectangleF(trackLeft, track.Y, activeWidth, thickness);
                    LensDraw.FillRounded(graphics, active, radius, _theme.Accent);
                }

                float thumbRadius = Math.Max(6f, _theme.Scale(7));
                RectangleF thumb = new RectangleF(thumbX - thumbRadius, centerY - thumbRadius,
                    thumbRadius * 2f, thumbRadius * 2f);
                using (SolidBrush fill = new SolidBrush(Color.White))
                {
                    graphics.FillEllipse(fill, thumb);
                }
                using (Pen outline = new Pen(Focused ? _theme.Accent : _theme.Stroke,
                    Focused ? 2f : 1.5f))
                {
                    graphics.DrawEllipse(outline, thumb);
                }

                Rectangle valueBounds = new Rectangle(Width - valueWidth, 0, valueWidth, Height);
                TextFormatFlags flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                TextRenderer.DrawText(graphics, ValueText, Font, valueBounds,
                    _theme.TextPrimary, flags);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            Focus();
            Capture = true;
            _dragging = true;
            SetFromPoint(e.X, false);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) SetFromPoint(e.X, true);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            _dragging = false;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_dragging) Invalidate();
        }

        private void SetFromPoint(int x, bool allowOutside)
        {
            int trackLeft;
            int trackRight;
            int valueWidth;
            GetTrackBounds(out trackLeft, out trackRight, out valueWidth);
            int span = Math.Max(1, trackRight - trackLeft);

            if (!allowOutside && (x < trackLeft - _theme.Scale(4) || x > trackRight + _theme.Scale(4)))
            {
                return;
            }

            float ratio = (x - trackLeft) / (float)span;
            if (ratio < 0f) ratio = 0f;
            if (ratio > 1f) ratio = 1f;
            Value = _minimum + (int)Math.Round(ratio * (_maximum - _minimum));
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right
                || keyData == Keys.Home || keyData == Keys.End
                || keyData == Keys.PageUp || keyData == Keys.PageDown)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Left)
            {
                Value = _value - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                Value = _value + 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                Value = _value - 10;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageUp)
            {
                Value = _value + 10;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home)
            {
                Value = _minimum;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End)
            {
                Value = _maximum;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
    }

    // ------------------------------------------------------------------
    // 设置页
    // ------------------------------------------------------------------

    internal sealed class LensSettingsPage : IPluginSettingsPage, IDisposable
    {
        private Panel _view;
        private LensCard _card;
        private IPluginSettingsContext _context;
        private LensTheme _theme;
        private Font _titleFont;
        private Font _subtitleFont;
        private Font _rowTitleFont;
        private Font _rowDescFont;
        private Font _noteFont;
        private Label _cardTitle;
        private Label _cardSubtitle;
        private Label _note;
        private Label[] _rowTitles;
        private Label[] _rowDescriptions;
        private LensSegment _zoom;
        private LensSegment _size;
        private LensSegment _shape;
        private LensToggle _smooth;
        private LensToggle _crosshair;
        private LensSlider _buffer;
        private LensSlider _distance;
        private LensToggle _excludeCapture;
        private LensToggle _coverCursor;
        private bool _syncing;
        private bool _layouting;
        private bool _disposed;

        public string Title { get { return "放大镜"; } }

        public Control CreateView(IPluginSettingsContext context)
        {
            _context = context;
            _theme = new LensTheme(context.DarkMode, context.AccentColor, context.Dpi);

            _titleFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            _subtitleFont = new Font("Microsoft YaHei UI", 9f);
            _rowTitleFont = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            _rowDescFont = new Font("Microsoft YaHei UI", 9f);
            _noteFont = new Font("Microsoft YaHei UI", 9f);

            _view = new Panel();
            _view.BackColor = _theme.Background;
            _view.Width = _theme.Scale(760);

            _card = new LensCard(_theme);
            _view.Controls.Add(_card);

            _cardTitle = NewLabel("屏幕放大镜", _titleFont, _theme.TextPrimary, false);
            _cardSubtitle = NewLabel("镜片跟随鼠标；外观设置立即生效并自动保存。",
                _subtitleFont, _theme.TextSecondary, false);

            string[] titles = new string[]
            {
                "放大倍数", "镜片尺寸", "镜片形状", "平滑放大", "十字准心",
                "缓冲强度", "镜片距离", "捕获排除", "遮挡光标"
            };
            string[] descriptions = new string[]
            {
                "镜片相对屏幕的放大比例",
                "镜片在屏幕上的显示大小",
                "圆角、矩形或圆形镜片",
                "开启后双线性平滑，文字边缘更顺滑；关闭则按像素放大",
                "标出光标在镜片中的位置",
                "0% 为不缓冲；越大画面跟随越柔和、越慢",
                "镜片中心与光标相距多远；0 表示中心重合",
                "截图 / 录屏时不显示镜片，避免拍进自身",
                "镜片居中盖住光标并隐藏系统指针（优先于镜片距离）"
            };

            _rowTitles = new Label[titles.Length];
            _rowDescriptions = new Label[descriptions.Length];
            for (int i = 0; i < titles.Length; i++)
            {
                _rowTitles[i] = NewLabel(titles[i], _rowTitleFont, _theme.TextPrimary, false);
                _rowDescriptions[i] = NewLabel(descriptions[i], _rowDescFont, _theme.TextSecondary, false);
            }

            LensOptions options = LensService.Options;

            _zoom = new LensSegment(_theme);
            _zoom.SetItems(new string[] { "2×", "3×", "4×", "5×", "6×", "7×", "8×" });
            _zoom.SelectedIndex = options.Zoom - 2;
            _zoom.SelectedIndexChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_zoom);

            _size = new LensSegment(_theme);
            _size.SetItems(new string[] { "小", "中", "大", "特大" });
            _size.SelectedIndex = options.SizeId;
            _size.SelectedIndexChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_size);

            _shape = new LensSegment(_theme);
            _shape.SetItems(new string[] { "圆角", "矩形", "圆形" });
            _shape.SelectedIndex = options.Shape;
            _shape.SelectedIndexChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_shape);

            _smooth = new LensToggle(_theme);
            _smooth.Checked = options.Smooth;
            _smooth.CheckedChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_smooth);

            _crosshair = new LensToggle(_theme);
            _crosshair.Checked = options.Crosshair;
            _crosshair.CheckedChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_crosshair);

            _buffer = new LensSlider(_theme);
            _buffer.Minimum = 0;
            _buffer.Maximum = 100;
            _buffer.Suffix = "%";
            _buffer.Value = options.Buffer;
            _buffer.ValueChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_buffer);

            _distance = new LensSlider(_theme);
            _distance.Minimum = 0;
            _distance.Maximum = LensOptions.MaxDistance;
            _distance.Suffix = " px";
            _distance.Value = options.Distance;
            _distance.ValueChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_distance);

            _excludeCapture = new LensToggle(_theme);
            _excludeCapture.Checked = options.ExcludeCapture;
            _excludeCapture.CheckedChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_excludeCapture);

            _coverCursor = new LensToggle(_theme);
            _coverCursor.Checked = options.CoverCursor;
            _coverCursor.CheckedChanged += delegate { ApplyFromControls(); };
            _card.Controls.Add(_coverCursor);

            _note = NewLabel("设置会立即保存到插件目录下的 magnifier.ini；再次触发同一动作可关闭放大镜。",
                _noteFont, _theme.TextSecondary, true);

            LensService.Changed += OnServiceChanged;

            _view.Resize += delegate { Layout(); };
            Layout();
            return _view;
        }

        private Label NewLabel(string text, Font font, Color color, bool wrap)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.BackColor = _theme.Surface;
            label.ForeColor = color;
            label.Font = font;
            label.Text = text;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = !wrap;
            label.UseMnemonic = false;
            _card.Controls.Add(label);
            return label;
        }

        private void Layout()
        {
            if (_layouting || _view == null || _card == null || _theme == null) return;

            _layouting = true;
            try
            {
                int width = _view.ClientSize.Width;
                if (width <= 0) width = _theme.Scale(760);

                int pad = _theme.Scale(20);
                int cardX = pad;
                int cardY = _theme.Scale(14);
                int cardWidth = Math.Max(_theme.Scale(420), width - pad * 2);
                int inner = _theme.Scale(22);
                int contentWidth = cardWidth - inner * 2;

                int y = inner;
                int titleHeight = MeasuredHeight(_cardTitle.Text, _titleFont);
                _cardTitle.SetBounds(inner, y, contentWidth, titleHeight);
                y += titleHeight + _theme.Scale(4);

                int subtitleHeight = MeasuredHeight(_cardSubtitle.Text, _subtitleFont);
                _cardSubtitle.SetBounds(inner, y, contentWidth, subtitleHeight);
                y += subtitleHeight + _theme.Scale(14);

                _card.SeparatorY = y;
                y += _theme.Scale(14);

                int rowTitleHeight = 0;
                int rowDescriptionHeight = 0;
                for (int i = 0; i < _rowTitles.Length; i++)
                {
                    rowTitleHeight = Math.Max(rowTitleHeight, MeasuredHeight(_rowTitles[i].Text, _rowTitleFont));
                    rowDescriptionHeight = Math.Max(rowDescriptionHeight,
                        MeasuredHeight(_rowDescriptions[i].Text, _rowDescFont));
                }

                int rowHeight = Math.Max(_theme.Scale(64),
                    rowTitleHeight + rowDescriptionHeight + _theme.Scale(20));
                int segmentWidth = Math.Min(_theme.Scale(300),
                    Math.Max(_theme.Scale(170), contentWidth - _theme.Scale(140) - _theme.Scale(18)));

                for (int i = 0; i < _rowTitles.Length; i++)
                {
                    int rowY = y + i * rowHeight;
                    bool wideControl = i < 3 || i == 5 || i == 6;
                    int controlWidth = wideControl ? segmentWidth : _theme.Scale(48);
                    int controlHeight = wideControl ? _theme.Scale(32) : _theme.Scale(26);
                    int labelWidth = Math.Max(_theme.Scale(100),
                        contentWidth - controlWidth - _theme.Scale(18));

                    _rowTitles[i].SetBounds(inner, rowY + _theme.Scale(8), labelWidth, rowTitleHeight);
                    _rowDescriptions[i].SetBounds(inner,
                        rowY + _theme.Scale(8) + rowTitleHeight + _theme.Scale(2),
                        labelWidth, rowDescriptionHeight);

                    Control control = i == 0 ? (Control)_zoom
                        : i == 1 ? (Control)_size
                        : i == 2 ? (Control)_shape
                        : i == 3 ? (Control)_smooth
                        : i == 4 ? (Control)_crosshair
                        : i == 5 ? (Control)_buffer
                        : i == 6 ? (Control)_distance
                        : i == 7 ? (Control)_excludeCapture
                        : (Control)_coverCursor;
                    control.SetBounds(inner + contentWidth - controlWidth,
                        rowY + (rowHeight - controlHeight) / 2,
                        controlWidth, controlHeight);
                }

                y += _rowTitles.Length * rowHeight;
                int noteHeight = MeasuredBlockHeight(_note.Text, _noteFont, contentWidth);
                _note.SetBounds(inner, y + _theme.Scale(8), contentWidth, noteHeight);
                y = _note.Bottom + inner;

                _card.SetBounds(cardX, cardY, cardWidth, y - cardY);
                _card.ApplyRoundedRegion();
                _view.Height = y + pad;
                _view.Invalidate(true);
            }
            finally
            {
                _layouting = false;
            }
        }

        private int MeasuredHeight(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font).Height + _theme.Scale(4);
        }

        private int MeasuredBlockHeight(string text, Font font, int width)
        {
            Size size = TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            return Math.Max(MeasuredHeight(text, font), size.Height + _theme.Scale(2));
        }

        private void ApplyFromControls()
        {
            if (_syncing || _disposed) return;

            LensOptions options = new LensOptions(
                _zoom.SelectedIndex + 2,
                _size.SelectedIndex,
                _shape.SelectedIndex,
                _smooth.Checked,
                _crosshair.Checked,
                _buffer.Value,
                _distance.Value,
                _excludeCapture.Checked,
                _coverCursor.Checked);

            LensOptions current = LensService.Options;
            if (current.Zoom == options.Zoom
                && current.SizeId == options.SizeId
                && current.Shape == options.Shape
                && current.Smooth == options.Smooth
                && current.Crosshair == options.Crosshair
                && current.Buffer == options.Buffer
                && current.Distance == options.Distance
                && current.ExcludeCapture == options.ExcludeCapture
                && current.CoverCursor == options.CoverCursor)
            {
                return;
            }

            LensService.Apply(options, _context == null ? null : new Action<string>(_context.Error));
        }

        private void OnServiceChanged(object sender, EventArgs e)
        {
            if (_disposed || _view == null || _view.IsDisposed) return;

            try
            {
                if (_view.InvokeRequired) _view.BeginInvoke(new MethodInvoker(RefreshFromService));
                else RefreshFromService();
            }
            catch { }
        }

        private void RefreshFromService()
        {
            if (_disposed || _view == null || _view.IsDisposed) return;

            LensOptions options = LensService.Options;
            _syncing = true;
            try
            {
                _zoom.SelectedIndex = options.Zoom - 2;
                _size.SelectedIndex = options.SizeId;
                _shape.SelectedIndex = options.Shape;
                _smooth.Checked = options.Smooth;
                _crosshair.Checked = options.Crosshair;
                _buffer.Value = options.Buffer;
                _distance.Value = options.Distance;
                _excludeCapture.Checked = options.ExcludeCapture;
                _coverCursor.Checked = options.CoverCursor;
            }
            finally
            {
                _syncing = false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            LensService.Changed -= OnServiceChanged;

            if (_titleFont != null) { _titleFont.Dispose(); _titleFont = null; }
            if (_subtitleFont != null) { _subtitleFont.Dispose(); _subtitleFont = null; }
            if (_rowTitleFont != null) { _rowTitleFont.Dispose(); _rowTitleFont = null; }
            if (_rowDescFont != null) { _rowDescFont.Dispose(); _rowDescFont = null; }
            if (_noteFont != null) { _noteFont.Dispose(); _noteFont = null; }
        }
    }
}
