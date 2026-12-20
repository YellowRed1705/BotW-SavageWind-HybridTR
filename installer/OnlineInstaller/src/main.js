import { unzipSync, strFromU8 } from "fflate";

const $ = (selector) => document.querySelector(selector);
const state = { directory:null, checks:null, running:false, backupRoot:null, selectedExecutable:null };
const ui = {
  choose:$("#choose-folder"), install:$("#install"), restore:$("#restore"),
  status:$("#game-status"), folder:$("#folder-name"), notice:$("#browser-notice"),
  progressPanel:$("#progress-panel"), progressTitle:$("#progress-title"), progressMessage:$("#progress-message"),
  progressPercent:$("#progress-percent"), progressFill:$("#progress-fill"), progressTrack:$(".progress-track")
};
function log(message){console.info("[HybridTR]",message);}
function progress(value,title,message){
  ui.progressPanel.hidden=false;ui.progressTitle.textContent=title;ui.progressMessage.textContent=message;
  if(value===null){ui.progressPercent.textContent="…";ui.progressFill.style.width="32%";ui.progressTrack.classList.add("indeterminate");ui.progressTrack.removeAttribute("aria-valuenow");}
  else{const n=Math.max(0,Math.min(100,Math.round(value)));ui.progressPercent.textContent=n+"%";ui.progressFill.style.width=n+"%";ui.progressTrack.classList.remove("indeterminate");ui.progressTrack.setAttribute("aria-valuenow",String(n));}
  log(message);
}
function endProgress(success,message){progress(success?100:(Number.parseInt(ui.progressPercent.textContent,10)||0),success?"Tamamlandı":"İşlem durduruldu",message);}
function setBusy(value){
  state.running=value;ui.choose.disabled=value;
  ui.install.disabled=value||!state.checks?.valid;
  ui.restore.disabled=value||!state.backupRoot;
}
function supported(){return window.isSecureContext&&typeof window.showOpenFilePicker==="function"&&typeof window.showDirectoryPicker==="function"&&!!crypto?.subtle?.digest;}
function safePath(path){const p=String(path).replaceAll("\\","/");if(!p||p.startsWith("/")||p.includes(":")||p.split("/").some(x=>!x||x==="."||x===".."))throw new Error("Güvenli olmayan dosya yolu: "+path);return p;}
async function dirAt(root,path,create=false){let current=root;for(const part of safePath(path).split("/"))current=await current.getDirectoryHandle(part,{create});return current;}
async function fileAt(root,path){const bits=safePath(path).split("/");const name=bits.pop();const parent=bits.length?await dirAt(root,bits.join("/")):root;return parent.getFileHandle(name);}
async function readBytes(root,path){return new Uint8Array(await(await(await fileAt(root,path)).getFile()).arrayBuffer());}
async function writeBytes(root,path,bytes){const bits=safePath(path).split("/");const name=bits.pop();const parent=bits.length?await dirAt(root,bits.join("/"),true):root;const handle=await parent.getFileHandle(name,{create:true});const writable=await handle.createWritable({keepExistingData:false});try{await writable.write(bytes);await writable.close();}catch(error){try{await writable.abort();}catch{}throw error;}}
async function fileExists(root,path,min=1){try{return(await(await fileAt(root,path)).getFile()).size>=min;}catch{return false;}}
async function sha256(bytes){const hash=await crypto.subtle.digest("SHA-256",bytes);return Array.from(new Uint8Array(hash),x=>x.toString(16).padStart(2,"0")).join("");}
async function inspectFolder(root){
 const [exe,main,eu,rstb]=await Promise.all([
  fileExists(root,"savagewind.exe"),fileExists(root,"extracted/exefs/main",1024),
  fileExists(root,"extracted/romfs/Pack/Bootup_EUen.pack",100000),
  fileExists(root,"extracted/romfs/System/Resource/ResourceSizeTable.product.srsizetable",100)
 ]);
 return {exe,main,eu,rstb,valid:exe&&main&&eu&&rstb};
}
async function folderCheck(root){
  state.directory=root;
  state.checks=await inspectFolder(root);
  ui.folder.textContent=root.name||"Savage Wind";
  ui.status.textContent=state.checks.valid?"Savage Wind hazır":"Gerekli oyun dosyaları bulunamadı";
  ui.status.classList.toggle("ready",state.checks.valid);
  ui.status.classList.toggle("invalid",!state.checks.valid);
  const backup=await latestBackup(root);
  state.backupRoot=backup?.backupRoot??null;
  ui.restore.hidden=!state.backupRoot;
  ui.restore.disabled=!state.backupRoot||state.running;
  ui.install.disabled=!state.checks.valid||state.running;
  if(!state.running)ui.progressPanel.hidden=true;
}
async function chooseFolder(){
  if(!supported()||state.running)return;
  ui.choose.disabled=true;
  try{
    if(!state.selectedExecutable){
      const [handle]=await window.showOpenFilePicker({
        id:"savage-wind-executable",
        multiple:false,
        types:[{description:"Savage Wind executable",accept:{"application/octet-stream":[".exe"]}}],
        excludeAcceptAllOption:true
      });
      const file=await handle.getFile();
      if(file.name.toLowerCase()!=="savagewind.exe"){
        throw new Error("Lütfen SavageWind.exe dosyasını seç.");
      }
      state.directory=null;
      state.checks=null;
      state.backupRoot=null;
      ui.install.disabled=true;
      ui.restore.hidden=true;
      ui.restore.disabled=true;
      state.selectedExecutable={handle,size:file.size,lastModified:file.lastModified};
      ui.folder.textContent=file.name;
      ui.status.textContent="EXE seçildi. Şimdi bulunduğu klasör için yazma izni ver.";
      ui.status.classList.remove("ready","invalid");
      ui.choose.textContent="Aynı klasörü seç ve izin ver";
      return;
    }

    const root=await window.showDirectoryPicker({
      mode:"readwrite",
      id:"savage-wind-game-folder"
    });
    const selected=state.selectedExecutable;
    const actualHandle=await root.getFileHandle("savagewind.exe");
    const actual=await actualHandle.getFile();
    if(actual.size!==selected.size||actual.lastModified!==selected.lastModified){
      throw new Error("Seçtiğin SavageWind.exe dosyasının bulunduğu klasörü seçmelisin.");
    }

    state.selectedExecutable=null;
    ui.choose.textContent="SavageWind.exe dosyasını değiştir";
    await folderCheck(root);
  }catch(error){
    if(error?.name!=="AbortError"){
      ui.status.textContent=error?.message||"Dosya seçilemedi.";
      ui.status.classList.add("invalid");
    }
  }finally{
    ui.choose.disabled=false;
    ui.install.disabled=state.running||!state.checks?.valid;
  }
}
let compilerPromise;
let compilerScript=null;
function getCompiler(){
  if(globalThis.botwTrWasm)return Promise.resolve(globalThis.botwTrWasm);
  if(globalThis.__botwTrCompilerError)return Promise.reject(globalThis.__botwTrCompilerError);
  if(!compilerPromise){
    compilerPromise=new Promise((resolve,reject)=>{
      let settled=false;
      const cleanup=()=>{
        removeEventListener("botwtr-wasm-ready",ready);
        removeEventListener("botwtr-wasm-error",fail);
        compilerScript?.removeEventListener("error",scriptError);
      };
      const finish=(error,value)=>{
        if(settled)return;
        settled=true;cleanup();
        if(error)reject(error);else resolve(value);
      };
      const ready=()=>finish(globalThis.botwTrWasm?null:new Error("WebAssembly derleyicisi başlatılamadı."),globalThis.botwTrWasm);
      const fail=e=>finish(e.detail||e.error||new Error("WebAssembly derleyicisi başlatılamadı."));
      const scriptError=()=>fail({detail:new Error("WebAssembly dosyaları yüklenemedi.")});
      addEventListener("botwtr-wasm-ready",ready,{once:true});
      addEventListener("botwtr-wasm-error",fail,{once:true});
      compilerScript=document.createElement("script");
      compilerScript.type="module";
      compilerScript.src=new URL("../compiler/main.js",import.meta.url).href;
      compilerScript.addEventListener("error",scriptError,{once:true});
      document.head.append(compilerScript);
    });
  }
  return compilerPromise;
}
let payloadPromise;
function shutdownCompiler(){
  try{globalThis.botwTrWasmExit?.(0);}catch(error){console.warn("[HybridTR] WebAssembly kapatılırken hata:",error);}
  delete globalThis.botwTrWasm;
  delete globalThis.botwTrWasmExit;
  delete globalThis.__botwTrCompilerError;
  compilerPromise=null;
  payloadPromise=null;
  compilerScript?.remove();
  compilerScript=null;
}
function parseCsv(text){const rows=[];let row=[],field="",quoted=false;for(let i=0;i<text.length;i++){const c=text[i];if(quoted){if(c==='"'&&text[i+1]==='"'){field+='"';i++;}else if(c==='"')quoted=false;else field+=c;}else if(c==='"')quoted=true;else if(c===","){row.push(field);field="";}else if(c==="\n"){row.push(field.replace(/\r$/,""));rows.push(row);row=[];field="";}else field+=c;}if(field.length||row.length){row.push(field.replace(/\r$/,""));rows.push(row);}return rows;}
function findEntry(entries,prefix,suffix){const found=Object.keys(entries).find(p=>p.startsWith(prefix)&&p.endsWith(suffix));if(!found)throw new Error("Kaynak metadata dosyası bulunamadı: "+suffix);return found;}
async function verifySources(entries,root){
 const base=root+"Payload/",originalRoot=base+"OriginalSource/metin/tr/",hybridRoot=base+"HybridSource/metin/tr/";
 const oi=JSON.parse(strFromU8(entries[findEntry(entries,base,"OriginalSource/Metadata/SOURCE-INFO.json")]));
 const om=entries[findEntry(entries,base,"OriginalSource/Metadata/TREE-SHA256.csv")];
 const hi=JSON.parse(strFromU8(entries[findEntry(entries,base,"HybridSource/Metadata/V6.2-CONTEXT-MANIFEST.json")]));
 const hm=entries[findEntry(entries,base,"HybridSource/Metadata/V6.2-TREE-SHA256.csv")];
 const task=entries[findEntry(entries,base,"HybridSource/Metadata/TASK07-RECORD-PATCH.csv")];
 if(oi.source_commit!=="06654862829f7b9947f6dcbea3aed3cd5b1b75f9"||oi.source_file_count!==1060)throw new Error("Orijinal Türkçe kaynak sürümü beklenen v1.3.0 değil.");
 const origRows=parseCsv(strFromU8(om)).slice(1).filter(x=>x.length>=4);if(origRows.length!==1060)throw new Error("Orijinal kaynak manifesti 1.060 satır değil.");
 for(let i=0;i<origRows.length;i++){const [rel,size,hash,commit]=origRows[i];const f=entries[originalRoot+safePath(rel)];if(!f||f.length!==Number(size)||await sha256(f)!==hash.toLowerCase()||commit!==oi.source_commit)throw new Error("Orijinal kaynak doğrulanamadı: "+rel);const j=JSON.parse(strFromU8(f));if(!Array.isArray(j.entries))throw new Error("Orijinal JSON yapısı bozuk: "+rel);}
 if(hi.source_commit!==oi.source_commit||hi.source_file_count!==1060||await sha256(hm)!==hi.integrity.candidate_tree_manifest_sha256.toLowerCase())throw new Error("Hibrit kaynak bağlam manifesti doğrulanamadı.");
 const hybridRows=parseCsv(strFromU8(hm)).slice(1).filter(x=>x.length>=4);if(hybridRows.length!==1060)throw new Error("Hibrit manifest 1.060 satır değil.");
 for(const [rel,size,hash,commit] of hybridRows){const f=entries[hybridRoot+safePath(rel)];if(!f||f.length!==Number(size)||await sha256(f)!==hash.toLowerCase()||commit!==hi.source_commit)throw new Error("Hibrit kaynak doğrulanamadı: "+rel);}
 const patchRows=parseCsv(strFromU8(task)).slice(1);if(patchRows.length!==168)throw new Error("TASK07 onaylı terim listesi 168 kayıt değil.");
 const cache=new Map();for(const row of patchRows){if(row.length<7)throw new Error("TASK07 CSV satırı bozuk.");const rel=safePath(row[2]),label=row[3],en=row[4],tr=row[6],key=hybridRoot+rel;if(!cache.has(key))cache.set(key,JSON.parse(strFromU8(entries[key])));const match=cache.get(key).entries.filter(x=>x.label===label);if(match.length!==1||match[0].en!==en||match[0].tr!==tr)throw new Error("TASK07 onaylı terim kaydı uyuşmuyor: "+rel+" / "+label);}
}
async function loadPayload(){
 if(payloadPromise)return payloadPromise;
 payloadPromise=(async()=>{
  progress(3,"Kaynaklar indiriliyor","Yama ve çeviri kaynakları yükleniyor…");
  const response=await fetch("./payload/Installer-Payload.zip",{cache:"force-cache"});if(!response.ok)throw new Error("Kaynak paketi indirilemedi: HTTP "+response.status);
  const zip=new Uint8Array(await response.arrayBuffer());if(zip.length<100000)throw new Error("Kaynak paketi beklenenden küçük.");
  progress(7,"Kaynaklar açılıyor","Kaynak dosyaları belleğe alınıyor…");
  const rawEntries=unzipSync(zip),entries=Object.fromEntries(Object.entries(rawEntries).map(([path,bytes])=>[path.replaceAll("\\","/"),bytes])),manifest=Object.keys(entries).find(p=>p.endsWith("/PAYLOAD-MANIFEST.csv")||p==="PAYLOAD-MANIFEST.csv");if(!manifest)throw new Error("PAYLOAD-MANIFEST.csv bulunamadı.");
  const root=manifest.slice(0,-"PAYLOAD-MANIFEST.csv".length),rows=parseCsv(strFromU8(entries[manifest])).slice(1).filter(x=>x.length>=3&&x[0]);if(rows.length<2100)throw new Error("Payload manifesti eksik: "+rows.length+" dosya.");
  for(let i=0;i<rows.length;i++){if(i%100===0)progress(7+Math.round(i/rows.length*4),"Kaynaklar doğrulanıyor","SHA-256 kontrolü: "+(i+1)+"/"+rows.length);const [rel,size,hash]=rows[i],f=entries[root+safePath(rel)];if(!f||f.length!==Number(size)||await sha256(f)!==hash.toLowerCase())throw new Error("Payload dosyası doğrulanamadı: "+rel);}
  await verifySources(entries,root);progress(12,"Kaynaklar hazır","1.060 + 1.060 çeviri dosyası ve onaylı terimler doğrulandı.");return{entries,root};
 })().catch(e=>{payloadPromise=null;throw e;});
 return payloadPromise;
}
function toBase64(bytes){let s="";for(let i=0;i<bytes.length;i+=0x8000)s+=String.fromCharCode(...bytes.subarray(i,Math.min(i+0x8000,bytes.length)));return btoa(s);}
function fromBase64(value){const s=atob(value),b=new Uint8Array(s.length);for(let i=0;i<s.length;i++)b[i]=s.charCodeAt(i);return b;}
const decode=b=>new TextDecoder().decode(b),encode=s=>new TextEncoder().encode(s);
function jsonFiles(entries,prefix){return Object.keys(entries).filter(p=>p.startsWith(prefix)&&p.toLowerCase().endsWith(".json")).sort().map(p=>decode(entries[p]));}
function hybridSource(entries,root){const prefix=root+"Payload/HybridSource/metin/tr/";const paths=Object.keys(entries).filter(p=>p.startsWith(prefix)&&p.toLowerCase().endsWith(".json")).sort();return{paths:paths.map(p=>p.slice(prefix.length)),json:paths.map(p=>decode(entries[p]))};}
function modFiles(entries,root,name){const prefix=root+"Payload/Mods/"+name+"/",map=new Map();for(const p of Object.keys(entries)){if(p.startsWith(prefix)&&!p.endsWith("/"))map.set(safePath(p.slice(prefix.length)),new Uint8Array(entries[p]));}if(!map.size)throw new Error("Mod kaynak dosyası bulunamadı: "+name);return map;}
function metadata(name,author,version,description,source){const d={name,version,author,description};if(source)d.source=source;return encode(JSON.stringify(d,null,2));}
async function buildMods(compiler,payload,game){
 const {entries,root}=payload,originalTexts=jsonFiles(entries,root+"Payload/OriginalSource/metin/tr/"),hybrid=hybridSource(entries,root);
 if(originalTexts.length!==1060||hybrid.json.length!==1060)throw new Error("Çeviri kaynak sayıları beklenen 1.060/1.060 değil.");
 progress(16,"Hibrit dil profili hazırlanıyor","41 onaylı Türkçe istisna ve İngilizce terim kuralları uygulanıyor…");
 const hybridTexts=compiler.FilterHybridProfile(hybrid.paths,hybrid.json);
 const eu=await readBytes(game,"extracted/romfs/Pack/Bootup_EUen.pack");
 const hasUs=await fileExists(game,"extracted/romfs/Pack/Bootup_USen.pack",1);
 let us=null;if(hasUs){us=await readBytes(game,"extracted/romfs/Pack/Bootup_USen.pack");if(us.length<100000)throw new Error("Bootup_USen.pack eksik veya bozuk.");}
 let originalRstb=await readBytes(game,"extracted/romfs/System/Resource/ResourceSizeTable.product.srsizetable");
 const original=modFiles(entries,root,"BotW-Turkce-Yama"),hybridMod=modFiles(entries,root,"BotW-Hybrid-Localization");
 progress(23,"Orijinal Türkçe EU paketi derleniyor","Oyun içi metinler orijinal Türkçe katmana işleniyor…");
 let result=JSON.parse(compiler.BuildPack(toBase64(eu),originalTexts,toBase64(originalRstb),"Bootup_EUen.pack",false));
 original.set("romfs/Pack/Bootup_EUen.pack",fromBase64(result.packBase64));originalRstb=fromBase64(result.rstbBase64||toBase64(originalRstb));
 if(us){progress(40,"Orijinal Türkçe US paketi derleniyor","US dil paketi işleniyor…");result=JSON.parse(compiler.BuildPack(toBase64(us),originalTexts,toBase64(originalRstb),"Bootup_USen.pack",false));original.set("romfs/Pack/Bootup_USen.pack",fromBase64(result.packBase64));originalRstb=fromBase64(result.rstbBase64||toBase64(originalRstb));}
 let hybridRstb=originalRstb;
 progress(57,"Hibrit EU paketi derleniyor","İngilizce terimler orijinal Türkçe paket üstüne uygulanıyor…");
 result=JSON.parse(compiler.BuildPack(toBase64(original.get("romfs/Pack/Bootup_EUen.pack")),hybridTexts,toBase64(hybridRstb),"Bootup_EUen.pack",true));
 hybridMod.set("romfs/Pack/Bootup_EUen.pack",fromBase64(result.packBase64));hybridRstb=fromBase64(result.rstbBase64||toBase64(hybridRstb));
 if(us){progress(73,"Hibrit US paketi derleniyor","US dil paketi son kez doğrulanıyor…");result=JSON.parse(compiler.BuildPack(toBase64(original.get("romfs/Pack/Bootup_USen.pack")),hybridTexts,toBase64(hybridRstb),"Bootup_USen.pack",true));hybridMod.set("romfs/Pack/Bootup_USen.pack",fromBase64(result.packBase64));hybridRstb=fromBase64(result.rstbBase64||toBase64(hybridRstb));}
 original.set("romfs/System/Resource/ResourceSizeTable.product.srsizetable",originalRstb);
 hybridMod.set("romfs/System/Resource/ResourceSizeTable.product.srsizetable",hybridRstb);
 original.set("info.json",metadata("BOTW Türkçe Yama","Yusuf Talha Alişan","1.3.0","Orijinal tam Türkçe PC yaması. Kaynak: Yusuf Talha Alişan.","https://github.com/YusufAlisan53/BotW-SavageWind-Turkce"));
 hybridMod.set("info.json",metadata("BOTW Hybrid Localization","BotW-SavageWind-HybridTR","0.1.0-online-preview.1","Hibrit Türkçe hikâye ve diyaloglar; onaylı İngilizce oyun terimleri. Türkçe fontlar dahildir."));
 for(const mod of [original,hybridMod])for(const font of ["romfs/Font/Font_EU.sbfarc","romfs/Font/Font_US.sbfarc"])if(!mod.has(font))throw new Error("Türkçe font dosyası eksik: "+font);
 progress(81,"Paketler hazır","Orijinal ve hibrit modlar bellekte derlendi; şimdi yedekleme başlayacak.");
 return{original,hybridMod};
}
async function walkFiles(dir,base=""){const files=[];for await(const [name,h] of dir.entries()){const rel=base?base+"/"+name:name;if(h.kind==="file")files.push({path:rel,handle:h});else files.push(...await walkFiles(h,rel));}return files;}
async function copyTree(source,target){for(const item of await walkFiles(source))await writeBytes(target,item.path,new Uint8Array(await(await item.handle.getFile()).arrayBuffer()));}
async function deleteTree(parent,name){try{const d=await parent.getDirectoryHandle(name);for await(const [n,h] of d.entries()){if(h.kind==="directory")await deleteTree(d,n);else await d.removeEntry(n);}await parent.removeEntry(name);}catch(e){if(e?.name!=="NotFoundError")throw e;}}
async function writeMap(map,target){for(const [path,bytes] of map)await writeBytes(target,path,bytes);}
async function backupFolder(game,backup,name,manifest){
 const mods=await game.getDirectoryHandle("mods",{create:true});let source;try{source=await mods.getDirectoryHandle(name);}catch(e){if(e?.name==="NotFoundError")return false;throw e;}
 const dest=await dirAt(backup,"mods/"+name,true);
 for(const item of await walkFiles(source)){const bytes=new Uint8Array(await(await item.handle.getFile()).arrayBuffer());await writeBytes(dest,item.path,bytes);manifest.files.push({path:"mods/"+name+"/"+item.path,size:bytes.length,sha256:await sha256(bytes)});}
 return true;
}
async function makeBackup(game){
 const id=new Date().toISOString().replace(/[:.]/g,"-")+"-"+crypto.randomUUID(),backupRoot="backups/BotW-SavageWind-HybridTR/"+id,backup=await dirAt(game,backupRoot,true);
 const manifest={schema:1,product:"BotW-SavageWind-HybridTR",createdUtc:new Date().toISOString(),originalModExisted:false,hybridModExisted:false,modsTxtExisted:false,modsTxtSha256:null,files:[]};
 progress(83,"Mevcut modlar yedekleniyor","İki mod klasörü ve mods.txt ayrı yedek konumuna kopyalanıyor…");
 manifest.originalModExisted=await backupFolder(game,backup,"BotW-Turkce-Yama",manifest);
 manifest.hybridModExisted=await backupFolder(game,backup,"BotW-Hybrid-Localization",manifest);
 try{const bytes=await readBytes(game,"mods.txt");manifest.modsTxtExisted=true;manifest.modsTxtSha256=await sha256(bytes);await writeBytes(backup,"mods.txt",bytes);}catch(e){if(e?.name!=="NotFoundError")throw e;}
 manifest.files.sort((a,b)=>a.path.localeCompare(b.path));await writeBytes(backup,"backup-manifest.json",encode(JSON.stringify(manifest,null,2)));
 for(const f of manifest.files){const b=await readBytes(backup,f.path);if(b.length!==f.size||await sha256(b)!==f.sha256)throw new Error("Yedek hash doğrulaması başarısız: "+f.path);}
 if(manifest.modsTxtExisted&&await sha256(await readBytes(backup,"mods.txt"))!==manifest.modsTxtSha256)throw new Error("mods.txt yedeği doğrulanamadı.");
 state.backupRoot=backupRoot;ui.restore.disabled=false;return{backupRoot,manifest};
}
async function restoreFromBackup(game,backupRoot,manifest){
 const backup=await dirAt(game,backupRoot),mods=await game.getDirectoryHandle("mods",{create:true});
 for(const name of ["BotW-Turkce-Yama","BotW-Hybrid-Localization"]){await deleteTree(mods,name);const existed=name==="BotW-Turkce-Yama"?manifest.originalModExisted:manifest.hybridModExisted;if(existed){const src=await dirAt(backup,"mods/"+name),dest=await mods.getDirectoryHandle(name,{create:true});await copyTree(src,dest);}}
 if(manifest.modsTxtExisted){const b=await readBytes(backup,"mods.txt");if(await sha256(b)!==manifest.modsTxtSha256)throw new Error("Önceki mods.txt yedeği değişmiş.");await writeBytes(game,"mods.txt",b);}else{try{await game.removeEntry("mods.txt");}catch(e){if(e?.name!=="NotFoundError")throw e;}}
}
async function latestBackup(game){try{const root=await dirAt(game,"backups/BotW-SavageWind-HybridTR"),names=[];for await(const[n,h]of root.entries())if(h.kind==="directory")names.push(n);names.sort().reverse();for(const n of names){try{const p="backups/BotW-SavageWind-HybridTR/"+n,b=await dirAt(game,p),m=JSON.parse(decode(await readBytes(b,"backup-manifest.json")));if(m.schema===1&&m.product==="BotW-SavageWind-HybridTR")return{backupRoot:p,manifest:m};}catch{}}}catch{}return null;}
async function installTransaction(game,built){
 const {backupRoot,manifest}=await makeBackup(game),stageName=".HybridTR-Online-Stage-"+crypto.randomUUID(),stage=await game.getDirectoryHandle(stageName,{create:true});
 try{
  progress(88,"Kurulum hazırlanıyor","Derlenmiş modlar geçici klasöre yazılıyor…");
  const originalStage=await stage.getDirectoryHandle("BotW-Turkce-Yama",{create:true}),hybridStage=await stage.getDirectoryHandle("BotW-Hybrid-Localization",{create:true});
  await writeMap(built.original,originalStage);await writeMap(built.hybridMod,hybridStage);
  const mods=await game.getDirectoryHandle("mods",{create:true});
  progress(92,"Yama uygulanıyor","Önceki proje modları yedekli biçimde yenileniyor…");
  await deleteTree(mods,"BotW-Turkce-Yama");await deleteTree(mods,"BotW-Hybrid-Localization");
  const liveOriginal=await mods.getDirectoryHandle("BotW-Turkce-Yama",{create:true}),liveHybrid=await mods.getDirectoryHandle("BotW-Hybrid-Localization",{create:true});
  await copyTree(originalStage,liveOriginal);await copyTree(hybridStage,liveHybrid);
  let previous=[];try{previous=decode(await readBytes(game,"mods.txt")).replace(/^\uFEFF/,"").split(/\r?\n/);if(previous.at(-1)==="")previous.pop();}catch(e){if(e?.name!=="NotFoundError")throw e;}
  const lines=["1 BotW-Hybrid-Localization","1 BotW-Turkce-Yama",...previous.filter(x=>!/^\s*[01]\s+(BotW-Hybrid-Localization|BotW-Turkce-Yama)\s*$/i.test(x))];
  await writeBytes(game,"mods.txt",encode(lines.join("\r\n")+"\r\n"));
  const list=decode(await readBytes(game,"mods.txt")).split(/\r?\n/).filter(Boolean);
  if(list[0]?.trim()!=="1 BotW-Hybrid-Localization"||list[1]?.trim()!=="1 BotW-Turkce-Yama")throw new Error("mods.txt mod önceliği doğrulanamadı.");
  for(const [name,map,dir] of [["orijinal",built.original,liveOriginal],["hibrit",built.hybridMod,liveHybrid]])for(const [p,expected] of map){const actual=await readBytes(dir,p);if(actual.length!==expected.length||await sha256(actual)!==await sha256(expected))throw new Error(name+" mod dosyası doğrulanamadı: "+p);}
  progress(100,"Kurulum tamamlandı","İki mod ve mods.txt doğrulandı. Yedek: "+backupRoot);return backupRoot;
 }catch(error){
  progress(null,"Geri alma yapılıyor","Kurulum sırasında hata oluştu; eski dosyalar yedekten geri yükleniyor…");
  try{await restoreFromBackup(game,backupRoot,manifest);}catch(rollback){throw new Error(error.message+"\nGeri alma hatası: "+rollback.message+"\nYedek: "+backupRoot);}
  throw error;
 }finally{await deleteTree(game,stageName);}
}
async function install(){
 if(!state.directory||!state.checks?.valid||state.running)return;
 if(!confirm("Seçilen Savage Wind klasörüne yama kurulacak. Mevcut proje modları ve mods.txt yedeklenecek. Devam edilsin mi?"))return;
 setBusy(true);
 try{
  progress(1,"Hazırlanıyor","Kurulum bileşenleri yükleniyor…");
  const compiler=await getCompiler();
  const payload=await loadPayload();
  const built=await buildMods(compiler,payload,state.directory);
  await installTransaction(state.directory,built);
  await folderCheck(state.directory);
  endProgress(true,"Kurulum tamamlandı. Yedek: "+state.backupRoot);
 }catch(error){
  endProgress(false,error?.message||String(error));
  console.error(error);
 }finally{
  shutdownCompiler();
  setBusy(false);
 }
}
async function restore(){
 if(!state.directory||state.running)return;const backup=await latestBackup(state.directory);if(!backup){endProgress(false,"Geri alınabilecek online kurulum yedeği bulunamadı.");return;}
 if(!confirm("En son online kurulum geri alınacak. Önceki modlar ve mods.txt yedekten geri yüklenecek. Devam edilsin mi?"))return;
 setBusy(true);try{progress(10,"Yedek doğrulanıyor","Yedeklenen dosyaların SHA-256 değerleri kontrol ediliyor…");const dir=await dirAt(state.directory,backup.backupRoot);for(const f of backup.manifest.files){const b=await readBytes(dir,f.path);if(b.length!==f.size||await sha256(b)!==f.sha256)throw new Error("Yedek dosyası doğrulanamadı: "+f.path);}if(backup.manifest.modsTxtExisted&&await sha256(await readBytes(dir,"mods.txt"))!==backup.manifest.modsTxtSha256)throw new Error("mods.txt yedeği doğrulanamadı.");progress(65,"Önceki kurulum geri yükleniyor","Mod klasörleri ve mod listesi geri alınıyor…");await restoreFromBackup(state.directory,backup.backupRoot,backup.manifest);state.backupRoot=null;endProgress(true,"Önceki modlar ve mods.txt geri yüklendi.");await folderCheck(state.directory);}catch(e){endProgress(false,e?.message||String(e));}finally{setBusy(false);}
}
ui.choose.addEventListener("click",chooseFolder);
ui.install.addEventListener("click",install);
ui.restore.addEventListener("click",restore);
if(!supported()){
  ui.notice.hidden=false;
  ui.choose.disabled=true;
  ui.install.disabled=true;
}
