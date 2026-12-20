import { dotnet } from "./_framework/dotnet.js";

const runtime = await dotnet
  .withDiagnosticTracing(false)
  .create();

globalThis.botwTrWasmExit = (code = 0) => runtime.exit(code);

const { getAssemblyExports, getConfig, runMain } = runtime;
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
if (!compiler) {
  runtime.exit(1, new Error("BotwTr WebAssembly exports were not found."));
  throw new Error("BotwTr WebAssembly exports were not found in the loaded assembly.");
}

await runMain();
globalThis.botwTrWasm = compiler;
globalThis.dispatchEvent(new CustomEvent("botwtr-wasm-ready", {
  detail: { version: compiler.GetVersion() }
}));
