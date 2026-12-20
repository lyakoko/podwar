using UnityEngine;

// Standalone player smoke test. Never award career progress or change saved settings.
public partial class Tour
{
    int checkStep, savedProgress;
    double resumeTime;

    void CheckShow()
    {
        bool ok=false;
        switch(checkStep++)
        {
            case 0:
                savedProgress=PlayerPrefs.GetInt("career");
                AudioListener.volume=0;
                Enter(0,false,false);
                ok=mode==Mode.Walk && !free && !accepted;
                break;
            case 1:
                MainMenu();
                autoPlay=true;
                var last=Show.All[Show.All.Length-1];
                last.selection=last.tracks.Count;
                Enter(Show.All.Length-1,true,true);
                ok=free && usedCheat;
                break;
            case 2:
                if(mode==Mode.Loading && Time.realtimeSinceStartup<30){ checkStep--; ok=true; break; }
                ok=mode==Mode.Concert && Elapsed<0;
                if(ok){ Pause(); resumeTime=start-pausedAt; }
                break;
            case 3:
                if(mode!=Mode.Pause) break;
                Resume();
                ok=mode==Mode.Concert && System.Math.Abs(-Elapsed-resumeTime)<.2;
                break;
            case 4:
                if(Elapsed<3 && Time.realtimeSinceStartup<40){ checkStep--; ok=true; break; }
                ok=music.isPlaying && hits>0;
                if(ok) start=AudioSettings.dspTime-music.clip.length-1;
                break;
            case 5:
                if(mode==Mode.Result && passed && hits==notes.Count && PlayerPrefs.GetInt("career")==savedProgress)
                {
                    Debug.Log("Show check passed, hits="+hits);
                    Application.Quit();
                    return;
                }
                break;
        }
        if(ok) Invoke(nameof(CheckShow),.24f);
        else
        {
            Debug.LogError("Show check failed at "+checkStep+" in "+mode);
            Application.Quit(1);
        }
    }
}
