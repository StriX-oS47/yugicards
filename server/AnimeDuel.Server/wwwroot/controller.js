// Anime Duel player controller (landscape). Flow: tap a hand card -> tap an action -> tap a zone.
const $=id=>document.getElementById(id);
const params=new URLSearchParams(location.search);
$('code').value=(params.get('code')||'').toUpperCase();
let socket=null,playerId=null,stateVersion=0,reconnectTimer=null,manualClose=false,currentPrivate=null,currentPublic=null;
let sel=null;      // {kind:'hand'|'mon'|'st', id}
let mode=null;     // {type:'zone',action,cardId,row} | {type:'target',attackerId}
let peek=null;     // card dict from tapping an opponent card
const prev={phase:null,active:null,lp:{},cells:{}};
const THEME_IDS=['atem','atem2','joey','joey2','pegasus','kaiba','weevil','bonz'];
function setTheme(id){if(!THEME_IDS.includes(id))id='atem';document.body.dataset.theme=id;if(window.applyBoardTheme)applyBoardTheme(id);const picker=$('themePicker');if(picker&&picker.value!==id)picker.value=id;try{localStorage.setItem('animeDuelTheme',id)}catch{}}
setTheme((()=>{try{return localStorage.getItem('animeDuelTheme')||'atem'}catch{return 'atem'}})());
$('themePicker').addEventListener('change',e=>{setTheme(e.target.value);banner(e.target.options[e.target.selectedIndex].text+' ARENA',false)});
const PHASE_CHIP={Draw:'DP',Standby:'SP',Main1:'M1',BattleStart:'BP',BattleStep:'BP',Damage:'BP',BattleEnd:'BP',Main2:'M2',End:'EP'};
const PHASE_BANNER={Draw:'Draw Phase',Standby:'Standby Phase',Main1:'Main Phase 1',BattleStart:'Battle Phase',Main2:'Main Phase 2',End:'End Phase'};

$('code').addEventListener('input',e=>e.target.value=e.target.value.toUpperCase().replace(/[^A-HJ-NP-Z2-9]/g,'').slice(0,6));
let deckInfo={};
function deckValue(){const v=$('deck').value;return v==='random'?'random:'+(+$('rM').value||0)+':'+(+$('rS').value||0)+':'+(+$('rT').value||0):v}
function deckUi(){const v=$('deck').value;$('deckBlurb').textContent=(deckInfo[v]||{}).blurb||'';$('randBox').classList.toggle('hidden',v!=='random');
 const t=(+$('rM').value||0)+(+$('rS').value||0)+(+$('rT').value||0);$('rTotal').textContent='Total '+t+' cards (must be 40-60)';$('rTotal').style.color=t>=40&&t<=60?'':'#ff9a9a';$('joinButton').disabled=v==='random'&&(t<40||t>60)}
['rM','rS','rT'].forEach(i=>$(i).addEventListener('input',deckUi));$('deck').addEventListener('change',deckUi);
fetch('/api/decks').then(r=>r.json()).then(list=>{const s=$('deck');s.innerHTML='';list.forEach(d=>{deckInfo[d.id]=d;const o=document.createElement('option');o.value=d.id;o.textContent=d.name;s.append(o)});s.value=list.find(d=>d.id==='kaiba')?'balanced':s.value;deckUi()}).catch(()=>{$('deckBlurb').textContent=''});
$('joinForm').onsubmit=async e=>{e.preventDefault();const code=$('code').value.trim(),name=$('name').value.trim();$('joinButton').disabled=true;$('joinStatus').textContent='Joining room…';try{const r=await fetch('/api/rooms/'+encodeURIComponent(code)+'/join',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({displayName:name,deckId:deckValue()})});const data=await r.json();if(!r.ok)throw new Error(data.error==='room_unavailable'?'Room not found, expired, or both seats are taken.':data.error||'Server error '+r.status);sessionStorage.setItem('animeDuelPlayerToken',data.sessionToken);sessionStorage.setItem('animeDuelPlayerId',data.playerId);playerId=data.playerId;showDuel();connect(data.sessionToken)}catch(err){$('joinStatus').textContent=err.message;$('joinStatus').className='status error';$('joinButton').disabled=false}};
function showDuel(){$('joinPanel').classList.add('hidden');$('duelPanel').classList.remove('hidden');document.body.classList.add('in-duel')}

function setStatus(message,error=false){$('dot').className='dot '+(error?'err':'ok');if(error)toast(message)}
function toast(text){const t=$('toast');t.textContent=text;t.classList.add('show');clearTimeout(toast.t);toast.t=setTimeout(()=>t.classList.remove('show'),2600)}
function connect(token){if(!token||manualClose)return;const proto=location.protocol==='https:'?'wss:':'ws:';socket=new WebSocket(proto+'//'+location.host+'/ws');socket.onopen=()=>socket.send(JSON.stringify({protocol:2,type:'authenticate',payload:{token}}));socket.onmessage=e=>{const m=JSON.parse(e.data);if(m.type==='welcome'){if(m.payload.nextSessionToken)sessionStorage.setItem('animeDuelPlayerToken',m.payload.nextSessionToken);setStatus('Connected')}if(m.type==='public_state')renderPublic(m.payload);if(m.type==='private_state')renderPrivate(m.payload);if(m.type==='action_result'){if(!m.payload.accepted)setStatus('Not allowed: '+String(m.payload.reason||'unknown').replaceAll('_',' '),true);else setStatus('ok')}if(m.type==='error')setStatus('Connection error: '+(m.payload.code||'unknown'),true)};socket.onerror=()=>setStatus('Connection problem. Reconnecting…',true);socket.onclose=()=>{setStatus('Disconnected · reconnecting…',true);if(!manualClose){clearTimeout(reconnectTimer);reconnectTimer=setTimeout(()=>connect(sessionStorage.getItem('animeDuelPlayerToken')),1800)}}}

