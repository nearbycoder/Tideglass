import {dotnet} from './_framework/dotnet.js';
import * as T from './three.js';

const hud = document.querySelector('#hud');
const ctx = hud.getContext('2d');
const render = new T.WebGLRenderer({canvas:document.querySelector('#reef'), antialias:true});
const world = new T.Scene();
const camera = new T.PerspectiveCamera(69,1,.035,65);
world.add(camera);
const degrees = Math.PI/180;
const time = {value:0}, sea = {value:new T.Vector3()};
const models = new Map(), objects = new Map();
const scratch = new T.Object3D();
const saveKey = 'tideglass1';

function material(name) {
    return new T.ShaderMaterial({
        vertexColors:true, side:T.DoubleSide,
        uniforms:{
            time, sea, sand:{value:name==='sand'}, shadow:{value:name==='shadow'},
            shine:{value:['pearl','bloom'].includes(name) ? 1 : ['gate','jelly'].includes(name) ? 2 : 0},
            hue:{value:new T.Vector3(1,1,1)}
        },
        vertexShader:`
            varying vec3 point, tint, local;
            uniform float shine;
            uniform vec3 hue;
            void main() {
                mat4 object = modelMatrix;
                #ifdef USE_INSTANCING
                    object *= instanceMatrix;
                #endif
                point = (object * vec4(position,1.)).xyz;
                local=position;
                vec3 n = normalize(mat3(object)*normal);
                if (shine==1. && dot(position,position)>.001) n=normalize(mix(n,normalize(mat3(object)*position),.72));
                vec3 sun = normalize(vec3(-.45,.82,.3));
                vec3 eye = normalize(cameraPosition-point);
                float diffuse = max(0.,dot(n,sun));
                float spark = pow(max(0.,dot(n,normalize(sun+eye))),16.);
                float edge = pow(clamp(1.-dot(n,eye),0.,1.),3.);
                tint = color*hue*(vec3(.39,.51,.59)+.55*diffuse)
                     + spark*(.11+shine*.57) + edge*vec3(.04,.15,.18);
                if(shine==1.) tint+=vec3(.24,.08,.21)*edge;
                if(shine==2.) tint=color*1.14+spark*.2;
                gl_Position = projectionMatrix*viewMatrix*vec4(point,1.);
            }`,
        fragmentShader:`
            varying vec3 point, tint, local;
            uniform float time;
            uniform bool sand, shadow;
            uniform vec3 sea;
            void main() {
                vec2 uv = vec2(point.x,-point.z);
                vec2 wave = uv+.32*sin(uv.yx*2.3+time);
                float lines = sin(wave.x*3.9+time)+cos(wave.y*4.5-time)+.4*sin(wave.x*2.+wave.y*4.);
                float light = pow(max(0.,1.-abs(lines)*.93),4.);
                vec3 color = tint;
                if (sand || shadow) {
                    float grain = sin(uv.x*15.+3.*cos(uv.y*2.2+sin(uv.x)))*.022;
                    float dune=.5+.25*cos(uv.x*.72+uv.y*.37)+.25*sin(uv.y*1.3+cos(uv.x));
                    color = mix(vec3(.045,.29,.36),vec3(.72,.76,.58),.22+.6*dune)+grain;
                    color=mix(color,sea,.24);
                }
                color += (sand || shadow ? .17 : .065)*light;
                if (shadow) color*=.38+.62*smoothstep(.14,.81,length(local.xz));
                float dist=distance(point,cameraPosition);
                float fog = smoothstep(1.,32.,dist)*.98;
                float stripe=uv.x*1.72+uv.y*.8+time*.45+point.y*.62;
                float shaft=.5+.5*sin(stripe+.7*sin(stripe*.47+time*.3));
                color += vec3(.13,.2,.17)*pow(shaft,5.)*smoothstep(.4,9.,dist);
                gl_FragColor = vec4(mix(color,sea,fog),1.);
            }`
    });
}

const sand = new T.Mesh(new T.PlaneGeometry(100,100), material('sand'));
sand.rotation.x = -Math.PI/2;
world.add(sand);
const surface=new T.Mesh(new T.SphereGeometry(52,48,32),new T.ShaderMaterial({
    side:T.BackSide,depthWrite:false,uniforms:{time,sea},
    vertexShader:`
        varying vec3 direction;
        void main() {
            direction=position;
            gl_Position=projectionMatrix*viewMatrix*vec4(position+cameraPosition,1.);
        }`,
    fragmentShader:`
        varying vec3 direction;
        uniform float time;
        uniform vec3 sea;
        void main() {
            vec3 d=normalize(direction);
            float rays=pow(.5+.5*sin(atan(d.x+.4,d.z-.38)*19.+time*.5),6.);
            float glow=pow(max(0.,dot(d,normalize(vec3(-.4,.8,.38)))),6.);
            gl_FragColor=vec4(mix(sea,vec3(.68,1.,.92),max(0.,d.y)*.65+glow*.4)+rays*glow*.11,1.);
        }`
}));
surface.frustumCulled=false;
world.add(surface);
let gun;

