using static System.MathF;

namespace Tideglass
{
    public sealed partial class Sanctuary
    {
        static readonly string[] Modules = { "Jet fins", "Quick pulse", "Wide intake", "Overdrive" };
        static readonly string[] Bonuses = { "Dash twice as often", "60% faster recharge", "Wider cone and +2 m reach", "Easier chains and 8 s Surge" };
        static readonly string[] Conditions = {
            "Chain 8 pearls for double value", "Gold stars pay eight times more",
            "Stars recharge your pulse", "Gate boosts last twice as long",
            "Every fifth pearl is a star", "Dash to refill your pulse"
        };
        readonly float[] gateX = new float[3], gateZ = new float[3];
        int dive, gate, module, medals;
        int relics;
        float chestX,chestZ;
        float briefing;
        int nestPearls;
        float nestX,nestZ,hatchTime;
        bool HasRelic => (relics & 1<<garden)!=0;
        bool NearChest => !HasRelic && (x-chestX)*(x-chestX)+(z-chestZ)*(z-chestZ)<11;
        int RelicCount
        {
            get
            {
                int count=0;
                for (int mask=relics;mask>0;mask>>=1) count+=mask&1;
                return count;
            }
        }
        float trialTime, jetTime, jetCooldown, noticeTime;
        float returnX, returnZ, returnPitch, returnYaw;
        string notice;

        int Tide => (garden+dive)%Conditions.Length;
        int StarPrice => Tide==1 ? 8 : 4;
        float SurgeDuration => module==3 ? 8 : 5;
        bool TrialComplete => gate==3;
        bool LastDive => garden==Gardens.Length-1 && dive==Dives[garden]-1;
        string NextDive => dive+1<Dives[garden] ? Gardens[garden]+"   /   Dive "+(dive+2) : Gardens[garden+1];
        float TrialLimit => 14-garden*.6f;

        static readonly string[] Tracks = { "music", "night", "tempest" };
        public static string Track(int region) => Tracks[region%Tracks.Length];

        // Derive the nest from the pearl layout so a reload preserves the rescue.
        bool InNest(Drop d)
        {
            float dx=d.x-nestX, dz=d.z-nestZ;
            return dx*dx+dz*dz<=2.25f;
        }

        void BeginRescue()
        {
            nestPearls=0;
            if (garden==0) return;
            var center=drops[drops.Length/3];
            nestX=center.x;
            nestZ=center.z;
            for (int i=0;i<drops.Length;i++)
                if (taken[i]==0 && InNest(drops[i])) nestPearls++;
            hatchTime=nestPearls==0 ? clock-4 : clock;
            scene.Place(4400,"turtle",nestX,1,nestZ,0,.78f);
            for (int i=0;i<18;i++)
                scene.Place(4410+i,"bubble",0,0,0,0,0);
        }

        void CheckRescue(int i)
        {
            if (nestPearls==0 || !InNest(drops[i])) return;
            nestPearls--;
            if (nestPearls>0) return;
            hatchTime=clock;
            cooldown=0;
            surge=12;
            chain=0;
            notice="Turtle free!   12 s Surge";
            noticeTime=3;
            scene.Play("surge");
        }

        void AnimateRescue(float t)
        {
            if (garden==0) return;
            float age=nestPearls>0 ? 0 : t-hatchTime;
            float progress=Min(1,age*.25f);
            float a=t*.32f;
            float tx=nestX+(6*Sin(a)-nestX)*progress;
            float tz=nestZ+(6*Cos(a)-nestZ)*progress;
            scene.Pose(4400,tx,1.05f+progress*3+.13f*Sin(t*3),tz,a/Rad+90,.78f);
            float radius=1.5f+age;
            float size=Max(0,.105f-age*.1f);
            for (int i=0;i<18;i++)
            {
                float angle=i*PI/9+t*.65f;
                scene.Pose(4410+i,nestX+radius*Sin(angle),.58f+.09f*Sin(angle*3)+age,
                    nestZ+radius*Cos(angle),0,size);
            }
        }