// ---------- helpers ----------
const myTurn=()=>currentPublic&&currentPublic.activePlayerId===playerId&&currentPublic.duelStarted!==false;
const isMyMainPhase=()=>myTurn()&&['Main1','Main2'].includes(currentPublic.phase);
const oppPlayer=()=>(currentPublic?.players||[]).find(p=>p.id!==playerId);
const handCard=id=>(currentPrivate?.hand||[]).find(c=>c.instanceId===id);
const fieldMon=id=>(currentPrivate?.fieldMonsters||[]).find(c=>c.instanceId===id);
const fieldSt=id=>(currentPrivate?.fieldSpellTraps||[]).find(c=>c.instanceId===id);
function el(tag,cls,text){const e=document.createElement(tag);if(cls)e.className=cls;if(text!==undefined)e.textContent=text;return e}

const ATTR={LIGHT:['#f6dd84','#8a6a14'],DARK:['#9a72d8','#241447'],FIRE:['#ff9468','#7a2410'],WATER:['#62b0ff','#0f3468'],WIND:['#74e6a2','#10603a'],EARTH:['#d2a86c','#52370f'],DIVINE:['#fff4b0','#7a5c0a']};
const KIND_ART={spell:['#58d8b8','#0c4a3c'],trap:['#e56fb0','#561a3c']};
const artCache={};
function artUrls(id){return ['png','jpg','jpeg','webp','bmp'].map(e=>'/cardart/'+encodeURIComponent(id)+'.'+e)}
function loadArt(id,node){if(!id)return;if(artCache[id]===null)return;if(artCache[id]){node.style.backgroundImage='url("'+artCache[id]+'")';node.classList.add('has-art');return}
 const urls=artUrls(id);const tryNext=i=>{if(i>=urls.length){artCache[id]=null;return}const im=new Image();im.onload=()=>{artCache[id]=urls[i];node.style.backgroundImage='url("'+urls[i]+'")';node.classList.add('has-art')};im.onerror=()=>tryNext(i+1);im.src=urls[i]};tryNext(0)}
const imgCache={},imgWait={};
function probe(key,urls,ok,fail){if(imgCache[key])return ok(imgCache[key]);if(imgCache[key]===null)return fail&&fail();
 if(imgWait[key]){imgWait[key].push([ok,fail]);return}imgWait[key]=[[ok,fail]];
 const done=u=>{imgCache[key]=u;const w=imgWait[key];delete imgWait[key];w.forEach(([o,f])=>u?o(u):f&&f())};
 const next=i=>{if(i>=urls.length)return done(null);const im=new Image();im.onload=()=>done(urls[i]);im.onerror=()=>next(i+1);im.src=urls[i]};next(0)}
const ART_EXT=['bmp','png','jpg','jpeg','webp'];
function loadFull(id,node){if(!id)return;probe('f:'+id,ART_EXT.map(e=>'/cardart/'+encodeURIComponent(id)+'.'+e),u=>{node.style.backgroundImage='url("'+u+'")';node.classList.add('has-full')})}
function loadMini(id,node){if(!id)return;probe('m:'+id,ART_EXT.map(e=>'/cardart/'+encodeURIComponent(id)+'_mini.'+e),u=>{node.style.backgroundImage='url("'+u+'")';node.classList.add('has-mini')},()=>loadFull(id,node))}
function miniCard(c,where){const kind=String(c.kind||'Monster').toLowerCase();const attr=String(c.attribute||c.Attribute||'').toUpperCase();
 const outer=el('div','mini kind-'+kind);const d=el('div','face');outer.append(d);
 const top=el('div','top');top.append(el('div','nm',c.name||c.Name||'?'));
 const orb=el('i','orb',kind==='monster'?(attr[0]||'?'):(kind==='spell'?'✦':'✖'));if(kind==='monster'&&ATTR[attr])orb.style.background='radial-gradient(circle at 35% 30%,#fff8,'+ATTR[attr][0]+' 40%,'+ATTR[attr][1]+')';top.append(orb);d.append(top);
 const lvl=Number(c.level??c.Level)||0;d.append(el('div','stars',kind==='monster'?'★'.repeat(Math.min(lvl,12)):'['+kind.toUpperCase()+' CARD]'));
 const art=el('div','art');const pal=kind==='monster'?(ATTR[attr]||['#8aa0c0','#26324a']):KIND_ART[kind];art.style.setProperty('--a1',pal[0]);art.style.setProperty('--a2',pal[1]);art.append(el('span','glyph',kind==='monster'?'⚔':kind==='spell'?'✦':'✖'));d.append(art);
 if(kind==='monster')d.append(el('div','st','ATK '+(c.attack??c.Attack??0)+' / DEF '+(c.defense??c.Defense??0)));
 if(where==='mat'){if(kind==='monster')outer.append(el('div','zst',(c.attack??c.Attack??0)+'/'+(c.defense??c.Defense??0)));loadMini(c.id||c.Id,outer)}else loadFull(c.id||c.Id,outer);
 return outer}
