import { isAdminRequest, isSameOrigin } from "@/lib/admin-auth";
import { handleAdminNominations } from "@/lib/song-nominations.mjs";

function handle(request: Request) {
  return handleAdminNominations(request, {
    supabaseUrl: process.env.SUPABASE_URL,
    supabaseKey: process.env.SUPABASE_SERVICE_ROLE_KEY
  }, isAdminRequest, isSameOrigin);
}

export { handle as GET, handle as PATCH };
