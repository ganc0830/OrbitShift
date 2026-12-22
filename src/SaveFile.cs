using System.IO;
using System.Text.Json;
namespace OrbitShift;
public sealed class SaveFile(string dir)
{
    public static string Home => Environment.GetEnvironmentVariable("ORBITSHIFT_DATA") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitShift","data");
    public string FileName=>Path.Combine(dir,"progress.json");
    public string Notice {get;private set;}="";
    bool broken;
    public Profile Load(){
        broken=false;
        foreach(string path in new[]{FileName,FileName+".bak"}){
            if(!File.Exists(path))continue;
            try{
                var data=JsonSerializer.Deserialize<Profile>(File.ReadAllText(path));
                if(data?.Valid()!=true)throw new InvalidDataException();
                if(path!=FileName) Notice="已从备份恢复";
                return data;
            }catch(Exception ex) when(ex is JsonException or InvalidDataException or IOException or UnauthorizedAccessException){
                broken=true;Notice="读取失败，保存时将保留原文件";
            }
        }
        return new();
    }
    public void Save(Profile data){
        Directory.CreateDirectory(dir);
        string tmp=FileName+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(data));
        if(broken){
            foreach(string path in new[]{FileName,FileName+".bak"})
                if(File.Exists(path))File.Copy(path,path+".recovery-"+Guid.NewGuid().ToString("N"));
            File.Move(tmp,FileName,true);broken=false;
        }else if(File.Exists(FileName))File.Replace(tmp,FileName,FileName+".bak");
        else File.Move(tmp,FileName);
    }
}