function tile(c,defense){const kind=String(c.kind||'Monster').toLowerCase();const d=el('div','tile kind-'+kind+(defense?' def':''));d.append(el('b','',c.name||'?'));d.append(el('span','',kind==='monster'?(defense?'DEF '+(c.defense??0):'ATK '+(c.attack??0)):kind.toUpperCase()));return d}
function tileBack(defense){const d=el('div','tile back');d.append(el('span','',defense?'SET · DEF':'SET'));return d}
function backCard(defense){return el('div','mini back'+(defense?' def':''))}

// ---------- public state ----------
function banner(text,opp){const b=$('banner');b.textContent=text;b.className='';void b.offsetWidth;b.className='show'+(opp?' opp':'')}
function floatDelta(capId,diff){const cap=$(capId);const f=el('span','float '+(diff>0?'up':'down'),(diff>0?'+':'')+diff);cap.append(f);setTimeout(()=>f.remove(),1500)}
function renderPublic(s){const oldPublic=currentPublic;currentPublic=s;stateVersion=s.stateVersion||0;const started=s.duelStarted!==false;
 if(oldPublic){for(const p of s.players||[]){const old=(oldPublic.players||[]).find(x=>x.id===p.id);if(!old)continue;const before=old.monsterZones||[],after=p.monsterZones||[];for(let i=0;i<Math.min(before.length,after.length);i++){if(after[i]?.occupied&&!before[i]?.occupied){banner('MONSTER SUMMONED',p.id!==playerId);break}}const oldST=(old.spellTrapZones||[]).filter(z=>z&&z.occupied).length,newST=(p.spellTrapZones||[]).filter(z=>z&&z.occupied).length;if((p.graveyardCount||0)>(old.graveyardCount||0)&&newST<oldST)banner('SPELL / TRAP RESOLVED',p.id!==playerId)}if(s.phase==='BattleStep'&&oldPublic.phase!=='BattleStep')banner('BATTLE PHASE',s.activePlayerId!==playerId);if(s.phase==='Damage'&&oldPublic.phase!=='Damage')banner('BATTLE DAMAGE',s.activePlayerId!==playerId);if(s.phase==='Finished'&&oldPublic.phase!=='Finished')banner('DUEL FINISHED',false)}
 const k=started?(PHASE_CHIP[s.phase]||''):'';document.querySelectorAll('#phaseStrip span').forEach(e=>e.classList.toggle('on',e.dataset.p===k));
 for(const p of s.players||[]){const mine=p.id===playerId;const lpId=mine?'meLp':'oppLp';const lp=Number(p.lifePoints);$(lpId).textContent=lp.toLocaleString();$(mine?'meName':'oppName').textContent=(p.displayName||p.id).toUpperCase();$(mine?'meCap':'oppCap').classList.toggle('active',started&&s.activePlayerId===p.id);
  if(prev.lp[p.id]!==undefined&&prev.lp[p.id]!==lp)floatDelta(mine?'meCap':'oppCap',lp-prev.lp[p.id]);prev.lp[p.id]=lp}
 const me=(s.players||[]).find(p=>p.id===playerId);const oppP=oppPlayer();$('btnOppSt').textContent='OPP S/T '+((oppP?.spellTrapZones||[]).filter(z=>z&&z.occupied).length);$('btnOppGy').textContent='OPP GRAVE '+(oppP?.graveyardCount||0);$('btnMyGy').textContent='MY GRAVE '+(me?.graveyardCount||0);if(!$('inspect').classList.contains('hidden'))renderInspect();
 const opp=oppPlayer();if(opp)$('oppInfo').textContent='hand '+(opp.handCount||0)+' · deck '+(opp.deckCount||0)+' · grave '+(opp.graveyardCount||0);
 if(started){if(prev.active!==null&&prev.active!==s.activePlayerId)banner(s.activePlayerId===playerId?'YOUR TURN':"OPPONENT'S TURN",s.activePlayerId!==playerId);
  else if(prev.phase!==null&&prev.phase!==s.phase&&PHASE_BANNER[s.phase])banner(PHASE_BANNER[s.phase],s.activePlayerId!==playerId);
  prev.phase=s.phase;prev.active=s.activePlayerId}
 if(!myTurn()){mode=null}
 renderAll();}

function updateSide(){const mine=myTurn();$('btnBattle').disabled=!(mine&&currentPublic.phase==='Main1');$('btnMain2').disabled=!(mine&&currentPublic.phase==='BattleStep');$('btnEnd').disabled=!mine||currentPublic.phase==='Finished'}

// ---------- rows ----------
function fillRow(rowId,key,items,pickFn){const row=$(rowId);row.innerHTML='';
 items.forEach((it,i)=>{const cell=el('div','cell');cell.dataset.idx=i;const sig=it?(it.id+'|'+it.sig):'';
  if(it){const wrap=el('div','big');wrap.append(it.node);cell.append(wrap);if(prev.cells[key+i]!==undefined&&prev.cells[key+i]!==sig)cell.classList.add('flash')}
  prev.cells[key+i]=sig;if(it&&sel&&sel.id===it.id)cell.classList.add('sel');
  if(pickFn&&pickFn(it,i))cell.classList.add('pick');
  cell.onclick=()=>onCellTap(key,i,it);row.append(cell)})}

