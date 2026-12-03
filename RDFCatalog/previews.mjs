import {assetUrl} from './preview-data.mjs';
const node=(tag,text,cls)=>{const n=document.createElement(tag);if(text!==undefined)n.textContent=text;if(cls)n.className=cls;return n;};
const source=(manifest,a)=>assetUrl(manifest,a);
let activeDialog=null;
export function closePreview(){if(activeDialog?.open)activeDialog.close();}
function image(manifest,a,small){
  const frame=node('div',undefined,'preview-image '+(small?'preview-small':'preview-large'));
  const img=node('img');img.alt=a.label||a.name;img.loading=small?'lazy':'eager';img.decoding='async';img.referrerPolicy='no-referrer';
  img.onerror=()=>{frame.replaceChildren(node('span','Image unavailable','muted'));};
  if(a.crop){const c=a.crop,s=a.atlasSize;const crop=node('div',undefined,'atlas-crop');crop.style.aspectRatio=c.w+'/'+c.h;crop.style.width=small?Math.min(72,52*c.w/c.h)+'px':'min(100%, '+c.w+'px)';img.style.width=(s.w/c.w*100)+'%';img.style.height=(s.h/c.h*100)+'%';img.style.left=(-c.x/c.w*100)+'%';img.style.top=(-c.y/c.h*100)+'%';crop.append(img);frame.append(crop);}else frame.append(img);
  img.src=source(manifest,a);return frame;
}
function audio(manifest,a){const box=node('div');const player=node('audio');player.controls=true;player.preload='none';player.src=source(manifest,a);player.setAttribute('aria-label',a.name);player.onerror=()=>box.append(node('p','Audio unavailable','muted'));box.append(player);return box;}
export function openPreview(manifest,a){
  closePreview();
  const d=node('dialog',undefined,'preview-dialog');activeDialog=d;
  const header=node('div',undefined,'preview-dialog-header'),h=node('h2',a.label||a.name),close=node('button','Close');close.type='button';close.onclick=()=>d.close();header.append(h,close);d.append(header,node('p',a.relation,'muted'));
  const body=node('div',undefined,'preview-dialog-body');d.append(body);
  const original=node('a','Open original repository file');original.href='https://github.com/'+manifest.repository+'/blob/'+manifest.sourceCommit+'/'+a.path.split('/').map(encodeURIComponent).join('/');original.target='_blank';original.rel='noopener noreferrer';d.append(original);
  let dispose=()=>{},closed=false;
  d.addEventListener('close',()=>{closed=true;dispose();for(const p of d.querySelectorAll('audio'))p.pause();d.remove();if(activeDialog===d)activeDialog=null;},{once:true});
  d.addEventListener('click',e=>{if(e.target===d)d.close();});
  document.body.append(d);d.showModal();close.focus();
  if(a.kind==='image')body.append(image(manifest,a,false));
  if(a.kind==='audio')body.append(audio(manifest,a));
  if(a.kind==='model'){
    body.append(node('p','Loading 3D model...','muted'));
    import('./model-viewer.mjs').then(m=>{if(closed)return;body.replaceChildren();return m.mountModel(body,source(manifest,a),a.format,()=>closed).then(cleanup=>{if(closed)cleanup();else dispose=cleanup;});}).catch(e=>{if(!closed)body.replaceChildren(node('p','3D preview unavailable: '+e.message,'warning'));});
  }
}
export function previewCell(manifest,previews){
  const wrap=node('div',undefined,'preview-cell');
  if(!previews.length){wrap.append(node('span','No linked asset','muted'));return wrap;}
  for(const a of previews.slice(0,3)){
    const btn=node('button',undefined,'preview-button');btn.type='button';btn.title=(a.label||a.name)+' - '+a.relation;btn.setAttribute('aria-label','Preview '+(a.label||a.name));
    if(a.kind==='image')btn.append(image(manifest,a,true));else btn.textContent=a.kind==='model'?'View 3D':'Play audio';
    btn.onclick=()=>openPreview(manifest,a);wrap.append(btn);
  }
  if(previews.length>3)wrap.append(node('span','+'+(previews.length-3),'muted'));
  return wrap;
}
export function previewGallery(manifest,previews){
  const section=node('section',undefined,'panel');section.append(node('h2','Asset previews'));
  if(!previews.length){section.append(node('p','No verified or related previewable asset is linked to this record.','muted'));return section;}
  const grid=node('div',undefined,'preview-gallery');section.append(grid);
  let count=0;const more=node('button','Show more assets');more.type='button';
  function append(){for(const a of previews.slice(count,count+24)){const card=node('div',undefined,'preview-card');const btn=node('button',undefined,'preview-button');btn.type='button';btn.setAttribute('aria-label','Preview '+(a.label||a.name));if(a.kind==='image')btn.append(image(manifest,a,false));else btn.textContent=a.kind==='model'?'Open interactive 3D viewer':'Open audio player';btn.onclick=()=>openPreview(manifest,a);card.append(btn,node('strong',a.label||a.name),node('span',a.relation,'muted'));if(a.kind==='audio')card.append(audio(manifest,a));grid.append(card);}count+=24;more.hidden=count>=previews.length;}
  more.onclick=append;section.append(more);append();return section;
}