async function loadModel(name) {
    const {v,c} = await fetch('art/'+name+'.json').then(r=>r.json());
    const vertices = [], colors = [];
    for (let i=0; i<c.length; i++) {
        const color = parseInt(c[i],16);
        // Convert Unity's +Z forward into camera space in WebGL.
        for (const index of [0,6,3]) {
            const k = i*9+index;
            vertices.push(v[k],v[k+1],-v[k+2]);
            colors.push((color>>16)/255,((color>>8)&255)/255,(color&255)/255);
        }
    }
    const geometry = new T.BufferGeometry();
    geometry.setAttribute('position',new T.Float32BufferAttribute(vertices,3));
    geometry.setAttribute('color',new T.Float32BufferAttribute(colors,3));
    geometry.computeVertexNormals();
    if (name==='tool') {
        gun=new T.Mesh(geometry,material(name));
        gun.scale.setScalar(.77);
        camera.add(gun);
        return;
    }
    const batch = new T.InstancedMesh(geometry,material(name),['pearl','bloom','shadow'].includes(name) ? 1000 : 128);
    batch.count=0;
    batch.frustumCulled=false;
    models.set(name,batch);
    world.add(batch);
}

function Pose(id,x,y,z,yaw,size) {
    const {batch,index}=objects.get(id);
    scratch.position.set(x,y,-z);
    scratch.rotation.set(0,-yaw*degrees,0);
    scratch.scale.setScalar(size);
    scratch.updateMatrix();
    batch.setMatrixAt(index,scratch.matrix);
    batch.instanceMatrix.needsUpdate=true;
}

const audio = new AudioContext();
const gain = audio.createGain();
gain.connect(audio.destination);
const sounds = new Map();
async function loadSound(key) {
    const raw=await fetch('art/'+key+'.wav').then(r=>r.arrayBuffer());
    sounds.set(key,await audio.decodeAudioData(raw));
}
function Play(name,loop=false) {
    const source=audio.createBufferSource();
    source.buffer=sounds.get(name);
    source.loop=loop;
    const volume=audio.createGain();
    volume.gain.value=loop ? .45 : name==='pluck' ? .32 : .63;
    source.connect(volume).connect(gain);
    source.start();
    return source;
}

let music, currentTrack;
async function soundtrack(track) {
    if (currentTrack===track) return;
    currentTrack=track;
    try {
        if (!sounds.has(track)) await loadSound(track);
        if (currentTrack!==track) return;
        music?.stop();
        music=Play(track,true);
    } catch (error) {
        currentTrack=null;
        console.warn('Unable to load soundtrack',error);
    }
}

let scale=1, mx=-1, my=-1;
const crest = new Image();
crest.src='art/Crest.png';
const bridge = {
    ResetScene(garden,track) {
        soundtrack(track);
        objects.clear();
        for (const batch of models.values()) batch.count=0;
        world.background=new T.Color([0x12899b,0x5a458d,0x19567c,0x106f66,0x6d3653,0x3277a7,0x292866,0x1f546f,0x123659][garden]);
        const rgb=world.background.clone().convertLinearToSRGB();
        sea.value.set(rgb.r,rgb.g,rgb.b);
        const hue=new T.Color([0xffffff,0xff8cc8,0xffe978,0x82ffaf,0xff9d77,0xabdeff,0xc48bff,0xffaeec,0x69ffc5][garden]).convertLinearToSRGB();
        models.get('pearl').material.uniforms.hue.value.set(hue.r*1.34,hue.g,hue.b);
    },
    Place(id,name,x,y,z,yaw,size) {
        const batch=models.get(name);
        objects.set(id,{batch,index:batch.count++});
        Pose(id,x,y,z,yaw,size);
    },
    Pose,
    Look(x,y,z,yaw,pitch,pump) {
        camera.position.set(x,y,-z);
        camera.rotation.set(-pitch*degrees,-yaw*degrees,0,'YXZ');
        gun.position.set(.345,-.265,-.71+pump*.042);
        gun.rotation.set(7*degrees,17*degrees,(3+4*pump)*degrees,'YXZ');
    },
    Play,
    Save(data) {
        try { localStorage.setItem(saveKey,data); } catch { /* Storage may be unavailable in embedded views. */ }
    },
    Crest(x,y,w) { ctx.drawImage(crest,x,y,w,w); },
    Box(x,y,w,h,r,color) {
        ctx.fillStyle='#'+color;
        ctx.beginPath();
        ctx.roundRect(x,y,w,h,r);
        ctx.fill();
    },
    Label(text,x,y,size,color,align) {
        ctx.font=size+'px Barlow';
        ctx.fillStyle='#'+color;
        ctx.textBaseline='middle';
        ctx.textAlign=['left','center','right'][align+1];
        ctx.fillText(text,x,y);
    }
};