// ---------- side piles (deck / graveyard / fusion / opp S-T) ----------
function pile(kind,label,count,fn){const d=el('div','pile '+kind+(fn?' tap':''));d.append(el('small','',label));d.append(el('b','',String(count)));if(fn)d.onclick=fn;return d}
function addPiles(rowId,l,r){const row=$(rowId);row.prepend(l||el('div','pile none'));row.append(r||el('div','pile none'))}
function showFusionDeck(){const m=$('dropMenu');m.innerHTML='';m.classList.add('wide');m.append(el('b','','Fusion Deck'));const list=currentPrivate?.fusionDeck||[];if(!list.length)m.append(el('p','imuted','Your Fusion Deck is empty.'));
 list.forEach(f=>{const b=el('div','chip fus'+(f.canFuse?'':' ghost'));b.append(el('strong','',f.name+'  ·  ATK '+(f.attack??0)+' / DEF '+(f.defense??0)));b.append(el('small','','Materials: '+(f.materials||[]).join(' + ')));m.append(b)});
 const x=el('button','chip ghost','CLOSE');x.type='button';x.onclick=()=>{m.classList.add('hidden');m.classList.remove('wide')};m.append(x);m.classList.remove('hidden')}
function zoneCard(c,defOverride){const pos=String(c.position||'');const down=pos.includes('FaceDown');const def=defOverride!==undefined?defOverride:pos.includes('Defense');
 const n=down?backCard(def):miniCard(c,'mat');if(def&&!down)n.classList.add('def');if(def&&down)n.classList.add('def');return n}
function renderOppRow(){const opp=oppPlayer();const zones=opp?.monsterZones||[];const items=[];
 for(let i=0;i<5;i++){const z=zones[i];if(!z||!z.occupied){items.push(null);continue}
  const def=String(z.position||'').includes('Defense');
  items.push({id:'o'+i,sig:(z.card?.name||'down')+z.position,card:z.card,node:z.card?zoneCard(z.card,def):backCard(def)})}
 fillRow('oppRow','opp',items,mode&&mode.type==='target'?(it)=>!!it:null)}
function renderMine(){const mons=[],sts=[];const fm=currentPrivate?.fieldMonsters||[],fs=currentPrivate?.fieldSpellTraps||[];
 for(let i=0;i<5;i++){const m=fm.find(x=>x.zoneIndex===i);mons.push(m?{id:m.instanceId,sig:m.position+m.name,card:m,node:zoneCard(m)}:null);
  const t=fs.find(x=>x.zoneIndex===i);sts.push(t?{id:t.instanceId,sig:t.position+t.name,card:t,node:zoneCard(t)}:null)}
 fillRow('monRow','mon',mons,mode&&mode.type==='zone'&&mode.row==='mon'?(it)=>!it||(mode.tributes||[]).includes(it.id):mode&&mode.type==='tribute'?(it)=>!!it&&!mode.chosen.includes(it.id):mode&&mode.type==='pickown'?(it)=>!!it&&!String(it.card?.position||'').includes('FaceDown'):null);
 fillRow('stRow','st',sts,mode&&mode.type==='zone'&&mode.row==='st'?(it)=>!it:null);
 const me=(currentPublic?.players||[]).find(p=>p.id===playerId);
 addPiles('monRow',pile('fus','FUSION',currentPrivate?.fusionDeckCount??(currentPrivate?.fusionDeck||[]).length,showFusionDeck),pile('gy','GRAVE',me?.graveyardCount||0,()=>openInspect('mygy')));
 addPiles('stRow',null,pile('deck','DECK',currentPrivate?.deckCount??0,null))}

function onCellTap(key,i,it){
 if(mode&&mode.type==='tribute'){if(key!=='mon'||!it)return cancel();const k=mode.chosen.indexOf(it.id);if(k>=0)mode.chosen.splice(k,1);else mode.chosen.push(it.id);
  if(mode.chosen.length>=mode.need){const m=mode;if(m.zone!=null){mode=null;sel=null;sendAction(m.action,m.cardId,m.zone,null,m.chosen.join(','));renderAll();return}mode={type:'zone',action:m.action,cardId:m.cardId,row:'mon',tributes:m.chosen.slice()}}renderAll();return}
 if(mode&&mode.type==='pickown'){if(key!=='mon'||!it||String(it.card?.position||'').includes('FaceDown'))return cancel();const m=mode;mode=null;sel=null;sendAction('activate_spell',m.cardId,null,null,it.id);renderAll();return}
 if(mode&&mode.type==='zone'){if(key!==mode.row)return cancel();if(it&&!(mode.tributes||[]).includes(it.id)){toast('That zone is occupied.');return}
  const a=mode.action,id=mode.cardId,tr=mode.tributes;mode=null;sel=null;sendAction(a,id,i,null,tr?tr.join(','):null);renderAll();return}
 if(mode&&mode.type==='target'){if(key!=='opp'||!it){return cancel()}const id=mode.attackerId;mode=null;sel=null;sendAction('attack',id,null,i);renderAll();return}
 if(key==='opp'){if(it&&it.card){peek=it.card;sel=null}else peek=null;renderAll();return}
 if(!it){sel=null;peek=null;renderAll();return}
 peek=null;sel=(sel&&sel.id===it.id)?null:{kind:key,id:it.id};renderAll()}
function cancel(){mode=null;renderAll()}

// ---------- private state / hand ----------
function renderPrivate(p){currentPrivate=p;if(sel&&!handCard(sel.id)&&!fieldMon(sel.id)&&!fieldSt(sel.id))sel=null;renderAll()}
function renderAll(){document.body.classList.toggle('picking',!!mode);renderHand();renderMine();renderOppRow();renderPreview();renderActions();updateSide();syncRespond()}
function renderHand(){const box=$('handCards');box.innerHTML='';const hand=currentPrivate?.hand||[];
 if(!hand.length){box.append(el('span','',''));return}
 const n=hand.length,m=(n-1)/2;let i=0;for(const c of hand){const d=el('div','hc'+(sel&&sel.id===c.instanceId?' sel':'')+(isMyMainPhase()?' ok':''));d.append(miniCard(c));const k=i++;d.style.setProperty('--r',((k-m)*Math.min(4,14/Math.max(n,1))).toFixed(1)+'deg');d.style.setProperty('--y',(Math.abs(k-m)**2*1.4).toFixed(1)+'px');
  d.onclick=()=>{if(Date.now()<dragBlock)return;peek=null;mode=null;sel=(sel&&sel.id===c.instanceId)?null:{kind:'hand',id:c.instanceId};renderAll();if(sel)d.scrollIntoView({inline:'center',block:'nearest',behavior:'smooth'})};
  d.addEventListener('pointerdown',e=>startDrag(e,c,d));box.append(d)}}

