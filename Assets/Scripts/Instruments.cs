using static System.MathF;

namespace Tideglass
{
    public interface IOverlay
    {
        void Box(float x, float y, float w, float h, float radius, string color);
        void Label(string text, float x, float y, float size, string color, int align);
        void Crest(float x, float y, float size);
    }

    public sealed partial class Sanctuary
    {
        const string Ink = "071d34", Mint = "59f8d9", Gold = "ffbd47", White = "fffaf0", Dim = "b9d9df";
        const string Glass = "061c32ed";
        static readonly string[] Gear = {"Pressure tank", "Jet intake", "Puffer drone", "Tidal pulse"};
        public bool TouchEnabled { get; set; }
        public bool Muted { get; set; }
        int steering=-1, aiming=-1;
        float originX, originY, stickX, stickY, lookX, lookY;
        bool touchPulse;

        // Both players use the same virtual controls in overlay coordinates.
        public void Touch(int finger, bool start, bool end, float px, float py,
            float dx, float dy, float width, float height)
        {
            if (end)
            {
                if (finger==steering) { steering=-1; stickX=stickY=0; }
                if (finger==aiming) aiming=-1;
                return;
            }
            if (Mode!=ScreenMode.Dive) return;
            if (start)
            {
                if (px>width-130 && py<120) { Pause(); return; }
                if (px>width-260 && py>height-148) { touchPulse=true; return; }
                if (px>width-220 && py>height-221) { Dash(); return; }
                if (px<350 && py>height-145) { Dock(); return; }
                if (px<width*.44f && steering<0)
                {
                    steering=finger;
                    originX=px;
                    originY=py;
                }
                else if (aiming<0) aiming=finger;
                return;
            }
            if (finger==steering)
            {
                float sx=px-originX, sy=originY-py;
                float distance=Max(70,Sqrt(sx*sx+sy*sy));
                stickX=sx/distance;
                stickY=sy/distance;
            }
            if (finger==aiming) { lookX+=dx*.18f; lookY+=dy*.18f; }
        }

        void ReleaseTouches()
        {
            steering=aiming=-1;
            stickX=stickY=lookX=lookY=0;
            touchPulse=false;
        }

        void Feedback(IOverlay ui, float cx, float cy)
        {
            if (briefing>0 && garden+dive>0)
            {
                ui.Box(cx-191,112,382,38,14,Glass);
                ui.Label(Conditions[Tide],cx,131,19,Gold,0);
            }
            if (jetTime>0)
            {
                for (int i=0;i<26;i++)
                {
                    float a=i*2.4f;
                    float r=(.45f+.075f*(i%5)+.3f-jetTime);
                    ui.Box(cx+cx*r*Cos(a),cy+cy*r*Sin(a),5,5,3,"b6fff7ae");
                }
            }
            if (burstWave>0)
            {
                float radius=24+420*(.5f-burstWave);
                for (int i=0; i<32; i++)
                {
                    float a=i*PI/16+burstWave;
                    float size=3+burstWave*12;
                    ui.Box(cx+radius*Cos(a)-size/2,cy+radius*Sin(a)-size/2,size,size,size/2,Mint);
                }
            }
            if (rewardTime>0)
            {
                float top=cy-35+rewardTime*60;
                ui.Box(cx+30,top-16,116,32,12,Glass);
                ui.Label("+"+earned+" CR",cx+88,top,17,Gold,0);
            }
            if (surge>0 || chain>0)
            {
                float top=cy-104;
                ui.Box(cx-109,top,218,55,15,Glass);
                ui.Label(surge>0 ? "SURGE   /   2x value" : "Surge   "+chain+" / "+ChainGoal,cx,top+20,19,surge>0 ? Gold : Mint,0);
                float progress=surge>0 ? Min(1,surge/SurgeDuration) : chain/(float)ChainGoal;
                ui.Box(cx-89,top+38,178,6,3,"244560");
                ui.Box(cx-89,top+38,178*progress,6,3,surge>0 ? Gold : Mint);
            }
        }

