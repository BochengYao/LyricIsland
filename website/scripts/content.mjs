import { readFile } from "node:fs/promises";
import { isDeepStrictEqual } from "node:util";

const [, , resource, file] = process.argv;
const token = process.env.LYRIC_HOVER_CONTENT_TOKEN;
if (!["previews", "features", "app-update"].includes(resource)) {
  throw new Error("Usage: node website/scripts/content.mjs previews|features|app-update [payload.json]");
}
if (!/^[a-f0-9]{64}$/.test(token ?? "")) throw new Error("Missing or invalid LYRIC_HOVER_CONTENT_TOKEN");

async function call(method = "GET", body) {
  const response = await fetch("https://lyric-island.top/api/incentives/admin/" + resource, {
    method, redirect: "error", cache: "no-store", signal: AbortSignal.timeout(30000),
    headers: { Authorization: "Bearer " + token, "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
  if (!response.ok) throw new Error(method + " HTTP " + response.status + " " + (await response.json()).error);
  return response.json();
}

if (!file) {
  console.log(JSON.stringify(await call(), null, 2));
} else {
  const data = JSON.parse((await readFile(file, "utf8")).replace(/^\uFEFF/, ""));
  let method = "PUT";
  if (resource === "previews") {
    method = Object.hasOwn(data, "id") ? "PATCH" : "POST";
    if (method === "POST") data.status ??= "draft";
    if (!["draft", "published"].includes(data.status) ||
        (method === "PATCH" && !data.id) ||
        (method === "POST" && !data.version)) throw new Error("Invalid preview payload");
  } else if (resource === "features" ? !data.content && !data.operation : typeof data.update?.enabled !== "boolean") {
    throw new Error("Missing content, operation or update");
  }
  const saved = await call(method, data);
  const current = await call();
  const actual = resource === "previews"
    ? [...current.drafts, ...current.previews].find(row => row.id === saved.preview.id)
    : current;
  if (!actual || !isDeepStrictEqual(actual, resource === "previews" ? saved.preview : saved)) {
    throw new Error("Write accepted but readback differs. Inspect GET before retrying.");
  }
  console.log(JSON.stringify(actual, null, 2));
}