// ---------- drag a hand card onto the field ----------
let dragBlock=0,drag=null;
function startDrag(e,c,node){if(e.button>0)return;const x0=e.clientX,y0=e.clientY;let on=false;
 const move=ev=>{const dx=ev.clientX-x0,dy=ev.clientY-y0;
  if(!on){if(Math.hypot(dx,dy)<12||Math.abs(dx)>Math.abs(dy)*1.2&&ev.pointerType==='touch'&&dy>-12)return;
   if(!isMyMainPhase()){cleanup();toast('Play cards in your Main Phase.');return}
   on=true;drag={c,ghost:null};peek=null;mode=null;sel={kind:'hand',id:c.instanceId};renderPreview();
   const g=el('div','dragghost');g.append(miniCard(c));document.body.append(g);drag.ghost=g;node.classList.add('dragging');markDropTargets(c,true)}
  drag.ghost.style.left=ev.clientX+'px';drag.ghost.style.top=ev.clientY+'px';ev.preventDefault();
  document.querySelectorAll('.cell.over').forEach(n=>n.classList.remove('over'));const t=cellAt(ev.clientX,ev.clientY);if(t&&t.ok)t.cell.classList.add('over')};
 const up=ev=>{const was=on,d=drag;cleanup();if(!was||!d)return;dragBlock=Date.now()+350;
  const t=cellAt(ev.clientX,ev.clientY);markDropTargets(c,false);d.ghost.remove();node.classList.remove('dragging');drag=null;
  if(t&&t.ok)showDropMenu(c,t.row,t.idx);else{renderAll()}};
 const cleanup=()=>{window.removeEventListener('pointermove',move);window.removeEventListener('pointerup',up);window.removeEventListener('pointercancel',up)};
 window.addEventListener('pointermove',move,{passive:false});window.addEventListener('pointerup',up);window.addEventListener('pointercancel',up)}
function wantRow(c){return String(c.kind||'Monster')==='Monster'?'mon':'st'}
function cellAt(x,y){const n=document.elementFromPoint(x,y);const cell=n&&n.closest?n.closest('#monRow .cell,#stRow .cell'):null;if(!cell||!drag)return null;
 const row=cell.parentElement.id==='monRow'?'mon':'st';const idx=+cell.dataset.idx;const occupied=!!cell.querySelector('.big');return{cell,row,idx,ok:row===wantRow(drag.c)&&!occupied}}
function markDropTargets(c,on){const row=$(wantRow(c)==='mon'?'monRow':'stRow');row.querySelectorAll('.cell').forEach(n=>{if(!n.querySelector('.big'))n.classList.toggle('pick',on)});document.body.classList.toggle('dragging',on);if(!on)document.querySelectorAll('.cell.over').forEach(n=>n.classList.remove('over'))}
function showDropMenu(c,row,idx){const m=$('dropMenu');m.innerHTML='';m.append(el('b','',c.name+' → '+(row==='mon'?'Monster':'Spell/Trap')+' zone '+(idx+1)));
 const addFn=(label,fn,cls)=>{const b=el('button','chip'+(cls?' '+cls:''),label);b.type='button';b.onclick=()=>{m.classList.add('hidden');sel=null;fn()};m.append(b)};
 const add=(label,act,cls)=>{const b=el('button','chip'+(cls?' '+cls:''),label);b.type='button';b.onclick=()=>{m.classList.add('hidden');sel=null;sendAction(act,c.instanceId,idx);renderAll()};m.append(b)};
 if(row==='mon'){const n=tributesNeeded(c);const t=n?' ('+n+' tribute'+(n>1?'s':'')+')':'';addFn('SUMMON · face-up Attack'+t,()=>startPlay('summon',c,idx));addFn('SET · face-down Defense'+t,()=>startPlay('set_monster',c,idx),'ghost')}
 else{if(c.kind==='Spell')addFn('ACTIVATE now',()=>startActivate(c));add('SET · face-down','set_spell_trap','ghost')}
 const x=el('button','chip ghost','CANCEL');x.type='button';x.onclick=()=>{m.classList.add('hidden');renderAll()};m.append(x);m.classList.remove('hidden');sel=null;renderAll()}
