-- Run once in the existing incentives Supabase project, not the support/payment project.
-- Idempotent migration. It neither rewrites old feedback nor changes incentive eligibility.
begin;
create table if not exists public.song_nominations (
  id uuid primary key default gen_random_uuid(),
  title text not null check (char_length(btrim(title)) between 1 and 120),
  artist text not null check (char_length(btrim(artist)) between 1 and 120),
  link text check (link is null or (char_length(link) between 1 and 500 and link ~* '^https?://')),
  reason text check (reason is null or char_length(reason) between 1 and 500),
  visitor_hash text not null check (visitor_hash ~ '^[0-9a-f]{64}$'),
  created_at timestamptz not null default now()
);
create index if not exists song_nominations_visitor_time
  on public.song_nominations (visitor_hash, created_at desc);
create index if not exists song_nominations_time
  on public.song_nominations (created_at desc);

alter table public.song_nominations add column if not exists read_at timestamptz;
create index if not exists song_nominations_unread
  on public.song_nominations (created_at desc, id desc) where read_at is null;
alter table public.song_nominations enable row level security;
revoke all on table public.song_nominations from public, anon, authenticated;
grant select, insert on table public.song_nominations to service_role;
grant update (read_at) on table public.song_nominations to service_role;

create or replace function public.submit_song_nomination(
  p_title text, p_artist text, p_link text, p_reason text, p_visitor_hash text
)
returns boolean
language plpgsql
security invoker
set search_path = ''
as $$
declare
  v_now timestamptz;
begin
  if p_visitor_hash is null or p_visitor_hash !~ '^[0-9a-f]{64}$' then
    raise exception 'Invalid request';
  end if;

  -- The check and write must be atomic across simultaneous edge requests.
  perform pg_advisory_xact_lock(hashtextextended('song-nominations:' || p_visitor_hash, 0));
  v_now := clock_timestamp();
  if (select count(*) from public.song_nominations
      where visitor_hash = p_visitor_hash and created_at > v_now - interval '10 minutes') >= 5
    or exists (select 1 from public.song_nominations
      where visitor_hash = p_visitor_hash and created_at > v_now - interval '1 minute'
        and lower(title) = lower(p_title) and lower(artist) = lower(p_artist)) then
    return false;
  end if;
  insert into public.song_nominations (title, artist, link, reason, visitor_hash, created_at)
    values (p_title, p_artist, p_link, p_reason, p_visitor_hash, v_now);
  return true;
end;
$$;

revoke all on function public.submit_song_nomination(text,text,text,text,text)
  from public, anon, authenticated;
grant execute on function public.submit_song_nomination(text,text,text,text,text)
  to service_role;
notify pgrst, 'reload schema';
commit;
