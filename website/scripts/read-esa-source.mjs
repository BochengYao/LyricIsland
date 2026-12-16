import { authorizeContent } from "../lib/content-auth.mjs";
import { readFile } from "node:fs/promises";
import { handleSongNomination, handleAdminNominations } from "../lib/song-nominations.mjs";

// ESA deploys one unbundled module. Inline the exact Next handler at build time
// rather than maintaining a second copy of its validation and storage logic.
export async function readEsaSource(template) {
  const source = await readFile(template, "utf8");
  const nominationImport = 'import { handleSongNomination, handleAdminNominations } from "../lib/song-nominations.mjs";';
  if (source.includes("handleSongNomination(") && !source.includes(nominationImport)) {
    throw new Error("Missing ESA song nominations handler import");
  }
  return source.replace('import { authorizeContent } from "../lib/content-auth.mjs";', () => authorizeContent.toString()).replace(nominationImport, () => [handleSongNomination, handleAdminNominations].join("\n"));
}
