export const topics = ['developer-tools','local-llm','windows','mcp','android','rag','automation','roblox'];
export const tasks = {
    'text-generation':'Text generation', 'image-text-to-text':'Vision + language',
    'text-to-image':'Text to image', 'automatic-speech-recognition':'Speech recognition',
    'text-to-speech':'Text to speech', 'feature-extraction':'Embeddings', 'text-ranking':'Reranking',
    'image-classification':'Image classifier', 'text-classification':'Text classifier',
    'object-detection':'Object detection', 'image-to-text':'Image to text', 'translation':'Translation',
    'text-to-video':'Text to video', 'audio-classification':'Audio classifier',
    'image-to-image':'Image to image', 'sentence-similarity':'Sentence similarity'
};
export function day(t) {
    const d=new Date(t);
    return [d.getFullYear(), d.getMonth()+1,d.getDate()].map(x=>String(x).padStart(2,'0')).join('-');
}
export function idOK(id){
    return typeof id==='string' && /^[\w-][\w.-]{0,70}\/[\w-][\w.-]{0,110}$/.test(id) && !id.includes('..');
}
export const urlOf = (source,id) => idOK(id) ? (source==='gh'?'https://github.com/':'https://huggingface.co/')+id : '';
const clean = (s,n=130)=>String(s||'').replace(/[\x00-\x1f\x7f\u202a-\u202e\u2066-\u2069]/g,' ').replace(/\s+/g,' ').trim().slice(0,n);
function valid(id) {
    return idOK(id) && !/(?:^|[-._/])(?:test\d*|testrepo|nsfw|porn|hentai|onlyfans|checkpoint|tmp|dummy|adult|nude|xxx|malware)(?:[-._/]|$)/i.test(id);
}
async function getJSON(url) {
    const cancel=new AbortController();
    const timer=setTimeout(()=>cancel.abort(),12000);
    try {
        const res=await fetch(url,{credentials:'omit',referrerPolicy:'no-referrer',redirect:'error',cache:'no-store',signal:cancel.signal});
        if(!res.ok) throw Error(String(res.status));
        return await res.json();
    } finally { clearTimeout(timer); }
}
function hash(s) {
    let n=0x811c9dc5;
    for(const c of s)n=Math.imul(n^c.charCodeAt(0),0x01000193);
    return (n>>>0)/4294967296;
}
function distinct(records) {
    const owners = new Set(), out=[];
    for(const row of records) {
        const owner=row.id.split('/')[0].toLowerCase();
        if(!owners.has(owner)){owners.add(owner);out.push(row);}
        if(out.length===9)break;
    }
    return out;
}
async function github(now,topic) {
    const stamp=day(now), rot=Math.floor(Date.parse(stamp)/86400000);
    const pool=topic==='mix' ? [['developer-tools','automation'][rot%2],['local-llm','mcp','rag'][rot%3],['windows','android','windows','roblox'][rot%4]] : [topic];
    const oldest=day(now-45*86400000);
    const sets=await Promise.allSettled(pool.map(async tag=>{
        if(!topics.includes(tag)) throw Error('Unknown topic');
        const q='topic:'+tag+' archived:false fork:false pushed:>='+oldest+' stars:>='+(tag==='roblox'?15:80);
        const data=await getJSON('https://api.github.com/search/repositories?'+new URLSearchParams({q,sort:'updated',order:'desc',per_page:'60'}));
        return data.items.filter(x=>valid(x.full_name) && !x.archived && !x.fork && !x.private && x.description && x.language &&
            !/(?:awesome-|spam|cheat|exploit|keygen|cracked|blackhat|executor|nsfw|hentai|malware|hacktool|bypass)/i.test(x.full_name+' '+x.description))
            .map(x=>({id:x.full_name,desc:clean(x.description),tag:clean(x.language,24),stars:Number(x.stargazers_count)||0,
                score:Math.log10(1+x.stargazers_count)+hash(stamp+'|'+x.full_name)*2.6}))
            .sort((a,b)=>b.score-a.score).map(({score,...row})=>row);
    }));
    const lists=sets.filter(s=>s.status==='fulfilled').map(s=>s.value);
    const ordered=[];
    for(let i=0;i<60;i++)for(const list of lists)if(list[i])ordered.push(list[i]);
    return distinct(ordered);
}
async function huggingFace(now,task) {
    const query=new URLSearchParams({sort:'createdAt',direction:'-1',limit:'240'});
    for(const field of ['createdAt','pipeline_tag','gated','private','tags'])query.append('expand[]',field);
    if(task!=='all') {
        if(!Object.hasOwn(tasks,task)) throw Error('Unknown task');
        query.set('filter',task);
    }
    const data=await getJSON('https://huggingface.co/api/models?'+query);
    const models=data.filter(m=>valid(m.id) && m.private===false && m.gated===false &&
        Object.hasOwn(tasks,m.pipeline_tag) && (task==='all'||m.pipeline_tag===task) &&
        !/(?:nsfw|explicit|porn|nude|hentai|gore|adult)/i.test((m.tags||[]).join(' ')) &&
        !/(?:testrepo|^test|slidertest|checkpoint[-_]\d+|^tmp[-_]|^myawesomemodel|^untitled)/i.test(m.id.split('/')[1]) &&
        Date.parse(m.createdAt)<=now+300000 && Date.parse(m.createdAt)>now-7*86400000)
        .sort((a,b)=>Date.parse(b.createdAt)-Date.parse(a.createdAt));
    return distinct(models.map(m=>({id:m.id,tag:tasks[m.pipeline_tag],created:Date.parse(m.createdAt)})));
}
export async function loadFeed(source,filter,now=Date.now()){
    const items=await (source==='gh'?github(now,filter):huggingFace(now,filter));
    if(!items.length)throw Error('No matching public results');
    return {filter,at:now,items};
}
