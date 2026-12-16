export async function authorizeContent(request, digest, isAdmin, sameOrigin) {
  const header = request.headers.get("authorization");
  if (header === null) {
    return (request.method === "GET" || sameOrigin(request)) && await isAdmin(request);
  }
  if (request.headers.has("origin") || request.headers.has("cookie") ||
      !/^[a-f0-9]{64}$/.test(digest) || !/^Bearer [a-f0-9]{64}$/.test(header)) return false;
  const bytes = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(header.slice(7)));
  const actual = Array.from(new Uint8Array(bytes), b => b.toString(16).padStart(2, "0")).join("");
  let diff = 0;
  for (let i = 0; i < actual.length; i++) diff |= actual.charCodeAt(i) ^ digest.charCodeAt(i);
  return diff === 0;
}
