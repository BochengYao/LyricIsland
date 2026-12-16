// Shared by Next and the single-file ESA worker. Keep this function self-contained:
// scripts/read-esa-source.mjs embeds it without exposing any configuration to the browser.
export async function handleSongNomination(request, config) {
  const json = (data, status, extra = {}) => new Response(JSON.stringify(data), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      "Cache-Control": "no-store",
      "X-Content-Type-Options": "nosniff",
      ...extra
    }
  });
  const invalid = () => json({ error: "Invalid nomination" }, 400);
  const unavailable = () => json({ error: "Nominations unavailable" }, 503);
  const tooLarge = () => json({ error: "Request too large" }, 413);
  if (request.method !== "POST") return json({ error: "Method not allowed" }, 405, { Allow: "POST" });
  if (request.headers.get("content-type")?.split(";")[0].trim().toLowerCase() !== "application/json") {
    return json({ error: "JSON required" }, 415);
  }
  const origin = request.headers.get("origin");
  if ((origin && origin !== new URL(request.url).origin) ||
      request.headers.get("sec-fetch-site") === "cross-site") {
    return json({ error: "Origin not allowed" }, 403);
  }

  // Bound streamed requests as well as bodies advertising a Content-Length.
  const maxBytes = 8192;
  if (Number(request.headers.get("content-length")) > maxBytes) return tooLarge();
  let input;
  try {
    if (!request.body) return invalid();
    const reader = request.body.getReader();
    const buffer = new Uint8Array(maxBytes);
    let size = 0;
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      if (size + value.byteLength > maxBytes) {
        await reader.cancel().catch(() => {});
        return tooLarge();
      }
      buffer.set(value, size);
      size += value.byteLength;
    }
    input = JSON.parse(new TextDecoder("utf-8", { fatal: true }).decode(buffer.subarray(0, size)));
  } catch {
    return invalid();
  }

  const fields = ["title", "artist", "link", "reason", "company"];
  if (!input || typeof input !== "object" || Array.isArray(input) ||
      Object.keys(input).some(key => !fields.includes(key) || typeof input[key] !== "string") ||
      input.company) return invalid();
  const title = input.title?.trim();
  const artist = input.artist?.trim();
  const link = input.link?.trim() || "";
  const reason = input.reason?.trim() || "";
  if (!title || !artist || title.length > 120 || artist.length > 120 ||
      link.length > 500 || reason.length > 500 ||
      [title, artist, link].some(value => /[\u0000-\u001f\u007f]/.test(value)) ||
      /[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f]/.test(reason)) return invalid();
  if (link) {
    try {
      if (!/^https?:\/\/[^\s\\/]/i.test(link) || /[\s\\]/.test(link)) return invalid();
      const url = new URL(link);
      if (!url.hostname || url.username || url.password) return invalid();
    } catch {
      return invalid();
    }
  }

  const { supabaseUrl, supabaseKey, adminSessionSecret } = config;
  if (!supabaseUrl || !supabaseKey || !adminSessionSecret) return unavailable();
  try {
    // Trust only addresses set/overwritten by the hosting proxy. Unknown clients
    // share a conservative bucket. Never persist the raw address or user agent.
    const address = ["ali-cdn-real-ip", "true-client-ip", "cf-connecting-ip",
      "ali-real-client-ip", "x-real-ip", "x-forwarded-for"]
      .map(name => request.headers.get(name)?.split(",")[0].trim())
      .find(value => value && value.length <= 128 && /^[0-9a-f:.]+$/i.test(value)) || "unknown";
    const encoder = new TextEncoder();
    const key = await crypto.subtle.importKey("raw", encoder.encode(adminSessionSecret),
      { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
    const day = new Date().toISOString().slice(0, 10);
    const signature = await crypto.subtle.sign("HMAC", key,
      encoder.encode("song-nominations:" + day + ":" + address.toLowerCase()));
    const visitorHash = Array.from(new Uint8Array(signature),
      byte => byte.toString(16).padStart(2, "0")).join("");
    const response = await fetch(supabaseUrl.replace(/\/$/, "") + "/rest/v1/rpc/submit_song_nomination", {
      method: "POST",
      headers: {
        apikey: supabaseKey,
        ...(supabaseKey.startsWith("sb_") ? {} : { Authorization: "Bearer " + supabaseKey }),
        "Content-Type": "application/json"
      },
      body: JSON.stringify({
        p_title: title, p_artist: artist, p_link: link || null, p_reason: reason || null,
        p_visitor_hash: visitorHash
      }),
      redirect: "error"
    });
    if (!response.ok) return unavailable();
    const stored = await response.json();
    if (stored === false) return json({ error: "Please wait before trying again" }, 429);
    if (stored !== true) return unavailable();
    return json({ ok: true }, 201);
  } catch {
    // Do not expose Supabase error responses, configuration or submitted text.
    return unavailable();
  }
}
// Kept self-contained for the unbundled ESA entry, just like the public handler.
export async function handleAdminNominations(request, config, isAdmin, sameOrigin) {
  const reply = (body, status = 200) => Response.json(body, { status, headers: { "Cache-Control": "private, no-store" } });
  const unavailable = () => reply({ error: "提名服务不可用，请检查数据库配置或稍后重试" }, 503);
  const { supabaseUrl, supabaseKey } = config;
  const pageSize = 25;
  const statuses = ["pending", "accepted", "declined", "archived"];
  try {
    if (!sameOrigin(request) || !(await isAdmin(request))) return reply({ error: "Unauthorized" }, 401);
    if (!supabaseUrl || !supabaseKey) return unavailable();
    const url = new URL(supabaseUrl.replace(/\/$/, "") + "/rest/v1/song_nominations");
    const params = url.searchParams;
    const headers = { apikey: supabaseKey, ...(supabaseKey.startsWith("sb_") ? {} : { Authorization: "Bearer " + supabaseKey }) };
    const options = { headers, cache: "no-store", redirect: "error" };
    if (request.method === "GET") {
      const query = new URL(request.url).searchParams;
      const badge = query.get("view") === "badge";
      const page = Number(query.get("page") || 1);
      if (!Number.isSafeInteger(page) || page < 1 || page > 1000000) return reply({ error: "页码无效" }, 400);
      if (badge || query.get("filter") === "unread") params.set("read_at", "is.null");
      const status = query.get("status");
      if (status && !statuses.includes(status)) return reply({ error: "无效状态" }, 400);
      if (status) params.set("status", "eq." + status);
      const term = query.get("q")?.trim();
      if (term) {
        if (term.length > 120 || /[\u0000-\u001f]/.test(term)) return reply({ error: "无效关键词" }, 400);
        const pattern = '"*' + term.replace(/[\\%_"]/g, c => '\\' + c) + '*"';
        params.set("or", ["title", "artist", "reason"].map(key => key + ".ilike." + pattern).join(",").replace(/^(.+)$/, "($1)"));
      }
      params.set("select", badge ? "id" : "id,title,artist,reason,link,created_at,read_at,status");
      params.set("order", "created_at.desc,id.desc");
      params.set("limit", badge ? "1" : String(pageSize + 1));
      if (!badge) params.set("offset", String((page - 1) * pageSize));
      const response = await fetch(url.href, options);
      if (!response.ok) return unavailable();
      const rows = await response.json();
      if (!Array.isArray(rows)) return unavailable();
      if (badge) return reply({ unread: rows.length > 0 });
      const items = rows.slice(0, pageSize).map(({ id, title, artist, reason, link, created_at, read_at, status }) =>
        ({ id, title, artist, reason, link, created_at, read_at, status }));
      return reply({ items, more: rows.length > pageSize });
    }
    if (request.method !== "PATCH") return reply({ error: "Method not allowed" }, 405);
    const body = await request.json().catch(() => null);
    const ids = body?.ids;
    const uuid = /^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/i;
    const review = statuses.includes(body?.status);
    if ((body?.status !== undefined ? !review || body.read !== undefined : typeof body?.read !== "boolean") || !Array.isArray(ids) || !ids.length || ids.length > pageSize ||
        !ids.every(id => typeof id === "string" && uuid.test(id))) return reply({ error: "无效的提名" }, 400);
    params.set("id", "in.(" + ids.join(",") + ")");
    params.set("select", "id");
    const response = await fetch(url.href, {
      ...options, method: "PATCH",
      headers: { ...headers, "Content-Type": "application/json", Prefer: "return=representation" },
      body: JSON.stringify(review ? { status: body.status, read_at: new Date().toISOString() } : { read_at: body.read ? new Date().toISOString() : null })
    });
    if (!response.ok) return unavailable();
    const updated = await response.json();
    if (!Array.isArray(updated) || !ids.every(id => updated.some(row => row.id === id))) return unavailable();
    return reply({ ok: true });
  } catch {
    return unavailable();
  }
}
