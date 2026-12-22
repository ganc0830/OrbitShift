using System.IO;
using System.Text.Json;
using System.Globalization;
namespace OrbitShift;
public static class SelfTests
{
    static int Slow(int b,int m,int n){
        int output=0;
        for(int r=0;r<n;r++)for(int c=0;c<n;c++){
            if((b&(1<<(r*n+c)))==0)continue;
            int row=r,col=c;
            if(m<2*n&&m/2==r)col=(c+(m%2==0?n-1:1))%n;
            if(m>=2*n&&m/2-n==c)row=(r+(m%2==0?n-1:1))%n;
            output|=1<<(row*n+col);
        }
        return output;
    }
    public static string Run(){
        List<string> log=[];
        void Check(bool value,string message="assertion failed"){if(!value)throw new InvalidDataException(message);}
        void Test(string label,Action action){action();log.Add("PASS "+label);}
        int positions=0,edges=0,steps=0,solves=0;
        var fixedPuzzles=Enumerable.Range(1,45).Select(x=>Puzzle.Get(x.ToString())).ToArray();
        var first=fixedPuzzles[0];
        Test("45 distinct puzzles with a left move tutorial",()=>{
            Check(fixedPuzzles.Select(p=>(p.Map.Size,p.Map.Goal,p.Start)).Distinct().Count()==45);
            Check(first.Map.Hint(first.Start)==0&&first.Minimum==1);
            foreach(int size in new[]{3,4,5})Check(fixedPuzzles.Count(p=>p.Map.Size==size)==15);
        });
        Test("all boards and moves vs cell-by-cell shift, inverse and shortest path certificates",()=>{
            var maps=fixedPuzzles.Select(p=>p.Map).Distinct().ToArray();
            Check(maps.Length==9);
            foreach(var a in maps){
                Check(a.Steps.Count==(a.Size==3?84:a.Size==4?1820:53130));
                foreach(var (b,d) in a.Steps){
                    positions++;
                    Check((d==0)==(b==a.Goal));
                    int h=a.Hint(b);
                    if(d==0)Check(h<0);else Check(h>=0&&a.Steps[Slow(b,h,a.Size)]==d-1);
                    for(int m=0;m<a.Count;m++){
                        int x=a.Shift(b,m);
                        Check(x==Slow(b,m,a.Size)&&a.Shift(x,m^1)==b);
                        Check(Math.Abs(a.Steps[x]-d)<=1);
                        edges++;
                    }
                }
            }
        });
        Test("45 levels and 730 daily puzzles with optimal hints",()=>{
            foreach(var key in Enumerable.Range(1,45).Select(x=>x.ToString()).Concat(Enumerable.Range(0,730).Select(j=>new DateOnly(2026,1,1).AddDays(j).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)))){
                var p=Puzzle.Get(key);Check(p==Puzzle.Get(key)&&p.Minimum>0);
                var r=new Round();r.Reset(p);
                for(int j=0;j<p.Minimum;j++){r.Hints++;Check(r.Play(p,p.Map.Hint(r.Board)));steps++;}
                Check(r.Board==p.Map.Goal&&r.Best?.Count==p.Minimum&&r.Solo==null&&r.Restore(p));
                Check(!r.Play(p,0));solves++;
            }
        });
        Test("ignored moves do not affect score",()=>{
            var r=new Round();r.Reset(first);
            Check(!r.Play(first,-1)&&!r.Play(first,12)&&!r.Play(first,6)&&r.Moves.Count==0);
        });
        Test("best route retained across undo redo and reset",()=>{
            var r=new Round();r.Reset(first);r.Play(first,0);r.Undo(first);
            Check(r.Solo==1&&r.Board==first.Start&&r.Restore(first));
            r.Forward(first);Check(r.Board==first.Map.Goal&&r.Solo==1);
            r.Reset(first);Check(r.Moves.Count==0&&r.Best!.SequenceEqual(new[]{0}));
            r.Play(first,1);r.Play(first,1);Check(r.Board==first.Map.Goal&&r.Best!.Count==1);
        });
        Test("new branch invalidates redo",()=>{
            var r=new Round();r.Reset(first);r.Play(first,1);r.Undo(first);
            Check(r.Redo.Count==1);r.Play(first,2);Check(r.Redo.Count==0&&r.Restore(first));
        });
        Test("hinted route distinct from solo record",()=>{
            var r=new Round();r.Reset(first);r.Hints=1;r.Play(first,0);
            Check(r.Solo==null);r.Reset(first);r.Play(first,1);r.Play(first,1);
            Check(r.Solo==2&&r.Best?.Count==1);
        });
        var dir=Path.Combine(Path.GetTempPath(),"OrbitShift-tests",Guid.NewGuid().ToString("N"));
        var file=new SaveFile(dir);
        Test("separate daily and level history on disk",()=>{
            var x=new Profile();x.Select("1");x.Current.Play(first,0);x.Select("2026-12-20");file.Save(x);
            var y=file.Load();Check(y.Key=="2026-12-20"&&y.Current.Moves.Count==0);
            y.Select("1");Check(y.Current.Board==first.Map.Goal&&y.Current.Best?.Count==1);
            file.Save(y);
        });
        Test("reject impossible history and malformed data",()=>{
            var y=file.Load();y.Current.Moves.Add(3);Check(!y.Valid());
            y=file.Load();y.Current.Best=[2];Check(!y.Valid());
            y=file.Load();y.Current.Redo.Add(99);Check(!y.Valid());
            y=file.Load();y.Runs.Add("2026-13-01",new());Check(!y.Valid());
            Check(!JsonSerializer.Deserialize<Profile>("{\"Runs\":null}")!.Valid());
        });
        Test("recover from backup without losing damaged file",()=>{
            File.WriteAllText(file.FileName,"broken");
            var y=file.Load();Check(y.Key=="2026-12-20");file.Save(y);
            Check(Directory.GetFiles(dir,"*.recovery-*").Any(x=>File.ReadAllText(x)=="broken"));
        });
        Test("week picker crosses year and leap day without creating progress",()=>{
            Check(WeekWindow.Dates("2027-01-02")[6]=="2026-12-27");
            Check(WeekWindow.Dates("2028-03-01")[1]=="2028-02-29");
            var y=new Profile();y.Select("1");
            var w=new WeekWindow(y,"2026-12-20");w.Measure(new System.Windows.Size(515,568));
            Check(y.Runs.Count==1&&w.Selected==null);w.Close();
        });
        Test("keyboard rows and columns in both directions",()=>{
            var columns=new[]{System.Windows.Input.Key.Q,System.Windows.Input.Key.W,System.Windows.Input.Key.E,System.Windows.Input.Key.R,System.Windows.Input.Key.T};
            for(int n=3;n<=5;n++)for(int i=0;i<5;i++)for(int d=0;d<2;d++){
                var key=(System.Windows.Input.Key)((int)System.Windows.Input.Key.D1+i);
                Check(MainWindow.Shortcut(key,n,d==1)==(i<n?2*i+d:(int?)null));
                Check(MainWindow.Shortcut(columns[i],n,d==1)==(i<n?2*(i+n)+d:(int?)null));
            }
        });
        Test("WPF board templates initialize on an isolated profile",()=>{
            Environment.SetEnvironmentVariable("ORBITSHIFT_DATA",Path.Combine(dir,"window"));
            var w=new MainWindow();w.Measure(new System.Windows.Size(970,780));w.Close();
        });
        return string.Join("\n",log)+$"\n{log.Count} checks passed, {positions} positions, {edges} shifts, {solves} solutions, {steps} steps\n";
    }
}
