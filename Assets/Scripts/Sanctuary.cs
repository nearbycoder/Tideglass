using System;
using System.Collections.Generic;
using static System.MathF;

namespace Tideglass
{
    public interface IReef
    {
        void ResetScene(int garden);
        void Place(int id, string model, float x, float y, float z, float yaw, float size);
        void Pose(int id, float x, float y, float z, float yaw, float size);
        void Look(float x, float y, float z, float yaw, float pitch, float pump);
        void Play(string sound);
        void Save(string data);
    }

    public enum ScreenMode { Title, Dive, Dock, Pause, Restored, Complete }

    public sealed partial class Sanctuary
    {
        const float Rad = PI / 180f;
        static readonly int[] Totals = {350,650,1000,750,800,850,900,950,1000};
        static readonly int[] Dives = {1,2,2,3,3,3,4,4,5};
        static readonly string[] Gardens = {
            "Sunwake Shoal", "Orchid Narrows", "The Gilded Deep", "Kelp Cathedral",
            "Ember Caldera", "Frostbell Sound", "Moonveil Ruins", "Stormglass Bay", "Aurora Trench"
        };
        static readonly int[] Values = {1,3,7,11,15,20,28,38,50};
        static readonly int[][] Costs = {
            new[] { 12, 48, 125, 375, 1200, 3700, 12200, 33600, 78000, 180000 },
            new[] { 16, 60, 160, 380, 1400, 4200, 13600, 38700, 84000, 205000 },
            new[] { 40, 125, 380, 1250, 5100, 14100, 45000, 101000, 200000 },
            new[] { 30, 110, 360, 1250, 4250, 11300, 37400, 75000, 175000 }
        };
        static readonly int[] Tanks = {12,22,36,56,80,120,175,220,270,340,425};
        static readonly float[] Rates = {1.8f,2.6f,3.6f,4.8f,6.2f,8.5f,11f,12f,13f,14f,16f};
        static readonly int[] Burst = {3,5,8,12,17,24,28,32,36,42};

        struct Drop
        {
            public float x, y, z, size;
            public bool gold;
        }
        struct Flight
        {
            public int id;
            public float age;
            public int drone;
        }
        readonly IReef scene;
        readonly int[] tier = new int[4];
        readonly List<Flight> flights = new List<Flight>();
        readonly List<int> sprouts = new List<int>();
        readonly string[] plants = {"fan","tube","kelp","lily"};
        Drop[] drops;
        byte[] taken;
        int garden, remaining, stored, cargo, credits, lastSale;
        float x, z, yaw, pitch, clock, pump, interval, droneTimer, cooldown, saveTimer;
        readonly float[] droneX = new float[9], droneZ = new float[9];
        int nextDrone, chain, earned;
        float chainTime, surge, burstWave, rewardTime;
        const int ChainGoal = 8;
        int target = -1;
        bool hasSave, dirty;
        uint seed;
        public ScreenMode Mode { get; private set; }
        public int Capacity => Tanks[tier[0]];
        public int Cargo => cargo;
        public int Credits => credits;
        public int Remaining => remaining;
        public int Garden => garden;
        public int Cost(int i) => tier[i] == Costs[i].Length ? -1 : Costs[i][tier[i]];

        public Sanctuary(IReef scene, string data)
        {
            this.scene = scene;
            hasSave = Restore(data);
            CreateGarden();
            Mode = ScreenMode.Title;
        }

