using UnityEngine;

// Standalone player smoke test. Never award career progress or change saved settings.
public partial class Tour
{
    int checkStep, savedProgress;
    double resumeTime;

    System.Collections.IEnumerator ShowFrame()
    {
        yield return new WaitForEndOfFrame();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,mode==Mode.Menu?"title-check.png":"concert-check.png"),image.EncodeToPNG());
        Destroy(image);
    }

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
                if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-localCheck")) last.selection=last.tracks.Count;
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
                if(Elapsed<Mathf.Max(3,notes[0].time+.6f) && Elapsed<music.clip.length-.5f){ checkStep--; ok=true; break; }
                StartCoroutine(ShowFrame());
                Debug.Log("Audio playing="+music.isPlaying+" samples="+music.timeSamples+" first="+notes[0].time+" hits="+hits);
                ok=music.isPlaying && hits>0;
                break;
            case 5:
                start=AudioSettings.dspTime-music.clip.length-1;
                ok=true;
                break;
            case 6:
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
