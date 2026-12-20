let loadPromise;

export function loadBotwTrCompiler() {
  if (globalThis.botwTrWasm) return Promise.resolve(globalThis.botwTrWasm);
  if (!loadPromise) {
    loadPromise = new Promise((resolve, reject) => {
      const ready = (event) => {
        cleanup();
        resolve(globalThis.botwTrWasm);
      };
      const failed = (event) => {
        cleanup();
        reject(event.error || new Error("WebAssembly derleyicisi başlatılamadı."));
      };
      const cleanup = () => {
        globalThis.removeEventListener("botwtr-wasm-ready", ready);
        globalThis.removeEventListener("error", failed);
      };
      globalThis.addEventListener("botwtr-wasm-ready", ready, { once: true });
      globalThis.addEventListener("error", failed, { once: true });
      import("./main.js").catch((error) => {
        cleanup();
        reject(error);
      });
    });
  }
  return loadPromise;
}
