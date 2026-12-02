export function validateCatalog(manifest, categories, sourcePaths) {
 const errors=[], ids=new Set(), catIds=new Set(), expected=manifest.collections.flatMap(x=>x.categories);
 if(manifest.schemaVersion!==1||!(/^[0-9a-f]{40}$/).test(manifest.sourceCommit)||manifest.sourceBranch!=="Development")errors.push("Invalid manifest baseline");
 if(expected.length!==41||new Set(expected.map(c=>c.id)).size!==41)errors.push("Expected 41 distinct manifest categories");
 for(const c of categories){if(catIds.has(c.id))errors.push("Duplicate category "+c.id);catIds.add(c.id);const m=expected.find(x=>x.id===c.id);if(!m||m.name!==c.name||m.group!==c.group||!Array.isArray(c.records))errors.push("Invalid category "+c.id);for(const r of c.records||[]){if(ids.has(r.id))errors.push("Duplicate ID "+r.id);ids.add(r.id);if(!r.id.startsWith(c.id.toLowerCase()+":")||!r.name||!r.status||typeof r.properties!=="object"||!r.source||r.source.commit!==manifest.sourceCommit||typeof r.source.path!=="string"||r.source.path.split("/").some(x=>x===".."||!x)||!Array.isArray(r.references))errors.push("Invalid record "+r.id);if(sourcePaths&&!sourcePaths.has(r.source?.path))errors.push("Unknown source "+r.id);}}
 for(const c of expected)if(!catIds.has(c.id))errors.push("Missing category "+c.id);
 for(const c of categories)for(const r of c.records||[])for(const ref of r.references||[])if(!ids.has(ref))errors.push("Broken link "+r.id+" -> "+ref);
 return errors;
}

export function filterRecords(records,query,status=""){const q=query.trim().toLowerCase();return records.filter(r=>(!status||r.status===status)&&(!q||[r.name,r.id,r.source.path,JSON.stringify(r.properties)].join(" ").toLowerCase().includes(q)));}

export function summarize(categories){return {categories:categories.length,records:categories.reduce((n,c)=>n+c.records.length,0),empty:categories.filter(c=>!c.records.length).length,unresolved:categories.reduce((n,c)=>n+c.records.reduce((s,r)=>s+(r.unresolvedReferences?.length||0),0),0)};}
