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
  status: string;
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
  const [filter, setFilter] = useState("");
  const [q, setQ] = useState("");
  const [selected, setSelected] = useState<string[]>([]);
  const [expanded, setExpanded] = useState("");
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState("");
  const params = new URLSearchParams({ page: String(page), q });
  if (filter) params.set(filter === "unread" ? "filter" : "status", filter);
  const { data, error } = useNominations<{ items: Nomination[]; more: boolean }>("?" + params);
  const items = data?.items ?? [];
  const ids = items.filter(row => selected.includes(row.id)).map(row => row.id);
  const unread = items.filter(row => !row.read_at).map(row => row.id);
  useEffect(() => { if (error === 401) onExpired(); }, [error, onExpired]);
  function move(next: number) {
    setPage(next);
    setSelected([]);
    setExpanded("");
    setMessage("");
  }
  async function update(target: string[], change: { read: boolean } | { status: string }) {
    if (saving || !target.length) return;
    setSaving(true);
    setMessage("");
    try {
      const response = await fetch(endpoint, {
        method: "PATCH", headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ ids: target, ...change })
      });
      if (response.status === 401) return onExpired();
      if (!response.ok || !(await response.json()).ok) throw new Error();
      setSelected([]);
      const removed = filter === "unread" ? ("status" in change || change.read)
        : filter && "status" in change && filter !== change.status;
      if (removed && !data?.more && target.length === items.length && page > 1) setPage(page - 1);
      setMessage("已更新 " + target.length + " 条");
      refresh();
    } catch {
      setMessage("更新失败，请刷新后重试");
    } finally { setSaving(false); }
  }
  const states = [["pending","待处理"],["accepted","已采纳"],["declined","未采纳"],["archived","已归档"]];
  const choices = states.map(([value,label]) => <option key={value} value={value}>{label}</option>);
  return <section className={styles.board} aria-label="歌曲提名管理">
    <header><h2>歌曲提名</h2>
      <form onSubmit={e => { e.preventDefault(); move(1); setQ(String(new FormData(e.currentTarget).get("q")).trim()); }}>
        <input type="search" name="q" maxLength={120} aria-label="搜索提名" placeholder="歌名、歌手或理由" onChange={e => { if (!e.target.value) { move(1); setQ(""); } }} />
        <button>搜索</button>
      </form>
      <button onClick={refresh}>刷新</button>
    </header>
    <fieldset disabled={saving}>
      <div className={styles.tools}>
        {[["","全部"],["unread","未读"],...states].map(([value,label]) =>
          <button key={value} aria-pressed={filter === value} onClick={() => { move(1); setFilter(value); }}>{label}</button>)}
        <span role="status">{message}</span>
        {ids.length > 0 && <select aria-label="批量处理" value="" onChange={e => {
          const status = e.target.value;
          if (status) void update(ids, { status });
        }}><option value="">批量处理 ({ids.length})</option>{choices}</select>}
        <button disabled={!ids.length && !unread.length} onClick={() => update(ids.length ? ids : unread, {read:true})}>{ids.length ? "选中标已读" : "本页标已读"}</button>
      </div>
      {error !== 0 && <p role="alert">加载失败，请检查提名表及服务配置后刷新。</p>}
      <div className={styles.scroll}><table>
        <thead><tr><th><input type="checkbox" aria-label="全选本页" checked={!!items.length && ids.length === items.length}
          onChange={e => setSelected(e.target.checked ? items.map(i => i.id) : [])}/></th>
          <th>歌曲</th><th>歌手</th><th>提名理由</th><th>链接</th><th>提交时间</th><th>处理状态</th><th>阅读</th></tr></thead>
        <tbody>{items.map(row => <tr key={row.id} data-unread={!row.read_at} data-selected={ids.includes(row.id)}>
          <td><input type="checkbox" aria-label={"选择 " + row.title} checked={ids.includes(row.id)}
            onChange={e => setSelected(e.target.checked ? [...ids,row.id] : ids.filter(id => id !== row.id))}/></td>
          <td><strong>{row.title}</strong></td><td>{row.artist}</td>
          <td>{row.reason ? <button className={styles.reason} aria-expanded={expanded === row.id}
            onClick={() => setExpanded(expanded === row.id ? "" : row.id)}>{row.reason}</button> : "—"}</td>
          <td>{row.link && /^https?:\/\//i.test(row.link) ? <a href={row.link} target="_blank" rel="noopener noreferrer nofollow">打开 ↗</a> : "—"}</td>
          <td><time dateTime={row.created_at}>{new Date(row.created_at).toLocaleString("zh-CN",{year:"numeric",month:"2-digit",day:"2-digit",hour:"2-digit",minute:"2-digit"})}</time></td>
          <td><select aria-label={row.title+" 处理状态"} data-status={row.status} value={row.status}
            onChange={e => update([row.id],{status:e.target.value})}>{choices}</select></td>
          <td><button title={row.read_at ? "标为未读" : "标为已读"} onClick={() => update([row.id], {read:!row.read_at})}>{row.read_at ? "已读" : "未读"}</button></td>
        </tr>)}</tbody>
      </table></div>
      {!error && !items.length && <p>{data ? "暂无提名" : "正在读取提名…"}</p>}
      <footer><span>本页 {items.length} 条 · 未读 {unread.length} 条</span>
        <button disabled={page === 1} onClick={() => move(page-1)}>上一页</button>第 {page} 页
        <button disabled={!data?.more} onClick={() => move(page+1)}>下一页</button>
      </footer>
    </fieldset>
  </section>;
}
