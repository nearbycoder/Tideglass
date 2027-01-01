using System.Runtime.InteropServices.JavaScript;
using Tideglass;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

public partial class Browser : IReef,IOverlay
{
    static readonly Browser view = new Browser();
    static Sanctuary game;

    public static void Main() {}

    [JSExport]
    public static void Start(string data,bool touch) => game = new Sanctuary(view,data) { TouchEnabled=touch };

    [JSExport]
    public static void Touch(int id,bool start,bool end,float x,float y,float dx,float dy,float w,float h)
    {
        game.TouchEnabled=true;
        game.Touch(id,start,end,x,y,dx,dy,w,h);
    }

    [JSExport]
    public static bool Muted() => game.Muted;

    [JSExport]
    public static int Tick(float dt,float dx,float dz,float yaw,float pitch,bool held,bool pulse)
    {
        game.Tick(dt,dx,dz,yaw,pitch,held,pulse);
        return (int)game.Mode;
    }

    [JSExport]
    public static int Input(string key)
    {
        switch (key)
        {
            case "ShiftLeft":
            case "ShiftRight": game.Dash(); break;
            case "KeyM": game.Muted=!game.Muted; break;
            case "KeyE":
                if (game.Mode==ScreenMode.Dock) game.Continue();
                else game.Dock();
                break;
            case "KeyP":
            case "Escape":
                if (game.Mode==ScreenMode.Pause || game.Mode==ScreenMode.Dock) game.Continue();
                else game.Pause();
                break;
            case "Enter": game.Continue(); break;
            case "blur": game.Pause(); break;
            case "save": game.Save(); break;
        }
        return (int)game.Mode;
    }

    [JSExport]
    public static int Paint(float width,float height,float x,float y,bool click)
    {
        game.Paint(view,width,height,x,y,click);
        return (int)game.Mode;
    }

    [JSImport("ResetScene", "reef")]
    internal static partial void OnResetScene(int garden,string track);
    public void ResetScene(int garden) => OnResetScene(garden,Sanctuary.Track(garden));

    [JSImport("Place", "reef")]
    internal static partial void OnPlace(int id,string model,float x,float y,float z,float yaw,float size);
    public void Place(int id,string model,float x,float y,float z,float yaw,float size) => OnPlace(id,model,x,y,z,yaw,size);

    [JSImport("Pose", "reef")]
    internal static partial void OnPose(int id,float x,float y,float z,float yaw,float size);
    public void Pose(int id,float x,float y,float z,float yaw,float size) => OnPose(id,x,y,z,yaw,size);

    [JSImport("Look", "reef")]
    internal static partial void OnLook(float x,float y,float z,float yaw,float pitch,float pump);
    public void Look(float x,float y,float z,float yaw,float pitch,float pump) => OnLook(x,y,z,yaw,pitch,pump);

    [JSImport("Play", "reef")]
    internal static partial void OnPlay(string name);
    public void Play(string name) => OnPlay(name);

    [JSImport("Save", "reef")]
    internal static partial void OnSave(string data);
    public void Save(string data) => OnSave(data);

    [JSImport("Box", "reef")]
    internal static partial void OnBox(float x,float y,float w,float h,float radius,string color);
    public void Box(float x,float y,float w,float h,float radius,string color) => OnBox(x,y,w,h,radius,color);

    [JSImport("Label", "reef")]
    internal static partial void OnLabel(string text,float x,float y,float size,string color,int alignment);
    public void Label(string text,float x,float y,float size,string color,int alignment) => OnLabel(text,x,y,size,color,alignment);

    [JSImport("Crest", "reef")]
    internal static partial void OnCrest(float x,float y,float size);
    public void Crest(float x,float y,float size) => OnCrest(x,y,size);
}