function metaOf(c){const kind=String(c.kind||'Monster');return kind==='Monster'?'['+(c.attribute||c.Attribute||'-')+' / '+(c.monsterType||c.MonsterType||'-')+'] Lv '+(c.level??c.Level??'?')+' · ATK '+(c.attack??c.Attack??0)+' DEF '+(c.defense??c.Defense??0):'['+kind.toUpperCase()+' CARD]'}
function renderPreview(){const c=peek||(sel&&(handCard(sel.id)||fieldMon(sel.id)||fieldSt(sel.id)));const card=$('pvCard'),t=$('pvText');card.innerHTML='';
 const kind=c?String(c.kind||'Monster'):'';
 if(!c){t.innerHTML='<b>No card selected</b><span class="meta">Tap a card</span><p></p>';return}
 const m=el('div','');m.style.width='92px';m.append(miniCard(c));card.append(m);
 t.innerHTML='<b></b><span class="meta"></span><p></p>';t.querySelector('b').textContent=c.name||c.Name;
 t.querySelector('.meta').textContent=kind==='Monster'?'['+(c.attribute||c.Attribute||'-')+' / '+(c.monsterType||c.MonsterType||'-')+'] Lv '+(c.level??c.Level??'?')+' · ATK '+(c.attack??c.Attack??0)+' DEF '+(c.defense??c.Defense??0):'['+kind.toUpperCase()+' CARD]';
 t.querySelector('p').textContent=(c.description||c.Description||'')+(c.implemented===false?'  ⚠ This card\'s effect isn\'t implemented yet.':'')}

// ---------- action chips ----------
function chip(label,act,ghost){const b=el('button','chip'+(ghost?' ghost':''),label);b.type='button';b.dataset.act=act;b.onclick=()=>onChip(act);return b}
function renderActions(){const box=$('actions'),hint=$('hint');box.innerHTML='';
 if(currentPublic&&currentPublic.duelStarted===false){hint.textContent='Waiting for both players to join…';return}
 if(currentPublic&&currentPublic.pending){hint.textContent=currentPublic.pending.responderId===playerId?'Choose a response…':'Waiting for the opponent to respond…';return}
 if(!myTurn()){hint.textContent="Opponent's turn — tap cards to read them.";return}
 if(mode){if(mode.type==='tribute'){hint.textContent='Tap '+(mode.need-mode.chosen.length)+' of your monsters to tribute.'}else if(mode.type==='pickown'){hint.textContent='Tap one of your face-up monsters.'}else if(mode.type==='zone'){hint.textContent='Tap a glowing zone to place the card.'}else{hint.textContent='Tap an enemy monster to attack it.';const opp=oppPlayer();if(!(opp?.monsterZones||[]).some(z=>z&&z.occupied))box.append(chip('DIRECT ATTACK','direct'))}box.append(chip('CANCEL','cancel',true));return}
 const main=isMyMainPhase();
 if(sel){
  if(sel.kind==='hand'){const c=handCard(sel.id);if(c&&main){if(c.kind==='Monster'){const n=tributesNeeded(c);box.append(chip('SUMMON'+(n?' ('+n+' tribute'+(n>1?'s':'')+')':''),'summon'),chip('SET','set_monster',true))}else if(c.kind==='Spell')box.append(chip('ACTIVATE','activate_hand'),chip('SET','set_spell_trap',true));else box.append(chip('SET','set_spell_trap'));hint.textContent=''}else hint.textContent=main?'':'Play cards in your Main Phase.'}
  else if(sel.kind==='mon'){const m=fieldMon(sel.id);if(m){if(main){box.append(String(m.position).includes('FaceDown')?chip('FLIP SUMMON','flip_summon'):chip('CHANGE POSITION','change_position'))}
    if(currentPublic.phase==='BattleStep'&&m.position==='FaceUpAttack'&&!m.hasAttacked)box.append(chip('ATTACK','attack'));hint.textContent=box.children.length?'':'No action available for this monster now.'}}
  else if(sel.kind==='st'){const t=fieldSt(sel.id);if(t&&main&&t.kind==='Spell'&&t.setOnTurn!==currentPublic.turnNumber)box.append(chip('ACTIVATE','activate_field'));hint.textContent=box.children.length?'':'Nothing to do with this card yet.'}
 }else hint.textContent='';
}
function onChip(act){
 if(act==='cancel')return cancel();
 if(act==='direct'){const id=mode.attackerId;mode=null;sel=null;sendAction('attack',id,null,null);renderAll();return}
 if(!sel)return;
 if(act==='activate_hand'){const c=handCard(sel.id);sel=null;startActivate(c);return}
 if(act==='activate_field'){const c=fieldSt(sel.id);sel=null;startActivate(c);return}
 if(act==='summon'||act==='set_monster'){const c=handCard(sel.id);startPlay(act,c,null);return}
 if(act==='set_spell_trap'){mode={type:'zone',action:act,cardId:sel.id,row:'st'};renderAll();return}
 if(act==='attack'){const o=oppPlayer();const has=(o?.monsterZones||[]).some(z=>z&&z.occupied);if(!has){const id=sel.id;sel=null;sendAction('attack',id,null,null);renderAll();return}atkId=sel.id;openInspect('target');return}
 const id=sel.id;sel=null;sendAction(act,id,0);renderAll()}

// ---------- sending ----------
function sendAction(action,cardInstanceId=null,zoneIndex=null,targetZoneIndex=null,targetInstanceId=null){if(!socket||socket.readyState!==WebSocket.OPEN)return;socket.send(JSON.stringify({protocol:2,type:'action',payload:{action,cardInstanceId,zoneIndex:zoneIndex??0,targetZoneIndex,targetInstanceId,expectedStateVersion:stateVersion}}))}
$('btnBattle').onclick=()=>sendAction('enter_battle_phase');
$('btnMain2').onclick=()=>sendAction('enter_main2');
$('btnEnd').onclick=()=>{if(!socket||socket.readyState!==WebSocket.OPEN)return;socket.send(JSON.stringify({protocol:2,type:'action',payload:{action:'end_turn',expectedStateVersion:stateVersion}}));$('btnEnd').disabled=true;mode=null;sel=null;renderAll()};
$('btnFs').onclick=()=>{try{document.documentElement.requestFullscreen().then(()=>{}).catch(()=>{})}catch{}};
// A refresh can recover the rotated, single-use credential issued after authentication.
window.addEventListener('load',()=>{const token=sessionStorage.getItem('animeDuelPlayerToken');if(token){playerId=sessionStorage.getItem('animeDuelPlayerId');showDuel();connect(token)}});

