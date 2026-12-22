using System.IO;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Shapes;

namespace OrbitShift;
public partial class MainWindow : Window
{
    readonly SaveFile file=new(SaveFile.Home);
    readonly Profile user;
    Puzzle p;
    Round R=>user.Current;
    Atlas A=>p.Map;
    int n=>A.Size;
    int page,tip=-1,preview=-1;
    bool Viewing=>preview>=0;
    bool Won=>R.Board==A.Goal;
    static SolidColorBrush ColorOf(byte r,byte g,byte b)=>new(Color.FromRgb(r,g,b));
    static readonly Brush Pale=ColorOf(227,241,255);
    static readonly Geometry Star=Geometry.Parse("M24,0 C27,16 32,21 48,24 C32,27 27,32 24,48 C21,32 16,27 0,24 C16,21 21,16 24,0 Z");
    static readonly Geometry Arrow=Geometry.Parse("M3,12 H21 M13,4 L21,12 L13,20");
    public MainWindow(){
        InitializeComponent();
        user=file.Load();p=user.Select(user.Key);page=n;
        SaveStatus.Text=file.Notice==""?"仅保存在本机":file.Notice;
        Closing+=(_,e)=>{if(!Save()&&!Ui.Confirm(this,"仍然关闭","进度未保存，取消后可以继续游戏。"))e.Cancel=true;};
        PreviewKeyDown+=(_,e)=>{
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.Z)Undo(this,e);
            else if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.Y)Redo(this,e);
            else if(Keyboard.Modifiers==ModifierKeys.None&&e.Key==Key.H&&!Viewing&&!Won)Suggest(this,e);
            else if(Viewing&&e.Key==Key.Escape)Replay(this,e);
            else if(Viewing&&e.Key==Key.Left)Undo(this,e);
            else if(Viewing&&e.Key==Key.Right)Redo(this,e);
            else if(!Viewing&&!Won&&Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift
                    && Shortcut(e.Key,n,Keyboard.Modifiers==ModifierKeys.Shift) is int m){
                if(R.Play(p,m))Commit();
            }
            else return;
            e.Handled=true;
        };
        Render();
    }
    bool Save(){
        try{file.Save(user);SaveStatus.Text="已保存到本机";return true;}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or NotSupportedException){
            SaveStatus.Text="存档失败，请检查目录权限";return false;
        }
    }
    void Commit(){preview=tip=-1;Render();Save();}
    void Select(string key){p=user.Select(key);page=n;Commit();}
    void Daily(object sender,RoutedEventArgs e)=>Select(Puzzle.Today);
    internal static int? Shortcut(Key key,int size,bool reverse){
        int row=(int)key-(int)Key.D1;
        int column=Array.IndexOf(new[]{Key.Q,Key.W,Key.E,Key.R,Key.T},key);
        int delta=reverse?1:0;
        if(row>=0&&row<size)return row*2+delta;
        if(column>=0&&column<size)return (column+size)*2+delta;
        return null;
    }
    void History(object sender,RoutedEventArgs e){
        var picker=new WeekWindow(user,Puzzle.Today){Owner=this};
        if(picker.ShowDialog()==true&&picker.Selected!=null)Select(picker.Selected);
    }
    void Help(object sender,RoutedEventArgs e)=>Ui.Confirm(this,"怎么玩","每颗星都要落入圆环。点左右箭头平移一整行，点上下箭头平移一整列。移出边界的星星会从另一端回来。\n\n圆环固定，星星可以互换。没有变化的操作不计步。提示标出一条最短路线的下一步。\n\n数字 1 至 5 左移对应行，Q W E R T 上移对应列。按住 Shift 反向。\n\n通关后可回看自己的最佳路线，左右键逐步查看，Esc 返回。",false);
    void Replay(object sender,RoutedEventArgs e){
        if(R.Best==null)return;
        preview=Viewing?-1:0;Render();
    }
    void Undo(object sender,RoutedEventArgs e){
        if(Viewing){preview=Math.Max(0,preview-1);Render();return;}
        if(R.Moves.Count>0){R.Undo(p);Commit();}
    }
    void Redo(object sender,RoutedEventArgs e){
        if(Viewing){preview=Math.Min(R.Best!.Count,preview+1);Render();return;}
        if(R.Redo.Count>0){R.Forward(p);Commit();}
    }
    void Reset(object sender,RoutedEventArgs e){
        if(Viewing){preview=0;Render();return;}
        if(!Won&&(R.Moves.Count+R.Redo.Count>0||R.Hints>0)&&
            !Ui.Confirm(this,"重玩本关","清空本局步数与提示次数，保留最佳路线和通关成绩。"))return;
        R.Reset(p);Commit();
    }
    void Suggest(object sender,RoutedEventArgs e){
        if(Viewing){Replay(this,e);return;}
        if(Won){
            if(int.TryParse(user.Key,out int i)&&i<Puzzle.Total)Select((i+1).ToString());
            else Select(Enumerable.Range(1,Puzzle.Total).Select(v=>v.ToString()).FirstOrDefault(s=>user.Runs.GetValueOrDefault(s)?.Best==null)??"1");
            return;
        }
        if(tip<0){tip=A.Hint(R.Board);R.Hints++;Render();Save();}
    }
    Button Tile(string text,bool active,bool done){
        return new Button {Style=(Style)FindResource("Tile"),Content=text,Background=active?Ui.Blue:done?Pale:Ui.Bg,
            BorderThickness=new Thickness(0),Foreground=active?Brushes.White:done?Ui.Blue:Ui.Ink,FontWeight=FontWeights.SemiBold,MinHeight=30};
    }
    void Navigation(){
        Chapters.Children.Clear();Levels.Children.Clear();
        for(int s=3;s<=5;s++){
            int k=s;
            var b=Tile($"{k} × {k}",false,page==k);b.Height=42;
            b.Click+=(_,_)=>{page=k;Navigation();};Chapters.Children.Add(b);
        }
        for(int i=1;i<=15;i++){
            int id=(page-3)*15+i;string key=id.ToString();
            var row=user.Runs.GetValueOrDefault(key);
            bool perfect=row?.Solo!=null&&row.Solo==Puzzle.Get(key).Minimum;
            var b=Tile(id.ToString("00")+(perfect?"✓":""),user.Key==key,row?.Best!=null);
            b.FontSize=13;AutomationProperties.SetName(b,$"第 {id} 关");
            b.Click+=(_,_)=>Select(key);Levels.Children.Add(b);
        }
        Complete.Text=$"已通过  {user.Runs.Count(k=>k.Key.Length<=2&&k.Value.Best!=null)} / {Puzzle.Total}";
    }
    void Draw(int board,int highlight){
        Board.Children.Clear();Board.RowDefinitions.Clear();Board.ColumnDefinitions.Clear();
        for(int j=0;j<n+2;j++){
            var length=j==0||j==n+1?new GridLength(54):new GridLength(1,GridUnitType.Star);
            Board.ColumnDefinitions.Add(new(){Width=length});Board.RowDefinitions.Add(new(){Height=length});
        }
        void Put(UIElement x,int row,int col){Grid.SetRow(x,row);Grid.SetColumn(x,col);Board.Children.Add(x);}
        for(int i=0;i<n*n;i++){
            int r=i/n,c=i%n;
            bool lit=(board&(1<<i))!=0,goal=(A.Goal&(1<<i))!=0;
            var cell=new Grid();
            var card=new Border{Margin=new(4),CornerRadius=new(16),Background=lit&&goal?Pale:Ui.Bg,Child=cell};
            double w=210d/n;
            if(goal)cell.Children.Add(new Ellipse{Width=w,Height=w,Stroke=lit?Ui.Blue:ColorOf(135,148,166),StrokeThickness=2.4});
            if(lit)cell.Children.Add(new System.Windows.Shapes.Path{Data=Star,Stretch=Stretch.Uniform,Fill=Ui.Blue,Width=w*.73,Height=w*.73,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
            else if(!goal)cell.Children.Add(new Ellipse{Width=5,Height=5,Fill=ColorOf(207,211,220)});
            AutomationProperties.SetName(card,$"第 {r+1} 行第 {c+1} 列，"+(lit?goal?"已归位":"星星":goal?"空圆环":"空格"));
            Put(card,r+1,c+1);
        }
        for(int j=0;j<A.Count;j++){
            int m=j,idx=m/2%n+1,edge=m%2==0?0:n+1;
            bool horiz=m<2*n,active=m==highlight;
            var b=Tile("",active,false);
            bool can=!Viewing&&!Won&&A.Shift(board,m)!=board;
            b.IsEnabled=can;b.Opacity=can||active?1:.38;b.Width=b.Height=46;
            var line=new System.Windows.Shapes.Path{Data=Arrow,Stroke=active?Brushes.White:Ui.Blue,StrokeThickness=2.4,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=24,Height=24,RenderTransformOrigin=new(.5,.5),RenderTransform=new RotateTransform(horiz?m%2==0?180:0:m%2==0?270:90)};
            b.Content=line;b.ToolTip=A.Name(m);
            AutomationProperties.SetName(b,A.Name(m));AutomationProperties.SetAutomationId(b,"Shift"+m);
            b.Click+=(_,_)=>{if(!Viewing&&R.Play(p,m))Commit();};
            Put(b,horiz?idx:edge,horiz?edge:idx);
        }
    }
    void Render(){
        int board=R.Board,highlight=tip;
        if(Viewing){
            board=p.Start;
            for(int i=0;i<preview;i++)board=A.Shift(board,R.Best![i]);
            highlight=preview==R.Best!.Count?-1:R.Best[preview];
        }
        Heading.Text=Viewing?$"路线回看   {preview} / {R.Best!.Count}":int.TryParse(user.Key,out var num)?$"第 {num:00} 关":$"每日一图  ·  {user.Key}";
        InPlace.Text=$"已归位  {BitOperations.PopCount((uint)(board&A.Goal))} / {n}";
        Moves.Text=(Viewing?preview:R.Moves.Count).ToString();Remaining.Text=A.Steps[board].ToString();Hints.Text=Viewing?"—":R.Hints.ToString();
        string Fmt(int? k)=>k==null?"—":$"{k} 步";
        Stats.Text=$"起始最短  {p.Minimum} 步     ·     最佳  {Fmt(R.Best?.Count)}\n无提示最佳  {Fmt(R.Solo)}";
        ReplayBtn.IsEnabled=R.Best!=null;ReplayBtn.Content=Viewing?"退出回看":"回看最佳路线";
        UndoBtn.Content=Viewing?"上一步":"撤销";RedoBtn.Content=Viewing?"下一步":"重做";
        UndoBtn.IsEnabled=Viewing?preview>0:R.Moves.Count>0;RedoBtn.IsEnabled=Viewing?preview<R.Best!.Count:R.Redo.Count>0;
        ResetBtn.Content=Viewing?"回到起点":"重玩";
        HintBtn.Content=Viewing?"返回棋局":Won?"继续闯关":"提示";
        Notice.Text=Viewing?(highlight<0?"回看完成，原棋局已保留。":"下一步 · "+A.Name(highlight)):
            Won?(p.Minimum==R.Moves.Count?"全部归位，走出了最短路线！":$"全部归位！还可以少走 {R.Moves.Count-p.Minimum} 步。"):
            tip>=0?"试试"+A.Name(tip)+"移动一格。":user.Key=="1"&&R.Moves.Count==0?"点击第一行左侧箭头，把星星送回圆环。":"圆环固定，移出边界的星星会从另一侧回来。";
        Draw(board,highlight);Navigation();
    }
}
