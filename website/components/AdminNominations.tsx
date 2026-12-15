"use client";

import { useEffect, useState } from "react";
import styles from "./AdminNominations.module.css";

const endpoint = "/api/incentives/admin/song-nominations";
const refreshEvent = "song-nominations-refresh";

type Nomination = {
  id: string;
  title: string;
  artist: string;
  reason: string | null;
  link: string | null;
  created_at: string;
  read_at: string | null;
};

function refresh() {
  window.dispatchEvent(new Event(refreshEvent));
}

// Keep notification requests independent of feedback and unsaved editor drafts.
function useNominations<T>(query: string) {
  const [result, setResult] = useState<{ query: string; data: T }>();
  const [error, setError] = useState(0);
  useEffect(() => {
    let controller: AbortController | undefined;
    async function load() {
      if (document.hidden) return;
      controller?.abort();
      controller = new AbortController();
      const { signal } = controller;
      try {
        const response = await fetch(endpoint + query, { cache: "no-store", signal });
        if (!response.ok) {
          if (!signal.aborted) setError(response.status);
          return;
        }
        const data = await response.json() as T;
        if (!signal.aborted) {
          setResult({ query, data });
          setError(0);
        }
      } catch {
        if (!signal.aborted) setError(503);
      }
    }
    void load();
    const timer = window.setInterval(load, 30000);
    document.addEventListener("visibilitychange", load);
    window.addEventListener(refreshEvent, load);
    return () => {
      controller?.abort();
      window.clearInterval(timer);
      document.removeEventListener("visibilitychange", load);
      window.removeEventListener(refreshEvent, load);
    };
  }, [query]);
  return { data: result?.query === query ? result.data : undefined, error };
}

export function NominationDot() {
  const { data } = useNominations<{ unread: boolean }>("?view=badge");
  return data?.unread ? <span className="nominationDot" role="img" aria-label="有未读提名" /> : null;
}

export function AdminNominations({ onExpired }: { onExpired: () => void }) {
  const [page, setPage] = useState(1);
  const [unread, setUnread] = useState(false);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState("");
  const { data, error } = useNominations<{ items: Nomination[]; more: boolean }>(
    "?page=" + page + "&filter=" + (unread ? "unread" : "all")
  );
  useEffect(() => {
    if (error === 401) onExpired();
  }, [error, onExpired]);

  const items = data?.items ?? [];
  const unreadIds = items.filter(item => !item.read_at).map(item => item.id);

  async function mark(ids: string[], read: boolean) {
    setSaving(true);
    setMessage("");
    try {
      const response = await fetch(endpoint, {
        method: "PATCH", headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ ids, read })
      });
      if (response.status === 401) return onExpired();
      if (!response.ok || !(await response.json()).ok) throw new Error();
      if (unread && read && !data?.more && ids.length === items.length && page > 1) setPage(page - 1);
      refresh();
    } catch {
      setMessage("未能更新已读状态，请重试。");
    } finally {
      setSaving(false);
    }
  }

  return (
    <section aria-label="歌曲提名管理">
      <header className="adminPageHeader">
        <div><p>SONG NOMINATIONS</p><h2>歌曲提名</h2></div>
        <div className="adminToolbar">
          <div className="adminFilterGroup" aria-label="提名筛选">
            {[false, true].map(value => (
              <button key={String(value)} className={value === unread ? "isActive" : ""}
                aria-pressed={value === unread} onClick={() => { setUnread(value); setPage(1); }}>
                {value ? "未读" : "全部"}
              </button>
            ))}
          </div>
          <button className="button buttonSecondary" onClick={refresh}>刷新</button>
          <button className="button buttonPrimary" disabled={saving || !unreadIds.length}
            onClick={() => void mark(unreadIds, true)}>本页标为已读</button>
        </div>
      </header>
      {error !== 0 && <p className="adminError" role="alert">无法刷新提名，请检查提名表和服务配置后重试。</p>}
      {message && <p className="adminError" role="alert">{message}</p>}
      {!data && !error && <p role="status">正在读取提名…</p>}
      {data && !items.length && <p role="status">{page > 1 ? "本页暂无记录" : unread ? "没有未读提名" : "还没有收到歌曲提名"}</p>}
      <div className={styles.list}>
        {items.map(item => (
          <article key={item.id} className={styles.card}>
            <div>
              <div className={styles.meta}>
                {!item.read_at && <strong>未读</strong>}
                <time dateTime={item.created_at}>{new Date(item.created_at).toLocaleString("zh-CN")}</time>
              </div>
              <h3>{item.title}</h3>
              <p>{item.artist}</p>
              {item.reason && <p className={styles.reason}>{item.reason}</p>}
              {item.link && /^https?:\/\//i.test(item.link) &&
                <a href={item.link} target="_blank" rel="noopener noreferrer nofollow">{item.link} ↗</a>}
            </div>
            <button className="button buttonSecondary" disabled={saving}
              onClick={() => void mark([item.id], !item.read_at)}>{item.read_at ? "标为未读" : "标为已读"}</button>
          </article>
        ))}
      </div>
      {(page > 1 || data?.more) && <div className={styles.pages}>
        <button className="button buttonSecondary" disabled={page === 1 || saving} onClick={() => setPage(page - 1)}>上一页</button>
        第 {page} 页
        <button className="button buttonSecondary" disabled={!data?.more || saving} onClick={() => setPage(page + 1)}>下一页</button>
      </div>}
    </section>
  );
}
