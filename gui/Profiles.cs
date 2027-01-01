namespace Mirror;

public partial class Main
{
    readonly StackPanel configHead = Stack();
    readonly List<(FrameworkElement Anchor, Button Button, Border Line)> sections = [];
    int? sectionTarget;

    void Section(string caption, FrameworkElement anchor)
    {
        if (sections.Count == 0)
        {
            sectionTarget = null;
            configHead.Children.Add(H());
            configHead.Children.Add(Rule());
        }
        else Add(Rule().Gap(t:26,b:18));
        int index = sections.Count;
        var button = Btn(caption, null, () =>
        {
            sectionTarget = index;
            content.ScrollToVerticalOffset(Offset(anchor));
            Highlight(index);
            Dispatcher.InvokeAsync(() =>
            {
                if (anchor.Parent != area) return;
                foreach (var card in SectionCards(anchor))
                {
                    var tint = new SolidColorBrush(Brush("Sel").Color);
                    card.Background = tint;
                    var pulse = new System.Windows.Media.Animation.ColorAnimation(Brush("Sel").Color,Brush("Paper").Color,
                        TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 600 : 0));
                    pulse.Completed += (_,_) => {
                        if (card.Background == tint) card.Ref(Border.BackgroundProperty,"Paper");
                    };
                    tint.BeginAnimation(SolidColorBrush.ColorProperty,pulse);
                }
            },DispatcherPriority.Loaded);
        }, true);
        button.Padding = new(5,0,5,0);
        var line = Box(null,"Green",1,0).WithHeight(2);
        ((StackPanel)configHead.Children[1]).Children.Add(Stack(button,line).Gap(r:Compact ? 10 : 24));
        sections.Add((anchor,button,line));
        Add(anchor);
        Highlight(0);
    }
    IEnumerable<Border> SectionCards(FrameworkElement anchor) => area.Children.Cast<UIElement>()
        .SkipWhile(c=>c!=anchor).TakeWhile(c=>c is not Border { Height:1 })
        .OfType<Border>().Where(card=>card.BorderThickness.Top>0);

    double Offset(FrameworkElement anchor) => Math.Max(0,anchor.TranslatePoint(new Point(),area).Y - 4);
    void SyncSections()
    {
        if (sections.Count == 0 || !area.IsArrangeValid) return;
        if (sectionTarget is int n && Math.Abs(content.VerticalOffset - Math.Min(content.ScrollableHeight,Offset(sections[n].Anchor))) < 2)
        { Highlight(n); return; }
        sectionTarget = null;
        int active = sections.FindLastIndex(x => Offset(x.Anchor) <= content.VerticalOffset + 2);
        if (content.ScrollableHeight > 0 && content.VerticalOffset >= content.ScrollableHeight - 1) active = sections.Count - 1;
        Highlight(Math.Max(0,active));
    }
    void Highlight(int active)
    {
        for (int i=0;i<sections.Count;i++)
        {
            sections[i].Button.Fg(i == active ? "Green" : "Muted");
            sections[i].Line.Opacity = i == active ? 1 : 0;
        }
    }

    void ReloadProfiles()
    {
        var y = content.VerticalOffset;
        Render(1);
        content.ScrollToVerticalOffset(y);
    }

    Border ProfileRow<TValue>(string title, ComboBox combo, Dictionary<string,TValue> saved,
        Func<TValue> snapshot, Func<string?> selectedName, Action<string?> select, Action details)
    {
        Label(combo,title);
        void Name(string? old)
        {
            var input = new TextBox { MaxLength = 30, Text = old ?? "" };
            input.SelectAll();
            Dialog(old == null ? "另存为" : "重命名",Stack(Txt("方案名称").Gap(b:6),input),"保存",() =>
            {
                var key = input.Text.Trim();
                var names = title == "投屏方案" ? Profile.Defaults().Keys.AsEnumerable() : Picture.Modes.Keys.AsEnumerable();
                if (key.Length == 0 || names.Append(Picture.Custom).SelectMany(k => new[]{k,English.GetValueOrDefault(k,k)})
                    .Concat(saved.Keys.Where(k => k != old)).Contains(key,StringComparer.OrdinalIgnoreCase))
                    throw new Exception("请输入不重复的方案名称");
                var value = old == null ? snapshot() : saved[old];
                if (old != null) saved.Remove(old);
                saved[key] = value;
                select(key); Save(); ReloadProfiles();
                return Task.FromResult(true);
            });
        }
        var link = Btn("查看方案明细",null,details,true).Fg("Green");
        link.Content = H(Txt("查看方案明细",12),UI.Icon("right",12).Gap(3));
        link.Padding = new(6,0,6,0);
        var label = H(Txt(title,15,null,true),link.Gap(5));
        var save = Btn("另存为","save",()=>Name(null));
        save.Padding = new(9,0,9,0);
        var menu = new ContextMenu().Bg("Paper").Fg("Text");
        var more = Btn("","more",()=>menu.IsOpen=true,false,"更多操作");
        more.Width = 35; more.Padding = new(0);
        menu.PlacementTarget = more;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.Opened += (_,_) =>
        {
            menu.Items.Clear();
            var name = selectedName();
            bool writable = name != null && saved.ContainsKey(name);
            void Item(string text,Action action)
            {
                var item = new MenuItem { Header=T(text),IsEnabled=writable }.Fg("Text");
                item.Click += (_,_)=>action();
                menu.Items.Add(item);
            }
            if (writable) menu.Items.Add(new MenuItem { Header=name,IsEnabled=false,MaxWidth=260 }.Fg("Muted"));
            Item("更新方案",()=>
            {
                if (!Confirm(this,Chinese ? $"用当前设置更新「{name}」？" : $"Update “{name}” with the current settings?", "更新方案")) return;
                saved[name!] = snapshot(); Save(); ReloadProfiles();
            });
            Item("重命名",()=>Name(name));
            Item("删除",()=>
            {
                if (!Confirm(this,Chinese ? $"删除方案「{name}」？" : $"Delete profile “{name}”?", "删除方案")) return;
                saved.Remove(name!); select(null); Save(); ReloadProfiles();
            });
        };
        combo.Width = tier == 2 ? 192 : 160;
        var controls = H(combo,save.Gap(9),more.Gap(8));
        FrameworkElement body = tier == 2 ? Columns((0,label),(-1,controls)) : Stack(label,controls.Gap(t:4));
        return Box(body.Gap(16,10,16,10));
    }

    FrameworkElement DetailRows(Profile? p)
    {
        var rows = Stack();
        void GroupTitle(string key) => rows.Children.Add(Txt(key,14,"Green",true).Gap(t:9,b:4));
        void Field(string label,object value)
        {
            var text = value is bool on ? T(on ? "开" : "关") : T(value.ToString()!);
            rows.Children.Add(Columns((0,Txt(label,13,"Muted")),(-1,Txt(text,13,null,true))).WithHeight(27));
        }
        if (p != null)
        {
            GroupTitle("视频设置");
            Field("最长边",p.Size); Field("帧率上限",p.Fps); Field("视频码率",p.Rate); Field("视频编码",p.Codec);
            GroupTitle("音频设置"); Field("音频转发",p.Audio);
            GroupTitle("设备控制");
            Field("允许鼠标和键盘控制手机",p.Control); Field("投屏时关闭手机屏幕",p.ScreenOff);
            Field("保持手机唤醒",p.Awake); Field("显示触摸位置",p.Touch); Field("自动同步剪贴板",p.Clipboard);
            GroupTitle("窗口设置"); Field("启动时全屏",p.Full); Field("投屏窗口置顶",p.Top);
        }
        else
        {
            GroupTitle("画面设置");
            Field("亮度",s.Brightness+"%"); Field("对比度",s.Contrast+"%"); Field("饱和度",s.Saturation+"%"); Field("色温",s.Warmth);
        }
        return rows;
    }
    void Details(Profile? p)
    {
        var key = p == null ? "画面方案明细" : "投屏方案明细";
        var dialog = new Window { Owner=this, Width=430, Title=T(key), ShowInTaskbar=false,
            SizeToContent=SizeToContent.Height, WindowStartupLocation=WindowStartupLocation.CenterOwner,
            ResizeMode=ResizeMode.NoResize, Style=(Style)Application.Current.Resources["Base"] };
        var ok = Btn("关闭",null,dialog.Close);
        ok.IsCancel=true; ok.HorizontalAlignment=HorizontalAlignment.Right;
        dialog.Content = Stack(new ScrollViewer { Content=DetailRows(p), VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            MaxHeight=Math.Max(160,SystemParameters.WorkArea.Height-180) },ok.Gap(t:15)).Gap(21,10,21,18);
        dialog.ShowDialog();
    }
}
