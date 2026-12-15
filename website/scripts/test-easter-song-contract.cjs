const fs = require('node:fs');
const path = require('node:path');
const Module = require('node:module');
const ts = require('typescript');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '..');
const original = Module._resolveFilename;
Module._resolveFilename = function(request, ...args) { return original.call(this, request.startsWith('@/') ? path.join(root, request.slice(2)) : request, ...args); };
require.extensions['.ts'] = (module, filename) => module._compile(ts.transpileModule(fs.readFileSync(filename, 'utf8'), { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS, esModuleInterop: true } }).outputText, filename);
const { easterSongs } = require('../data/easter-songs.ts');
const { drawSong } = require('../lib/easter-song-games.ts');
const facts = require('../data/song-effect-facts.json');
const catalog = require('../data/song-effects-catalog.json');
const { superSceneFor } = require('../lib/song-effect-super-scenes.ts');
const { proceduralPreviews } = require('../data/song-effect-source.json');
assert.equal(easterSongs.length, catalog.entries.length);
assert.equal(new Set(easterSongs.map(song => song.id)).size, easterSongs.length);
for (const title of ['Poker Face', 'Vogue', 'Lover', 'You Need to Calm Down']) {
  const matches = easterSongs.filter(song => song.title === title);
  assert.equal(matches.length, 1, title);
  assert.equal(typeof superSceneFor(matches[0].effect), 'function');
}
for (const entry of catalog.entries) {
  const song = easterSongs.find(s => s.id === entry.id);
  assert.deepEqual(song.definition, entry.effect);
  assert.deepEqual(song.aliases, entry.match.artistAliases);
  assert.equal(song.title, entry.match.titleBase);
  assert.equal(facts[song.signature].length, 4);
  assert.equal(!!superSceneFor(song.effect), Object.hasOwn(proceduralPreviews, song.effect));
  if (!superSceneFor(song.effect)) assert.ok(song.assets.length && song.assets.every(name => name.endsWith('.svg')));
}
for (let i = 0; i < easterSongs.length; i++) {
  const drawn = drawSong(undefined, () => (i + .1) / easterSongs.length);
  assert.equal(drawn.id, easterSongs[i].id);
  for (let j = 0; j < easterSongs.length - 1; j++) {
    assert.notEqual(drawSong(drawn.id, () => (j + .1) / (easterSongs.length - 1)).id, drawn.id);
  }
}
console.log('Passed: all song/effect/alias mappings, four-language facts, every song drawable, no consecutive repeats.');
