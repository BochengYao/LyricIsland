import { lstatSync } from "node:fs";
import { readEsaSource } from "./read-esa-source.mjs";
import { mkdir, readFile, rename, rm, rmdir, writeFile } from "node:fs/promises";
import { resolve } from "node:path";
import { spawn } from "node:child_process";

const root = resolve(import.meta.dirname, "..");
const apiDirectory = resolve(root, "app", "api");
const stagingDirectory = resolve(root, "esa-source-staging");
const stagedApiDirectory = resolve(stagingDirectory, "api");
const functionBuildDirectory = resolve(root, "esa-dist");
const functionTemplate = resolve(root, "esa", "api.js");
const functionEntry = resolve(functionBuildDirectory, "entry.js");
const featureContentDefaultPath = resolve(root, "data", "feature-content-default.json");
const releasePreviewDefaultPath = resolve(root, "data", "release-preview-default.json");
const nextCli = resolve(root, "node_modules", "next", "dist", "bin", "next");

const lock = resolve(stagingDirectory, "build.lock");
await mkdir(stagingDirectory, { recursive: true });
await mkdir(lock);
let moved = false;

try {
  // An interrupted export may have left the only copy of the routes here.
  if (lstatSync(stagedApiDirectory, { throwIfNoEntry: false })) {
    throw new Error("Existing staged API in esa-source-staging/api. Reconcile with app/api before retrying.");
  }
  await rename(apiDirectory, stagedApiDirectory);
  moved = true;
  await rm(resolve(root, "out"), { recursive: true, force: true });
  const exitCode = await new Promise((resolveExit, reject) => {
    const child = spawn(process.execPath, [nextCli, "build"], {
      cwd: root,
      env: { ...process.env, ESA_STATIC_EXPORT: "1", NEXT_PUBLIC_LIQUID_GLASS_PREVIEW: "1" },
      stdio: "inherit",
      shell: false
    });
    child.once("error", reject);
    child.once("exit", (code) => resolveExit(code ?? 1));
  });

  if (exitCode !== 0) {
    throw new Error(`Next.js static export failed with exit code ${exitCode}`);
  }

  const replacements = {
    "__ESA_SUPABASE_URL__": process.env.SUPABASE_URL ?? "",
    "__ESA_SUPABASE_SERVICE_ROLE_KEY__": process.env.SUPABASE_SERVICE_ROLE_KEY ?? "",
    "__ESA_SUPABASE_STORAGE_BUCKET__": process.env.SUPABASE_STORAGE_BUCKET ?? "lyric-island-submissions",
    "__ESA_CONTENT_TOKEN_SHA256__": process.env.CONTENT_TOKEN_SHA256 ?? "1396d650c0cefa380d4e124f9ee5c31c083281edab256300dec5a6ea2047c698",
    "__ESA_ADMIN_PASSWORD__": process.env.ADMIN_PASSWORD ?? "",
    "__ESA_ADMIN_SESSION_SECRET__": process.env.ADMIN_SESSION_SECRET ?? "",
    "__ESA_DEEPSEEK_API_KEY__": process.env.DEEPSEEK_API_KEY ?? "",
    "__ESA_DEEPSEEK_BASE_URL__": process.env.DEEPSEEK_BASE_URL ?? "https://api.deepseek.com",
    "__ESA_DEEPSEEK_MODEL__": process.env.DEEPSEEK_MODEL ?? "deepseek-v4-flash",
    "__ESA_FEATURE_CONTENT_JSON__": await readFile(featureContentDefaultPath, "utf8"),
    "__ESA_RELEASE_PREVIEW_JSON__": await readFile(releasePreviewDefaultPath, "utf8")
  };
  let functionSource = await readEsaSource(functionTemplate);
  for (const [marker, value] of Object.entries(replacements)) {
    functionSource = functionSource.replaceAll(JSON.stringify(marker), JSON.stringify(value));
  }
  await mkdir(functionBuildDirectory, { recursive: true });
  await writeFile(functionEntry, functionSource, "utf8");
} finally {
  if (moved) {
    if (lstatSync(apiDirectory, { throwIfNoEntry: false })) {
      throw new Error("app/api reappeared. Preserve both copies and reconcile the staged API before unlocking.");
    }
    await rename(stagedApiDirectory, apiDirectory);
  }
  await rmdir(lock);
}
