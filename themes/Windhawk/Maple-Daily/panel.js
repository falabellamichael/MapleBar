import {day, idOK, loadFeed, tasks, topics, urlOf} from './feeds.mjs';
import panelCss from './panel.css';
import artwork from './sunset.svg';

// Windhawk runs this in Windows Search. Use its home state, never the query.
const key='maple-daily-v1:', tag='maple-daily-search', installed='windhawk-windows-11-start-menu-styler-style';
const get=id=>document.getElementById(id);
const sources=['gh','hf'], labels={gh:'GitHub',hf:'Hugging Face'};
const base={gh:'mix',hf:'all'};
const defaults=__FIRST_EDITION__;
const read=(name,def)=>{try{return JSON.parse(localStorage.getItem(key+name))??def;}catch{return def;}};
const save=(name,value)=>{try{localStorage.setItem(key+name,JSON.stringify(value));}catch{}};
function validFeed(f){
    return f && Number.isFinite(f.at) && f.at>0 && f.at<=Date.now()+300000 && Array.isArray(f.items) &&
      f.items.length>0 && f.items.length<=9 && f.items.every(row=>idOK(row?.id)&&typeof row.tag==='string');
}
function node(parent,kind,attrs={},text){
    const el=document.createElement(kind);
    for(const [k,v] of Object.entries(attrs))el.setAttribute(k,v);
    if(text!==undefined)el.textContent=text;
    parent?.append(el);
    return el;
}
const host=node(null,'aside',{id:tag,'aria-label':'Maple Daily'});
const ui=host.attachShadow({mode:'open'});
const sheet=node(null,'style',{id:tag+'-layout'},__LAYOUT__);
node(ui,'style',{},panelCss);
const card=node(ui,'div',{id:'daily'});
const banner=node(card,'header',{id:'banner'});
banner.style.backgroundImage='url(data:image/svg+xml;base64,'+artwork+')';
const heading=node(banner,'div');
node(heading,'h1',{},'Maple Daily');
const today=node(heading,'div',{id:'today'});
const collapse=node(banner,'button',{id:'hide',title:'Show the original Windows Search home','aria-label':'Collapse Maple Daily'},'−');
const reopen=node(ui,'button',{id:'reopen'},'Maple Daily');
const lists=node(card,'div',{id:'lists'});
const slots={}, pages={gh:0,hf:0}, filters={}, feeds={}, busy={}, failed={}, retryAt={}, selectors={};
for(const source of sources){
    const box=node(lists,'section',{class:source});
    const head=node(box,'div',{class:'heading'});
    const badge=node(head,'span',{class:'badge','aria-hidden':'true'},source==='gh'?'':'🤗');
    if(source==='gh'){
        const mark=document.createElementNS('http://www.w3.org/2000/svg','svg');
        mark.setAttribute('viewBox','0 0 20 20');
        const line=document.createElementNS(mark.namespaceURI,'path');
        line.setAttribute('d','M5 7V13M5 12C5 9 15 11 15 7M3 5a2 2 0 1 0 4 0a2 2 0 1 0-4 0M13 5a2 2 0 1 0 4 0a2 2 0 1 0-4 0M3 15a2 2 0 1 0 4 0a2 2 0 1 0-4 0');
        line.setAttribute('fill','none');line.setAttribute('stroke','currentColor');line.setAttribute('stroke-width','1.8');
        mark.append(line);badge.append(mark);
    }
    node(head,'h2',{},source==='gh'?'GitHub picks':'New on Hugging Face');
    const pager=node(head,'button',{class:'pager','aria-label':'Next '+labels[source]+' picks'});
    pager.onclick=()=>{pages[source]++;render(source);};
    slots[source]={box,pager};
}
const options=node(card,'div',{id:'options',hidden:''});
const foot=node(card,'footer');
const status=node(foot,'span',{id:'status','aria-live':'polite'});
const tune=node(foot,'button',{'aria-expanded':'false','aria-controls':'options'},'Filters');
const refresh=node(foot,'button',{title:'Refresh both feeds'},'Refresh');
for(const source of sources){
    const label=node(options,'label',{},source==='gh'?'GitHub topic':'Model task');
    const sel=selectors[source]=node(label,'select');
    const choices=source==='gh'?{mix:'Daily mix',...Object.fromEntries(topics.map(s=>[s,({'developer-tools':'Developer tools','local-llm':'Local AI',windows:'Windows',mcp:'MCP',rag:'RAG',android:'Android',roblox:'Roblox',automation:'Automation'})[s]]))}:{all:'All tasks',...tasks};
    for(const [id,text] of Object.entries(choices))node(sel,'option',{value:id},text);
    const chosen=read(source+'-filter',base[source]);
    filters[source]=sel.value=Object.hasOwn(choices,chosen)?chosen:base[source];
    const cache=read(source+'-edition',null);
    feeds[source]=validFeed(cache)?cache:defaults[source];
    sel.onchange=()=>{
        filters[source]=sel.value;
        save(source+'-filter',sel.value);
        update(source,true);
    };
}
node(options,'p',{id:'info'},'Active public repositories and recently created models. Updates on the first search visit each day.');
tune.onclick=()=>{
    options.hidden=!options.hidden;
    tune.textContent=options.hidden?'Filters':'Done';
    tune.setAttribute('aria-expanded',String(!options.hidden));
};
const time=t=>new Date(t).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'});
const stamp=t=>day(t)===day(Date.now())?time(t):new Date(t).toLocaleDateString(undefined,{month:'short',day:'numeric'});
function age(t){
    const mins=Math.max(0,Math.floor((Date.now()-t)/60000));
    return mins<1?'new':mins<60?mins+'m':mins<1440?Math.floor(mins/60)+'h':Math.floor(mins/1440)+'d';
}
function footer(){
    const stale=sources.filter(s=>failed[s]);
    refresh.disabled=sources.some(s=>busy[s]);
    status.textContent=refresh.disabled?'Updating…':stale.length?(stale.length===2?'Saved picks':(stale[0]==='hf'?'HF':'GitHub')+' saved'):'Updated '+stamp(Math.min(feeds.gh.at,feeds.hf.at));
    status.title=sources.map(s=>labels[s]+' • '+stamp(feeds[s].at)+(failed[s]?' • '+failed[s]:'')).join('\n');
    today.textContent=new Date().toLocaleDateString('en-US',{weekday:'long',month:'short',day:'numeric'});
}
function render(s){
    const {box,pager}=slots[s], data=feeds[s];
    const total=Math.ceil(data.items.length/3);
    pages[s]%=total;
    pager.replaceChildren((pages[s]+1)+' / '+total);
    node(pager,'b',{'aria-hidden':'true'},'›');
    pager.hidden=total===1;
    for(const old of box.querySelectorAll('.row'))old.remove();
    for(const row of data.items.slice(pages[s]*3,pages[s]*3+3)){
        const url=urlOf(s,row.id);
        if(!url)continue;
        const [owner,title]=row.id.split('/'), gh=s==='gh';
        const detail=gh?(row.desc||''):owner+' · '+new Date(row.created).toLocaleString();
        const link=node(box,'a',{class:'row',href:url,target:'_blank',rel:'noopener noreferrer',title:row.id+'\n'+row.tag+' · '+detail});
        const line=node(link,'div',{class:'line'});
        node(line,'span',{class:'name'},gh?row.id:title);
        node(line,'span',{class:'meta'},gh?'★ '+new Intl.NumberFormat('en',{notation:'compact',maximumFractionDigits:1}).format(row.stars):age(row.created));
        const note=node(link,'div',{class:'note'});
        node(note,'span',{class:'lang'},row.tag);
        note.append('  ·  '+(gh?detail:owner));
        link.onclick=ev=>{
            if(ev.ctrlKey||ev.shiftKey||ev.altKey||ev.metaKey)return;
            const api=window.WSB?.Host;
            if(typeof api?.launchUrlWithDefaultBrowserAsync!=='function')return;
            ev.preventDefault();
            const fallback=()=>window.open(url,'_blank','noopener,noreferrer');
            try{Promise.resolve(api.launchUrlWithDefaultBrowserAsync(url)).then(ok=>{if(ok===false)fallback();},fallback);}
            catch{fallback();}
        };
    }
    footer();
}
async function update(s,manual=false){
    const now=Date.now(),filter=filters[s];
    if(busy[s]||(!manual && (retryAt[s]>now ||
        (feeds[s].filter===filter && day(feeds[s].at)===day(now) && validFeed(read(s+'-edition',null))))))return;
    busy[s]=selectors[s].disabled=true;
    footer();
    try{
        const fresh=await loadFeed(s,filter,now);
        if(!live||!validFeed(fresh))return;
        feeds[s]=fresh;
        save(s+'-edition',fresh);
        retryAt[s]=new Date(now).setHours(24,0,0,0);
        pages[s]=0;
        failed[s]='';
        render(s);
    }catch{
        retryAt[s]=now+30*60000;
        failed[s]='Last refresh failed. Showing saved results.';
        if(feeds[s].filter!==filter) {
            filters[s]=selectors[s].value=feeds[s].filter;
            save(s+'-filter',feeds[s].filter);
        }
    }finally{
        busy[s]=selectors[s].disabled=false;
        footer();
    }
}
refresh.onclick=()=>sources.forEach(s=>update(s,true));
let compact=read('compact',false)===true;
function toggle(value){
    compact=value;save('compact',compact);
    host.toggleAttribute('compact',compact);
    card.hidden=compact;reopen.hidden=!compact;
    if(!compact)tick();
}
collapse.onclick=()=>toggle(true);
reopen.onclick=()=>toggle(false);
function tick(){
    if(!live||!host.isConnected||!get('root')?.classList.contains('zeroInput19H1')||document.hidden||compact)return;
    for(const s of sources){render(s);update(s);}
    requestAnimationFrame(()=>{
        if(live && card.offsetWidth>0 && card.offsetHeight>0)save('layout','maple-visible-'+card.offsetWidth+'x'+card.offsetHeight);
    });
}
let live=true,root,bar,active=false;
const dark=matchMedia('(prefers-color-scheme: dark)');
function sync(){
    if(!get(installed)) {destroy();return;}
    const next=get('root'), target=get('horizontalScrollBar');
    if(!next||!target||!next.contains(target))return;
    if(root!==next||bar!==target) {
        root=next;bar=target;active=false;
        watch.disconnect();
        watch.observe(root,{attributes:true,attributeFilter:['class']});
        watch.observe(bar,{childList:true});
        watch.observe(document.head,{childList:true});
        watch.observe(root.parentElement,{childList:true});
        watch.observe(bar.parentElement,{childList:true});
    }
    if(host.parentElement!==bar)bar.append(host);
    host.toggleAttribute('dark',root.classList.contains('darkTheme')||(!root.classList.contains('lightTheme')&&dark.matches));
    const home=root.classList.contains('zeroInput19H1')&&!root.classList.contains('dismissed');
    if(home!==active){active=home;if(home)tick();}
}
const watch=new MutationObserver(sync);
const start=()=>{if(document.body){watch.observe(document.body,{childList:true,subtree:true});sync();}};
const onVisible=()=>{if(!document.hidden){sync();tick();}};
const interval=setInterval(onVisible,15*60000);
function destroy(){
    if(!live)return;
    live=false;
    watch.disconnect();clearInterval(interval);
    document.removeEventListener('visibilitychange',onVisible);
    document.removeEventListener('DOMContentLoaded',start);
    dark.removeEventListener('change',sync);
    host.remove();sheet.remove();
}
get(tag)?.dispatchEvent(new Event('maple-dispose'));
get(tag+'-layout')?.remove();
document.head.append(sheet);
host.addEventListener('maple-dispose',destroy,{once:true});
document.addEventListener('visibilitychange',onVisible);
dark.addEventListener('change',sync);
for(const s of sources)render(s);
toggle(compact);
if(document.body)start();else document.addEventListener('DOMContentLoaded',start,{once:true});
