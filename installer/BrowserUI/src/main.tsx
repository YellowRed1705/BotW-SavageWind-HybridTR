import React, { useCallback, useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import "./style.css";

type Status = { version: string; selectedGameExe: string | null; launcherTurkish: boolean; uiLanguage: string; gameValid: boolean; canRestorePatch: boolean; canRollbackApp: boolean };
type Operation = { id: string; kind: string; running: boolean; success: boolean | null; progress: number; message: string; logs: string[] };
type UpdateInfo = { available: boolean; currentVersion: string; latestTag: string | null; releaseNotes: string; message: string; canRollback: boolean };
const SESSION = new URLSearchParams(window.location.search).get("session") ?? "";

async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("X-HybridTR-Session", SESSION);
  headers.set("Accept", "application/json");
  if (init.body) headers.set("Content-Type", "application/json");
  const response = await fetch(path, { ...init, headers, cache: "no-store" });
  const contentType = response.headers.get("content-type") ?? "";
  const payload = contentType.includes("application/json") ? await response.json() : await response.text();
  if (!response.ok) {
    const message = typeof payload === "object" && payload && "message" in payload ? String(payload.message) : String(payload || "Request failed.");
    throw new Error(message);
  }
  return payload as T;
}

const copy = {
  tr: {
    title:"Hibrit Türkçe Yama", subtitle:"Savage Wind için kolay ve güvenli kurulum.",
    gameFolder:"Oyun klasörü", gameHint:"SavageWind.exe dosyasını seç veya bilgisayarında otomatik ara.",
    noGame:"Henüz oyun klasörü seçilmedi.", detect:"Oyunları bul", browse:"Gözat",
    chooseDetected:"Kullanacağın oyun kurulumunu seç.", verified:"Oyun bulundu",
    menuLanguage:"Oyun menü dili", turkish:"Türkçe", english:"İngilizce",
    install:"YAMAYI KUR", installHint:"Mevcut modlar ve ayarlar kurulumdan önce yedeklenir.",
    launch:"Oyunu başlat", advanced:"Gelişmiş seçenekler",
    restore:"Önceki yamayı geri al", updates:"Uygulama güncellemeleri",
    checkUpdates:"Güncellemeleri kontrol et", installUpdate:"Yeni sürümü yükle",
    rollbackApp:"Önceki uygulama sürümüne dön",
    patchBackupAvailable:"Önceki yama geri alınabilir.", noPatchBackup:"Geri alınabilecek yama yedeği bulunamadı.",
    appBackupAvailable:"Önceki uygulama sürümü yedekli.", noAppBackup:"Geri dönülebilecek uygulama yedeği yok.",
    noUpdate:"Uygulama güncel.", updateAvailable:"Yeni sürüm bulundu",
    working:"İşlem devam ediyor…", progress:"İlerleme",
    showDetails:"İşlem kayıtlarını göster", hideDetails:"İşlem kayıtlarını gizle",
    close:"Kapat",
    confirmInstall:"Hibrit Türkçe yama seçilen oyun klasörüne kurulacak. Mevcut modlar ve ayarlar yedeklenecek. Devam edilsin mi?",
    confirmRestore:"Seçilen oyun klasöründeki mevcut yama geri alınacak. Devam edilsin mi?",
    confirmUpdate:"Yeni uygulama sürümü indirilecek. Önce mevcut sürüm yedeklenecek. Devam edilsin mi?",
    confirmRollback:"Önceki uygulama sürümü geri yüklenecek. Devam edilsin mi?",
    confirmExit:"Hibrit Yama uygulaması kapatılacak. Devam edilsin mi?",
    searching:"Oyun klasörleri taranıyor…", selected:"Oyun klasörü doğrulandı.",
    installSuccess:"Yama başarıyla kuruldu.", restoreSuccess:"Önceki yama geri yüklendi.",
    failed:"İşlem tamamlanamadı.", closing:"Uygulama kapatılıyor…",
    startupError:"Oturum bulunamadı. Bu pencereyi kapatıp 00 Hibrit Yamayı Kur.bat dosyasını yeniden çalıştırın.",
    credit:"Orijinal Türkçe çeviri: Yusuf Talha Alişan."
  },
  en: {
    title:"Hybrid Turkish Patch", subtitle:"A simple and safe setup for Savage Wind.",
    gameFolder:"Game folder", gameHint:"Select savagewind.exe or automatically search this PC.",
    noGame:"No game folder selected yet.", detect:"Find games", browse:"Browse",
    chooseDetected:"Select the game installation you want to use.", verified:"Game found",
    menuLanguage:"In-game menu language", turkish:"Turkish", english:"English",
    install:"INSTALL PATCH", installHint:"Existing mods and settings are backed up before installation.",
    launch:"Launch game", advanced:"Advanced options",
    restore:"Restore previous patch", updates:"Application updates",
    checkUpdates:"Check for updates", installUpdate:"Install update",
    rollbackApp:"Restore previous app version",
    patchBackupAvailable:"The previous patch can be restored.", noPatchBackup:"No patch backup is available.",
    appBackupAvailable:"The previous app version is backed up.", noAppBackup:"No previous app version backup is available.",
    noUpdate:"The application is up to date.", updateAvailable:"Update available",
    working:"Working…", progress:"Progress",
    showDetails:"Show operation log", hideDetails:"Hide operation log",
    close:"Exit",
    confirmInstall:"The Hybrid Turkish patch will be installed in the selected game folder. Existing mods and settings will be backed up. Continue?",
    confirmRestore:"The current patch in the selected game folder will be restored. Continue?",
    confirmUpdate:"The new application version will be downloaded. The current version will be backed up first. Continue?",
    confirmRollback:"The previous application version will be restored. Continue?",
    confirmExit:"The HybridTR application will close. Continue?",
    searching:"Searching for game folders…", selected:"Game folder verified.",
    installSuccess:"The patch was installed successfully.", restoreSuccess:"The previous patch was restored.",
    failed:"The operation could not be completed.", closing:"Closing application…",
    startupError:"The session could not be found. Close this page and run 00 Hibrit Yamayı Kur.bat again.",
    credit:"Original Turkish translation: Yusuf Talha Alişan."
  }
};

