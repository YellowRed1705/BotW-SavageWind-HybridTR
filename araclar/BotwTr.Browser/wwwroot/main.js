import { dotnet } from "./_framework/dotnet.js";

const { getAssemblyExports, getConfig, runMain } = await dotnet
  .withDiagnosticTracing(false)
  .create();

const config = getConfig();
const assembly = await getAssemblyExports(config.mainAssemblyName);

function findCompilerExports(value, seen = new Set()) {
  if (!value || (typeof value !== "object" && typeof value !== "function") || seen.has(value)) return null;
  seen.add(value);
  if (typeof value.GetVersion === "function" &&
      typeof value.InspectPack === "function" &&
      typeof value.FilterHybridProfile === "function" &&
      typeof value.BuildPack === "function") return value;
  for (const key of Object.keys(value)) {
    const found = findCompilerExports(value[key], seen);
    if (found) return found;
  }
  return null;
}

const compiler = findCompilerExports(assembly);
if (!compiler) throw new Error("BotwTr WebAssembly exports were not found in the loaded assembly.");
globalThis.botwTrWasm = compiler;
globalThis.dispatchEvent(new CustomEvent("botwtr-wasm-ready", {
  detail: { version: compiler.GetVersion() }
}));
await runMain();