        void Chart(IOverlay ui,float cx,float cy)
        {
            ui.Box(cx-180,cy-245,360,490,30,Glass);
            ui.Label("Expedition",cx-148,cy-198,28,White,-1);
            ui.Label(medals+" / 27 gold",cx+146,cy-198,17,Gold,1);
            for (int i=0;i<Gardens.Length;i++)
            {
                float y=cy-142+i*37;
                bool current=i==garden;
                if (current) ui.Box(cx-162,y-17,324,34,10,"19516a");
                ui.Label(Gardens[i],cx-147,y,19,current ? Mint : i<garden ? White : Dim,-1);
                for (int j=0;j<Dives[i];j++)
                {
                    bool cleared=i<garden || current && j<dive;
                    string color=cleared ? Mint : current && j==dive ? Gold : "376179";
                    ui.Box(cx+40+j*15,y-5,11,11,5,color);
                }
                if ((relics & 1<<i)!=0) ui.Crest(cx+120,y-13,26);
            }
            ui.Label(HasRelic ? "Relic recovered   ·   Pulse +"+RelicCount : "Pulse near a chest to collect a relic",cx,cy+201,17,Gold,0);
        }

        void Compass(IOverlay ui,float cx)
        {
            if (TrialComplete && nestPearls==0 && remaining>12 && target>=0 && noticeTime==0) return;
            ui.Box(cx-154,24,308,66,17,Glass);
            if (noticeTime>0)
            {
                ui.Label(notice,cx,56,21,Gold,0);
                return;
            }
            if (TrialComplete && remaining==0)
            {
                ui.Label("Route cleared",cx,56,21,Mint,0);
                return;
            }
            float dx,dz;
            string heading;
            if (!TrialComplete)
            {
                dx=gateX[gate]-x;
                dz=gateZ[gate]-z;
                heading="Swim through gate "+(gate+1)+" / 3";
                if (trialTime>0) heading="Gate "+(gate+1)+" / 3    ·    "+Ceiling(trialTime)+" s left for gold";
            }
            else if (nestPearls>0)
            {
                dx=nestX-x;
                dz=nestZ-z;
                heading="Free turtle   ·   "+nestPearls+" left in ring";
            }
            else
            {
                var next=drops[Nearest(x,z)];
                dx=next.x-x;
                dz=next.z-z;
                heading=remaining+" pearls left";
            }
            float delta=Atan2(dx,dz)/Rad-yaw;
            delta=(delta+900)%360-180;
            float distance=Sqrt(dx*dx+dz*dz);
            string hint=delta>0 ? "Turn right" : "Turn left";
            if (Abs(delta)<19) hint=TrialComplete && distance<3 ? "Look down" : "Swim ahead";
            if (TrialComplete && target>=0 && nestPearls==0) hint="In reach";
            if (TrialComplete && nestPearls>0 && distance<3) hint="Pull pearls from the ring";
            ui.Label(heading,cx,43,18,White,0);
            ui.Label(hint+"   ·   "+Ceiling(distance)+" m",cx,67,18,Mint,0);
            ui.Box(cx+delta*.72f-5,85,10,10,5,Gold);
        }
        string UpgradeText(int i)
        {
            bool maxed = Cost(i)<0;
            int level = tier[i];
            int next = maxed ? level : level+1;
            string Change(float before, float after) => maxed ? before.ToString() : before+" to "+after;
            switch (i)
            {
                case 0: return Change(Tanks[level],Tanks[next])+" pearls per tank";
                case 1: return Change(Rates[level],Rates[next])+" pulls per second";
                case 2: return Change(level,next)+" auto-banked every 4 s";
                default: return Change(Burst[level]+RelicCount,Burst[next]+RelicCount)+" pearls per burst";
            }
        }

