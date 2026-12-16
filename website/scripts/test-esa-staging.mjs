import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { copyFile, mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import test from "node:test";

async function fixture(t) {
  const root = await mkdtemp(join(tmpdir(), "lyrichover-build-"));
  t.after(() => rm(root, { recursive: true, force: true }));
  const path = name => join(root, name);
  for (const dir of ["scripts", "app/api", "out", "node_modules/next/dist/bin"]) {
    await mkdir(path(dir), { recursive: true });
  }
  await mkdir(path("lib"));
  await copyFile(new URL("./read-esa-source.mjs", import.meta.url), path("scripts/read-esa-source.mjs"));
  await copyFile(new URL("../lib/song-nominations.mjs", import.meta.url), path("lib/song-nominations.mjs"));
  await copyFile(new URL("../lib/content-auth.mjs", import.meta.url), path("lib/content-auth.mjs"));
  await copyFile(new URL("./build-esa-static.mjs", import.meta.url), path("scripts/build.mjs"));
  await writeFile(path("node_modules/next/dist/bin/next"), "process.exit(17)");
  await writeFile(path("app/api/source"), "current");
  await writeFile(path("out/previous"), "previous");
  return {
    path,
    read: name => readFile(path(name), "utf8"),
    run(expectedStatus = 1) {
      const result = spawnSync(process.execPath, [path("scripts/build.mjs")], {
        cwd: root, encoding: "utf8", timeout: 15000
      });
      assert.ifError(result.error);
      assert.equal(result.status, expectedStatus, result.stderr);
      return result.stderr;
    }
  };
}

test("failed Next build restores source and releases lock for retry", async t => {
  const f = await fixture(t);
  for (let i = 0; i < 2; i++) {
    assert.match(f.run(), /exit code 17/);
    assert.equal(await f.read("app/api/source"), "current");
  }
  // Retry in the same tree after the simulated compiler failure clears.
  await mkdir(f.path("data"));
  await mkdir(f.path("esa"));
  await writeFile(f.path("data/feature-content-default.json"), "{}");
  await writeFile(f.path("data/release-preview-default.json"), "{}");
  await writeFile(f.path("esa/api.js"), "export default {};");
  await writeFile(f.path("node_modules/next/dist/bin/next"), "process.exit(0)");
  f.run(0);
  assert.equal(await f.read("esa-dist/entry.js"), "export default {};");
  assert.equal(await f.read("app/api/source"), "current");
  await assert.rejects(f.read("esa-source-staging/build.lock"), { code: "ENOENT" });
});

test("routes created during export never overwrite staged sources", async t => {
  const f = await fixture(t);
  await writeFile(f.path("node_modules/next/dist/bin/next"),
    "const fs = require('node:fs'); fs.mkdirSync('app/api'); fs.writeFileSync('app/api/new','other'); process.exit(17)");
  assert.match(f.run(), /app\/api reappeared/);
  assert.equal(await f.read("app/api/new"), "other");
  assert.equal(await f.read("esa-source-staging/api/source"), "current");
  assert.match(f.run(), /EEXIST/);
});

for (const dir of ["api", "build.lock"]) {
  test("preserve existing staging/" + dir + " and previous output", async t => {
    const f = await fixture(t);
    const stage = "esa-source-staging/" + dir;
    await mkdir(f.path(stage), { recursive: true });
    await writeFile(f.path(stage + "/only-copy"), "saved");
    const error = f.run();
    assert.equal(await f.read(stage + "/only-copy"), "saved");
    assert.equal(await f.read("out/previous"), "previous");
    assert.equal(await f.read("app/api/source"), "current");
    assert.match(error, /EEXIST|staged API/);
  });
}
