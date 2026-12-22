using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Automation;

namespace OrbitShift;
public sealed class WeekWindow:Window
{
    public string? Selected{get;private set;}
    internal static string[] Dates(string today){
        var day=DateOnly.ParseExact(today,"yyyy-MM-dd",CultureInfo.InvariantCulture);
        return Enumerable.Range(0,7).Select(i=>day.AddDays(-i).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)).ToArray();
    }
    public WeekWindow(Profile user,string today){
        Title="近七天 · 星图归位";Width=515;Height=568;MaxHeight=SystemParameters.WorkArea.Height;
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
        FontFamily=new FontFamily("SF Pro Display, SF Pro Text, PingFang SC, Microsoft YaHei");FontSize=14;
        var dock=new DockPanel();
        Content=new Border{CornerRadius=new(18),Background=Ui.Bg,BorderThickness=new(1),BorderBrush=Brushes.LightGray,Padding=new(22),Child=dock};
        var top=new DockPanel();DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
        var heading=Ui.Text("近七天",24);heading.FontWeight=FontWeights.SemiBold;top.Children.Add(heading);
        var done=Ui.Button("关闭",Close);done.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(done);
        var list=new StackPanel();
        var dates=Dates(today);
        int count=dates.Count(k=>user.Runs.GetValueOrDefault(k)?.Best!=null);
        var report=Ui.Text($"已完成 {count} / 7    ·    按北京时间更新，点击日期继续挑战。",14,Ui.Muted);
        report.Margin=new(4,8,0,12);list.Children.Add(report);
        dock.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=list});
        foreach(string key in dates){
            var data=user.Runs.GetValueOrDefault(key);
            var p=Puzzle.Get(key);
            var state=data?.Best!=null?$"最佳 {data.Best.Count} 步":data!=null?$"已走 {data.Moves.Count} 步":"未开始";
            var b=new Button{Style=(Style)FindResource("Tile"),Height=52,BorderThickness=new(0),Background=Brushes.White};
            var line=new Grid{Width=398};
            string label=key==today?"今天  "+key[5..]:key;
            var date=Ui.Text(label,15);date.HorizontalAlignment=HorizontalAlignment.Left;line.Children.Add(date);
            var target=Ui.Text($"{p.Map.Size} × {p.Map.Size}    最短 {p.Minimum} 步",13,Ui.Muted);
            target.HorizontalAlignment=HorizontalAlignment.Center;line.Children.Add(target);
            var status=Ui.Text(state,14,data?.Best==null?Ui.Muted:Ui.Blue);status.HorizontalAlignment=HorizontalAlignment.Right;line.Children.Add(status);
            b.Content=line;AutomationProperties.SetName(b,key+" "+state);AutomationProperties.SetAutomationId(b,"Day"+key);
            b.Click+=(_,_)=>{Selected=key;DialogResult=true;};list.Children.Add(b);
        }
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();};
    }
}
