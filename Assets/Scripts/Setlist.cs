using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public class Show
{
    public readonly string artist, venue, title, alternate;
    public readonly int bpm;
    public Show(string artist, string venue, string title, int bpm, string alternate = "")
    {
        this.artist = artist;
        this.venue = venue;
        this.title = title;
        this.bpm = bpm;
        this.alternate = alternate;
    }

    public static readonly Show[] All = {
        new Show("greyrock", "Смена 2.0", "распять", 100),
        new Show("королевский XVII", "Смена 2.0", "charles de gaulle", 108),
        new Show("ivycraft", "Смена 2.0", "БЕГИИИИ", 110),
        new Show("FORTUNA 812", "Город", "OBRAZ ZHIZNI", 115),
        new Show("3g0th2002", "Город", "похуй", 118),
        new Show("Voskresenskii", "Urban", "Еду по Москве", 120),
        new Show("ONDA ANDAR", "Urban", "cachalot", 125),
        new Show("CUPSIZE", "Base", "ты любишь танцевать", 128),
        new Show("VILLIAN", "Atmosphere", "ДИНАСТИЯ", 132, "8 миля"),
        new Show("Scally Milano", "Atmosphere", "Вирт", 138),
        new Show("тёмный принц", "VK Stadium", "овердоз", 142, "завтра"),
        new Show("madk1d", "МТС Live Холл", "так похуй", 146, "рехаб")
    };

    static readonly string[] palettes={
        "D9EEFF 516CA4","E2A033 7429AA","95FF37 06776B","FF9226 E31667",
        "B56CFF 4845FD","FFDB70 CB3216","18F8DE 2142FF","FF55AC 8F1D49",
        "FF5C11 FFE3AE","6AA6FF DFFF48","9359FF 32B9FA","FF2414 DCE6FC"};
    public string Hue(int slot)=>palettes[Array.IndexOf(All,this)].Split(' ')[slot];
    public UnityEngine.Color Accent(int slot){
        UnityEngine.ColorUtility.TryParseHtmlString("#"+Hue(slot),out var color);
        return color;
    }
    public readonly List<string> tracks=new List<string>();
    public int selection;
    public string Selected => selection<tracks.Count ? tracks[selection] : null;
    public string DisplayTitle
    {
        get
        {
            if(Selected==null) return title+"  •  нет файла";
            string stem=Path.GetFileNameWithoutExtension(Selected);
            int cut=stem.IndexOf(" - ",StringComparison.Ordinal);
            return cut<0?stem:stem.Substring(cut+3);
        }
    }

    public static void Refresh(string playlist,bool local)
    {
        foreach(var show in All)
        {
            show.tracks.Clear();
            show.selection=0;
        }
        try
        {
            for(int i=0;i<All.Length;i++)
            {
                string path=All[i].FindTrack(i,local);
                if(path!=null) All[i].tracks.Add(path);
            }
            var music=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Music");
            if(Directory.Exists(music)) Scan(music,true);
            if(local) Scan(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"),false);
            if(!File.Exists(playlist)) return;
            foreach(string line in File.ReadLines(playlist))
            {
                var parts=line.Split('\t');
                if(parts.Length!=2 || !int.TryParse(parts[0],out int id) || id<1 || id>All.Length) continue;
                string path=parts[1];
                if(!Path.IsPathRooted(path) || path.StartsWith(@"\\") || !File.Exists(path)) continue;
                var tracks=All[id-1].tracks;
                if(!tracks.Contains(path,StringComparer.OrdinalIgnoreCase)) tracks.Add(path);
            }
            foreach(var path in All.SelectMany(s=>s.tracks).Distinct().ToArray())
            {
                string credit=Path.GetFileNameWithoutExtension(path);
                foreach(var other in All)
                    if(credit.IndexOf(other.artist,StringComparison.OrdinalIgnoreCase)>=0 && !other.tracks.Contains(path,StringComparer.OrdinalIgnoreCase)) other.tracks.Add(path);
            }
        }
        catch(IOException ex){UnityEngine.Debug.LogWarning(ex.Message);}
        catch(UnauthorizedAccessException ex){UnityEngine.Debug.LogWarning(ex.Message);}
    }

    static void Scan(string folder,bool nested)
    {
        if(!Directory.Exists(folder)) return;
        foreach(string path in Directory.EnumerateFiles(folder,"*",nested?SearchOption.AllDirectories:SearchOption.TopDirectoryOnly))
        {
            if(!new[]{".mp3",".ogg",".wav"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase)) continue;
            string stem=Path.GetFileNameWithoutExtension(path).Replace('_',' ').ToLowerInvariant().Replace('ё','е');
            for(int i=0;i<All.Length;i++)
            {
                var s=All[i];
                string id=(i+1).ToString("00");
                bool match=nested && (Path.GetFileName(Path.GetDirectoryName(path))==id || stem.StartsWith(id+" "));
                if(!match && !stem.Contains(s.artist.ToLowerInvariant().Replace('ё','е'))) continue;
                if(!s.tracks.Contains(path,StringComparer.OrdinalIgnoreCase)) s.tracks.Add(path);
            }
        }
    }

    string FindTrack(int index, bool local)
    {
        var music = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Music");
        foreach (var ext in new[]{".mp3",".ogg",".wav"})
        {
            string file = Path.Combine(music,(index+1).ToString("00")+ext);
            if (File.Exists(file)) return file;
        }
        if (!local) return null;
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
        if (!Directory.Exists(folder)) return null;
        string[] candidates = Directory.GetFiles(folder,"*.mp3");
        foreach (string name in new[]{title,alternate})
        {
            if (name.Length==0) continue;
            var found = candidates.FirstOrDefault(path => {
                string stem = Path.GetFileNameWithoutExtension(path);
                return stem.IndexOf(artist,StringComparison.OrdinalIgnoreCase)>=0 &&
                    stem.IndexOf(" - "+name,StringComparison.OrdinalIgnoreCase)>=0;
            });
            if (found!=null) return found;
        }
        return null;
    }
}
