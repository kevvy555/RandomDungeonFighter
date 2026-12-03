import * as THREE from 'three';
import {OrbitControls} from 'three/addons/controls/OrbitControls.js';
import {FBXLoader} from 'three/addons/loaders/FBXLoader.js';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';

export async function mountModel(host,url,format,isClosed){
  const manager=new THREE.LoadingManager();
  const root=new URL(url);const prefix=root.pathname.split('/').slice(0,4).join('/')+'/';
  let missingTexture=false;
  manager.setURLModifier(value=>{
    if(value.startsWith('blob:')||value.startsWith('data:'))return value;
    const candidate=new URL(value,url);
    if(candidate.origin===root.origin&&candidate.pathname.startsWith(prefix))return candidate.href;
    missingTexture=true;return 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAACklEQVR4nGNgAAAAAgABSK+kcQAAAABJRU5ErkJggg==';
  });
  manager.onError=()=>{missingTexture=true;};
  const scene=new THREE.Scene();scene.background=new THREE.Color(0xe8e4dc);
  const renderer=new THREE.WebGLRenderer({antialias:true});renderer.setPixelRatio(Math.min(devicePixelRatio,2));
  const camera=new THREE.PerspectiveCamera(45,1,0.001,10000);
  const controls=new OrbitControls(camera,renderer.domElement);controls.enableDamping=true;
  const light=new THREE.HemisphereLight(0xffffff,0x555555,2.5);scene.add(light);
  const key=new THREE.DirectionalLight(0xffffff,3);key.position.set(5,8,6);scene.add(key);
  let object,mixer,observer,raf=0,disposed=false;
  const release=()=>{if(disposed)return;disposed=true;cancelAnimationFrame(raf);observer?.disconnect();controls.dispose();mixer?.stopAllAction();if(object){const textures=new Set(),materials=new Set(),geometries=new Set();object.traverse(n=>{if(n.geometry)geometries.add(n.geometry);for(const m of Array.isArray(n.material)?n.material:[n.material])if(m){materials.add(m);for(const v of Object.values(m))if(v?.isTexture)textures.add(v);}});textures.forEach(t=>t.dispose());materials.forEach(m=>m.dispose());geometries.forEach(g=>g.dispose());}renderer.dispose();renderer.forceContextLoss();};
  try{
    const result=format==='fbx'?await new FBXLoader(manager).loadAsync(url):await new GLTFLoader(manager).loadAsync(url);
    object=format==='fbx'?result:result.scene;
    if(isClosed()){release();return release;}
    let meshes=0;object.traverse(n=>{if(n.isMesh)meshes++;});
    if(!meshes){release();host.textContent='This file contains no renderable mesh. A compatible rig/model is required for animation-only previews.';return release;}
    scene.add(object);const bounds=new THREE.Box3().setFromObject(object),size=bounds.getSize(new THREE.Vector3()),center=bounds.getCenter(new THREE.Vector3());
    const radius=Math.max(size.x,size.y,size.z);if(!Number.isFinite(radius)||radius<=0)throw Error('Model bounds are empty or invalid');
    const distance=radius*2.8;camera.near=Math.max(radius/10000,0.000001);camera.far=radius*100;camera.position.copy(center).add(new THREE.Vector3(1,0.65,1).normalize().multiplyScalar(distance));camera.updateProjectionMatrix();controls.target.copy(center);controls.minDistance=radius*.1;controls.maxDistance=radius*20;controls.update();controls.saveState();
    const viewport=document.createElement('div');viewport.className='model-viewport';viewport.append(renderer.domElement);host.append(viewport);
    const toolbar=document.createElement('div');toolbar.className='toolbar';const reset=document.createElement('button');reset.textContent='Reset camera';reset.onclick=()=>controls.reset();toolbar.append(reset);
    const clips=result.animations||object.animations||[];if(clips.length){mixer=new THREE.AnimationMixer(object);const select=document.createElement('select');select.setAttribute('aria-label','Animation clip');clips.forEach((clip,i)=>{const opt=document.createElement('option');opt.value=i;opt.textContent=clip.name||'Clip '+(i+1);select.append(opt);});const play=document.createElement('button');let playing=false;play.textContent='Play animation';const choose=()=>{mixer.stopAllAction();if(playing)mixer.clipAction(clips[Number(select.value)]).reset().play();};play.onclick=()=>{playing=!playing;play.textContent=playing?'Pause animation':'Play animation';mixer.timeScale=playing?1:0;if(playing&&!mixer.existingAction(clips[Number(select.value)]))choose();};select.onchange=choose;toolbar.append(select,play);}
    host.append(toolbar);const note=document.createElement('p');note.className='muted';note.textContent='Drag to orbit; right-drag to pan; scroll to zoom. Reference model, not verified active game content. External textures may be missing.';host.append(note);
    const resize=()=>{const w=Math.max(1,viewport.clientWidth),h=Math.max(1,viewport.clientHeight);renderer.setSize(w,h);camera.aspect=w/h;camera.updateProjectionMatrix();};observer=new ResizeObserver(resize);observer.observe(viewport);resize();const clock=new THREE.Clock();const draw=()=>{if(disposed)return;const dt=Math.min(clock.getDelta(),.05);mixer?.update(dt);controls.update();renderer.render(scene,camera);raf=requestAnimationFrame(draw);};draw();return release;
  }catch(e){release();throw e;}
}
