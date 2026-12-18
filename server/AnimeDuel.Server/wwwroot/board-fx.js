/* Board skin + effects for the phone controller. Themes come from the "Atem Duel Board" design mock;
   all gameplay stays in controller.js. No external scripts, no card data. */
(()=>{
const $=id=>document.getElementById(id);
const TH={
atem:{ic:['⚔','❖'],name:'ATEM',sub:'KING OF GAMES',emb:'puz',serif:'Georgia,serif',gl:'☥ ◇ ✦ ◇ ☥ ◇ ✦',atk:'SPELLCASTER STRIKE!',g:'#d9aa4f',g2:'#f6d58c',v:'#8a4dff',v2:'#9a63ff',l:'#5b3fa0',l2:'#8e72d0',d:{bg0:'#06060c',bg1:'#1b1233',b1:'#171027',b2:'#0a0b19',b3:'#120b22',p1:'#2a1b45',p2:'#140e26',p3:'#0e0a1c',f1:'#33206a',f2:'#150d2c'}},
joey:{ic:['♨','♦'],name:'JOEY',sub:'FLAME GAMBLER',emb:'emb-joey',serif:'Impact,"Arial Black",sans-serif',gl:'♦ ♠ ♣ ♥ ✹ ♦ ♠',atk:'FLAME STRIKE!',g:'#f0a040',g2:'#ffd89a',v:'#ff4b3a',v2:'#ff8a6a',l:'#a63a2a',l2:'#c0583f',d:{bg0:'#0a0605',bg1:'#2a120c',b1:'#2a110c',b2:'#120807',b3:'#1f0d09',p1:'#4a1c14',p2:'#240c09',p3:'#180907',f1:'#6a2a1a',f2:'#2a0f0b'}},
pegasus:{ic:['★','✿'],name:'PEGASUS',sub:'CREATOR OF DUEL MONSTERS',emb:'emb-pegasus',serif:'"Comic Sans MS","Chalkboard SE",cursive',gl:'★ ✧ ♪ ✿ ★ ✧ ♪',atk:'TOON STRIKE!',g:'#f2c14e',g2:'#fff0b0',v:'#ff5fb0',v2:'#ff9ad0',l:'#a0408f',l2:'#c25aae',d:{bg0:'#09050b',bg1:'#2a0f2e',b1:'#2e1233',b2:'#150a1c',b3:'#27102c',p1:'#552060',p2:'#2a1030',p3:'#1c0a22',f1:'#6e2a74',f2:'#2c1034'}},
kaiba:{name:'KAIBA',sub:'CEO OF KAIBACORP',emb:'emb-kaiba',serif:'"Segoe UI","Helvetica Neue",Arial,sans-serif',gl:'◢ ◣ ◤ ◥ ◢ ◣ ◤',ic:['◈','◇'],atk:'CYBER STRIKE!',g:'#4fc3ff',g2:'#bfe9ff',v:'#2f7bff',v2:'#7fc4ff',l:'#2a5fa8',l2:'#4a86c8',d:{bg0:'#030812',bg1:'#0c2548',b1:'#0b1d38',b2:'#050d1c',b3:'#08162c',p1:'#16396a',p2:'#0a1c38',p3:'#061124',f1:'#10346a',f2:'#050d1c'}},
weevil:{ic:['⬡','✢'],name:'WEEVIL',sub:'INSECT MASTER',emb:'emb-weevil',serif:'Georgia,serif',gl:'❂ ⬡ ✢ ⬡ ❂ ⬡ ✢',atk:'SWARM STRIKE!',g:'#9ccc3c',g2:'#e0f58a',v:'#4fd05a',v2:'#9af09a',l:'#2f7a35',l2:'#4a9a50',d:{bg0:'#050a06',bg1:'#12281a',b1:'#10231a',b2:'#08140c',b3:'#0d1f12',p1:'#1f4a2a',p2:'#0d2414',p3:'#08170d',f1:'#245a2e',f2:'#0d2a16'}},
bonz:{ic:['☠','✝'],name:'BONZ',sub:'ZOMBIE MASTER',emb:'emb-bonz',serif:'"Palatino Linotype","Book Antiqua",serif',gl:'☠ ✝ ☽ ☠ ✝ ☽ ☠',atk:'HAUNTING STRIKE!',g:'#6fd6c8',g2:'#c9fff4',v:'#3fd0c0',v2:'#8af0e0',l:'#2a7a76',l2:'#4a9a96',d:{bg0:'#050a0b',bg1:'#10282b',b1:'#0f2528',b2:'#081416',b3:'#0c1e21',p1:'#1d4a4c',p2:'#0b2426',p3:'#07171a',f1:'#1f5b5c',f2:'#0a2a2c'}}};
TH.atem.env='motes';TH.joey.env='embers';TH.pegasus.env='sparkle';TH.weevil.env='fireflies';TH.bonz.env='wisps';TH.kaiba.env='data';TH.atem.fl='fil';TH.joey.fl='flame';TH.pegasus.fl='star';TH.weevil.fl='leaf';TH.bonz.fl='iron';TH.kaiba.fl='tech';
TH.pegasus.wmc='#b0602a';
TH.atem2=Object.assign({},TH.atem,{env:'dust',sub:'THE PHARAOH',gl:'☥ ✦ ◬ ✦ ☥ ✦ ◬',fl:'fil',wmc:'#6b4a14',g:'#e0b24a',g2:'#ffe08a',v:'#2f5fd0',v2:'#6f9bff',l:'#8a6a2a',l2:'#b08a3a',serif:'Georgia,serif',d:{bg0:'#0a0703',bg1:'#2a1c0a',b1:'#2b1d0c',b2:'#120c05',b3:'#21160a',p1:'#4a3314',p2:'#241808',p3:'#1a1206',f1:'#7a5a22',f2:'#2a1c0a'}});
TH.joey2=Object.assign({},TH.joey,{env:'rain',sub:'STREET DUELIST',emb:'emb-joey2',gl:'▮ ▯ ▮ ★ ▮ ▯ ▮',fl:'rivet',atk:'FLAME STRIKE!',ic:['✕','▢'],serif:'Impact,"Arial Black",sans-serif',g:'#ffcf4a',g2:'#fff0a8',v:'#ff7a3a',v2:'#ffb07a',l:'#59606c',l2:'#808a98',d:{bg0:'#07080a',bg1:'#1d2229',b1:'#1e232b',b2:'#0c0e12',b3:'#171b21',p1:'#3a414d',p2:'#1b1f26',p3:'#101318',f1:'#2a2f38',f2:'#12151a'}});

const WMs=(()=>{const WM={atem:'<path d="M50 100L6 24H94Z"/><ellipse cx="50" cy="52" rx="18" ry="11"/><circle cx="50" cy="52" r="5" fill="COL"/>',joey:'<path d="M50 6C60 30 82 40 78 66C76 84 62 98 50 98C36 98 22 84 22 66C22 50 34 44 38 28C44 38 47 22 50 6Z"/><ellipse cx="50" cy="76" rx="10" ry="5"/><circle cx="50" cy="76" r="3" fill="COL"/>',pegasus:'<circle cx="50" cy="52" r="42"/><path d="M12 52Q50 14 88 52Q50 90 12 52Z"/><circle cx="50" cy="52" r="14"/><circle cx="50" cy="52" r="5" fill="COL"/><path d="M50 67V98"/>',weevil:'<path d="M50 6L88 28V76L50 98L12 76V28Z"/><ellipse cx="50" cy="60" rx="9" ry="22"/><path d="M41 50Q18 36 22 60Q30 68 42 62ZM59 50Q82 36 78 60Q70 68 58 62Z"/>',kaiba:'<path d="M50 4L92 52L50 100L8 52Z"/><path d="M22 52Q50 28 78 52Q50 76 22 52Z"/><circle cx="50" cy="52" r="10" fill="COL"/>',bonz:'<path d="M50 6C26 6 14 24 14 44C14 58 22 66 30 70V86H70V70C78 66 86 58 86 44C86 24 74 6 50 6Z"/><ellipse cx="36" cy="46" rx="9" ry="11"/><ellipse cx="64" cy="46" rx="9" ry="11"/><path d="M50 56L44 68H56ZM38 86V76M46 86V76M54 86V76M62 86V76"/>'};
WM.atem2='<circle cx="50" cy="34" r="14"/><path d="M50 12V4M50 56V64M28 34H20M72 34H80M34 18L28 12M66 18L72 12M34 50L28 56M66 50L72 56"/><path d="M6 100L50 52L94 100Z"/>';WM.joey2='<path d="M50 8L58 34H86L63 50L72 78L50 61L28 78L37 50L14 34H42Z"/><path d="M10 96H90M10 86H90"/>';
return WM})();
const SYMS="<symbol id=\"puz\" viewBox=\"0 0 100 104\"><circle cx=\"50\" cy=\"8\" r=\"6\" fill=\"none\" stroke=\"#d9aa4f\" stroke-width=\"3\"/><path d=\"M50 14V22\" stroke=\"#d9aa4f\" stroke-width=\"3\"/><path d=\"M50 100L6 24H94Z\" fill=\"#d9aa4f\" stroke=\"#fff3c9\" stroke-width=\"3\" stroke-linejoin=\"round\"/><path d=\"M50 84L22 32H78Z\" fill=\"#8f6a28\"/><ellipse cx=\"50\" cy=\"52\" rx=\"18\" ry=\"11\" fill=\"#150d2c\" stroke=\"#fff3c9\" stroke-width=\"3\"/><circle cx=\"50\" cy=\"52\" r=\"6\" fill=\"#8a4dff\"/><circle cx=\"50\" cy=\"52\" r=\"2.4\" fill=\"#fff\"/><path d=\"M50 66V78M40 64L34 74M60 64L66 74\" stroke=\"#150d2c\" stroke-width=\"2.5\"/></symbol><symbol id=\"emb-kaiba\" viewBox=\"0 0 100 104\"><path d=\"M50 4L92 52L50 100L8 52Z\" style=\"fill:rgb(var(--t-g) / .2);stroke:rgb(var(--t-g));stroke-width:4\"/><path d=\"M22 52Q50 28 78 52Q50 76 22 52Z\" style=\"fill:#e8f6ff;stroke:rgb(var(--t-g));stroke-width:3\"/><circle cx=\"50\" cy=\"52\" r=\"11\" style=\"fill:rgb(var(--t-v))\"/><circle cx=\"50\" cy=\"52\" r=\"4.5\" fill=\"#031020\"/></symbol><symbol id=\"emb-joey2\" viewBox=\"0 0 100 104\"><rect x=\"8\" y=\"14\" width=\"84\" height=\"78\" rx=\"3\" style=\"fill:rgb(var(--t-g) / .15);stroke:rgb(var(--t-g));stroke-width:4\"/><path d=\"M8 40H92M8 66H92M36 14V40M64 40V66M36 66V92\" style=\"stroke:rgb(var(--t-g));stroke-width:3;fill:none\"/><path d=\"M50 44L54 55H66L56 62L60 74L50 67L40 74L44 62L34 55H46Z\" style=\"fill:rgb(var(--t-v))\"/></symbol><symbol id=\"emb-joey\" viewBox=\"0 0 100 104\"><path style=\"fill:rgb(var(--t-g))\" d=\"M50 4C60 28 82 38 78 64C76 84 62 98 50 98C36 98 22 84 22 64C22 48 34 42 38 26C44 36 47 20 50 4Z\"/><path style=\"fill:rgb(var(--t-v))\" d=\"M50 42C56 56 66 62 64 74C63 84 57 90 50 90C43 90 37 84 36 74C36 66 42 60 44 52C47 56 49 50 50 42Z\"/><ellipse cx=\"50\" cy=\"76\" rx=\"9\" ry=\"5\" fill=\"#150808\"/><circle cx=\"50\" cy=\"76\" r=\"2.6\" fill=\"#fff\"/></symbol><symbol id=\"emb-pegasus\" viewBox=\"0 0 100 104\"><circle cx=\"50\" cy=\"52\" r=\"42\" style=\"fill:rgb(var(--t-g) / .25);stroke:rgb(var(--t-g));stroke-width:4\"/><path d=\"M12 52Q50 14 88 52Q50 90 12 52Z\" style=\"fill:#fff3d6;stroke:rgb(var(--t-g));stroke-width:3\"/><circle cx=\"50\" cy=\"52\" r=\"15\" style=\"fill:rgb(var(--t-v))\"/><circle cx=\"50\" cy=\"52\" r=\"6\" fill=\"#150a14\"/><path d=\"M50 67V96\" style=\"stroke:rgb(var(--t-g));stroke-width:4\"/></symbol><symbol id=\"emb-weevil\" viewBox=\"0 0 100 104\"><path d=\"M50 6L88 28V76L50 98L12 76V28Z\" style=\"fill:rgb(var(--t-g) / .2);stroke:rgb(var(--t-g));stroke-width:4\"/><ellipse cx=\"50\" cy=\"60\" rx=\"9\" ry=\"22\" style=\"fill:rgb(var(--t-g))\"/><path d=\"M41 50Q18 36 22 60Q30 68 42 62Z M59 50Q82 36 78 60Q70 68 58 62Z\" style=\"fill:rgb(var(--t-v) / .85)\"/><path d=\"M46 40Q42 28 36 24M54 40Q58 28 64 24\" style=\"stroke:rgb(var(--t-g));stroke-width:3;fill:none\"/></symbol><symbol id=\"emb-bonz\" viewBox=\"0 0 100 104\"><path d=\"M50 6C26 6 14 24 14 44C14 58 22 66 30 70V86H70V70C78 66 86 58 86 44C86 24 74 6 50 6Z\" style=\"fill:rgb(var(--t-g2));stroke:rgb(var(--t-g));stroke-width:3\"/><ellipse cx=\"36\" cy=\"46\" rx=\"9\" ry=\"11\" fill=\"#07161a\"/><ellipse cx=\"64\" cy=\"46\" rx=\"9\" ry=\"11\" fill=\"#07161a\"/><circle cx=\"36\" cy=\"48\" r=\"3\" style=\"fill:rgb(var(--t-v))\"/><circle cx=\"64\" cy=\"48\" r=\"3\" style=\"fill:rgb(var(--t-v))\"/><path d=\"M50 56L44 68H56Z\" fill=\"#07161a\"/><path d=\"M38 86V76M46 86V76M54 86V76M62 86V76\" style=\"stroke:rgb(var(--t-g));stroke-width:3\"/></symbol>";
document.body.insertAdjacentHTML('beforeend','<svg width="0" height="0" style="position:absolute" aria-hidden="true">'+SYMS+'</svg>');
const rgbT=h=>{const n=parseInt(h.slice(1),16);return (n>>16&255)+' '+(n>>8&255)+' '+(n&255)};
const wmURI=(k,col)=>'url("data:image/svg+xml,'+encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 104" fill="none" stroke="'+col+'" stroke-width="2">'+(WMs[k]||WMs.atem).replace(/COL/g,col)+'</svg>')+'")';
const FS='<svg viewBox="0 0 48 48" fill="none" stroke="currentColor">',FE='</svg>';
const FLS={
 fil:FS+'<path d="M3 45V14Q3 3 14 3H45" stroke-width="2"/><path d="M9 45V19Q9 9 19 9H45" stroke-width="1" opacity=".5"/><circle cx="12" cy="12" r="3" fill="currentColor"/>'+FE,
 tech:FS+'<path d="M3 45V12L12 3H45" stroke-width="2"/><path d="M9 45V17L17 9H45" stroke-width="1" opacity=".55"/><rect x="12" y="12" width="6" height="6" fill="currentColor"/>'+FE,
 flame:FS+'<path d="M3 45V20Q3 6 20 3H45" stroke-width="2"/><path d="M14 8Q20 16 15 22Q24 18 20 8Z" fill="currentColor"/>'+FE,
 rivet:FS+'<path d="M3 45V3H45" stroke-width="4"/><circle cx="8" cy="8" r="2.6" fill="currentColor"/><circle cx="8" cy="28" r="2.2" fill="currentColor"/><circle cx="28" cy="8" r="2.2" fill="currentColor"/>'+FE,
 star:FS+'<path d="M3 45V16Q3 3 16 3H45" stroke-width="2"/><path d="M16 7L18.2 13H24L19.4 16.6L21.2 22.4L16 19L10.8 22.4L12.6 16.6L8 13H13.8Z" fill="currentColor"/>'+FE,
 leaf:FS+'<path d="M3 45V14Q3 3 14 3H45" stroke-width="2"/><path d="M16 6Q27 4 29 15Q18 17 16 6Z" fill="currentColor"/><path d="M6 16Q4 27 15 29Q17 18 6 16Z" fill="currentColor"/>'+FE,
 iron:FS+'<path d="M3 45V10L10 3H45" stroke-width="2"/><path d="M15 9V22M9 15H21" stroke-width="2.4"/>'+FE};
let cur='atem';
const reduce=matchMedia('(prefers-reduced-motion:reduce)').matches;
// ---- decorations inside the duel panel
const panel=$('duelPanel');
['tl','tr','bl','br'].forEach(c=>{const s=document.createElement('span');s.className='fl '+c;panel.append(s)});
[['meCap',''],['oppCap','opp']].forEach(([id])=>{const cap=$(id);if(!cap)return;
 const av=document.createElementNS('http://www.w3.org/2000/svg','svg');av.setAttribute('class','av');av.innerHTML='<use href="#puz"/>';cap.prepend(av);
 const bar=document.createElement('span');bar.className='bar';bar.innerHTML='<i></i>';cap.append(bar)});
document.querySelectorAll('#phaseStrip span').forEach(s=>{if(s.textContent==='M1')s.textContent='MP1';if(s.textContent==='M2')s.textContent='MP2'});
// ---- theme
window.applyBoardTheme=function(k){const t=TH[k];if(!t)return;cur=k;const st=document.documentElement.style,set=(n,v)=>st.setProperty(n,v);
 ['g','g2','v','v2','l','l2'].forEach(n=>set('--t-'+n,rgbT(t[n])));
 Object.entries(t.d).forEach(([n,v])=>set('--t-'+n,v));set('--t-p3r',rgbT(t.d.p3));set('--t-serif',t.serif);set('--t-wm',wmURI(k,t.wmc||t.g));
 panel.querySelectorAll('.fl').forEach(e=>e.innerHTML=FLS[t.fl||'fil']);
 document.querySelectorAll('.cap .av use').forEach(u=>u.setAttribute('href','#'+t.emb));
 env.type=t.env;envInit()};
// ---- environment particles (behind the board)
const env={type:'motes',ps:[],cv:null,cx:null,run:true};
const ENV={motes:{n:36,r:[1,2.4],vx:.1,vy:-.12,tw:1},dust:{n:46,r:[.6,1.6],vx:.25,vy:.05,tw:.6},sparkle:{n:34,r:[1,3],vx:.05,vy:-.08,tw:2},fireflies:{n:26,r:[1.5,3],vx:.2,vy:.2,tw:2,wob:1},wisps:{n:24,r:[2,5],vx:.05,vy:-.25,tw:.8},embers:{n:40,r:[.8,2.2],vx:.1,vy:-.7,tw:1.2},rain:{n:60,len:14,vx:-.8,vy:5,line:1},data:{n:40,len:20,vx:0,vy:2.2,line:1}};
function envInit(){const c=env.cv;if(!c)return;c.width=panel.clientWidth||innerWidth;c.height=panel.clientHeight||innerHeight;const e=ENV[env.type]||ENV.motes;
 env.ps=Array.from({length:e.n},()=>({x:Math.random()*c.width,y:Math.random()*c.height,k:Math.random(),ph:Math.random()*6.28,r:e.r?e.r[0]+Math.random()*(e.r[1]-e.r[0]):1,s:.5+Math.random()}))}
env.cv=document.createElement('canvas');env.cv.id='envfx';panel.prepend(env.cv);env.cx=env.cv.getContext('2d');
let last=0;
function envTick(t){requestAnimationFrame(envTick);if(reduce||document.hidden||t-last<33||!panel||panel.classList.contains('hidden'))return;last=t;
 const c=env.cv,x=env.cx,e=ENV[env.type]||ENV.motes,th=TH[cur];if(c.width!==panel.clientWidth)envInit();x.clearRect(0,0,c.width,c.height);
 x.fillStyle=x.strokeStyle=th.g2;
 for(const p of env.ps){p.x+=(e.vx+(e.wob?Math.sin(t/700+p.ph)*.4:0))*p.s;p.y+=e.vy*p.s;
  if(p.y<-20)p.y=c.height+10;if(p.y>c.height+20)p.y=-10;if(p.x<-20)p.x=c.width+10;if(p.x>c.width+20)p.x=-10;
  if(e.line){x.globalAlpha=.35*p.s;x.lineWidth=1;x.beginPath();x.moveTo(p.x,p.y);x.lineTo(p.x+e.vx*e.len/e.vy,p.y-e.len);x.stroke()}
  else{x.globalAlpha=.25+.55*Math.abs(Math.sin(t/900*(e.tw||1)+p.ph));x.beginPath();x.arc(p.x,p.y,p.r,0,6.283);x.fill()}}
 x.globalAlpha=1}
requestAnimationFrame(envTick);
addEventListener('resize',()=>setTimeout(envInit,200));
// ---- burst canvas (hits, summons)
const bc=document.createElement('canvas');bc.id='burstfx';document.body.append(bc);const bx=bc.getContext('2d');let bp=[],bOn=false;
function size(){bc.width=innerWidth;bc.height=innerHeight}size();addEventListener('resize',size);
window.fxBurst=function(x,y,col,n){if(reduce)return;for(let i=0;i<n;i++){const a=Math.random()*6.283,s=1+Math.random()*5;bp.push({x,y,vx:Math.cos(a)*s,vy:Math.sin(a)*s-1,l:1,d:.012+Math.random()*.02,r:1+Math.random()*2.5,c:col})}if(!bOn){bOn=true;requestAnimationFrame(bTick)}};
function bTick(){bx.clearRect(0,0,bc.width,bc.height);bp=bp.filter(p=>p.l>0);for(const p of bp){p.x+=p.vx;p.y+=p.vy;p.vy+=.08;p.vx*=.985;p.l-=p.d;bx.globalAlpha=Math.max(0,p.l);bx.fillStyle=p.c;bx.beginPath();bx.arc(p.x,p.y,p.r,0,6.283);bx.fill()}bx.globalAlpha=1;if(bp.length)requestAnimationFrame(bTick);else{bOn=false;bx.clearRect(0,0,bc.width,bc.height)}}
// ---- LP bars, hit effects, plate shatter at 0
const rerun=(e,c)=>{e.classList.remove(c);void e.offsetWidth;e.classList.add(c)};
function shatter(pl,red){const r=pl.getBoundingClientRect();if(!r.width||pl.dataset.broken)return;pl.dataset.broken=1;
 const COLS=6,ROWS=2,pts=[];for(let j=0;j<=ROWS;j++){pts[j]=[];for(let i=0;i<=COLS;i++){const ex=i===0||i===COLS,ey=j===0||j===ROWS;pts[j][i]=[i/COLS*r.width+(ex?0:(Math.random()-.5)*r.width/COLS*.8),j/ROWS*r.height+(ey?0:(Math.random()-.5)*r.height/ROWS*.8)]}}
 const cx=r.width/2,cy=r.height/2;
 for(let j=0;j<ROWS;j++)for(let i=0;i<COLS;i++){const q=[pts[j][i],pts[j][i+1],pts[j+1][i+1],pts[j+1][i]];
  const xs=q.map(v=>v[0]),ys=q.map(v=>v[1]),x0=Math.min(...xs),y0=Math.min(...ys),w=Math.max(...xs)-x0,hh=Math.max(...ys)-y0,s=document.createElement('div');
  s.style.cssText='position:fixed;z-index:60;pointer-events:none;overflow:hidden;left:'+(r.left+x0)+'px;top:'+(r.top+y0)+'px;width:'+w+'px;height:'+hh+'px;clip-path:polygon('+q.map(v=>(v[0]-x0)+'px '+(v[1]-y0)+'px').join(',')+')';
  const c=pl.cloneNode(true);c.querySelectorAll('[id]').forEach(e=>e.removeAttribute('id'));c.classList.remove('hurt');c.style.cssText='position:absolute;left:'+(-x0)+'px;top:'+(-y0)+'px;width:'+r.width+'px;height:'+r.height+'px;margin:0;animation:none;visibility:visible';s.append(c);document.body.append(s);
  const mx=x0+w/2-cx,my=y0+hh/2-cy,d=Math.hypot(mx,my)||1,sp=50+Math.random()*120,dx=mx/d*sp,dy=my/d*sp*.6-(20+Math.random()*40),fall=80+Math.random()*160,rot=(Math.random()-.5)*480;
  s.animate([{transform:'translate(0,0) rotate(0)',opacity:1},{transform:'translate('+dx*.5+'px,'+dy+'px) rotate('+rot*.4+'deg)',opacity:1,offset:.3},{transform:'translate('+dx+'px,'+(dy+fall)+'px) rotate('+rot+'deg)',opacity:0}],{duration:900+Math.random()*500,easing:'cubic-bezier(.3,.1,.6,1)'}).onfinish=()=>s.remove()}
 pl.style.visibility='hidden';fxBurst(r.left+r.width/2,r.top+r.height/2,red?'#ff5a44':TH[cur].v2,70);if(navigator.vibrate)navigator.vibrate([30,20,30,20,140])}
const lastLp={};
function watchLp(id){const n=$(id),cap=n&&n.closest('.cap');if(!n)return;
 const upd=()=>{const v=parseInt(n.textContent,10);if(isNaN(v))return;const from=lastLp[id];lastLp[id]=v;
  cap.style.setProperty('--pct',Math.max(0,Math.min(100,v/80)));
  if(v>0&&cap.dataset.broken){delete cap.dataset.broken;cap.style.visibility=''}
  if(from!==undefined&&v<from){const dmg=from-v,big=dmg>=1000||v===0;panel.classList.toggle('big',big);rerun(panel,'shake');rerun(cap,'hurt');
   const r=cap.getBoundingClientRect();fxBurst(r.left+r.width/2,r.top+r.height/2,'#ff3b2a',big?80:40);
   if(v===0)setTimeout(()=>shatter(cap,id==='meLp'),380);else if(navigator.vibrate)navigator.vibrate(big?[60,40,90]:[40])}};
 new MutationObserver(upd).observe(n,{childList:true,characterData:true,subtree:true});upd()}
watchLp('meLp');watchLp('oppLp');
// ---- phase strip: mark finished phases
const strip=$('phaseStrip');
function marks(){const sp=[...strip.children];const i=sp.findIndex(s=>s.classList.contains('on'));sp.forEach((s,k)=>{const d=i>=0&&k<i;if(s.classList.contains('done')!==d)s.classList.toggle('done',d)})}
new MutationObserver(marks).observe(strip,{attributes:true,attributeFilter:['class'],subtree:true});marks();
// ---- themed battle banner
const ob=window.banner;if(typeof ob==='function')window.banner=(t,o)=>ob(t==='Battle Phase'&&!o&&TH[cur]?TH[cur].atk:t,o);
// ---- pick a theme that matches the chosen pack
const PACK_THEME={yugi:'atem',joey:'joey',pegasus:'pegasus',kaiba:'kaiba',weevil:'weevil',bonz:'bonz'};
const deck=$('deck');if(deck)deck.addEventListener('change',()=>{const t=PACK_THEME[deck.value];if(t&&typeof setTheme==='function')setTheme(t)});
applyBoardTheme(document.body.dataset.theme||'atem');
})();
