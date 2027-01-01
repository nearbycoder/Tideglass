using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tideglass
{
    public sealed class Dive : MonoBehaviour, IReef, IOverlay
    {
        [Serializable]
        sealed class Model
        {
            public float[] v = Array.Empty<float>();
            public string[] c = Array.Empty<string>();
        }

        sealed class Batch
        {
            public Mesh mesh;
            public Material material;
            public Matrix4x4[] poses = new Matrix4x4[1023];
            public int count;
        }

        readonly Dictionary<string,Batch> batches = new Dictionary<string,Batch>();
        readonly Dictionary<int,(Batch batch,int index)> instances = new Dictionary<int,(Batch,int)>();
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        readonly Dictionary<string,Color> palette = new Dictionary<string,Color>();
        const string SaveKey = "tideglass1";
        Sanctuary game;
        Camera eye;
        Transform tool;
        AudioSource effects;
        AudioSource music;
        Font font;
        Texture2D crest;
        GUIStyle label;
        Material sand;
        Transform surface;
        Material water;

        void Awake()
        {
            eye = new GameObject("Diver").AddComponent<Camera>();
            eye.gameObject.AddComponent<AudioListener>();
            eye.nearClipPlane = .035f;
            eye.farClipPlane = 65;
            eye.fieldOfView = 69;
            eye.clearFlags = CameraClearFlags.SolidColor;
            font = Resources.Load<Font>("Barlow");
            crest = Resources.Load<Texture2D>("Crest");
            effects = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            music.volume = .45f;
            music.loop = true;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 10;
            sand = new Material(Resources.Load<Shader>("Reef"));
            sand.SetFloat("_Floor",1);
            floor.GetComponent<Renderer>().sharedMaterial = sand;
            surface=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            surface.localScale=Vector3.one*104;
            Destroy(surface.GetComponent<Collider>());
            water=new Material(sand);
            water.SetFloat("_Floor",3);
            surface.GetComponent<Renderer>().sharedMaterial=water;
            tool = new GameObject("Extractor").transform;
            tool.SetParent(eye.transform,false);
            var gun = GetBatch("tool");
            tool.gameObject.AddComponent<MeshFilter>().sharedMesh = gun.mesh;
            tool.gameObject.AddComponent<MeshRenderer>().sharedMaterial = gun.material;
            game = new Sanctuary(this, PlayerPrefs.GetString(SaveKey));
            game.TouchEnabled=Application.isMobilePlatform;
            if (game.TouchEnabled)
            {
                Input.simulateMouseWithTouches=false;
                Application.targetFrameRate=60;
            }
        }

        Color Tint(string hex)
        {
            if (!palette.TryGetValue(hex,out Color value))
            {
                ColorUtility.TryParseHtmlString("#"+hex,out value);
                palette.Add(hex,value);
            }
            return value;
        }

        Batch GetBatch(string name)
        {
            if (batches.TryGetValue(name,out var batch)) return batch;
            var data = JsonUtility.FromJson<Model>(Resources.Load<TextAsset>(name).text);
            var vertices = new Vector3[data.v.Length/3];
            var colors = new Color32[vertices.Length];
            var indices = new int[vertices.Length];
            for (int i=0; i<vertices.Length; i++)
            {
                vertices[i]=new Vector3(data.v[3*i],data.v[3*i+1],data.v[3*i+2]);
                indices[i]=i;
                colors[i]=Tint(data.c[i/3]);
            }
            var mesh = new Mesh {name=name,vertices=vertices,colors32=colors,triangles=indices};
            mesh.RecalculateNormals();
            var material = new Material(Resources.Load<Shader>("Reef")) {enableInstancing=true};
            if (name=="pearl" || name=="bloom") material.SetFloat("_Glint",1);
            if (name=="shadow") material.SetFloat("_Floor",2);
            if (name=="gate" || name=="jelly") material.SetFloat("_Glint",2);
            material.SetColor("_Depth",eye.backgroundColor);
            batch=new Batch {mesh=mesh,material=material};
            batches.Add(name,batch);
            return batch;
        }

        public void ResetScene(int garden)
        {
            var track=Resources.Load<AudioClip>(Sanctuary.Track(garden));
            if (music.clip!=track)
            {
                music.clip=track;
                music.Play();
            }
            eye.backgroundColor=Tint(new[]{"12899b","5a458d","19567c","106f66","6d3653","3277a7","292866","1f546f","123659"}[garden]);
            water.SetColor("_Depth",eye.backgroundColor);
            sand.SetColor("_Depth",eye.backgroundColor);
            instances.Clear();
            foreach (var batch in batches.Values)
            {
                batch.count=0;
                batch.material.SetColor("_Depth",eye.backgroundColor);
            }
            var pearl=Tint(new[]{"ffffff","ff8cc8","ffe978","82ffaf","ff9d77","abdeff","c48bff","ffaeec","69ffc5"}[garden]);
            GetBatch("pearl").material.SetVector("_Hue",new Vector4(pearl.r*1.34f,pearl.g,pearl.b,1));
        }

        public void Place(int id,string model,float x,float y,float z,float yaw,float size)
        {
            var batch=GetBatch(model);
            instances.Add(id,(batch,batch.count++));
            Pose(id,x,y,z,yaw,size);
        }

        public void Pose(int id,float x,float y,float z,float yaw,float size)
        {
            var item=instances[id];
            item.batch.poses[item.index]=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one*size);
        }

        public void Look(float x,float y,float z,float yaw,float pitch,float pump)
        {
            eye.transform.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(pitch,yaw,0));
            surface.position=eye.transform.position;
            tool.localPosition=new Vector3(.345f,-.265f,.71f-pump*.042f);
            tool.localRotation=Quaternion.Euler(-7,-17,3+4*pump);
            tool.localScale=Vector3.one*.77f;
        }

        public void Play(string sound)
        {
            if (!sounds.TryGetValue(sound,out AudioClip clip))
                sounds.Add(sound,clip=Resources.Load<AudioClip>(sound));
            effects.PlayOneShot(clip,sound=="pluck" ? .32f : .63f);
        }

        public void Save(string data)
        {
            PlayerPrefs.SetString(SaveKey,data);
            PlayerPrefs.Save();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) game?.Pause();
        }

        void OnApplicationQuit() => game?.Save();

        void OnApplicationPause(bool suspended)
        {
            if (suspended) game?.Pause();
        }

        Rect Area => game.TouchEnabled ? Screen.safeArea : new Rect(0,0,Screen.width,Screen.height);
        float Scale => Mathf.Min(Area.height/720f,Area.width/970f);

        void ReadTouches()
        {
            var area=Area;
            float scale=Scale;
            for (int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                float x=(t.position.x-area.xMin)/scale, y=(area.yMax-t.position.y)/scale;
                bool start=t.phase==TouchPhase.Began;
                if (start && game.Mode!=ScreenMode.Dive)
                {
                    // Defer menu painting until the GUI event. Ignore held fingers on return.
                    tap=new Vector2(x,y);
                    continue;
                }
                game.Touch(t.fingerId,start,t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled,
                    x,y,t.deltaPosition.x/scale,-t.deltaPosition.y/scale,area.width/scale,area.height/scale);
            }
        }
        Vector2? tap;

        void Update()
        {
            if (game.TouchEnabled) ReadTouches();
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) game.Dash();
            if (Input.GetKeyDown(KeyCode.M)) game.Muted=!game.Muted;
            AudioListener.pause=game.Muted;
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (game.Mode==ScreenMode.Pause || game.Mode==ScreenMode.Dock) game.Continue();
                else game.Pause();
            }
            else if (Input.GetKeyDown(KeyCode.E))
            {
                if (game.Mode==ScreenMode.Dock) game.Continue();
                else game.Dock();
            }
            else if (Input.GetKeyDown(KeyCode.Return)) game.Continue();

            bool diving=game.Mode==ScreenMode.Dive;
            Cursor.lockState=diving && !game.TouchEnabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!diving;
            tool.gameObject.SetActive(diving);
            if (game.TouchEnabled) game.Tick(Time.unscaledDeltaTime,0,0,0,0,false,false);
            else game.Tick(Time.unscaledDeltaTime,Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"),
                    2.2f*Input.GetAxis("Mouse X"),-2.2f*Input.GetAxis("Mouse Y"),
                    Input.GetMouseButton(0),Input.GetKeyDown(KeyCode.Space));
            foreach (var batch in batches.Values)
            {
                if (batch.count==0) continue;
                if (SystemInfo.supportsInstancing)
                    Graphics.DrawMeshInstanced(batch.mesh,0,batch.material,batch.poses,batch.count,null,
                        ShadowCastingMode.Off,false,0,eye,LightProbeUsage.Off);
                else
                    for (int i=0; i<batch.count; i++)
                        Graphics.DrawMesh(batch.mesh,batch.poses[i],batch.material,0,eye);
            }
        }

        void OnGUI()
        {
            var e=Event.current;
            if (e.type!=EventType.Repaint && e.type!=EventType.MouseUp) return;
            float scale=Scale;
            var area=Area;
            Vector2 mouse=tap ?? e.mousePosition/scale;
            var original=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.xMin,Screen.height-area.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            bool click=game.TouchEnabled ? tap.HasValue : e.type==EventType.MouseUp && e.button==0;
            tap=null;
            game.Paint(this,area.width/scale,area.height/scale,mouse.x,mouse.y,click);
            GUI.matrix=original;
        }

        public void Box(float x,float y,float w,float h,float radius,string color)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(color),0,radius);
        }

        public void Label(string text,float x,float y,float size,string color,int align)
        {
            if (label==null) label=new GUIStyle {font=font,clipping=TextClipping.Overflow};
            label.normal.textColor=Tint(color);
            label.fontSize=(int)size;
            label.alignment=align<0 ? TextAnchor.MiddleLeft : align>0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x-(align+1)*350,y-size,700,2*size),text,label);
        }

        public void Crest(float x,float y,float size) => GUI.DrawTexture(new Rect(x,y,size,size),crest);
    }
}
