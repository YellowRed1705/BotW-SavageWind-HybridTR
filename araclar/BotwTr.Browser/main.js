import { dotnet } from "./wwwroot/_framework/dotnet.js";

const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
const config = getConfig();
const exports = await getAssemblyExports(config.mainAssemblyName);

globalThis.botwTrWasm = exports.BotwTr.BrowserExports;
globalThis.dispatchEvent(new CustomEvent("botwtr-wasm-ready", {
  detail: { version: globalThis.botwTrWasm.GetVersion() }
}));

await runMain();