        float Random()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0xffffff) / 16777216f;
        }

        void CreateGarden()
        {
            scene.ResetScene(garden);
            flights.Clear();
            sprouts.Clear();
            seed = (uint)(1429 + garden * 2017 + dive * 8753);
            int count = Totals[garden];
            drops = new Drop[count];
            taken = taken ?? new byte[count];
            remaining = 0;
            for (int i = 0; i < count; i++)
            {
                var d = MakeDrop(i,count);
                drops[i] = d;
                if (taken[i] != 0)
                {
                    Grow(i);
                    continue;
                }
                remaining++;
                scene.Place(i, d.gold ? "bloom" : "pearl", d.x, d.y, d.z, i * 73f, d.size);
                scene.Place(5000+i, "shadow", d.x, .008f, d.z, 0, d.size);
            }
            Decorate();
            x = yaw = pump = interval = droneTimer = cooldown = 0;
            chainTime = surge = burstWave = rewardTime = 0;
            chain = nextDrone = 0;
            z = -11.5f;
            pitch = 16;
            target = -1;
            BeginTrial();
            BeginRescue();
            Animate(0);
        }

        void Decorate()
        {
            int id = 2000;
            string[] landmarks={"arch","orchid","sundial","tree","vent","ice","luna","wreck","halo"};
            scene.Place(id++,landmarks[garden],0,-.18f,16,garden==7 ? 31 : 0,garden==0 ? 1.6f : 1.25f);
            if (garden>=3)
            {
                for (int i=0;i<5;i++)
                {
                    float a=1.15f+i*1.04f;
                    string piece=garden==7 || garden==8 ? "vent" : garden==6 ? "ice" : landmarks[garden];
                    scene.Place(id++,piece,20*Sin(a),-.4f,20*Cos(a),a/Rad,.36f+Random()*.39f);
                }
            }
            scene.Place(id++, "bank", 0, 0, -16.5f, 180, 1.25f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2 * PI / 26;
                float r = 23 + Random() * 6;
                scene.Place(id++, "cliff", r*Sin(a), -.4f, r*Cos(a), i*103, .55f+Random()*1.2f);
            }
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2 * PI / 11 + garden*.36f;
                if (Abs(Cos(a))>.89f) continue;
                scene.Place(id++, i%4==0 ? "arch" : "pillar", 17*Sin(a), -.1f, 17*Cos(a), a/Rad, .85f+Random()*.48f);
            }
            for (int i = 0; i < 60; i++)
            {
                float a = i*2*PI/60;
                if (Cos(a) < -.95f) continue;
                float r = 14.4f + Random()*3;
                scene.Place(id++, "rock", r*Sin(a), -.32f, r*Cos(a), i*65, .45f+Random());
                scene.Place(id++, plants[i%4], (r-.9f)*Sin(a), 0, (r-.9f)*Cos(a), i*89, .75f+Random()*1.45f);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = i*2*PI/30;
                scene.Place(1200+i, plants[(i+garden)%4], 11.5f*Sin(a), 0, 11.5f*Cos(a), i*71, .1f);
            }
            for (int i = 0; i < 32; i++)
                scene.Place(1000+i, i%11==0 ? "ray" : "fish", 0,0,0,0,1);
            for (int i=0;i<12;i++)
                scene.Place(1400+i,"jelly",0,0,0,0,0);
            scene.Place(1500,"whale",0,0,0,0,1);
            for (int i=1;i<=4;i++)
                scene.Place(1500+i,"turtle",0,0,0,0,1);
            for (int i = 0; i < droneX.Length; i++)
                scene.Place(1100+i, "drone", 0,0,0,0,0);
            scene.Place(1300, "drone", 0,0,0,0,0);
            for (int i = 0; i < 74; i++)
                scene.Place(4000+i, "bubble", 0,0,0,0,0);
            for (int i=0;i<15;i++)
                scene.Place(4300+i,"bubble",0,0,0,0,0);
        }

        void Grow(int i)
        {
            // Leave a living trail in cleared patches, low enough to swim over.
            int spacing = Math.Max(7,drops.Length/54);
            if (i%spacing!=0) return;
            var d=drops[i];
            scene.Place(3000+i, plants[(i/spacing+garden)%4], d.x,0,d.z,i*71,.4f);
            sprouts.Add(i);
        }

        void Animate(float dt)
        {
            float t = clock;
            bool title = Mode==ScreenMode.Title;
            scene.Look(title ? 1.3f*Sin(t*.16f) : x, 1.8f + .05f*Sin(t*2), z,
                title ? -6*Sin(t*.16f) : yaw, title ? 6 : pitch, pump);
            scene.Pose(1300, 1.6f+.76f*Sin(t*.16f), 1.65f+.14f*Sin(t*2),z+3.5f,27+Sin(t)*9,title ? 1.45f : 0);
            AnimateTrial(t);
            AnimateRescue(t);
            float heading=-t*.09f+garden*1.78f;
            scene.Pose(1500,11*Sin(heading),7+.45f*Sin(t*.6f),11*Cos(heading),heading/Rad-90,1.1f);
            for (int i=1;i<=4;i++)
            {
                float a=t*.17f+i*1.58f;
                scene.Pose(1500+i,9*Sin(a),3.25f+.55f*Sin(t+i),9*Cos(a),a/Rad+90,.8f+i*.09f);
            }
            for (int i=0;i<12;i++)
            {
                float a=i*2.4f+t*.042f+garden*.91f;
                float r=6+i%9;
                float wave=Sin(t*1.5f+i);
                scene.Pose(1400+i,r*Sin(a),5.4f+.75f*wave+i%4,r*Cos(a),a/Rad,.5f+.1f*wave+.08f*(i%3));
            }
            for (int i = 0; i < 74; i++)
            {
                float a = i*2.4f;
                float r = 2.5f + (i%13)*1.1f;
                float h = (i*3.71f + t*(.33f+i%7*.04f))%10;
                scene.Pose(4000+i,r*Sin(a)+.19f*Sin(t+i),h,r*Cos(a),0,.023f+.017f*(i%4));
            }
            foreach (int i in sprouts)
            {
                var d=drops[i];
                scene.Pose(3000+i,d.x,0,d.z,i*71+Sin(t+i)*8,.4f+.02f*Cos(t+i));
            }
            for (int i = 0; i < 32; i++)
            {
                float a = i*.38f + t*(.12f+.017f*(i%5))+garden*.51f;
                float r = title ? 7+i%3 : 8.5f+i%6;
                bool ray = i%11==0;
                scene.Pose(1000+i, r*Sin(a), (ray ? 5 : 2.2f)+Sin(a*3+i)+.32f*(i%7), r*Cos(a), a/Rad, ray ? 3.4f : .48f+.09f*(i%4));
            }
            float growth = 1f - (remaining+cargo)/(float)drops.Length;
            for (int i = 0; i < 30; i++)
            {
                float a = i*2*PI/30;
                float scale = .12f + .82f*Clamp(growth*3 - i%3,0,1);
                scene.Pose(1200+i, 11.5f*Sin(a), 0, 11.5f*Cos(a), i*71+Sin(t+i)*6, scale);
            }
            for (int i = 0; i < tier[2]; i++)
            {
                float a = t*.51f + 2*PI*i/tier[2];
                droneX[i] = (6+i%3)*Sin(a);
                droneZ[i] = (6+i%3)*Cos(a);
                scene.Pose(1100+i, droneX[i], 1.38f+.22f*Sin(5*a), droneZ[i], a/Rad-90, .8f);
            }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                var d = drops[f.id];
                f.age = Min(1, f.age + dt*3.8f);
                float u = f.age*f.age;
                float tx = f.drone>=0 ? droneX[f.drone] : x + .54f*Sin(yaw*Rad);
                float tz = f.drone>=0 ? droneZ[f.drone] : z + .54f*Cos(yaw*Rad);
                scene.Pose(f.id, d.x+(tx-d.x)*u, d.y+(1.5f-d.y)*u + .39f*Sin(PI*f.age), d.z+(tz-d.z)*u, f.age*330, d.size*(1-u));
                if (f.age>=1) flights.RemoveAt(i);
                else flights[i] = f;
            }
            // Draw a helix of bubbles from the targeted pearl to the extractor.
            if (pulling || hadStream)
            {
                bool show=pulling && Mode==ScreenMode.Dive && target>=0 && cargo<Capacity;
                float s=Sin(yaw*Rad), c=Cos(yaw*Rad);
                float tipX=x+.38f*c+.88f*s*Cos(pitch*Rad);
                float tipZ=z-.38f*s+.88f*c*Cos(pitch*Rad);
                float tipY=1.55f-.88f*Sin(pitch*Rad);
                var d=show ? drops[target] : default;
                for (int i=0;i<15;i++)
                {
                    float u=(i/15f+t*2.1f)%1;
                    float a=u*13+t*9;
                    float spread=.02f+.14f*(1-u);
                    scene.Pose(4300+i,d.x+(tipX-d.x)*u+c*spread*Cos(a),
                        d.y+(tipY-d.y)*u+spread*Sin(a),d.z+(tipZ-d.z)*u-s*spread*Cos(a),0,show ? .06f : 0);
                }
                hadStream=show;
            }
        }

        bool pulling,hadStream;
        static float Clamp(float v, float min, float max) => Max(min,Min(max,v));

        public void Tick(float dt, float strafe, float forward, float turn, float tilt, bool extract, bool pulse)
        {
            dt = Clamp(dt, 0, .1f);
            if (Mode == ScreenMode.Title)
            {
                clock += dt;
                Animate(dt);
                return;
            }
            if (Mode != ScreenMode.Dive) return;
            strafe+=stickX;
            forward+=stickY;
            turn+=lookX;
            tilt+=lookY;
            lookX=lookY=0;
            extract|=aiming>=0;
            pulling=extract;
            pulse|=touchPulse;
            touchPulse=false;
            clock += dt;
            yaw = (yaw + turn) % 360;
            pitch = Clamp(pitch + tilt, -70, 85);
            UpdateTrial(dt);
            float speed = (jetTime>0 ? 15f : 5.6f)*dt / Max(1,Sqrt(strafe*strafe + forward*forward));
            if (jetTime>0 && strafe==0 && forward==0) forward=1;
            float sin = Sin(yaw*Rad), cos = Cos(yaw*Rad);
            x += (strafe*cos + forward*sin)*speed;
            z += (forward*cos - strafe*sin)*speed;
            float bound = Max(1, Sqrt(x*x+z*z)/13.1f);
            x /= bound;
            z /= bound;
            cooldown = Max(0,cooldown-dt*(module==1 ? 1.6f : 1));
            surge = Max(0,surge-dt);
            burstWave = Max(0,burstWave-dt);
            rewardTime = Max(0,rewardTime-dt);
            chainTime = Max(0,chainTime-dt);
            if (chainTime==0) chain=0;
            interval = Max(0,interval-dt);
            pump = Max(0,pump-5*dt);
            target = Aim();
            int prevCargo = cargo;
            int prevValue = stored;
            if (pulse && NearChest) OpenChest();
            else if (pulse && cooldown<=0 && cargo<Capacity && target>=0)
            {
                scene.Play("dash");
                burstWave=.5f;
                cooldown = 9 - tier[3]*.44f;
                int count=Burst[tier[3]]+RelicCount;
                for (int i = 0; i < count && cargo<Capacity && target>=0; i++)
                {
                    Take(target);
                    target = Aim();
                }
            }
            else if (extract && interval<=0 && target>=0 && cargo<Capacity)
            {
                Take(target);
                target = Aim();
                interval = (surge>0 ? .62f : 1f)/Rates[tier[1]];
                scene.Play("pluck");
            }
            if (prevCargo!=cargo)
            {
                earned = stored-prevValue;
                rewardTime=.6f;
            }
            if (tier[2]>0 && remaining>0)
            {
                droneTimer -= dt;
                if (droneTimer<=0)
                {
                    Take(Nearest(droneX[nextDrone],droneZ[nextDrone]),nextDrone);
                    nextDrone = (nextDrone+1)%tier[2];
                    droneTimer = 4f/tier[2];
                }
            }
            Animate(dt);
            if (remaining==0 && cargo==0 && TrialComplete) Finish();
            saveTimer += dt;
            if (dirty && saveTimer>=3) Save();
        }

        int Nearest(float originX, float originZ)
        {
            int best = -1;
            float limit = float.MaxValue;
            for (int i=0; i<drops.Length; i++)
            {
                if (taken[i]!=0) continue;
                float dx = drops[i].x-originX, dz = drops[i].z-originZ;
                float distance = dx*dx+dz*dz;
                if (distance>=limit) continue;
                limit=distance;
                best=i;
            }
            return best;
        }

        int Aim()
        {
            int best = -1;
            float limit = 2f+.26f*tier[1]+(module==2 ? 3 : 0);
            float reach = 4.8f + tier[1]*.48f + (module==2 ? 2 : 0);
            float flat = Cos(pitch*Rad);
            float fx = Sin(yaw*Rad)*flat, fz = Cos(yaw*Rad)*flat, fy = -Sin(pitch*Rad);
            for (int i=0; i<drops.Length; i++)
            {
                if (taken[i]!=0) continue;
                var d = drops[i];
                float dx = d.x-x, dy = d.y-1.8f, dz = d.z-z;
                float along = dx*fx + dz*fz + dy*fy;
                if (along<0 || along>reach) continue;
                // Bias the cone toward nearby pearls when several overlap the reticle.
                float score = dx*dx+dz*dz+dy*dy - along*along + .065f*along;
                if (score>=limit) continue;
                limit=score;
                best=i;
            }
            return best;
        }

        void Take(int i, int drone=-1)
        {
            int value = Values[garden] * (drops[i].gold ? StarPrice : 1);
            scene.Pose(5000+i,0,0,0,0,0);
            taken[i] = 1;
            remaining--;
            Grow(i);
            flights.Add(new Flight {id=i, drone=drone});
            if (drone>=0) credits += value;
            else
            {
                if (surge>0) value*=2;
                else
                {
                    chainTime=module==3 ? 3 : 1.8f;
                    if (++chain==ChainGoal)
                    {
                        chain=0;
                        surge=SurgeDuration;
                        scene.Play("surge");
                    }
                }
                if (drops[i].gold && Tide==2) cooldown=Max(0,cooldown-.8f);
                cargo++;
                stored += value;
                pump = 1;
                if (cargo==Capacity) scene.Play("full");
            }
            dirty = true;
            CheckRescue(i);
        }

        void Finish()
        {
            ReleaseTouches();
            Mode = LastDive ? ScreenMode.Complete : ScreenMode.Restored;
            scene.Play("finish");
            Save();
        }

        public void Pause()
        {
            if (Mode!=ScreenMode.Dive) return;
            Mode = ScreenMode.Pause;
            ReleaseTouches();
            Save();
        }

        public void Dock()
        {
            if (Mode!=ScreenMode.Dive) return;
            lastSale = stored;
            pulling=false;
            ReleaseTouches();
            chain=0;
            surge=chainTime=burstWave=rewardTime=0;
            credits += stored;
            stored = cargo = 0;
            returnX=x;
            returnZ=z;
            returnYaw=yaw;
            returnPitch=pitch;
            x=0;
            z=-13.1f;
            yaw=180;
            pitch=5;
            Animate(.3f);
            if (remaining==0 && TrialComplete) { Finish(); return; }
            Mode = ScreenMode.Dock;
            scene.Play("sell");
            Save();
        }

        public void Buy(int i)
        {
            if (Mode!=ScreenMode.Dock || i<0 || i>=4) return;
            int cost = Cost(i);
            if (cost<0 || credits<cost) return;
            credits -= cost;
            tier[i]++;
            scene.Play("upgrade");
            Save();
        }

        public void Continue()
        {
            if (Mode==ScreenMode.Dive) return;
            if (Mode==ScreenMode.Title && remaining==0 && cargo==0 && TrialComplete)
            {
                Mode = LastDive ? ScreenMode.Complete : ScreenMode.Restored;
                return;
            }
            if (Mode==ScreenMode.Complete || Mode==ScreenMode.Restored)
            {
                if (Mode==ScreenMode.Complete)
                {
                    Array.Clear(tier,0,tier.Length);
                    credits = garden = dive = module = medals = relics = 0;
                }
                else if (++dive==Dives[garden]) { garden++; dive=0; }
                gate=0;
                taken=null;
                CreateGarden();
                Save();
            }
            if (Mode==ScreenMode.Dock)
            {
                x=returnX;
                z=returnZ;
                yaw=returnYaw;
                pitch=returnPitch;
            }
            Mode = ScreenMode.Dive;
            Animate(0);
            scene.Play("dash");
        }

        public void Save()
        {
            scene.Save(string.Join(":", garden,credits,cargo,stored,string.Join(",",tier),
                Convert.ToBase64String(taken),dive,gate,module,medals,relics));
            saveTimer=0;
            dirty=false;
        }

        bool Restore(string data)
        {
            if (string.IsNullOrEmpty(data)) return false;
            try
            {
                var p=data.Split(':');
                if (p.Length!=6 && p.Length!=10 && p.Length!=11) return false;
                int level=int.Parse(p[0]), wallet=int.Parse(p[1]), load=int.Parse(p[2]), value=int.Parse(p[3]);
                int[] upgrades=Array.ConvertAll(p[4].Split(','),int.Parse);
                var mask=Convert.FromBase64String(p[5]);
                if (level<0 || level>=Totals.Length || mask.Length!=Totals[level] || upgrades.Length!=4) return false;
                for (int i=0; i<4; i++)
                    if (upgrades[i]<0 || upgrades[i]>Costs[i].Length) return false;
                if (wallet<0 || load<0 || load>Tanks[upgrades[0]] || value<0 || Array.Exists(mask,n=>n>1)) return false;
                int stage=p.Length>=10 ? int.Parse(p[6]) : 0;
                int rings=p.Length>=10 ? int.Parse(p[7]) : (load==0 && Array.IndexOf(mask,(byte)0)<0 ? 3 : 0);
                int gear=p.Length>=10 ? int.Parse(p[8]) : 0;
                int awards=p.Length>=10 ? int.Parse(p[9]) : 0;
                int treasures=p.Length==11 ? int.Parse(p[10]) : 0;
                if (treasures<0 || treasures>=1<<Gardens.Length) return false;
                if (stage<0 || stage>=Dives[level] || rings<0 || rings>3 ||
                    gear<0 || gear>3 || awards<0 || awards>27) return false;
                relics=treasures;
                garden=level;
                dive=stage;
                gate=rings;
                module=gear;
                medals=awards;
                credits=wallet;
                cargo=load;
                stored=value;
                upgrades.CopyTo(tier,0);
                taken=mask;
                return true;
            }
            catch (FormatException) { return false; }
            catch (OverflowException) { return false; }
        }
    }
}
