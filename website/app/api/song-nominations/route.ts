import { handleSongNomination } from "@/lib/song-nominations.mjs";

export function POST(request: Request) {
  return handleSongNomination(request, {
    supabaseUrl: process.env.SUPABASE_URL,
    supabaseKey: process.env.SUPABASE_SERVICE_ROLE_KEY,
    adminSessionSecret: process.env.ADMIN_SESSION_SECRET
  });
}
