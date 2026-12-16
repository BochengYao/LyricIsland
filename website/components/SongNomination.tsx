"use client";

import { useEffect, useId, useRef, useState, type FormEvent, type RefObject } from "react";
import type { Locale } from "@/data/site-copy";
import { GlassCard } from "@/lib/vendor/bilal-glass/glass-card";
import { DecorativeStar } from "./DecorativeStar";
import { PreviewAction } from "./PreviewGlass";
import styles from "./SongNomination.module.css";

const copy = {
  zh: {
    open: "提名歌曲", title: "下一幕，想留给哪首歌？", song: "歌名", artist: "歌手",
    link: "歌曲链接", reason: "想看到的彩蛋", optional: "选填", idea: "哪一句响起时，你想看到什么？",
    note: "提名仅供歌词岛团队查看，请勿填写个人信息。", submit: "提交提名", pending: "正在提交…",
    success: "已收到你的提名", done: "回到歌单", close: "关闭", required: "请填写歌名和歌手。",
    invalidLink: "请填写以 http:// 或 https:// 开头的公开歌曲链接。",
    invalid: "请检查歌名、歌手和链接后再提交。", busy: "提名太频繁，请稍后再试。",
    failed: "暂时无法确认提交结果，请稍后重试。填写的内容还在。",
  },
  zhHant: {
    open: "提名歌曲", title: "下一幕，想留給哪首歌？", song: "歌名", artist: "歌手",
    link: "歌曲連結", reason: "想看到的彩蛋", optional: "選填", idea: "哪一句響起時，你想看到什麼？",
    note: "提名僅供歌詞島團隊查看，請勿填寫個人資訊。", submit: "送出提名", pending: "正在送出…",
    success: "已收到你的提名", done: "回到歌單", close: "關閉", required: "請填寫歌名和歌手。",
    invalidLink: "請填寫以 http:// 或 https:// 開頭的公開歌曲連結。",
    invalid: "請檢查歌名、歌手和連結後再送出。", busy: "提名次數過多，請稍後再試。",
    failed: "暫時無法確認送出結果，請稍後再試。填寫的內容仍保留在這裡。",
  },
  en: {
    open: "Nominate a song", title: "Which song gets the next scene?", song: "Song title", artist: "Artist",
    link: "Song link", reason: "Your idea for the Easter egg", optional: "Optional", idea: "What should happen, and at which lyric?",
    note: "Only the Lyric Hover team sees your nomination. Leave out personal details.", submit: "Send nomination", pending: "Sending…",
    success: "Nomination received", done: "Back to playlist", close: "Close", required: "Enter the song title and artist.",
    invalidLink: "Enter a public song link starting with http:// or https://.",
    invalid: "Check the title, artist and link, then try again.", busy: "Too many nominations. Please try again later.",
    failed: "We couldn’t confirm your submission. Your entries are still here. Please try again later.",
  },
  ja: {
    open: "曲をリクエスト", title: "次の演出は、どの曲に？", song: "曲名", artist: "アーティスト",
    link: "曲のリンク", reason: "見てみたい演出", optional: "任意", idea: "どの歌詞で、どんな演出が見たいですか？",
    note: "内容は歌詞島チームのみが確認します。個人情報は入力しないでください。", submit: "リクエストを送る", pending: "送信中…",
    success: "リクエストを受け付けました", done: "曲一覧に戻る", close: "閉じる", required: "曲名とアーティストを入力してください。",
    invalidLink: "http:// または https:// で始まる公開リンクを入力してください。",
    invalid: "曲名、アーティスト、リンクを確認してください。", busy: "リクエストが多すぎます。しばらくしてからお試しください。",
    failed: "送信を確認できませんでした。入力内容はそのままです。しばらくしてからお試しください。",
  },
} as const;

type Props = { locale: Locale; dialog: RefObject<HTMLDialogElement | null> };

export function NominationButton({ locale, dialog }: Props) {
  return <PreviewAction primary>
    <button type="button" className={styles.trigger} aria-haspopup="dialog" onClick={event => {
      event.currentTarget.focus({ preventScroll: true });
      dialog.current?.showModal();
      dialog.current?.querySelector<HTMLInputElement>('input[name="title"]')?.focus({ preventScroll: true });
    }}>
      <span aria-hidden="true">+</span>{copy[locale].open}
    </button>
  </PreviewAction>;
}

