export function handleSongNomination(request: Request, config: {
  supabaseUrl?: string;
  supabaseKey?: string;
  adminSessionSecret?: string;
}): Promise<Response>;
export function handleAdminNominations(request: Request, config: {
  supabaseUrl?: string;
  supabaseKey?: string;
}, isAdmin: (request: Request) => Promise<boolean>, sameOrigin: (request: Request) => boolean): Promise<Response>;
