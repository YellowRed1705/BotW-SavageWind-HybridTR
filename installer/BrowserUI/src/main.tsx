import React, { useCallback, useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import "./style.css";

type Status = { version:string; selectedGameExe:string|null; launcherTurkish:boolean; uiLanguage:string; gameValid:boolean; canRestorePatch:boolean; canRollbackApp:boolean };
type Operation = { id:string; kind:string; running:boolean; success:boolean|null; progress:number; message:string; logs:string[] };
type UpdateInfo = { available:boolean; currentVersion:string; latestTag:string|null; releaseNotes:string; message:string; canRollback:boolean };
const SESSION = new URLSearchParams(window.location.search).get("session") ?? "";

async function api<T>(path:string,init:RequestInit={}):Promise<T>{
  const headers=new Headers(init.headers);
  headers.set("X-HybridTR-Session",SESSION);
  headers.set("Accept","application/json");
  if(init.body) headers.set("Content-Type","application/json");
  const response=await fetch(path,{...init,headers,cache:"no-store"});
  const type=response.headers.get("content-type")??"";
  const payload=type.includes("application/json")?await response.json():await response.text();
  if(!response.ok){
    const message=typeof payload==="object"&&payload&&"message" in payload?String(payload.message):String(payload||"İstek tamamlanamadı.");
    throw new Error(message);
  }
  return payload as T;
}

const texts={
  tr:{
    eyebrow:"THE LEGEND OF ZELDA · SAVAGE WIND",title:"Hibrit Türkçe Yama",subtitle:"Kurulum, geri alma ve güncellemeler. Tek bir sade arayüzden.",
    local:"YEREL UYGULAMA",ready:"Hazır",game:"Oyun klasörü",gameHint:"SavageWind.exe dosyasını seç veya bilgisayarında otomatik ara.",
    detect:"Oyunları bul",browse:"Gözat",notSelected:"Henüz oyun klasörü seçilmedi.",menu:"Savage Wind menü dili",turkish:"Türkçe",english:"İngilizce",
    install:"Yamayı kur",restore:"Önceki yamayı geri al",launch:"Oyunu başlat",safety:"Kurulumdan önce mevcut modlar ve mods.txt güvenli şekilde yedeklenir.",
    activity:"İşlem durumu",waiting:"Bir işlem başlatıldığında ayrıntılar burada görünecek.",updates:"Uygulama güncellemeleri",
    current:"Yüklü sürüm",check:"Güncellemeleri kontrol et",update:"Yeni sürümü yükle",rollback:"Önceki sürüme dön",
    updateBackup:"Güncelleme öncesinde uygulama dosyaları yedeklenir. Geri dönüş arayüzden yapılabilir.",
    credit:"Orijinal Türkçe çevirinin sahibi Yusuf Talha Alişan'dır. Hibrit düzenleme bağımsız bir uyarlamadır.",
    footer:"Savage Wind standalone · Windows",working:"İşlem devam ediyor…",progress:"İlerleme",
    confirmInstall:"Seçilen Savage Wind klasörüne Türkçe yama kurulacak. Mevcut modlar ve mods.txt yedeklenecek. Devam edilsin mi?",
    confirmRestore:"Seçilen Savage Wind klasöründeki mevcut yama geri alınacak. Devam edilsin mi?",
    confirmUpdate:"Yeni uygulama sürümü indirilecek. Mevcut uygulama dosyaları yedeklenerek güncellenecek. Devam edilsin mi?",
    confirmRollback:"Önceki uygulama sürümü geri yüklenecek. Devam edilsin mi?",
    noBackup:"Önceki sürüm yedeği bulunmuyor.",backup:"Önceki sürüm yedeği mevcut.",
    noUpdate:"Daha yeni bir tarayıcı Beta sürümü yayımlanmamış.",updateAvailable:"Yeni sürüm bulundu",patchSuccess:"İşlem başarıyla tamamlandı.",patchFailed:"İşlem tamamlanamadı.",
    checking:"Kontrol ediliyor…",installed:"Oyun klasörü doğrulandı.",searching:"Oyun klasörleri taranıyor…",exit:"Kapat",confirmExit:"Hibrit Yama uygulaması kapatılacak. Devam edilsin mi?",closing:"Uygulama kapatılıyor…"
  },
  en:{
    eyebrow:"THE LEGEND OF ZELDA · SAVAGE WIND",title:"Hybrid Turkish Patch",subtitle:"Install, restore and update from one clean interface.",
    local:"LOCAL APPLICATION",ready:"Ready",game:"Game folder",gameHint:"Select savagewind.exe or automatically search this PC.",
    detect:"Find games",browse:"Browse",notSelected:"No game folder selected yet.",menu:"Savage Wind menu language",turkish:"Turkish",english:"English",
    install:"Install patch",restore:"Restore previous patch",launch:"Launch game",safety:"Existing mods and mods.txt are backed up before installation.",
    activity:"Operation status",waiting:"Details will appear here when an operation starts.",updates:"Application updates",
    current:"Installed version",check:"Check for updates",update:"Install update",rollback:"Restore previous version",
    updateBackup:"Application files are backed up before an update. You can roll back from this interface.",
    credit:"The original Turkish translation belongs to Yusuf Talha Alişan. The hybrid edit is an independent adaptation.",
    footer:"Savage Wind standalone · Windows",working:"Working…",progress:"Progress",
    confirmInstall:"The patch will be installed in the selected Savage Wind folder. Existing mods and mods.txt will be backed up. Continue?",
    confirmRestore:"The current patch in the selected Savage Wind folder will be restored. Continue?",
    confirmUpdate:"The new application version will be downloaded. Existing application files will be backed up before replacement. Continue?",
    confirmRollback:"The previous application version will be restored. Continue?",
    noBackup:"No previous version backup was found.",backup:"A previous version backup is available.",
    noUpdate:"No newer browser Beta has been published.",updateAvailable:"Update available",patchSuccess:"Operation completed successfully.",patchFailed:"The operation could not be completed.",
    checking:"Checking…",installed:"Game folder verified.",searching:"Searching game folders…",exit:"Exit",confirmExit:"The HybridTR application will close. Continue?",closing:"Closing application…"
  }
};

function App(){
  const [status,setStatus]=useState<Status|null>(null);
  const [update,setUpdate]=useState<UpdateInfo|null>(null);
  const [operation,setOperation]=useState<Operation|null>(null);
  const [candidates,setCandidates]=useState<string[]>([]);
  const [launcherTurkish,setLauncherTurkish]=useState(true);
  const [language,setLanguage]=useState<"tr"|"en">("tr");
  const [busy,setBusy]=useState(false);
  const [checking,setChecking]=useState(false);
  const [updating,setUpdating]=useState(false);
  const [message,setMessage]=useState("");
  const [showLogs,setShowLogs]=useState(false);
  const t=texts[language];
  const selectedGame=status?.selectedGameExe??null;

  const refreshStatus=useCallback(async()=>{
    const next=await api<Status>("/api/status");
    setStatus(next);
    setLanguage(next.uiLanguage==="en"?"en":"tr");
    setLauncherTurkish(next.launcherTurkish);
  },[]);
  const checkUpdates=useCallback(async(silent=false)=>{
    setChecking(true);
    try{const next=await api<UpdateInfo>("/api/updates/check");setUpdate(next);if(!silent)setMessage(next.message);}
    catch(e){if(!silent)setMessage(e instanceof Error?e.message:String(e));}
    finally{setChecking(false);}
  },[]);

  useEffect(()=>{
    if(!SESSION){setMessage("Oturum bulunamadı. BAT dosyasını yeniden çalıştırın.");return;}
    refreshStatus().catch(e=>setMessage(String(e)));
    checkUpdates(true);
  },[refreshStatus,checkUpdates]);

  const savePreferences=async(nextLanguage:"tr"|"en",nextMenuTurkish:boolean)=>{
    setLanguage(nextLanguage);setLauncherTurkish(nextMenuTurkish);
    try{await api("/api/preferences",{method:"POST",body:JSON.stringify({uiLanguage:nextLanguage,launcherTurkish:nextMenuTurkish})});}
    catch(e){setMessage(e instanceof Error?e.message:String(e));}
  };
  const detectGames=async()=>{
    setBusy(true);setMessage(t.searching);setCandidates([]);
    try{
      const result=await api<{candidates:string[];message:string}>("/api/games/detect");
      setCandidates(result.candidates);setMessage(result.message);await refreshStatus();
    }catch(e){setMessage(e instanceof Error?e.message:String(e));}
    finally{setBusy(false);}
  };
  const selectGame=async(exePath:string)=>{
    setBusy(true);
    try{
      await api("/api/games/select",{method:"POST",body:JSON.stringify({exePath})});
      setCandidates([]);setMessage(t.installed);await refreshStatus();
    }catch(e){setMessage(e instanceof Error?e.message:String(e));}
    finally{setBusy(false);}
  };
  const browseGame=async()=>{
    setBusy(true);
    try{
      const result=await api<{cancelled:boolean}>("/api/games/browse",{method:"POST",body:"{}"});
      if(!result.cancelled){setMessage(t.installed);await refreshStatus();}
    }catch(e){setMessage(e instanceof Error?e.message:String(e));}
    finally{setBusy(false);}
  };
  const runOperation=async(kind:"install"|"restore")=>{
    if(!window.confirm(kind==="install"?t.confirmInstall:t.confirmRestore))return;
    setBusy(true);setOperation(null);setMessage(t.working);
    try{
      const initial=await api<Operation>("/api/"+kind,{
        method:"POST",
        body:kind==="install"?JSON.stringify({launcherTurkish}):"{}"
      });
      setOperation(initial);
      const poll=async()=>{
        try{
          const latest=await api<Operation>("/api/operations/"+initial.id);
          setOperation(latest);
          if(latest.running)window.setTimeout(poll,650);
          else{setBusy(false);setMessage(latest.success?t.patchSuccess:(latest.message||t.patchFailed));await refreshStatus();}
        }catch(e){setBusy(false);setMessage(e instanceof Error?e.message:String(e));}
      };
      window.setTimeout(poll,350);
    }catch(e){setBusy(false);setMessage(e instanceof Error?e.message:String(e));}
  };
  const installUpdate=async()=>{
    if(!window.confirm(t.confirmUpdate))return;
    setUpdating(true);setMessage(t.working);
    try{const result=await api<{message:string}>("/api/updates/install",{method:"POST",body:"{}"});setMessage(result.message);}
    catch(e){setUpdating(false);setMessage(e instanceof Error?e.message:String(e));}
  };
  const rollbackApp=async()=>{
    if(!window.confirm(t.confirmRollback))return;
    setUpdating(true);setMessage(t.working);
    try{const result=await api<{message:string}>("/api/updates/rollback",{method:"POST",body:"{}"});setMessage(result.message);}
    catch(e){setUpdating(false);setMessage(e instanceof Error?e.message:String(e));}
  };
  const launchGame=async()=>{
    try{await api("/api/games/launch",{method:"POST",body:"{}"});setMessage(language==="tr"?"Oyun başlatıldı.":"Game launched.");}
    catch(e){setMessage(e instanceof Error?e.message:String(e));}
  };
  const exitApp=async()=>{
    if(!window.confirm(t.confirmExit))return;
    setMessage(t.closing);
    try{await api("/api/exit",{method:"POST",body:"{}"});}
    catch(e){setMessage(e instanceof Error?e.message:String(e));}
  };
  const logEntries=useMemo(()=>operation?.logs??[],[operation]);

  return <main className="app-shell">
    <div className="ambient ambient-one"/><div className="ambient ambient-two"/>
    <header className="topbar">
      <a className="brand" href="#"><span className="brand-mark">H</span><span className="brand-copy"><strong>HYBRID<span>TR</span></strong><small>SAVAGE WIND PATCH</small></span></a>
      <div className="topbar-right"><span className="local-pill"><i/>{t.local}</span><div className="language-switch"><button className={language==="tr"?"active":""} onClick={()=>savePreferences("tr",launcherTurkish)}>TR</button><button className={language==="en"?"active":""} onClick={()=>savePreferences("en",launcherTurkish)}>EN</button></div><button className="exit-button" onClick={exitApp}><PowerIcon/>{t.exit}</button></div>
    </header>
    <section className="hero">
      <div className="hero-copy"><div className="eyebrow"><span className="eyebrow-line"/>{t.eyebrow}</div><h1>{t.title}<span className="title-period">.</span></h1><p>{t.subtitle}</p></div>
      <div className="version-card"><div className="version-orb">H</div><div><div className="version-kicker">HYBRID EDITION</div><div className="version-number">{status?.version??"0.1.0-beta"}</div><div className="version-status"><span className="pulse-dot"/>{t.ready}</div></div></div>
    </section>
    <section className="workspace">
      <div className="main-column">
        <article className="panel">
          <div className="panel-heading"><div className="heading-icon"><GamepadIcon/></div><div><div className="section-kicker">01 / SETUP</div><h2>{t.game}</h2></div><span className="step-state">{status?.gameValid?"●":"○"}</span></div>
          <p className="panel-description">{t.gameHint}</p>
          <div className="path-box"><span className="path-icon"><FolderIcon/></span><span className={selectedGame?"path-value":"path-value muted"}>{selectedGame??t.notSelected}</span>{status?.gameValid&&<span className="verified"><CheckIcon/> VERIFIED</span>}</div>
          <div className="button-row"><button className="button button-primary" onClick={detectGames} disabled={busy}><ScanIcon/>{t.detect}</button><button className="button button-secondary" onClick={browseGame} disabled={busy}><FolderIcon/>{t.browse}</button>{status?.gameValid&&<button className="button button-quiet" onClick={launchGame} disabled={busy}><PlayIcon/>{t.launch}</button>}</div>
          {candidates.length>0&&<div className="candidate-list"><div className="candidate-title">{t.detect}</div>{candidates.map(path=><button className="candidate-item" key={path} onClick={()=>selectGame(path)}><span><FolderIcon/>{path}</span><ChevronIcon/></button>)}</div>}
          <div className="subtle-note"><ShieldIcon/>{t.safety}</div>
        </article>
        <article className="panel">
          <div className="panel-heading"><div className="heading-icon"><LayersIcon/></div><div><div className="section-kicker">02 / PATCH</div><h2>HYBRID TURKISH</h2></div><span className="step-state">●</span></div>
          <div className="patch-description"><strong>{language==="tr"?"Türkçe hikâye, İngilizce oyun terminolojisi.":"Turkish story, English in-game terminology."}</strong><p>{language==="tr"?"Hibrit paket mevcut kurulum motoruyla hazırlanır. Orijinal çeviri kaynakları korunur ve gerekli oyun dosyaları kurulum sırasında doğrulanır.":"The hybrid package is prepared by the existing installer engine. Original translation sources are preserved and required game files are verified during installation."}</p></div>
          <div className="menu-language"><div><strong>{t.menu}</strong><small>{language==="tr"?"Oyunun menü dili için tercih.":"Preference for the in-game menu language."}</small></div><div className="segmented"><button className={launcherTurkish?"active":""} onClick={()=>savePreferences(language,true)}>{t.turkish}</button><button className={!launcherTurkish?"active":""} onClick={()=>savePreferences(language,false)}>{t.english}</button></div></div>
          <div className="button-row install-actions"><button className="button button-install" onClick={()=>runOperation("install")} disabled={!status?.gameValid||busy}><SparkleIcon/>{t.install}</button><button className="button button-restore" onClick={()=>runOperation("restore")} disabled={!status?.canRestorePatch||busy}><UndoIcon/>{t.restore}</button></div>
          <div className="subtle-note"><ShieldIcon/>{t.safety}</div>
        </article>
        <article className="panel activity-panel">
          <div className="panel-heading"><div className="heading-icon"><ActivityIcon/></div><div><div className="section-kicker">03 / ACTIVITY</div><h2>{t.activity}</h2></div>{operation&&<span className={operation.running?"operation-badge running":operation.success?"operation-badge done":"operation-badge failed"}>{operation.running?t.working:operation.success?"SUCCESS":"FAILED"}</span>}</div>
          {operation?<><div className="operation-message">{operation.message}</div><div className="progress-meta"><span>{t.progress}</span><strong>{operation.progress}%</strong></div><div className="progress-track"><span style={{width:operation.progress+"%"}}/></div><button className="log-toggle" onClick={()=>setShowLogs(!showLogs)}>{showLogs?"−":"+"} {showLogs?"Hide":"Show"} details</button>{showLogs&&<div className="log-window">{logEntries.map((line,index)=><div key={index}>{line}</div>)}</div>}</>:<div className="empty-activity"><span className="activity-radar"><ActivityIcon/></span><p>{t.waiting}</p></div>}
          {message&&<div className="feedback-message"><span className="feedback-mark">i</span>{message}</div>}
        </article>
      </div>
      <aside className="side-column">
        <article className="panel update-panel">
          <div className="panel-heading"><div className="heading-icon update-icon"><RefreshIcon/></div><div><div className="section-kicker">04 / MAINTENANCE</div><h2>{t.updates}</h2></div></div>
          <div className="current-version"><span>{t.current}</span><strong>{status?.version??"—"}</strong></div>
          {update?.available?<div className="update-available"><span className="update-spark">✦</span><div><strong>{t.updateAvailable}: {update.latestTag}</strong><small>{update.message}</small></div></div>:<div className="update-status"><span className="status-check"><CheckIcon/></span><span>{update?.message??t.noUpdate}</span></div>}
          <button className="button button-secondary button-full" onClick={()=>checkUpdates(false)} disabled={checking||updating}><RefreshIcon/>{checking?t.checking:t.check}</button>
          {update?.available&&<button className="button button-primary button-full" onClick={installUpdate} disabled={updating}><DownloadIcon/>{t.update}</button>}
          <div className="update-divider"/>
          <div className="backup-info"><span className="backup-icon"><HistoryIcon/></span><div><strong>{t.rollback}</strong><small>{status?.canRollbackApp||update?.canRollback?t.backup:t.noBackup}</small></div></div>
          <button className="button button-quiet button-full" onClick={rollbackApp} disabled={updating||!(status?.canRollbackApp||update?.canRollback)}><UndoIcon/>{t.rollback}</button>
          <p className="backup-footnote">{t.updateBackup}</p>
        </article>
        <article className="credit-card"><div className="credit-emblem">✦</div><div className="credit-kicker">WITH RESPECT</div><p>{t.credit}</p><div className="credit-line"/><span>HYBRIDTR · COMMUNITY PROJECT</span></article>
      </aside>
    </section>
    <footer className="footer"><span>{t.footer}</span><span>HYBRIDTR <b>·</b> {status?.version??"BETA"}</span></footer>
    {updating&&<div className="update-overlay"><div className="spinner"/><strong>{language==="tr"?"Uygulama güncelleniyor":"Updating application"}</strong><span>{language==="tr"?"Önceki sürüm yedekleniyor. Yeni arayüz birazdan açılacak.":"The previous version is being backed up. The new interface will open shortly."}</span></div>}
  </main>;
}

function GamepadIcon(){return <svg viewBox="0 0 24 24"><path d="M6.5 9.2h11a4.5 4.5 0 0 1 4.3 5.8l-.8 2.7a2.7 2.7 0 0 1-4.3 1.3l-2.1-1.7h-5.2l-2.1 1.7A2.7 2.7 0 0 1 3 17.7l-.8-2.7a4.5 4.5 0 0 1 4.3-5.8Z"/><path d="M7.5 12v4m-2-2h4m7-1h.01M17 15h.01"/></svg>;}
function FolderIcon(){return <svg viewBox="0 0 24 24"><path d="M3 7.5A2.5 2.5 0 0 1 5.5 5H10l2 2h6.5A2.5 2.5 0 0 1 21 9.5v8a2.5 2.5 0 0 1-2.5 2.5h-13A2.5 2.5 0 0 1 3 17.5Z"/><path d="M3 9h18"/></svg>;}
function ScanIcon(){return <svg viewBox="0 0 24 24"><path d="M4 8V5a1 1 0 0 1 1-1h3m8 0h3a1 1 0 0 1 1 1v3M20 16v3a1 1 0 0 1-1 1h-3m-8 0H5a1 1 0 0 1-1-1v-3M4 12h16"/></svg>;}
function CheckIcon(){return <svg viewBox="0 0 24 24"><path d="m5 12 4.5 4.5L19 7"/></svg>;}
function PlayIcon(){return <svg viewBox="0 0 24 24"><path d="m8 5 11 7-11 7Z"/></svg>;}
function ChevronIcon(){return <svg viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg>;}
function ShieldIcon(){return <svg viewBox="0 0 24 24"><path d="M12 3 20 6v5c0 5-3.4 8.5-8 10-4.6-1.5-8-5-8-10V6Z"/><path d="m9 12 2 2 4-4"/></svg>;}
function LayersIcon(){return <svg viewBox="0 0 24 24"><path d="m12 3 9 5-9 5-9-5Z"/><path d="m3 12 9 5 9-5M3 16l9 5 9-5"/></svg>;}
function SparkleIcon(){return <svg viewBox="0 0 24 24"><path d="m12 3 1.5 6.5L20 11l-6.5 1.5L12 19l-1.5-6.5L4 11l6.5-1.5Z"/></svg>;}
function UndoIcon(){return <svg viewBox="0 0 24 24"><path d="M9 14 4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-2"/></svg>;}
function ActivityIcon(){return <svg viewBox="0 0 24 24"><path d="M3 12h4l3-8 4 16 3-8h4"/></svg>;}
function RefreshIcon(){return <svg viewBox="0 0 24 24"><path d="M20 7v5h-5"/><path d="M4 17v-5h5"/><path d="M5.6 9a7 7 0 0 1 11.6-2L20 12M4 12l2.8 5a7 7 0 0 0 11.6-2"/></svg>;}
function DownloadIcon(){return <svg viewBox="0 0 24 24"><path d="M12 3v12m-5-5 5 5 5-5"/><path d="M4 17v3h16v-3"/></svg>;}
function HistoryIcon(){return <svg viewBox="0 0 24 24"><path d="M3 12a9 9 0 1 0 2.6-6.4L3 8"/><path d="M3 3v5h5m4-1v5l3 2"/></svg>;}
function PowerIcon(){return <svg viewBox="0 0 24 24"><path d="M12 2v10"/><path d="M5.2 5.2a9.6 9.6 0 1 0 13.6 0"/></svg>;}

createRoot(document.getElementById("root")!).render(<React.StrictMode><App/></React.StrictMode>);
