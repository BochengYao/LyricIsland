"use client";

import { useMemo, useRef, useState } from "react";
import { easterCopy, easterSongs, songEffectName, type EasterSong } from "@/data/easter-songs";
import { drawCopy } from "@/data/easter-play-copy";
import { drawSong } from "@/lib/easter-song-games";
import type { Locale } from "@/data/site-copy";
import { DecorativeStar } from "./DecorativeStar";
import { NominationButton, SongNomination } from "./SongNomination";
import { GlassSearch, type GlassSearchLayer } from "@/lib/vendor/bilal-glass/glass-search";
import { PreviewAction } from "./PreviewGlass";
import styles from "./EasterSongsPage.module.css";

const normalize = (text: string) => text.normalize("NFKD").replace(/[\u0300-\u036f]/g, "").toLowerCase();

const searchHints = { zh: "搜索", zhHant: "搜尋", en: "Search", ja: "検索" };
const filterLabels = {
  zh: "搜索分类", zhHant: "搜尋分類", en: "Search filters", ja: "検索カテゴリー"
};

const categories = {
  zh: ["歌曲", "歌手", "彩蛋"],
  zhHant: ["歌曲", "歌手", "彩蛋"],
  en: ["Songs", "Artists", "Effects"],
  ja: ["曲", "歌手", "演出"]
};

// Catalog aliases belong to the artist, even when only one song lists a translation.
const artistIndex = new Map<string, { aliases: Set<string>; count: number }>();
for (const { artist, aliases } of easterSongs) {
  const entry = artistIndex.get(artist) ?? { aliases: new Set<string>(), count: 0 };
  aliases.forEach(alias => entry.aliases.add(alias));
  entry.count++;
  artistIndex.set(artist, entry);
}

function searchLayers(locale: Locale): GlassSearchLayer[] {
  const [songs, artists, effects] = categories[locale];
  const icon = (d: string) => <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={d} /></svg>;
  const unique = (names: string[]) => [...new Set(names)].map(label => ({ label, value: label }));
  return [
    { value: "songs", label: songs, icon: icon("M9 18V5l12-2v13M9 18a3 3 0 1 1-6 0 3 3 0 1 1 6 0M21 16a3 3 0 1 1-6 0 3 3 0 1 1 6 0"),
      items: easterSongs.map(song => ({ value: song.id, label: song.title, description: song.artist })) },
    { value: "artists", label: artists, icon: icon("M16 8a4 4 0 1 1-8 0 4 4 0 1 1 8 0M4 21a8 7 0 0 1 16 0"),
      items: Array.from(artistIndex, ([label, { aliases, count }]) => ({
        label, value: label, keywords: [...aliases],
        detail: locale === "en" ? count + (count === 1 ? " song" : " songs")
          : count + ({ zh: " 首", zhHant: " 首", ja: " 曲" })[locale]
      })) },
    { value: "effects", label: effects, icon: icon("M10 3Q11 12 19 13Q11 14 10 22Q9 14 1 13Q9 12 10 3ZM19 2v6m-3-3h6"),
      items: unique(easterSongs.map(song => songEffectName(song, locale))) }
  ];
}

export function EasterSongsExplorer({ locale }: { locale: Locale }) {
  const copy = easterCopy[locale], play = drawCopy[locale];
  const [drawn, setDrawn] = useState<EasterSong | null>(null);
  const [query, setQuery] = useState("");
  const layers = useMemo(() => searchLayers(locale), [locale]);
  const [layer, setLayer] = useState<string | null>(null);
  const [resetKey, setResetKey] = useState(0);
  const nomination = useRef<HTMLDialogElement>(null);
  const normalized = normalize(query.trim());
  const filtered = easterSongs.filter(song => {
    const fields = { songs: [song.title], artists: Array.from(artistIndex.get(song.artist)?.aliases ?? song.aliases), effects: [songEffectName(song, locale)] };
    return Object.entries(fields).some(([name, values]) =>
      (!layer || layer === name) && values.some(text => normalize(text).includes(normalized)));
  });

  return <>
    <SongNomination locale={locale} dialog={nomination} />

    <section className={styles.playlist} id="playlist" aria-labelledby="playlist-title">
      <div className={styles.playlistHeading}>
        <h2 id="playlist-title">{copy.list}</h2>
        <div className={styles.playlistTools}>
          <div data-search-slot="">
            <GlassSearch key={resetKey} className={styles.search} label={copy.search} placeholder={searchHints[locale]} layerGroupLabel={filterLabels[locale]}
              layers={layers} onQueryChange={setQuery} onLayerChange={setLayer} empty={null} tempo="quick" optics={{ shadow: 0 }} />
          </div>
          <NominationButton locale={locale} dialog={nomination} />
        </div>
      </div>
      <p className={styles.results} role="status">{filtered.length} / {easterSongs.length} {copy.count}</p>
      <ul className={styles.songs}>
        {filtered.map(song => {
          const label = songEffectName(song, locale);
          const separator = song.names[0].startsWith("超级彩蛋 · ") ? label.indexOf(" · ") : -1;
          const isSuper = separator > 0;
          return (
            <li key={song.id} data-song-id={song.id} data-super={isSuper || undefined} className={styles.songRow}>
              <span className={styles.songNumber} aria-hidden="true">{String(easterSongs.indexOf(song) + 1).padStart(2, "0")}</span>
              <span className={styles.songInfo}><strong>{song.title}</strong><small>{song.artist}</small></span>
              <span className={styles.effectTag}>
                {isSuper ? <><strong>{label.slice(0, separator)}</strong>{label.slice(separator)}</> : label}
              </span>
            </li>
          );
        })}
      </ul>
      {!filtered.length && <div className={styles.empty}>
        <h3>{copy.empty}</h3>
        <p>{copy.emptyNote}</p>
        <PreviewAction><button type="button" className={styles.textButton} onClick={() => { setQuery(""); setLayer(null); setResetKey(key => key + 1); }}>{copy.reset}</button></PreviewAction>
        {" "}<NominationButton locale={locale} dialog={nomination} />
      </div>}
    </section>

    <section className={styles.daily} id="daily" aria-labelledby="daily-title">
      <div className={styles.dailyIntro}>
        <h2 id="daily-title">{play.draw}</h2>
        <p>{play.drawNote}</p>
      </div>
      <div className={styles.drawArea} aria-live="polite">
        {!drawn ? <button className={styles.sleeve} type="button" onClick={() => setDrawn(drawSong())} aria-label={play.sleeve}>
          <span className={styles.sleeveTop}>LYRIC HOVER / HIDDEN TRACKS</span>
          <DecorativeStar className={styles.sleeveArt} />
          <strong>{play.drawHint}</strong>
          <span className={styles.sleeveBottom}>SIDE A <span>↗</span> YOUR NEXT FAVORITE</span>
        </button> : <div className={styles.drawResult} key={drawn.id}>
          <span className={styles.kicker}>{play.result}</span>
          <h3>{drawn.title}</h3>
          <p className={styles.artist}>{drawn.artist}</p>
          <div className={styles.fact}><small>{play.effect}</small><strong>{songEffectName(drawn, locale)}</strong></div>
          <div className={styles.resultActions}>
            <PreviewAction><button type="button" onClick={() => setDrawn(drawSong(drawn.id))}>{play.drawAgain} ↻</button></PreviewAction>
          </div>
        </div>}
      </div>
    </section>
  </>;
}
