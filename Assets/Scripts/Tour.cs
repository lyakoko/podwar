using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Networking;

public partial class Tour : MonoBehaviour
{
    public Shader lit, flat, beam, audience, footprint, sign, wallArt;
    enum Mode { Menu, Select, Walk, Talk, Loading, Concert, Pause, Result, Options, Portrait, Venue }
    int venueView;
    int portraitView;
    bool reviewing;
    Mode mode, beforePause;
    Camera eyes;
    AudioSource music;
    Club club;
    List<Note> notes;
    int level, unlocked, combo, bestCombo, hits, judged, offset;
    float yaw, pitch, points, feedbackUntil, beat;
    bool free, accepted, autoPlay, god, usedCheat, passed, local, console;
    string track="", feedback="", command="", log="";
    double start, pausedAt;
    Show Current => Show.All[level];
    float Accuracy => points/Mathf.Max(1,notes.Count);
    float Goal => .5f+level*.025f;
    float Elapsed => (float)(AudioSettings.dspTime-start);
    static readonly KeyCode[] Keys={KeyCode.D,KeyCode.F,KeyCode.J,KeyCode.K};
    static readonly KeyCode[] Arrows={KeyCode.LeftArrow,KeyCode.DownArrow,KeyCode.UpArrow,KeyCode.RightArrow};