// ---------- inspect overlay: opponent spell/trap zones and graveyards ----------
let inspectTab=null,inspectSel=null,atkId=null,pickCb=null,pickLabel='ATTACK THIS';
function openInspect(tab){inspectTab=tab;inspectSel=null;$('inspect').classList.remove('hidden');renderInspect()}
function renderInspect(){const tabs=inspectTab==='revive'?[['revive','CHOOSE A MONSTER TO REVIVE']]:inspectTab==='target'?[['target',pickCb?'CHOOSE A TARGET':'CHOOSE ATTACK TARGET']]:[['oppst','OPP SPELL / TRAP'],['oppgy','OPP GRAVEYARD'],['mygy','MY GRAVEYARD']];const tb=$('inTabs');tb.innerHTML='';
 tabs.forEach(([k,l])=>{const b=el('button','itab'+(k===inspectTab?' on':''),l);b.type='button';b.onclick=()=>{inspectTab=k;inspectSel=null;renderInspect()};tb.append(b)});
 const opp=oppPlayer(),me=(currentPublic?.players||[]).find(p=>p.id===playerId);let items=[];
 if(inspectTab==='revive'){const all=[...((me?.graveyard)||[]),...((opp?.graveyard)||[])];all.filter(c=>c.kind==='Monster').forEach(c=>items.push({card:c}))}
 else if(inspectTab==='target')(opp?.monsterZones||[]).forEach((z,i)=>items.push(z&&z.occupied?{card:z.card||null,zone:i}:{empty:true}));
 else if(inspectTab==='oppst')(opp?.spellTrapZones||[]).forEach((z,i)=>items.push(z&&z.occupied?{card:z.card||null}:{empty:true}));
 else items=((inspectTab==='oppgy'?opp:me)?.graveyard||[]).map(c=>({card:c}));
 const grid=$('inGrid');grid.innerHTML='';$('inspect').classList.toggle('tmode',inspectTab==='target');
 if(inspectTab==='target'){items.forEach((it,idx)=>{const w=el('div','tcell'+(it.empty?' none':'')+(inspectSel===idx?' sel':''));
  if(!it.empty){const def=false;w.append(it.card?tile(it.card,String((currentPublic.players.find(p=>p.id!==playerId).monsterZones[it.zone]||{}).position||'').includes('Defense')):tileBack(true));w.onclick=()=>{inspectSel=idx;renderInspect()}}
  grid.append(w)});
  const d=$('inDetail');d.innerHTML='';const it=items[inspectSel];
  if(it&&!it.empty){if(it.card){const t=el('div','itext');t.append(el('b','',it.card.name));t.append(el('span','meta',metaOf(it.card)));t.append(el('p','',it.card.description||''));d.append(t)}else d.append(el('p','imuted','A face-down card.'));
   const b=el('button','atkgo',pickCb?'TARGET THIS':'ATTACK THIS');b.type='button';b.onclick=()=>{$('inspect').classList.add('hidden');if(pickCb){const cb=pickCb;pickCb=null;cb(it.zone);return}const id=atkId;atkId=null;sel=null;sendAction('attack',id,null,it.zone);renderAll()};d.append(b)}
  else d.append(el('p','imuted','Tap an opponent monster to target it.'));return}
 if(!items.length)grid.append(el('p','imuted','Nothing here yet.'));
 items.forEach((it,idx)=>{const w=el('div','icell'+(inspectSel===idx?' sel':''));
  if(it.empty)w.append(el('div','islot','empty'));else if(!it.card)w.append(el('div','islot back','SET'));else w.append(miniCard(it.card));
  w.onclick=()=>{inspectSel=idx;renderInspect()};grid.append(w)});
 const d=$('inDetail');d.innerHTML='';const it=items[inspectSel];
 if(inspectTab==='revive'&&it&&it.card){const b=el('button','atkgo','REVIVE THIS');b.type='button';b.onclick=()=>{$('inspect').classList.add('hidden');if(pickCb){const cb=pickCb;pickCb=null;cb(it.card.instanceId)}};d.append(b)}
 if(it&&it.card){const big=el('div','ibig');big.append(miniCard(it.card));d.append(big);const t=el('div','itext');t.append(el('b','',it.card.name));t.append(el('span','meta',metaOf(it.card)));t.append(el('p','',it.card.description||''));d.append(t)}
 if(inspectTab==='target'&&it&&!it.empty){const b=el('button','atkgo','ATTACK THIS');b.type='button';b.onclick=()=>{const id=atkId;atkId=null;sel=null;$('inspect').classList.add('hidden');sendAction('attack',id,null,it.zone);renderAll()};d.append(b)}
 if(it&&it.card){}
 else if(it&&!it.empty)d.append(el('p','imuted','A face-down card. Only its owner knows what it is.'));
 else d.append(el('p','imuted',items.length?'Tap a card to read it.':''))}
$('btnOppSt').onclick=()=>openInspect('oppst');$('btnOppGy').onclick=()=>openInspect('oppgy');$('btnMyGy').onclick=()=>openInspect('mygy');
$('inClose').onclick=()=>{$('inspect').classList.add('hidden');atkId=null;pickCb=null};