function App() {
  const [status, setStatus] = useState<Status | null>(null);
  const [update, setUpdate] = useState<UpdateInfo | null>(null);
  const [operation, setOperation] = useState<Operation | null>(null);
  const [candidates, setCandidates] = useState<string[]>([]);
  const [launcherTurkish, setLauncherTurkish] = useState(true);
  const [language, setLanguage] = useState<"tr" | "en">("tr");
  const [busy, setBusy] = useState(false);
  const [checking, setChecking] = useState(false);
  const [updating, setUpdating] = useState(false);
  const [showLogs, setShowLogs] = useState(false);
  const [message, setMessage] = useState("");
  const t = copy[language];
  const selectedGame = status?.selectedGameExe ?? null;

  const refreshStatus = useCallback(async () => {
    const next = await api<Status>("/api/status");
    setStatus(next);
    setLanguage(next.uiLanguage === "en" ? "en" : "tr");
    setLauncherTurkish(next.launcherTurkish);
  }, []);

  const checkUpdates = useCallback(async (silent = false) => {
    setChecking(true);
    try {
      const next = await api<UpdateInfo>("/api/updates/check");
      setUpdate(next);
      if (!silent) setMessage(next.message);
    } catch (error) {
      if (!silent) setMessage(error instanceof Error ? error.message : String(error));
    } finally {
      setChecking(false);
    }
  }, []);

  useEffect(() => {
    if (!SESSION) { setMessage(copy.tr.startupError); return; }
    refreshStatus().catch(error => setMessage(error instanceof Error ? error.message : String(error)));
    checkUpdates(true);
  }, [refreshStatus, checkUpdates]);

  const savePreferences = async (nextLanguage: "tr" | "en", nextLauncherTurkish: boolean) => {
    setLanguage(nextLanguage);
    setLauncherTurkish(nextLauncherTurkish);
    try {
      await api("/api/preferences", { method:"POST", body:JSON.stringify({ uiLanguage:nextLanguage, launcherTurkish:nextLauncherTurkish }) });
    } catch (error) {
      setMessage(error instanceof Error ? error.message : String(error));
    }
  };

  const detectGames = async () => {
    setBusy(true); setMessage(t.searching); setCandidates([]);
    try {
      const result = await api<{ candidates:string[]; message:string }>("/api/games/detect");
      setCandidates(result.candidates); setMessage(result.message); await refreshStatus();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : String(error));
    } finally { setBusy(false); }
  };

  const selectGame = async (exePath: string) => {
    setBusy(true);
    try {
      await api("/api/games/select", { method:"POST", body:JSON.stringify({ exePath }) });
      setCandidates([]); setMessage(t.selected); await refreshStatus();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : String(error));
    } finally { setBusy(false); }
  };

  const browseGame = async () => {
    setBusy(true);
    try {
      const result = await api<{ cancelled:boolean }>("/api/games/browse", { method:"POST", body:"{}" });
      if (!result.cancelled) { setMessage(t.selected); await refreshStatus(); }
    } catch (error) {
      setMessage(error instanceof Error ? error.message : String(error));
    } finally { setBusy(false); }
  };

  const runOperation = async (kind: "install" | "restore") => {
    if (!window.confirm(kind === "install" ? t.confirmInstall : t.confirmRestore)) return;
    setBusy(true); setOperation(null); setMessage(t.working);
    try {
      const initial = await api<Operation>("/api/" + kind, {
        method:"POST",
        body:kind === "install" ? JSON.stringify({ launcherTurkish }) : "{}"
      });
      setOperation(initial);
      const poll = async () => {
        try {
          const latest = await api<Operation>("/api/operations/" + initial.id);
          setOperation(latest);
          if (latest.running) window.setTimeout(poll, 650);
          else {
            setBusy(false);
            setMessage(latest.success ? (kind === "install" ? t.installSuccess : t.restoreSuccess) : (latest.message || t.failed));
            await refreshStatus();
          }
        } catch (error) {
          setBusy(false);
          setMessage(error instanceof Error ? error.message : String(error));
        }
      };
      window.setTimeout(poll, 350);
    } catch (error) {
      setBusy(false);
      setMessage(error instanceof Error ? error.message : String(error));
    }
  };

  const installUpdate = async () => {
    if (!window.confirm(t.confirmUpdate)) return;
    setUpdating(true); setMessage(t.working);
    try {
      const result = await api<{ message:string }>("/api/updates/install", { method:"POST", body:"{}" });
      setMessage(result.message);
    } catch (error) {
      setUpdating(false);
      setMessage(error instanceof Error ? error.message : String(error));
    }
  };

  const rollbackApp = async () => {
    if (!window.confirm(t.confirmRollback)) return;
    setUpdating(true); setMessage(t.working);
    try {
      const result = await api<{ message:string }>("/api/updates/rollback", { method:"POST", body:"{}" });
      setMessage(result.message);
    } catch (error) {
      setUpdating(false);
      setMessage(error instanceof Error ? error.message : String(error));
    }
  };

  const launchGame = async () => {
    try {
      await api("/api/games/launch", { method:"POST", body:"{}" });
      setMessage(language === "tr" ? "Oyun başlatıldı." : "Game launched.");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : String(error));
    }
  };

  const exitApp = async () => {
    if (!window.confirm(t.confirmExit)) return;
    setMessage(t.closing);
    try { await api("/api/exit", { method:"POST", body:"{}" }); }
    catch (error) { setMessage(error instanceof Error ? error.message : String(error)); }
  };

  const logs = operation?.logs ?? [];

  return (
    <main className="app-shell">
      <header className="topbar">
        <a className="brand" href="#" aria-label="HybridTR">
          <span className="brand-mark">H</span>
          <span className="brand-copy"><strong>HYBRID<span>TR</span></strong><small>SAVAGE WIND</small></span>
        </a>
        <div className="topbar-actions">
          <span className="version-pill">{status?.version ?? "BETA"}</span>
          <div className="language-switch" aria-label="Interface language">
            <button className={language === "tr" ? "active" : ""} onClick={() => savePreferences("tr", launcherTurkish)}>TR</button>
            <button className={language === "en" ? "active" : ""} onClick={() => savePreferences("en", launcherTurkish)}>EN</button>
          </div>
          <button className="exit-button" onClick={exitApp} title={t.close}><PowerIcon /></button>
        </div>
      </header>

      <section className="intro">
        <div className="intro-mark">H</div>
        <div className="intro-copy">
          <div className="eyebrow">THE LEGEND OF ZELDA · SAVAGE WIND</div>
          <h1>{t.title}</h1>
          <p>{t.subtitle}</p>
        </div>
      </section>

      <section className="setup-card">
        <div className="section-heading">
          <div><span className="section-label">01</span><h2>{t.gameFolder}</h2></div>
          {status?.gameValid && <span className="verified"><CheckIcon />{t.verified}</span>}
        </div>
        <div className="game-path">
          <FolderIcon />
          <span className={selectedGame ? "path-value" : "path-value muted"}>{selectedGame ?? t.noGame}</span>
        </div>
        <div className="folder-actions">
          <button className="button button-secondary" onClick={detectGames} disabled={busy}><ScanIcon />{busy ? t.working : t.detect}</button>
          <button className="button button-secondary" onClick={browseGame} disabled={busy}><FolderIcon />{t.browse}</button>
          {status?.gameValid && <button className="button button-quiet launch-button" onClick={launchGame} disabled={busy}><PlayIcon />{t.launch}</button>}
        </div>
        {candidates.length > 0 && (
          <div className="candidate-list">
            <p>{t.chooseDetected}</p>
            {candidates.map(path => <button className="candidate-item" key={path} onClick={() => selectGame(path)}><span>{path}</span><ChevronIcon /></button>)}
          </div>
        )}
      </section>

      <section className="install-card">
        <div className="section-heading">
          <div><span className="section-label">02</span><h2>{language === "tr" ? "Kurulum" : "Installation"}</h2></div>
          <span className="hybrid-mark">HYBRID</span>
        </div>
        <div className="patch-summary">
          <span className="patch-symbol">✦</span>
          <div>
            <strong>{language === "tr" ? "Hibrit Türkçe Yama" : "Hybrid Turkish Patch"}</strong>
            <p>{language === "tr" ? "Türkçe hikâye, İngilizce oyun terminolojisi." : "Turkish story, English in-game terminology."}</p>
          </div>
        </div>
        <div className="menu-language">
          <span>{t.menuLanguage}</span>
          <div className="segmented">
            <button className={launcherTurkish ? "active" : ""} onClick={() => savePreferences(language, true)}>{t.turkish}</button>
            <button className={!launcherTurkish ? "active" : ""} onClick={() => savePreferences(language, false)}>{t.english}</button>
          </div>
        </div>
        <button className="install-button" onClick={() => runOperation("install")} disabled={!status?.gameValid || busy || updating}>
          {busy ? <Spinner /> : <DownloadIcon />}
          <span>{busy ? t.working : t.install}</span>
        </button>
        <p className="install-hint"><ShieldIcon />{t.installHint}</p>
      </section>

      {(operation || message) && (
        <section className="activity-card" aria-live="polite">
          {operation && (
            <>
              <div className="activity-heading"><h2>{t.working}</h2><strong>{operation.progress}%</strong></div>
              <p>{operation.message || message}</p>
              <div className="progress-track"><span style={{ width:operation.progress + "%" }} /></div>
              <button className="log-toggle" onClick={() => setShowLogs(!showLogs)}>{showLogs ? t.hideDetails : t.showDetails}</button>
              {showLogs && <div className="log-window">{logs.map((line, index) => <div key={index}>{line}</div>)}</div>}
            </>
          )}
          {message && !operation?.running && <p className="feedback-message">{message}</p>}
        </section>
      )}

      <details className="advanced-card">
        <summary><span>{t.advanced}</span><ChevronIcon /></summary>
        <div className="advanced-content">
          <div className="advanced-row">
            <div><strong>{t.restore}</strong><small>{status?.canRestorePatch ? t.patchBackupAvailable : t.noPatchBackup}</small></div>
            <button className="button button-outline" onClick={() => runOperation("restore")} disabled={!status?.canRestorePatch || busy || updating}><UndoIcon />{t.restore}</button>
          </div>
          <div className="advanced-row">
            <div><strong>{t.updates}</strong><small>{update?.available ? t.updateAvailable + ": " + update.latestTag : update?.message ?? t.noUpdate}</small></div>
            <button className="button button-outline" onClick={() => checkUpdates(false)} disabled={checking || updating || busy}><RefreshIcon />{checking ? t.working : t.checkUpdates}</button>
          </div>
          {update?.available && <button className="button button-primary advanced-full" onClick={installUpdate} disabled={updating || busy}><DownloadIcon />{t.installUpdate}</button>}
          <div className="advanced-row">
            <div><strong>{t.rollbackApp}</strong><small>{status?.canRollbackApp || update?.canRollback ? t.appBackupAvailable : t.noAppBackup}</small></div>
            <button className="button button-outline" onClick={rollbackApp} disabled={updating || busy || !(status?.canRollbackApp || update?.canRollback)}><HistoryIcon />{t.rollbackApp}</button>
          </div>
        </div>
      </details>

      <footer className="footer"><span>{t.credit}</span><span>HYBRIDTR · {status?.version ?? "BETA"}</span></footer>

      {updating && <div className="update-overlay"><Spinner /><strong>{language === "tr" ? "Uygulama güncelleniyor" : "Updating application"}</strong><span>{language === "tr" ? "Mevcut sürüm yedekleniyor. Yeni arayüz birazdan açılacak." : "The current version is being backed up. The new interface will open shortly."}</span></div>}
    </main>
  );
}

