begin;
alter table public.song_nominations add column if not exists status text not null default 'pending'
  check (status in ('pending','accepted','declined','archived'));
grant update (status) on public.song_nominations to service_role;
notify pgrst, 'reload schema';
commit;