function resize() {
    camera.aspect=innerWidth/innerHeight;
    camera.updateProjectionMatrix();
    render.setSize(innerWidth,innerHeight,false);
    const density=Math.min(devicePixelRatio,2);
    hud.width=innerWidth*density;
    hud.height=innerHeight*density;
    scale=Math.min(innerHeight/720,innerWidth/970);
    ctx.scale(scale*density,scale*density);
}
function controls(game) {
    const keys=new Set();
    const fingers=new Map();
    let touch=matchMedia('(pointer: coarse)').matches;
    let mode=0, held=false, pulse=false, dx=0, dy=0, last=performance.now();
    function switchMode(next) {
        if (next===mode) return;
        mode=next;
        held=pulse=false;
        dx=dy=0;
        keys.clear();
        fingers.clear();
        hud.style.cursor=mode===1 ? 'crosshair' : 'default';
        if (mode===1) lock();
        else if (document.pointerLockElement) document.exitPointerLock();
    }
    function lock() {
        if (touch || document.pointerLockElement || !hud.requestPointerLock) return;
        try { hud.requestPointerLock()?.catch(()=>{}); } catch { /* Relative drag remains available. */ }
    }
    function paint(clicked) {
        const width=innerWidth/scale, height=innerHeight/scale;
        ctx.clearRect(0,0,width,height);
        switchMode(game.Paint(width,height,mx,my,clicked));
        gain.gain.value=game.Muted() ? 0 : 1;
    }
    function handleTouch(e) {
        if (e.pointerType==='mouse') return;
        e.preventDefault();
        touch=true;
        const start=e.type==='pointerdown';
        const end=e.type==='pointerup'||e.type==='pointercancel';
        const id=e.pointerId;
        const x=e.clientX/scale, y=e.clientY/scale;
        if (start) {
            audio.resume();
            hud.setPointerCapture(id);
            if (mode!==1) {
                mx=x;
                my=y;
                paint(true);
                return;
            }
        } else if (!fingers.has(id)) return;
        const prev=fingers.get(id)||{x,y};
        if (end) fingers.delete(id);
        else fingers.set(id,{x,y});
        game.Touch(id,start,end,x,y,x-prev.x,y-prev.y,innerWidth/scale,innerHeight/scale);
        if (start) paint(false);
    }
    for (const event of ['pointerdown','pointermove','pointerup','pointercancel'])
        hud.addEventListener(event,handleTouch);
    addEventListener('mousemove',e=>{
        mx=e.clientX/scale;
        my=e.clientY/scale;
        if (mode===1 && (held || document.pointerLockElement)) {
            dx+=e.movementX*.15;
            dy+=e.movementY*.15;
        }
    });
    hud.addEventListener('mousedown',e=>{
        if (e.button!==0) return;
        audio.resume();
        mx=e.clientX/scale;
        my=e.clientY/scale;
        if (mode===1) { held=true; lock(); }
        else paint(true);
    });
    addEventListener('mouseup',()=>held=false);
    addEventListener('keydown',e=>{
        if (e.repeat) return;
        audio.resume();
        keys.add(e.code);
        if (e.code==='Space') { pulse=true; e.preventDefault(); }
        else switchMode(game.Input(e.code));
    });
    addEventListener('keyup',e=>keys.delete(e.code));
    addEventListener('blur',()=>switchMode(game.Input('blur')));
    addEventListener('pagehide',()=>game.Input('save'));
    document.addEventListener('pointerlockchange',()=>{
        if (!document.pointerLockElement && mode===1) switchMode(game.Input('blur'));
    });
    function frame(now) {
        const dt=Math.min(.1,(now-last)/1000);
        last=now;
        const axis=(a,b)=>Number(keys.has(a))-Number(keys.has(b));
        dx+=axis('ArrowRight','ArrowLeft')*dt*90;
        dy+=axis('ArrowDown','ArrowUp')*dt*80;
        switchMode(game.Tick(dt,axis('KeyD','KeyA'),axis('KeyW','KeyS'),dx,dy,held,pulse));
        dx=dy=0;
        pulse=false;
        gun.visible=mode===1;
        time.value=now*.0007;
        render.render(world,camera);
        paint(false);
        requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);
}

async function start() {
    const files='tool rock cliff arch pillar fan tube lily kelp fish ray pearl bloom drone bank bubble shadow gate tree vent ice luna wreck halo jelly whale turtle chest relic orchid sundial';
    const cues='dash finish full pluck sell upgrade surge';
    const [runtime]=await Promise.all([
        dotnet.create(),crest.decode(),document.fonts.load('24px Barlow'),
        ...files.split(' ').map(loadModel), ...cues.split(' ').map(loadSound)
    ]);
    runtime.setModuleImports('reef',bridge);
    const {Browser}=await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    resize();
    addEventListener('resize',resize);
    let data='';
    try { data=localStorage.getItem(saveKey)||''; } catch {}
    Browser.Start(data,matchMedia('(pointer: coarse)').matches);
    controls(Browser);
    document.querySelector('#loading').remove();
}
start().catch(error=>{
    console.error(error);
    document.querySelector('#loading').textContent='Loading failed. '+error.message;
});