    AudioSource pad;
    UnityEngine.Rendering.HighDefinition.Fog mist;
    float kick;
    int countIn;
    void Awake()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=90;
        unlocked=Mathf.Clamp(PlayerPrefs.GetInt("career"),0,Show.All.Length);
        offset=PlayerPrefs.GetInt("offset");
        local=PlayerPrefs.GetInt("local")==1;
        RefreshTracks();
        AudioListener.volume=PlayerPrefs.GetFloat("volume",.72f);
        eyes=new GameObject("Eyes").AddComponent<Camera>();
        eyes.gameObject.AddComponent<AudioListener>();
        Application.runInBackground=true;
        for(int i=0;i<4;i++) SetKey(i,(KeyCode)PlayerPrefs.GetInt("lane"+i,(int)Keys[i]));
        pad=gameObject.AddComponent<AudioSource>();
        var tap=new float[4400];
        for(int i=0;i<tap.Length;i++){
            float t=i/44100f;
            tap[i]=Mathf.Exp(-52*t)*(.52f*Mathf.Sin(920*t+8*(1-Mathf.Exp(-400*t)))+.14f*Mathf.Sin(5800*t));
        }
        pad.clip=AudioClip.Create("Pad",tap.Length,1,44100,false);
        pad.clip.SetData(tap,0);
        var hd=eyes.gameObject.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
        hd.backgroundColorHDR=new Color(.01f,.009f,.018f);
        hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
        var volume=gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal=true;
        hd.volumeLayerMask=~0;
        volume.priority=100;
        volume.profile.Add<VisualEnvironment>().skyType.Override(0);
        volume.profile.Add<MotionBlur>().intensity.Override(0);
        var indirect=volume.profile.Add<IndirectLightingController>();
        indirect.indirectDiffuseLightingMultiplier.Override(0);
        indirect.reflectionLightingMultiplier.Override(0);
        mist=volume.profile.Add<UnityEngine.Rendering.HighDefinition.Fog>();
        mist.enabled.Override(true);
        mist.enableVolumetricFog.Override(true);
        mist.meanFreePath.Override(52);
        mist.baseHeight.Override(5);
        mist.maximumHeight.Override(17);
        mist.depthExtent.Override(48);
        var exposure=volume.profile.Add<Exposure>();
        exposure.mode.Override(ExposureMode.Fixed);
        exposure.fixedExposure.Override(0);
        var bloom=volume.profile.Add<Bloom>();
        bloom.threshold.Override(.68f);
        bloom.intensity.Override(.18f);
        bloom.scatter.Override(.74f);
        volume.profile.Add<Vignette>().intensity.Override(.34f);
        eyes.nearClipPlane=.04f;
        eyes.farClipPlane=85;
        eyes.fieldOfView=74;
        eyes.clearFlags=CameraClearFlags.SolidColor;
        eyes.backgroundColor=new Color(.014f,.018f,.06f);
        music=gameObject.AddComponent<AudioSource>();
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.13f,.13f,.2f);
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.045f,.035f,.09f);
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.026f;
        ChangeVenue(0);
        MainMenu();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkShow")>=0)
        {
            StartCoroutine(ShowFrame());
            Invoke(nameof(CheckShow),.45f);
            return;
        }
        reviewing=Array.IndexOf(Environment.GetCommandLineArgs(),"-portraitReview")>=0;
        if(reviewing) StartCoroutine(Review());
        else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-venueReview")>=0)
        {
            reviewing=true;
            StartCoroutine(ReviewVenue());
        }
    }

    void OpenPortrait(int index=11)
    {
        ChangeVenue(index);
        portraitView=1;
        club.ShowPortrait(true);
        SetMode(Mode.Portrait);
    }

    IEnumerator ReviewVenue()
    {
        OpenPortrait(0);
        for(int i=0;i<5;i++)
        {
            if(i==1) SetMode(Mode.Venue);
            venueView=i-1;
            yield return null;
            yield return new WaitForEndOfFrame();
            SavePortrait("venue-"+i);
        }
        Application.Quit();
    }

    IEnumerator Review()
    {
        OpenPortrait();
        portraitView=0;
        for(int i=0;i<7;i++)
        {
            if(i==1) club.ToggleShades();
            if(i==2){club.ToggleShades(); club.Rotate(-18); portraitView=1;}
            if(i==3){club.ToggleShades(); club.Rotate(98); portraitView=0;}
            if(i==4){club.Rotate(-80); portraitView=1;}
            if(i==5){club.ShowPortrait(false);}
            if(i==6){club.ShowPortrait(true); portraitView=2;}
            yield return null;
            yield return new WaitForEndOfFrame();
            for(int frame=0;frame<10;frame++) yield return new WaitForEndOfFrame();
            SavePortrait("madk1d-"+i);
        }
        Application.Quit();
    }

    void SavePortrait(string name)
    {
        int side=Mathf.Min(Screen.width,Screen.height);
        var image=new Texture2D(side,side,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect((Screen.width-side)/2,(Screen.height-side)/2,side,side),0,0);
        File.WriteAllBytes(Path.Combine(Application.persistentDataPath,name+".png"),image.EncodeToPNG());
        Destroy(image);
    }

    void ChangeVenue(int index)
    {
        if(club!=null && index==level) return;
        club?.Dispose();
        level=index;
        club=new Club(this,index);
    }

    void RefreshTracks()
    {
        Show.Refresh(Path.Combine(Application.persistentDataPath,"playlist.tsv"),local);
    }

    void SetMode(Mode next)
    {
        if(mode==Mode.Venue && next!=Mode.Venue) eyes.fieldOfView=74;
        if(mode==Mode.Portrait && next!=Mode.Portrait)
        {
            club.ShowPortrait(false);
            eyes.fieldOfView=74;
        }
        if(next!=Mode.Concert && next!=Mode.Pause) eyes.fieldOfView=74;
        mist.enabled.Override(next!=Mode.Portrait);
        eyes.GetComponent<HDAdditionalCameraData>().antialiasing=next==Mode.Portrait?
            HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing:
            HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
        mode=next;
        bool locked=mode==Mode.Walk && !console;
        Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!locked && mode!=Mode.Concert;
    }

    void MainMenu()
    {
        EndAudio();
        autoPlay=god=usedCheat=false;
        SetMode(Mode.Menu);
    }

    int guest=-1, pending=-1;
    string notice="";
    void Enter(int index,bool practice,bool instant,bool guestChosen=false)
    {
        EndAudio();
        if(!practice && Show.All[index].Selected==null && !instant && !guestChosen){
            pending=index;
            notice="Для "+Show.All[index].artist+" нет файла. Выбери гостевой трек для этого концерта.";
            SetMode(Mode.Select);
            return;
        }
        if(!guestChosen && !instant) guest=-1;
        ChangeVenue(index);
        free=practice;
        usedCheat=autoPlay || god;
        accepted=instant;
        yaw=pitch=0;
        eyes.transform.SetPositionAndRotation(new Vector3(0,1.68f,instant?club.stage-6:-20),Quaternion.identity);
        SetMode(Mode.Walk);
        if(instant) StartCoroutine(Prepare());
    }

    void EndAudio()
    {
        StopAllCoroutines();
        music.Stop();
        if(music.clip) Destroy(music.clip);
        music.clip=null;
    }

    IEnumerator Prepare()
    {
        SetMode(Mode.Loading);
        yield return null;
        Show source=Current;
        if(source.Selected==null && guest>=0) source=Show.All[guest];
        string path=source.Selected;
        AudioClip clip=null;
        if(path!=null)
        {
            var ext=Path.GetExtension(path).ToLowerInvariant();
            var type=ext==".mp3"?AudioType.MPEG:ext==".ogg"?AudioType.OGGVORBIS:AudioType.WAV;
            using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri.Replace("+","%2B"),type))
            {
                yield return request.SendWebRequest();
                if(request.result!=UnityWebRequest.Result.Success) Debug.LogWarning("Track load: "+request.error);
                if(request.result==UnityWebRequest.Result.Success)
                {
                    clip=DownloadHandlerAudioClip.GetContent(request);
                    if(clip)
                    {
                        try { notes=Beatmap.Create(clip,level,false); }
                        catch(Exception ex){ Debug.LogWarning(ex.Message); Destroy(clip); clip=null; }
                    }
                }
            }
        }
        Debug.Log("Track status "+(path!=null)+" decoded="+(clip!=null));
        if(!clip)
        {
            notice=path==null?"Нет записи. Выбери трек из списка.":"Не удалось разобрать трек. Выбери другую запись.";
            SetMode(Mode.Select);
            yield break;
        }
        track=(source==Current?"":source.artist+" — ")+source.DisplayTitle+"  /  "+(60/Beatmap.Period).ToString("0.#")+" BPM";
        Debug.Log("Concert "+(level+1)+" | "+notes.Count+" notes | "+clip.length+" s");
        Debug.Log("First onset "+notes[0].time);
        music.clip=clip;
        combo=hits=bestCombo=judged=0;
        points=feedbackUntil=0;
        eyes.transform.SetPositionAndRotation(new Vector3(0,1.78f,club.stage-6),Quaternion.Euler(-10,0,0));
        countIn=4;
        start=AudioSettings.dspTime+2.5;
        music.PlayScheduled(start);
        SetMode(Mode.Concert);
    }

    void Pause()
    {
        beforePause=mode;
        if(mode==Mode.Concert)
        {
            pausedAt=AudioSettings.dspTime;
            if(pausedAt<start) music.Stop();
            else music.Pause();
        }
        SetMode(Mode.Pause);
    }

    void Resume()
    {
        if(beforePause==Mode.Concert)
        {
            start+=AudioSettings.dspTime-pausedAt;
            if(start>AudioSettings.dspTime) music.PlayScheduled(start);
            else music.UnPause();
        }
        SetMode(beforePause);
    }

    void Update()
    {
        if(mode==Mode.Options && binding>=0)
        {
            if(Input.GetKeyDown(KeyCode.Escape)) binding=-1;
            for(int i=0;i<=26 && binding>=0;i++){
                var k=i==26?KeyCode.Space:(KeyCode)((int)KeyCode.A+i);
                if(k==KeyCode.R || !Input.GetKeyDown(k)) continue;
                int other=Array.IndexOf(Keys,k);
                if(other>=0) SetKey(other,Keys[binding]);
                SetKey(binding,k);
                binding=-1;
                pad.Play();
            }
            return;
        }
        if(Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.F1))
        {
            console=!console;
            if(console && (mode==Mode.Walk || mode==Mode.Concert)) Pause();
            SetMode(mode);
            return;
        }
        if(console) return;
        if(mode==Mode.Concert && Input.GetKeyDown(KeyCode.R))
        {
            Enter(level,free || usedCheat,true);
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(mode==Mode.Portrait || mode==Mode.Venue) SetMode(Mode.Select);
            else if(mode==Mode.Pause) Resume();
            else if(mode==Mode.Walk || mode==Mode.Concert) Pause();
            else if(mode==Mode.Talk) SetMode(Mode.Walk);
            else if(mode!=Mode.Menu) MainMenu();
            else Application.Quit();
            return;
        }
        if(mode==Mode.Venue)
        {
            float z=club.stage;
            eyes.fieldOfView=venueView==2?44:65;
            switch(venueView)
            {
                case 0:
                    eyes.transform.position=new Vector3(0,1.71f,z-6);
                    eyes.transform.LookAt(new Vector3(0,2.7f,z));
                    break;
                case 1:
                    eyes.transform.position=new Vector3(-.15f,2.56f,z-.55f);
                    eyes.transform.LookAt(new Vector3(.35f,1.53f,z-4.1f));
                    break;
                case 2:
                    eyes.transform.position=new Vector3(0,1.65f,z-.55f);
                    eyes.transform.LookAt(new Vector3(-1.68f,1.47f,z-1.6f));
                    break;
                default:
                    eyes.transform.position=new Vector3(3.2f,3.8f,z-9);
                    eyes.transform.LookAt(new Vector3(0,1.7f,z));
                    break;
            }
        }
        else if(mode==Mode.Portrait)
        {
            eyes.fieldOfView=36;
            float height=portraitView==0?2.71f:portraitView==1?2.28f:1.99f;
            float distance=portraitView==0?.58f:portraitView==1?1.75f:2.85f;
            eyes.transform.SetPositionAndRotation(new Vector3(0,height,club.stage-distance),Quaternion.identity);
            if(Input.GetMouseButton(0)) club.Rotate(Input.GetAxisRaw("Mouse X")*3);
        }
        else if(mode==Mode.Walk) Walk();
        else if(mode==Mode.Concert) Play();
        else if(mode==Mode.Menu || mode==Mode.Select || mode==Mode.Options)
        {
            float x=-3+Mathf.Sin(Time.time*.28f)*1.6f;
            eyes.transform.position=new Vector3(x,2.42f,club.stage-10);
            eyes.transform.LookAt(new Vector3(-3.75f,3.55f,club.stage+2));
        }
        if(mode!=Mode.Pause)
        {
            beat=mode==Mode.Concert?(Elapsed-Beatmap.Phase)/Beatmap.Period:Time.time*1.6f;
            club.Animate(beat,mode==Mode.Concert?Mathf.Clamp01(combo/18f):.1f,music);
        }
    }

    bool AtGate => Mathf.Abs(eyes.transform.position.x)<2.1f && eyes.transform.position.z>Club.Gate-3;
    bool AtStage => eyes.transform.position.z>club.stage-7;
    void Walk()
    {
        yaw+=Input.GetAxisRaw("Mouse X")*2;
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-78,78);
        eyes.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        Vector3 input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        var old=eyes.transform.position;
        var pos=old+Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(input,1)*
            (Input.GetKey(KeyCode.LeftShift)?6:3.6f)*Time.deltaTime;
        pos.x=Mathf.Clamp(pos.x,1-club.width,club.width-1);
        pos.z=Mathf.Clamp(pos.z,-22,club.stage-1);
        if(!accepted) pos.z=Mathf.Min(pos.z,Club.Gate-1);
        if(Mathf.Abs(pos.z-Club.Gate)<.9f && Mathf.Abs(pos.x)>1.55f)
        {
            if(Mathf.Abs(old.z-Club.Gate)<.9f) pos.x=old.x;
            else pos.z=old.z;
        }
        if(Mathf.Abs(pos.z+16)<.4f && Mathf.Abs(pos.x)>2.35f) pos=old;
        eyes.transform.position=pos;
        if(!Input.GetKeyDown(KeyCode.E)) return;
        if(!accepted && AtGate) SetMode(Mode.Talk);
        else if(accepted && AtStage) StartCoroutine(Prepare());
    }

    void Play()
    {
        if(Elapsed<0 && Mathf.CeilToInt(-Elapsed)<countIn){
            countIn=Mathf.CeilToInt(-Elapsed);
            pad.PlayOneShot(pad.clip,.64f);
        }
        kick=Mathf.MoveTowards(kick,0,Time.deltaTime*5);
        eyes.fieldOfView=56-kick*1.35f;
        eyes.transform.position=new Vector3(.38f*Mathf.Sin(beat*.27f),1.86f+.04f*kick,club.stage-5.65f);
        eyes.transform.LookAt(new Vector3(0,1.24f,club.stage));
        float t=Elapsed-offset*.001f;
        for(int i=0;i<notes.Count;i++)
        {
            var note=notes[i];
            if(note.time>t) break;
            if(note.judged) continue;
            if(autoPlay) Judge(note,0);
            else if(t-note.time>.16f) Judge(note,1);
        }
        for(int lane=0;lane<4;lane++)
        {
            if(!Input.GetKeyDown(Keys[lane]) && !Input.GetKeyDown(Arrows[lane])) continue;
            Note target=null;
            float closest=.161f;
            foreach(var note in notes)
            {
                if(note.time>t+.16f) break;
                float delta=Mathf.Abs(t-note.time);
                if(!note.judged && note.lane==lane && delta<closest)
                {
                    target=note;
                    closest=delta;
                }
            }
            if(target!=null) Judge(target,closest);
            else if(!autoPlay && t>0) combo=0;
        }
        if(Elapsed>music.clip.length+.5f) Finish(false);
    }

    void Judge(Note note,float delta)
    {
        note.judged=true;
        judged++;
        float value=delta<=.04f?1:delta<=.08f?.85f:delta<=.12f?.65f:delta<=.16f?.35f:0;
        points+=value;
        if(value>0){ flash[note.lane]=Time.time+.2f; kick=1; pad.PlayOneShot(pad.clip,.48f); hits++; combo++; }
        else combo=0;
        bestCombo=Mathf.Max(combo,bestCombo);
        feedback=value==1?"PERFECT":value>.8f?"GREAT":value>.5f?"GOOD":value>0?"BAD":"MISS";
        feedbackUntil=Time.time+.32f;
    }

    void Finish(bool skip)
    {
        music.Stop();
        passed=skip || god || Accuracy>=Goal;
        if(!free && !usedCheat && !skip && passed)
        {
            unlocked=Mathf.Max(unlocked,level+1);
            PlayerPrefs.SetInt("career",unlocked);
            PlayerPrefs.Save();
        }
        SetMode(Mode.Result);
    }
}