// ---------- playing cards: tributes, spell effects, fusion, trap responses ----------
function tributesNeeded(c){const l=Number(c.level??c.Level??0);return l>=7?2:l>=5?1:0}
function startPlay(act,c,zone){const n=tributesNeeded(c);
 if(n>0){const mine=(currentPrivate?.fieldMonsters||[]).length;if(mine<n){toast('You need '+n+' monster'+(n>1?'s':'')+' on your field to tribute.');renderAll();return}
  mode={type:'tribute',action:act,cardId:c.instanceId,need:n,chosen:[],zone};renderAll();return}
 if(zone!=null){sendAction(act,c.instanceId,zone);renderAll();return}
 mode={type:'zone',action:act,cardId:c.instanceId,row:'mon'};renderAll()}
function startActivate(c){if(!c)return;const need=c.needs;
 if(!need){sendAction('activate_spell',c.instanceId);renderAll();return}
 if(need==='oppMonster'){const o=oppPlayer();if(!(o?.monsterZones||[]).some(z=>z&&z.occupied)){toast('Your opponent has no monsters to target.');renderAll();return}
  pickCb=z=>{sendAction('activate_spell',c.instanceId,null,z);renderAll()};atkId=null;openInspect('target');return}
 if(need==='ownMonster'){if(!(currentPrivate?.fieldMonsters||[]).length){toast('You have no monsters to target.');renderAll();return}mode={type:'pickown',cardId:c.instanceId};renderAll();return}
 if(need==='graveyard'){pickCb=id=>{sendAction('activate_spell',c.instanceId,null,null,id);renderAll()};openInspect('revive');return}
 if(need==='fusion'){openFusion(c);return}}
function openFusion(spell){const m=$('dropMenu');m.innerHTML='';m.classList.add('wide');m.append(el('b','','Fusion Summon — choose a monster'));
 const list=currentPrivate?.fusionDeck||[];if(!list.length)m.append(el('p','imuted','Your Fusion Deck is empty.'));
 list.forEach(f=>{const b=el('button','chip fus'+(f.canFuse?'':' ghost'));b.type='button';b.disabled=!f.canFuse;
  b.append(el('strong','',f.name+'  ·  ATK '+(f.attack??0)+' / DEF '+(f.defense??0)));b.append(el('small','','Materials: '+(f.materials||[]).join(' + ')+(f.canFuse?'':'  (missing)')));
  b.onclick=()=>pickMaterials(spell,f);m.append(b)});
 const x=el('button','chip ghost','CANCEL');x.type='button';x.onclick=()=>{m.classList.add('hidden');m.classList.remove('wide');renderAll()};m.append(x);m.classList.remove('hidden')}
let respKey='';
function syncRespond(){const m=$('dropMenu');const p=currentPublic&&currentPublic.pending;
 if(!p||p.responderId!==playerId){if(respKey){respKey='';m.classList.add('hidden');m.classList.remove('wide')}return}
 const opts=currentPrivate?.respondOptions||[];const key=currentPublic.stateVersion+'|'+opts.length;if(key===respKey)return;respKey=key;
 m.innerHTML='';m.classList.remove('wide');m.append(el('b','','⚠ '+p.attackerName+' attacks!'));
 m.append(el('p','imuted',(p.attackerAttack!=null?'ATK '+p.attackerAttack+' · ':'')+(p.targetZone==null?'Direct attack on you.':'Targeting your monster in zone '+(p.targetZone+1)+'.')));
 opts.forEach(o=>{const b=el('button','chip','ACTIVATE · '+o.name);b.type='button';b.onclick=()=>{m.classList.add('hidden');respKey='';sendAction('respond',o.instanceId)};m.append(b)});
 const pass=el('button','chip ghost','PASS');pass.type='button';pass.onclick=()=>{m.classList.add('hidden');respKey='';sendAction('respond',null)};m.append(pass);m.classList.remove('hidden')}

function pickMaterials(spell,f){const m=$('dropMenu');m.innerHTML='';m.classList.add('wide');const need=(f.materials||[]).length;const chosen=[];
 m.append(el('b','','Choose '+need+' materials for '+f.name));m.append(el('p','imuted','Needs: '+(f.materials||[]).join(' + ')));
 const cands=[...(currentPrivate?.hand||[]).filter(c=>c.kind==='Monster').map(c=>({...c,from:'hand'})),...(currentPrivate?.fieldMonsters||[]).map(c=>({...c,from:'field'}))];
 const row=el('div','matrow');const go=el('button','chip','FUSION SUMMON');go.type='button';go.disabled=true;
 cands.forEach(c=>{const b=el('button','chip ghost mat',c.name+' · '+c.from);b.type='button';b.onclick=()=>{const k=chosen.indexOf(c.instanceId);if(k>=0)chosen.splice(k,1);else chosen.push(c.instanceId);b.classList.toggle('on',k<0);go.disabled=chosen.length!==need};row.append(b)});
 m.append(row);
 go.onclick=()=>{m.classList.add('hidden');m.classList.remove('wide');sendAction('activate_spell',spell.instanceId,null,null,[f.instanceId,...chosen].join(','));renderAll()};
 const auto=el('button','chip ghost','AUTO-PICK');auto.type='button';auto.onclick=()=>{m.classList.add('hidden');m.classList.remove('wide');sendAction('activate_spell',spell.instanceId,null,null,f.instanceId);renderAll()};
 const x=el('button','chip ghost','CANCEL');x.type='button';x.onclick=()=>{m.classList.add('hidden');m.classList.remove('wide');renderAll()};
 m.append(go,auto,x);m.classList.remove('hidden')}
