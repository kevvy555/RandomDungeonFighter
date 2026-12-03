export function assetUrl(manifest, asset) {
  return 'https://raw.githubusercontent.com/'+manifest.repository+'/'+manifest.sourceCommit+'/'+asset.path.split('/').map(encodeURIComponent).join('/');
}
export function validatePreviewIndex(manifest,index,records) {
  const errors=[],byId=new Map(records.map(r=>[r.id,r]));
  if(index.schemaVersion!==1||index.sourceCommit!==manifest.sourceCommit)errors.push('Preview source revision mismatch');
  for(const [id,a] of Object.entries(index.assets)){
    const r=byId.get(id),ext=a.path.split('.').pop().toLowerCase();
    const expected=/^(png|jpg|jpeg|webp|svg)$/.test(ext)?'image':/^(fbx|glb|gltf)$/.test(ext)?'model':/^(wav|ogg|mp3)$/.test(ext)?'audio':null;
    if(!r||r.source.path!==a.path||r.source.commit!==manifest.sourceCommit||r.properties.format!==ext||a.format!==ext||expected!==a.kind||!a.path.split('/').every(s=>s&&s!=='.'&&s!=='..')||!['RandomDungeonFighter.GraphicsEngine/Content/','ThirdPersonPlatformer/Resources/','RandomDungeonFighter.POC.Godot/art/'].some(p=>a.path.startsWith(p)))errors.push('Invalid preview asset '+id);
  }
  for(const [id,entries] of Object.entries(index.associations)){
    if(!byId.has(id))errors.push('Unknown preview owner '+id);
    for(const a of entries){
      if(!index.assets[a.assetId]||!a.relation)errors.push('Invalid preview association '+id);
      if(a.crop){const {x,y,w,h}=a.crop,s=a.atlasSize;
        if(!s||![x,y,w,h,s.w,s.h].every(Number.isInteger)||x<0||y<0||w<=0||h<=0||x+w>s.w||y+h>s.h||index.assets[a.assetId]?.kind!=='image')errors.push('Invalid atlas crop '+id);
      }
    }
  }
  return errors;
}
export function createPreviewResolver(index,records){
  const byId=new Map(records.map(r=>[r.id,r])),byPath=new Map(Object.entries(index.assets).map(([id,a])=>[a.path,id]));
  return function resolve(record,{maxDepth=2,limit=Infinity}={}){
    const found=[],keys=new Set(),seen=new Set();
    function add(entry){
      const asset=index.assets[entry.assetId];if(!asset)return;
      const key=asset.path+JSON.stringify(entry.crop||null);
      if(keys.has(key))return;keys.add(key);found.push({...asset,...entry});
    }
    function visit(r,depth){
      if(!r||seen.has(r.id)||found.length>=limit)return;seen.add(r.id);
      const id=byPath.get(r.source.path);if(id)add({assetId:id,relation:depth?'Linked record asset':'Source asset'});
      for(const a of index.associations[r.id]||[])add(depth?{...a,relation:'Via '+r.name+': '+a.relation}:a);
      if(depth<maxDepth)for(const ref of r.references||[])visit(byId.get(ref),depth+1);
    }
    visit(record,0);return found.slice(0,limit);
  };
}