        public void Paint(IOverlay ui, float width, float height, float mx, float my, bool click)
        {
            float cx=width/2, cy=height/2;

            bool Button(string name, float left, float top, float w, float h, bool active=true)
            {
                bool hover = active && mx>=left && mx<left+w && my>=top && my<top+h;
                ui.Box(left,top+4,w,h,12,active ? "9c5323" : Ink);
                ui.Box(left,top,w,h,12,active ? (hover ? "ffde87" : Gold) : "254961");
                ui.Label(name,left+w/2,top+h/2,21,active ? Ink : Dim,0);
                return hover && click;
            }

            if (Mode==ScreenMode.Dive)
            {
                Feedback(ui,cx,cy);
                ui.Box(24,24,310,88,18,Glass);
                ui.Crest(35,35,66);
                ui.Label(Gardens[garden],111,51,23,White,-1);
                ui.Label("DIVE "+(dive+1)+"/"+Dives[garden]+"    "+(drops.Length-remaining-cargo)+" / "+drops.Length+" BANKED",111,77,15,Mint,-1);
                ui.Box(111,91,194,6,3,"244560");
                float progress=(drops.Length-remaining-cargo)/(float)drops.Length;
                if (progress>0) ui.Box(111,91,194*progress,6,3,Mint);
                float wallet=width-(TouchEnabled ? 292 : 199);
                ui.Box(wallet,24,175,57,16,Glass);
                ui.Label(credits+"  CR",wallet+88,52,25,Gold,0);
                if (TouchEnabled)
                {
                    ui.Box(width-100,24,76,72,18,Glass);
                    ui.Box(width-76,45,10,30,3,White);
                    ui.Box(width-58,45,10,30,3,White);
                    float sx=steering>=0 ? originX : 143;
                    float sy=steering>=0 ? originY : height-249;
                    ui.Box(sx-77,sy-77,154,154,77,"071d3488");
                    ui.Box(sx-34+stickX*46,sy-34-stickY*46,68,68,34,"59f8d9bb");
                }
                ui.Box(cx-13,cy-13,26,26,13,Ink);
                ui.Box(cx-11,cy-11,22,22,11,target>=0 ? Mint : White);
                ui.Box(cx-7,cy-7,14,14,7,"153446");
                ui.Box(cx-2,cy-2,4,4,2,White);
                if (NearChest)
                {
                    ui.Box(cx-183,cy+39,366,48,16,Gold);
                    ui.Label(TouchEnabled ? "Pulse to unlock relic" : "SPACE    Unlock relic",cx,cy+63,22,Ink,0);
                }
                else if (cargo==Capacity || remaining==0 && cargo>0)
                {
                    ui.Box(cx-183,cy+39,366,48,16,Gold);
                    ui.Label((remaining==0 ? "Last haul!" : "Tank full!")+(TouchEnabled ? "   Tap tank to bank" : "   E   Bank pearls"),cx,cy+63,22,Ink,0);
                }
                else if (remaining==drops.Length && gate==0)
                {
                    ui.Box(cx-155,cy+38,310,42,15,Glass);
                    ui.Label(TouchEnabled ? "Hold right side to aim & pull" : "Hold left mouse to pull pearls",cx,cy+59,19,White,0);
                }
                ui.Box(24,height-124,315,98,18,Glass);
                ui.Label("TANK   "+cargo+" / "+Capacity,44,height-98,21,White,-1);
                ui.Label("+"+stored+" CR",319,height-98,19,Gold,1);
                ui.Box(44,height-78,275,10,5,"224661");
                if (cargo>0) ui.Box(44,height-78,275f*cargo/Capacity,10,5,cargo==Capacity ? Gold : Mint);
                ui.Label(TouchEnabled ? "Tap to bank & upgrade" : "E    Bank & upgrade",44,height-49,18,Mint,-1);
                float h=TouchEnabled ? 100 : 58;
                ui.Box(width-257,height-26-h,233,h,17,Glass);
                ui.Label(NearChest ? "Open chest" : cooldown>0 ? "Pulse    "+Ceiling(cooldown)+" s" : TouchEnabled ? "Tidal pulse" : "SPACE    Tidal pulse",width-141,height-26-h/2,22,cooldown>0 && !NearChest ? Dim : Mint,0);
                if (tier[2]>0)
                {
                    ui.Box(wallet,88,175,38,13,Glass);
                    ui.Label("Drones   "+tier[2],wallet+88,107,17,Mint,0);
                }
                float dashHeight=TouchEnabled ? 72 : 44;
                ui.Box(width-222,height-36-h-dashHeight,198,dashHeight,14,Glass);
                string dash=jetCooldown>0 ? "Dash   "+Ceiling(jetCooldown)+" s" : TouchEnabled ? "Dash" : "SHIFT   Dash";
                ui.Label(dash,width-123,height-36-h-dashHeight/2,19,jetCooldown>0 ? Dim : Mint,0);
                Compass(ui,cx);
                return;
            }

            if (Mode==ScreenMode.Title)
            {
                float left=Max(36, width*.065f);
                ui.Box(0,0,width,height,0,"04213a25");
                ui.Box(left,cy-237,448,474,32,Glass);
                left+=34;
                ui.Crest(left,cy-208,81);
                ui.Label("TIDEGLASS",left-2,cy-79,68,White,-1);
                ui.Label(hasSave ? Gardens[garden]+"   /   Dive "+(dive+1) : "Explore nine sunken reefs.",left,cy-19,25,Mint,-1);
                ui.Label("Bank every pearl and swim through",left,cy+21,21,Dim,-1);
                ui.Label("three golden gates to restore each reef.",left,cy+48,21,Dim,-1);
                if (Button(hasSave ? "Continue dive" : "Start dive",left,cy+89,380,62)) Continue();
                ui.Label(TouchEnabled ? "Left thumb to swim    /    Right to collect" : "WASD  Move      Mouse  Aim      P  Pause",left,cy+192,18,White,-1);
                return;
            }

            ui.Box(0,0,width,height,0,"03192e6b");
            if (Mode==ScreenMode.Dock)
            {
                ui.Box(cx-456,cy-309,912,618,29,Glass);
                cx-=110;
                ui.Crest(cx-320,cy-284,65);
                ui.Label("Dive station",cx-239,cy-263,34,White,-1);
                ui.Label("Banked    +"+lastSale+" CR",cx-239,cy-229,18,Mint,-1);
                ui.Label(credits+" CR",cx+309,cy-255,29,Gold,1);
                for (int i=0; i<4; i++)
                {
                    float top=cy-191+i*97;
                    ui.Box(cx-317,top,634,87,14,"16374f");
                    ui.Label(Gear[i],cx-298,top+25,23,White,-1);
                    ui.Label(UpgradeText(i),cx-298,top+57,17,Dim,-1);
                    for (int j=0; j<Costs[i].Length; j++)
                        ui.Box(cx-26+j*16,top+40,12,9,4,j<tier[i] ? Mint : "396079");
                    int price=Cost(i);
                    if (Button(price<0 ? "Max" : price+" CR",cx+155,top+17,142,50,price>=0 && price<=credits)) Buy(i);
                }
                ui.Label("Equip a module",cx+441,cy-229,23,Mint,0);
                for (int i=0;i<4;i++)
                {
                    float top=cy-191+i*97;
                    if (Button(module==i ? Modules[i]+"   ON" : Modules[i],cx+340,top,202,50,module!=i))
                    {
                        module=i;
                        scene.Play("upgrade");
                        Save();
                    }
                    ui.Label(Bonuses[i],cx+441,top+71,16,White,0);
                }
                ui.Label(medals+" / 27 gold medals",cx+441,cy+234,18,Gold,0);
                ui.Label(RelicCount+" / 9 relics",cx+441,cy+260,18,Mint,0);
                if (Button("Return to reef",cx-317,cy+217,634,60)) Continue();
                return;
            }

            bool paused=Mode==ScreenMode.Pause;
            bool final=Mode==ScreenMode.Complete;
            if (paused)
            {
                Chart(ui,cx+291,cy);
                cx-=193;
            }
            ui.Box(cx-278,cy-245,556,490,30,Glass);
            ui.Crest(cx-56,cy-215,112);
            ui.Label(paused ? "Dive paused" : final ? "Sanctuary restored" : dive+1==Dives[garden] ? "Reef restored" : "Dive complete",cx,cy-61,42,White,0);
            ui.Label(paused ? Conditions[Tide] : Gardens[garden]+"  ·  "+drops.Length+" pearls banked",cx,cy-2,22,Mint,0);
            ui.Label(paused ? (TouchEnabled ? "Drag left to swim. Hold right to extract." : "Hold left mouse to collect. Space to pulse.") : final ? "All 23,250 pearls recovered." : "Next   /   "+NextDive,cx,cy+37,20,White,0);
            if (paused)
            {
                if (Button(Muted ? "Sound off" : "Sound on",cx-100,cy+65,200,50)) Muted=!Muted;
            }
            else ui.Label(medals+" / 27 gold medals     ·     "+RelicCount+" / 9 relics",cx,cy+78,20,Gold,0);
            if (Button(paused ? "Resume" : final ? "Play again" : "Descend",cx-218,cy+138,436,64)) Continue();
        }
    }
}
