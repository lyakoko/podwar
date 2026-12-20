using System;
using UnityEngine;

public partial class Tour
{
    static readonly Color Lime=new Color(1,.94f,.87f);
    static readonly Color Ink=new Color(.018f,.015f,.017f,.94f);
    static readonly Color Smoke=new Color(.105f,.09f,.09f,.85f);
    static readonly Color Rose=new Color(1,.22f,.43f);
    static readonly Color Silver=new Color(.79f,.79f,.85f);
    static readonly string[] Names={"D","F","J","K"};
    Texture2D poster;
    GUIStyle textStyle;
    float screen;
    bool focusCommand;

    void Fill(float x,float y,float w,float h,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Label(float x,float y,float w,float h,string text,int size,Color color,bool center=false)
    {
        textStyle.fontSize=size;
        textStyle.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        textStyle.normal.textColor=color;
        GUI.Label(new Rect(x,y,w,h),text,textStyle);
    }

    bool Button(float x,float y,float w,string text,bool hot=false)
    {
        Rect r=new Rect(x,y,w,50);
        bool active=hot || r.Contains(Event.current.mousePosition);
        bool home=mode==Mode.Menu;
        bool hover=r.Contains(Event.current.mousePosition);
        Fill(x,y,w,50,hover?Lime:hot?new Color(.84f,.045f,.035f):home?Color.clear:Smoke);
        if(home && !active) Fill(x,y+49,w,1,new Color(1,1,1,.25f));
        Label(x+16,y,w-30,50,home?text.ToUpperInvariant():text,home?21:18,hover?Color.black:Color.white);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void OnGUI()
    {
        if(reviewing) return;
        if(textStyle==null) textStyle=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,richText=false};
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        screen=Screen.width/scale;
        float middle=screen*.5f;
        if(mode==Mode.Menu || mode==Mode.Select || mode==Mode.Options)
        {
            if(!poster) poster=Resources.Load<Texture2D>("Poster");
            GUI.DrawTexture(new Rect(0,0,screen,Screen.height/scale),poster,ScaleMode.ScaleAndCrop);
            if(mode!=Mode.Menu) Fill(0,0,screen,Screen.height/scale,new Color(0,0,0,.54f));
        }
        GUI.enabled=!console;
        if(mode==Mode.Menu)
        {

            Label(48,72,400,32,"МОСКВА   /   КОНЦЕРТНЫЙ ТУР",17,Lime);
            textStyle.fontStyle=FontStyle.BoldAndItalic;
            Label(39,92,565,131,"ПОДШАР",103,Color.white);
            textStyle.fontStyle=FontStyle.Bold;
            Label(48,218,410,40,"ПРОЙДЕНО   "+unlocked+"  /  "+Show.All.Length,17,Silver);
            Fill(48,268,395,4,Smoke);
            Fill(48,268,395*unlocked/Show.All.Length,4,Color.red);
            if(Button(48,321,395,unlocked==0?"Начать карьеру":unlocked==12?"Повторить финал":"Продолжить карьеру",true))
                Enter(Math.Min(unlocked,11),false,false);
            if(Button(48,379,395,"Свободная игра")) SetMode(Mode.Select);
            if(Button(48,437,395,"Звук и управление")) SetMode(Mode.Options);
            if(Button(48,495,395,"Выйти")) Application.Quit();
            Label(48,635,410,44,"F1   /   КОНСОЛЬ ТЕСТИРОВАНИЯ",15,Silver);
        }
        else if(mode==Mode.Options)
        {
            Controls();
            Fill(48,90,620,520,Ink);
            Label(75,115,510,60,"ЗВУК",44,Lime);
            Label(75,205,460,30,"Громкость",20,Color.white);
            AudioListener.volume=GUI.HorizontalSlider(new Rect(75,250,530,24),AudioListener.volume,0,1);
            Label(75,285,510,30,"Смещение нот   "+offset+" мс",20,Color.white);
            offset=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(75,330,530,24),offset,-250,250));
            if(Button(75,375,535,"Искать треки в Загрузках   /   "+(local?"ДА":"НЕТ"))) local=!local;
            Label(75,432,560,40,"Треки по артистам   /   Music/01 … Music/12",17,Silver);
            if(Button(310,500,295,"Обновить треки")){RefreshTracks(); notice="";SetMode(Mode.Select);}
            if(Button(75,500,220,"Сохранить",true))
            {
                binding=-1;
                for(int i=0;i<4;i++) PlayerPrefs.SetInt("lane"+i,(int)Keys[i]);
                PlayerPrefs.SetFloat("volume",AudioListener.volume);
                PlayerPrefs.SetInt("offset",offset);
                PlayerPrefs.SetInt("local",local?1:0);
                PlayerPrefs.Save();
                RefreshTracks();
                MainMenu();
            }
        }
        else if(mode==Mode.Select)
        {
            Fill(middle-570,48,1140,622,Ink);
            Label(middle-530,75,900,60,pending>=0?"ГОСТЕВОЙ ТРЕК":"СВОБОДНАЯ ИГРА",46,Lime);
            Label(middle-530,136,1040,32,notice==""?"Выбери артиста. Справа переключаются записи.":notice,17,Color.white);
            for(int i=0;i<Show.All.Length;i++)
            {
                var s=Show.All[i];
                float x=middle-530+(i/6)*540;
                float y=193+i%6*62;
                Rect row=new Rect(x,y,428,54);
                bool hover=row.Contains(Event.current.mousePosition);
                Fill(x,y,428,54,hover?Lime:Smoke);
                Fill(x,y,3,54,s.Accent(0));
                Label(x+14,y+1,407,28,(i+1).ToString("00")+"    "+s.artist,18,hover?Color.black:Color.white);
                Label(x+14,y+26,405,24,s.DisplayTitle+"    /    "+s.venue,14,hover?Color.black:s.Selected==null?Silver:Lime);
                if(s.tracks.Count>1 && Button(x+434,y,86,(s.selection+1)+"/"+s.tracks.Count+" ›"))
                    s.selection=(s.selection+1)%s.tracks.Count;
                if(GUI.Button(row,GUIContent.none,GUIStyle.none))
                {
                    if(s.Selected==null){notice="Добавь запись в Music/"+(i+1).ToString("00")+" и обнови список в настройках.";break;}
                    notice="";
                    if(pending>=0){
                        guest=i;
                        int target=pending;
                        pending=-1;
                        Enter(target,false,false,true);
                    } else Enter(i,true,true);
                    break;
                }
            }
            if(Button(middle-530,590,210,"Назад")){ pending=guest=-1;notice="";MainMenu(); }
            if(mode==Mode.Select && Button(middle-300,590,192,"Посмотреть зал"))
            {
                ChangeVenue(0);
                venueView=0;
                SetMode(Mode.Venue);
            }
            if(mode==Mode.Select && Button(middle-94,590,272,"Рассмотреть ведущего")) OpenPortrait(0);
            if(mode==Mode.Select && Button(middle+192,590,328,"Рассмотреть madk1d",true))
            {
                OpenPortrait();
            }
        }
        else if(mode==Mode.Venue)
        {
            if(Button(38,624,208,"К списку песен")) SetMode(Mode.Select);
            if(Button(screen-284,624,246,"Сменить ракурс   "+(venueView+1)+"/4",true))
                venueView=(venueView+1)%4;
        }
        else if(mode==Mode.Portrait)
        {
            Fill(28,26,316,132,Ink);
            Label(48,39,280,52,level==11?"madk1d":"Ведущий",36,Lime);
            Label(48,94,280,48,"Зажми левую кнопку мыши\nи тяни для поворота",16,Silver);
            if(level==11 && Button(48,488,248,club.Shades?"Снять очки":"Надеть очки")) club.ToggleShades();
            string nextView=portraitView==0?"Показать одежду":portraitView==1?"В полный рост":"Крупный план";
            if(Button(48,548,248,nextView)) portraitView=(portraitView+1)%3;
            if(Button(48,608,248,"К списку песен",true)) SetMode(Mode.Select);
        }
        else if(mode==Mode.Walk)
        {
            Fill(30,26,450,98,Ink);
            Label(48,35,420,38,Current.venue+"    /    "+Current.artist,22,Lime);
            Label(48,76,410,36,accepted?"Пройди к сцене через танцпол":"Получи пропуск у входа",18,Color.white);
            Fill(middle-2,358,5,5,Color.white);
            if((!accepted && AtGate) || (accepted && AtStage))
            {
                Fill(middle-171,532,342,54,Lime);
                Label(middle-171,532,342,54,accepted?"E    НАЧАТЬ ВЫСТУПЛЕНИЕ":"E    ПОГОВОРИТЬ НА ВХОДЕ",18,Color.black,true);
            }
            Label(36,650,1100,45,"WASD   идти       SHIFT   бег       МЫШЬ   обзор       E   действие       ESC   пауза",17,Color.white);
        }
        else if(mode==Mode.Talk)
        {
            Fill(middle-440,410,880,257,Ink);
            Label(middle-410,434,760,41,"ОРГАНИЗАТОР   /   "+Current.venue,22,Lime);
            Label(middle-410,480,810,68,"Ты в списке. Сегодня играет "+Current.artist+". Проходи ближе к сцене.\nЧтобы попасть на следующий концерт, набери "+Goal.ToString("P0")+" точности.",20,Color.white);
            if(Button(middle-410,574,315,"Забрать пропуск",true)){ accepted=true; SetMode(Mode.Walk); }
            if(Button(middle-80,574,220,"Позже")) SetMode(Mode.Walk);
        }
        else if(mode==Mode.Concert) RhythmUI(middle);
        else if(mode==Mode.Loading) Label(0,310,screen,100,"ГОТОВИМ ЗВУК…",35,Lime,true);
        else if(mode==Mode.Pause)
        {
            Fill(middle-220,165,440,388,Ink);
            Label(middle-185,190,360,70,"ПАУЗА",46,Lime);
            if(Button(middle-185,280,370,"Продолжить",true)) Resume();
            if(Button(middle-185,340,370,"Начать заново")) Enter(level,free,beforePause==Mode.Concert);
            if(Button(middle-185,400,370,"Главное меню")) MainMenu();
            if(free && Button(middle-185,460,370,"К списку песен")) {EndAudio(); SetMode(Mode.Select);}
        }
        else if(mode==Mode.Result)
        {
            Fill(middle-360,110,720,510,Ink);
            string title=passed?(level==11?"ТУР ЗАВЕРШЁН":"ЗАЛ ТВОЙ!"):"ЕЩЁ ОДИН ДУБЛЬ";
            Label(middle-324,142,660,75,title,46,passed?Lime:Rose);
            Label(middle-324,223,650,38,Current.artist+"   /   "+track,20,Color.white);
            Label(middle-324,275,640,45,"Точность "+Accuracy.ToString("P1")+"    Попадания "+hits+"/"+notes.Count+"    Серия "+bestCombo,21,Lime);
            Label(middle-324,335,640,38,free||usedCheat?"Тестовая сессия":("Цель "+Goal.ToString("P0")+"    /    Пройдено "+unlocked+" из 12"),18,Color.white);
            if(passed && level<11 && Button(middle-324,397,385,"Дальше    /    "+Show.All[level+1].artist,true))
                Enter(level+1,free||usedCheat,false);
            if(Button(middle-324,458,385,"Повторить")) Enter(level,free||usedCheat,true);
            if(Button(middle-324,519,385,free?"К списку песен":"Главное меню"))
            {
                if(free){EndAudio(); SetMode(Mode.Select);}
                else MainMenu();
            }
        }
        GUI.enabled=true;
        if(console) ConsoleUI();
        else focusCommand=true;
    }

    int binding=-1;
    readonly float[] flash=new float[4];
    readonly Color[] neon={new Color(1,.32f,.22f),new Color(1,.74f,.57f),new Color(.85f,.95f,1),new Color(.44f,.74f,1)};
    void Controls()
    {
        Fill(690,90,540,520,Ink);
        Label(720,115,480,60,"УПРАВЛЕНИЕ",38,Lime);
        Label(720,175,490,40,"Стрелки работают всегда. Выбери вторую клавишу.",16,Silver);
        for(int i=0;i<4;i++)
        {
            Arrow(755,248+i*61,i,neon[i],1);
            if(Button(800,223+i*61,395,binding==i?"Буква кроме R или пробел • Esc отмена":Names[i],binding==i)) binding=i;
        }
        if(Button(725,500,310,"Сбросить на D F J K"))
        {
            binding=-1;
            for(int i=0;i<4;i++) SetKey(i,(KeyCode)("dfjk"[i]));
        }
    }

    void SetKey(int i,KeyCode k)
    {
        Keys[i]=k;
        Names[i]=k==KeyCode.Space?"Space":k.ToString();
    }

    readonly Texture2D[] icons=new Texture2D[4];
    void Arrow(float x,float y,int lane,Color c,float size)
    {
        if(!icons[lane])
        {
            var icon=new Texture2D(72,72,TextureFormat.RGBA32,false);
            for(int j=0;j<72;j++)
            for(int i=0;i<72;i++)
            {
                float u=i-35.5f,v=j-35.5f;
                float h=lane==0?-u:lane==1?-v:lane==2?v:u;
                float w=Mathf.Abs(lane==0||lane==3?v:u);
                bool shape=(w<8 && h>=-30 && h<18) || (w<32 && h<=34-w && h>=14-w);
                icon.SetPixel(i,j,shape?Color.white:Color.clear);
            }
            icon.Apply(false,true);
            icons[lane]=icon;
        }
        GUI.color=c;
        GUI.DrawTexture(new Rect(x-18*size,y-18*size,36*size,36*size),icons[lane]);
        GUI.color=Color.white;
    }

    void RhythmUI(float m)
    {
        float t=Elapsed-offset*.001f;
        float speed=216+level*9;
        float left=m-116;
        Fill(left,283,232,396,new Color(.012f,.01f,.009f,.84f));
        Fill(left,283,232,3,Smoke);
        Fill(left,283,232*Mathf.Clamp01(Elapsed/music.clip.length),3,Current.Accent(0));
        Label(left,289,232,34,Elapsed<0?"СТАРТ   "+Mathf.CeilToInt(-Elapsed):"×"+combo+"     "+(points/Mathf.Max(1,judged)).ToString("P0")+(autoPlay?"   AUTO":""),19,Color.white,true);
        Fill(left,323,232,1,Smoke);
        for(int i=0;i<4;i++)
        {
            float x=left+29+i*58;
            bool down=Input.GetKey(Keys[i])||Input.GetKey(Arrows[i]);
            float glow=Mathf.Clamp01((flash[i]-Time.time)*5);
            Color c=neon[i];
            Fill(x-28,325,56,303,new Color(c.r,c.g,c.b,.055f+glow*.23f));
            Fill(x-27,572,54,54,down?Color.white:Color.Lerp(Smoke,c,glow));
            Arrow(x,599,i,down||glow>.5f?Color.black:c,1);
            Label(x-29,628,58,32,Names[i],Names[i].Length>1?13:18,Color.white,true);
            if(glow>0) for(int j=0;j<7;j++){
                float a=j*2.4f, r=29+32*(1-glow);
                Fill(x+r*Mathf.Cos(a),599+r*Mathf.Sin(a),4*glow,4*glow,c);
            }
        }
        foreach(var n in notes)
        {
            if(n.judged) continue;
            float y=599-(n.time-t)*speed;
            if(y<339) break;
            float x=left+29+n.lane*58;
            var c=neon[n.lane];
            Fill(x-24,y-17,48,34,c);
            Arrow(x,y,n.lane,Ink,.8f);
        }
        Label(left,655,232,22,"R  заново   /   ESC  пауза",12,Silver,true);
        if(Elapsed>=0 && judged==0 && notes[0].time-t>1)
            Label(left,409,232,50,"ВСТУПЛЕНИЕ  "+Mathf.CeilToInt(notes[0].time-t),17,Silver,true);
        if(Time.time<feedbackUntil) Label(m+124,570,180,55,feedback,23,feedback=="MISS"?Rose:Lime);
        Fill(16,14,428,73,new Color(.009f,.009f,.014f,.83f));
        Fill(16,14,3,73,Current.Accent(0));
        Label(28,20,412,34,Current.artist.ToUpperInvariant()+"   /   "+Current.venue,20,Color.white);
        Label(28,53,412,28,track,16,Color.white);
        Fill(left,680,232,30,Ink);
        Label(m-115,680,230,30,"ЦЕЛЬ "+Goal.ToString("P0")+"    •    "+Mathf.CeilToInt(music.clip.length-Mathf.Max(0,Elapsed))+" с",15,Color.white,true);
    }

    void ConsoleUI()
    {
        Fill(0,0,screen,191,Ink);
        Label(28,10,screen-56,38,"play 1–12    /    tp 1–12    /    unlock all    /    win    /    god    /    autoplay    /    menu",18,Lime);
        Label(28,52,screen-56,34,log,17,Color.white);
        Event e=Event.current;
        if(e.type==EventType.KeyDown && (e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter))
        {
            e.Use();
            string cmd=command.Trim().ToLowerInvariant();
            command="";
            console=false;
            Execute(cmd);
            return;
        }
        GUI.SetNextControlName("input");
        command=GUI.TextField(new Rect(28,106,screen-56,46),command,100);
        if(focusCommand){GUI.FocusControl("input"); focusCommand=false;}
    }

    void Execute(string cmd)
    {
        var words=cmd.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        if(cmd=="unlock all" || cmd=="unlock"){EndAudio(); SetMode(Mode.Select); return;}
        if(cmd=="menu"){MainMenu(); return;}
        if(words.Length==2 && (words[0]=="play" || words[0]=="tp") &&
            int.TryParse(words[1],out var number) && number>=1 && number<=12)
        {
            Enter(number-1,true,words[0]=="play");
            return;
        }
        if(cmd=="win" && mode==Mode.Pause && beforePause==Mode.Concert)
        {
            usedCheat=true;
            Finish(true);
            return;
        }
        if(cmd=="autoplay" || cmd=="god")
        {
            if(cmd=="autoplay") autoPlay=!autoPlay;
            else god=!god;
            usedCheat=true;
            log="autoplay "+autoPlay+"   /   god "+god;
            if(mode==Mode.Pause) Resume();
            return;
        }
        log=cmd=="help"?"F1 закрывает консоль. Введите play 1 для тестового запуска.":"Команда недоступна. Введите help";
        console=true;
        focusCommand=true;
    }
}
