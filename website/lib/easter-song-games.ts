import { easterSongs, type EasterSong } from "@/data/easter-songs";

export function drawSong(previous?: string, random = Math.random): EasterSong {
  const pool = easterSongs.filter(song => song.id !== previous);
  return pool[Math.floor(random() * pool.length)];
}