        Drop MakeDrop(int i,int count)
        {
            float angle = i*2.399963f + Random()*.055f;
            float density = (i+.5f)/count;
            float radius = 10.5f*Sqrt(density);
            switch ((garden+dive*3)%7)
            {
                case 1: radius *= .82f+.18f*Cos(5*angle); break;
                case 2: radius = Sqrt(5+.94f*radius*radius)*(.91f+.09f*Sin(3*angle+radius)); break;
                case 3: angle = i%4*PI/2 + density*4 + Random()*.85f; break;
                case 4: radius = 6.8f+3.6f*density; break;
                case 5: radius *= .74f+.26f*Cos(2*angle+radius*.22f); break;
                case 6: angle = i%6*PI/3+Random()*.62f; break;
            }
            // Keep an inviting trail within reach of the entrance on every dive.
            if (i<12)
            {
                angle = -PI/2+(i%3-1)*.07f;
                radius = 9.7f-i/3*.63f;
            }
            float size = (.35f+.15f*Random()) * Sqrt(350f/count) + .13f;
            return new Drop {
                x=radius*Cos(angle), z=radius*Sin(angle),
                y=size*.51f+.04f*Random(), size=size,
                gold=Tide==4 ? i%5==4 : Random()<.115f
            };
        }

        void BeginTrial()
        {
            // Partial routes survive a reload. Only a continuous swim earns a medal.
            trialTime = jetTime = jetCooldown = noticeTime = 0;
            briefing=6;
            float bearing=garden*2.4f+dive*1.22f+1.1f;
            chestX=11.35f*Sin(bearing);
            chestZ=11.35f*Cos(bearing);
            scene.Place(4200,"chest",chestX,.04f,chestZ,180+bearing/Rad,HasRelic ? 0 : 1);
            scene.Place(4201,"relic",0,0,0,0,0);
            for (int i=0; i<3; i++)
            {
                float angle = (garden*.81f + dive*1.68f + i*(2.09f+dive*.13f));
                float radius = 6.8f + (garden+i+dive)%4;
                gateX[i]=radius*Sin(angle);
                gateZ[i]=radius*Cos(angle);
                scene.Place(4100+i,"gate",gateX[i],1.7f,gateZ[i],0,0);
            }
        }

        void AnimateTrial(float t)
        {
            scene.Pose(4201,chestX,1.7f+.15f*Sin(t*2),chestZ,t*80,HasRelic ? 0 : .8f);
            for (int i=0;i<3;i++)
            {
                float face=Atan2(gateX[i]-x,gateZ[i]-z)/Rad;
                float size=i==gate ? 1+.045f*Sin(3*t) : 0;
                scene.Pose(4100+i,gateX[i],1.68f+.09f*Sin(t*2),gateZ[i],face,size);
            }
        }

        void OpenChest()
        {
            relics|=1<<garden;
            scene.Pose(4200,0,0,0,0,0);
            scene.Play("finish");
            notice="Relic found!   Pulse +1";
            noticeTime=3;
            burstWave=.5f;
            cooldown=0;
            Save();
        }

        public void Dash()
        {
            if (Mode!=ScreenMode.Dive || jetCooldown>0) return;
            jetTime=.28f;
            jetCooldown=module==0 ? 1.6f : 3.2f;
            if (Tide==5) cooldown=0;
            scene.Play("dash");
        }

        void UpdateTrial(float dt)
        {
            briefing=Max(0,briefing-dt);
            jetTime=Max(0,jetTime-dt);
            jetCooldown=Max(0,jetCooldown-dt);
            trialTime=Max(0,trialTime-dt);
            noticeTime=Max(0,noticeTime-dt);
            if (TrialComplete) return;
            float dx=gateX[gate]-x, dz=gateZ[gate]-z;
            if (dx*dx+dz*dz>2.1f) return;
            if (gate==0) trialTime=TrialLimit;
            gate++;
            cooldown=0;
            jetCooldown=0;
            surge=Max(surge,Tide==3 ? 12 : 6);
            chain=0;
            burstWave=.5f;
            scene.Play("surge");
            bool medal=TrialComplete && trialTime>0;
            if (medal) medals++;
            int reward=Values[garden]*(medal ? 100 : 12);
            credits+=reward;
            notice=(medal ? "Gold medal" : TrialComplete ? "Route cleared" : "Gate "+gate+" / 3")+"   +"+reward+" CR";
            noticeTime=TrialComplete ? 2 : .45f;
            Save();
        }
    }
}