function validLink(value: string) {
  if (!/^https?:\/\//i.test(value)) return false;
  try {
    const parsed = new URL(value);
    return !parsed.username && !parsed.password;
  } catch { return false; }
}

export function SongNomination({ locale, dialog }: Props) {
  const t = copy[locale];
  const heading = useId();
  const done = useRef<HTMLButtonElement>(null);
  const request = useRef<AbortController | null>(null);
  const backdrop = useRef(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const [received, setReceived] = useState<{ title: string; artist: string } | null>(null);

  useEffect(() => () => request.current?.abort(), []);
  useEffect(() => {
    if (received && dialog.current?.open) done.current?.focus();
  }, [received, dialog]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (request.current) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    const read = (key: string) => String(data.get(key) ?? "").trim();
    const title = read("title"), artist = read("artist"), link = read("link");
    if (!title || !artist || (link && !validLink(link))) {
      const name = !title ? "title" : !artist ? "artist" : "link";
      const input = form.elements.namedItem(name) as HTMLInputElement;
      input.setCustomValidity(name === "link" ? t.invalidLink : t.required);
      input.reportValidity();
      return;
    }

    const controller = new AbortController();
    request.current = controller;
    const timeout = window.setTimeout(() => controller.abort(), 15000);
    setSending(true);
    setError("");
    try {
      const response = await fetch("/api/song-nominations", {
        method: "POST", headers: { "Content-Type": "application/json" }, signal: controller.signal,
        body: JSON.stringify({ title, artist, link, reason: read("reason"), company: read("company") }),
      });
      if (response.status === 201 && (await response.json())?.ok === true) {
        setReceived({ title, artist });
        form.reset();
      } else {
        setError(response.status === 429 ? t.busy : [400, 413].includes(response.status) ? t.invalid : t.failed);
      }
    } catch {
      setError(t.failed);
    } finally {
      window.clearTimeout(timeout);
      request.current = null;
      setSending(false);
    }
  }

  const Sheet = received ? GlassCard : "div";
  return <dialog ref={dialog} className={styles.dialog} data-success={received ? "" : undefined} aria-labelledby={heading}
    onClose={() => setReceived(null)}
    onKeyDown={event => { if (event.key === "Escape") event.stopPropagation(); }}
    onPointerDown={event => { backdrop.current = event.target === event.currentTarget; }}
    onClick={event => {
      event.stopPropagation();
      if (backdrop.current && event.target === event.currentTarget) event.currentTarget.close();
    }}>
    <Sheet className={styles.sheet} {...(received ? { tint: 0.64, blur: 10 } : {})}>
      {!received && <button type="button" className={styles.close} aria-label={t.close} onClick={() => dialog.current?.close()}>×</button>}
      <div className={styles.kicker} role={received ? "status" : undefined}><DecorativeStar />{received ? t.success : t.open}</div>
      {!received && <h2 id={heading}>{t.title}</h2>}
      {received ? <>
        <div className={styles.track}>
          <h2 id={heading}>{received.title}</h2>
          <p className={styles.receipt}>{received.artist}</p>
        </div>
        <button type="button" ref={done} className={styles.primary} onClick={() => dialog.current?.close()}>{t.done}</button>
      </> : <form onSubmit={submit} aria-busy={sending} onInput={event => {
        if (event.target instanceof HTMLInputElement) event.target.setCustomValidity("");
        setError("");
      }}>
        <fieldset disabled={sending}>
          <div className={styles.pair}>
            <label>{t.song}<input name="title" required maxLength={120} /></label>
            <label>{t.artist}<input name="artist" required maxLength={120} /></label>
          </div>
          <label><span>{t.link} <small>{t.optional}</small></span>
            <input name="link" type="url" inputMode="url" autoComplete="off" maxLength={500} placeholder="https://" />
          </label>
          <label><span>{t.reason} <small>{t.optional}</small></span>
            <textarea name="reason" rows={3} maxLength={500} placeholder={t.idea} />
          </label>
          <input type="text" name="company" autoComplete="off" tabIndex={-1} hidden />
        </fieldset>
        <p className={styles.note}>{t.note}</p>
        {error && <p role="alert" className={styles.error}>{error}</p>}
        <button type="submit" className={styles.primary} disabled={sending}>{sending ? t.pending : t.submit}</button>
      </form>}
    </Sheet>
  </dialog>;
}
