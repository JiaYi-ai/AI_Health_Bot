const url='', publishableKey='';
const $=id=>document.getElementById(id);
const story=$('story'), node=$('node'), source=$('source'), statusLine=$('statusText');
const colors=['#bdfa85','#a99aff','#74daed'];
let graph, ticket=0, counts=[], selected;
games.forEach((g,i)=>{
  story.add(new Option(g.title,i));
  const a=document.createElement('a');
  a.href='#stats';
  a.innerHTML='<small>'+g.id.toUpperCase()+'</small><h3>'+g.title+'</h3>'+g.nodes.length+' nodes · 2 endings ↗';
  a.onclick=()=>{story.value=i;switchStory()};
  $('library').append(a);
});
function switchStory(){
  node.replaceChildren();
  games[story.value].nodes.forEach((n,i)=>{if(n.choices.length)node.add(new Option(n.id,i))});
  if(story.value==='0')node.value=3;
  refresh();
}
function draw(){
  graph?.destroy();
  $('ring').hidden=!window.Chart||!counts.some(Boolean);
  if(!$('ring').hidden)graph=new Chart($('chart'),{
    type:'doughnut',data:{labels:selected.choices.map(c=>c.label),
    datasets:[{data:counts,backgroundColor:colors,borderColor:'#192636',borderWidth:4}]},
    options:{animation:false,cutout:'68%',plugins:{legend:{display:false}}}
  });
}
function render(sample,focus){
  const total=counts.reduce((a,b)=>a+b,0);
  statusLine.textContent=(sample?'Sample · local simulation':'Supabase · fetched '+new Date().toLocaleTimeString())+' · '+total+' first choices';
  $('rows').replaceChildren();
  selected.choices.forEach((c,i)=>{
    const pct=total?100*counts[i]/total:0;
    const row=document.createElement('div');
    row.textContent=c.label+'  ·  '+counts[i]+'  /  '+(total?pct.toFixed(1)+'%':'—');
    $('rows').append(row);
    if(sample){
      const b=document.createElement('button');
      b.textContent='+1';b.setAttribute('aria-label','Simulate '+c.label);
      b.onclick=()=>{counts[i]++;render(true,i)};
      row.append(b);if(i===focus)b.focus({preventScroll:true});
    }
    const bar=document.createElement('progress');
    bar.max=100;bar.value=pct;bar.style.accentColor=colors[i];
    bar.setAttribute('aria-label',c.label);row.append(bar);
  });
  draw();
}
async function refresh(){
  const request=++ticket,g=games[story.value],sample=source.value==='Sample';
  selected=g.nodes[node.value];
  $('promptText').textContent=selected.line;
  $('reload').textContent=sample?'Reset sample':'Refresh';
  if(sample){counts=selected.choices.length===3?[65,25,10]:[38,22];render(true);return}
  counts=[];draw();$('rows').replaceChildren();
  if(!url||!publishableKey){statusLine.textContent='Supabase is not configured.';return}
  statusLine.textContent='Fetching first choices…';
  try{
    const r=await fetch(url+'/rest/v1/rpc/stats',{method:'POST',signal:AbortSignal.timeout(8000),
      headers:{apikey:publishableKey,'Content-Type':'application/json'},
      body:JSON.stringify({g:g.id,v:'1.0',n:selected.id})});
    if(!r.ok)throw Error();
    const {rows}=await r.json();
    if(ticket!==request)return;
    counts=selected.choices.map(c=>rows.find(x=>x.choice===c.id).votes);
    render(false);
  }catch{if(ticket===request)statusLine.textContent='Data unavailable. Try Refresh.'}
}
story.onchange=switchStory;
node.onchange=source.onchange=$('reload').onclick=refresh;
switchStory();