function FolderIcon() { return <svg viewBox="0 0 24 24"><path d="M3 7.5A2.5 2.5 0 0 1 5.5 5H10l2 2h6.5A2.5 2.5 0 0 1 21 9.5v8a2.5 2.5 0 0 1-2.5 2.5h-13A2.5 2.5 0 0 1 3 17.5Z"/><path d="M3 9h18"/></svg>; }
function ScanIcon() { return <svg viewBox="0 0 24 24"><path d="M4 8V5a1 1 0 0 1 1-1h3m8 0h3a1 1 0 0 1 1 1v3M20 16v3a1 1 0 0 1-1 1h-3m-8 0H5a1 1 0 0 1-1-1v-3M4 12h16"/></svg>; }
function CheckIcon() { return <svg viewBox="0 0 24 24"><path d="m5 12 4.5 4.5L19 7"/></svg>; }
function PlayIcon() { return <svg viewBox="0 0 24 24"><path d="m8 5 11 7-11 7Z"/></svg>; }
function ChevronIcon() { return <svg viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg>; }
function ShieldIcon() { return <svg viewBox="0 0 24 24"><path d="M12 3 20 6v5c0 5-3.4 8.5-8 10-4.6-1.5-8-5-8-10V6Z"/><path d="m9 12 2 2 4-4"/></svg>; }
function UndoIcon() { return <svg viewBox="0 0 24 24"><path d="M9 14 4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-2"/></svg>; }
function RefreshIcon() { return <svg viewBox="0 0 24 24"><path d="M20 7v5h-5"/><path d="M4 17v-5h5"/><path d="M5.6 9a7 7 0 0 1 11.6-2L20 12M4 12l2.8 5a7 7 0 0 0 11.6-2"/></svg>; }
function DownloadIcon() { return <svg viewBox="0 0 24 24"><path d="M12 3v12m-5-5 5 5 5-5"/><path d="M4 17v3h16v-3"/></svg>; }
function HistoryIcon() { return <svg viewBox="0 0 24 24"><path d="M3 12a9 9 0 1 0 2.6-6.4L3 8"/><path d="M3 3v5h5m4-1v5l3 2"/></svg>; }
function PowerIcon() { return <svg viewBox="0 0 24 24"><path d="M12 2v10"/><path d="M5.2 5.2a9.6 9.6 0 1 0 13.6 0"/></svg>; }
function Spinner() { return <span className="spinner" aria-hidden="true" />; }

createRoot(document.getElementById("root")!).render(<React.StrictMode><App /></React.StrictMode>);
