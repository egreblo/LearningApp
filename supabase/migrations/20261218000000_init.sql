-- Znatiželja: početna shema. Pokreni u Supabase SQL Editoru.
-- Svi id-evi su UUID, vremena u UTC (timestamptz).
-- Razlika od CLAUDE.md: tablicu `users` zamjenjuje Supabase `auth.users`;
-- `profiles` čuva samo javne podatke (ime, e-pošta).

create table public.profiles (
  id uuid primary key references auth.users (id) on delete cascade,
  email text not null,
  name text,
  created_at timestamptz not null default now()
);

create table public.topics (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users (id) on delete cascade,
  name text not null
);
create unique index topics_user_name_uq on public.topics (user_id, lower(name));

create table public.threads (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users (id) on delete cascade,
  topic_id uuid not null references public.topics (id) on delete cascade,
  title text not null,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);
create index threads_user_updated_idx on public.threads (user_id, updated_at desc);

create table public.messages (
  id uuid primary key default gen_random_uuid(),
  thread_id uuid not null references public.threads (id) on delete cascade,
  role text not null check (role in ('user', 'assistant')),
  kind text not null check (kind in ('question', 'short', 'long', 'followup')),
  content text not null,
  model text,
  created_at timestamptz not null default now()
);
create index messages_thread_idx on public.messages (thread_id, created_at);

create table public.resources (
  id uuid primary key default gen_random_uuid(),
  message_id uuid not null references public.messages (id) on delete cascade,
  title text not null,
  url text not null,
  domain text not null
);
create index resources_message_idx on public.resources (message_id);

create table public.user_interests (
  user_id uuid not null references auth.users (id) on delete cascade,
  topic_id uuid not null references public.topics (id) on delete cascade,
  primary key (user_id, topic_id)
);

-- Profil se stvara automatski pri prvoj prijavi.
create function public.handle_new_user() returns trigger
language plpgsql security definer set search_path = public as $$
begin
  insert into public.profiles (id, email, name)
  values (new.id, new.email, coalesce(new.raw_user_meta_data ->> 'full_name', new.raw_user_meta_data ->> 'name'));
  return new;
end $$;

create trigger on_auth_user_created
  after insert on auth.users
  for each row execute function public.handle_new_user();

-- Row Level Security: svatko vidi i mijenja samo svoje.
alter table public.profiles enable row level security;
alter table public.topics enable row level security;
alter table public.threads enable row level security;
alter table public.messages enable row level security;
alter table public.resources enable row level security;
alter table public.user_interests enable row level security;

create policy profiles_own on public.profiles
  for all to authenticated using (id = auth.uid()) with check (id = auth.uid());

create policy topics_own on public.topics
  for all to authenticated using (user_id = auth.uid()) with check (user_id = auth.uid());

create policy threads_own on public.threads
  for all to authenticated using (user_id = auth.uid()) with check (user_id = auth.uid());

create policy messages_own on public.messages
  for all to authenticated
  using (exists (select 1 from public.threads t where t.id = thread_id and t.user_id = auth.uid()))
  with check (exists (select 1 from public.threads t where t.id = thread_id and t.user_id = auth.uid()));

create policy resources_own on public.resources
  for all to authenticated
  using (exists (
    select 1 from public.messages m join public.threads t on t.id = m.thread_id
    where m.id = message_id and t.user_id = auth.uid()))
  with check (exists (
    select 1 from public.messages m join public.threads t on t.id = m.thread_id
    where m.id = message_id and t.user_id = auth.uid()));

create policy interests_own on public.user_interests
  for all to authenticated using (user_id = auth.uid()) with check (user_id = auth.uid());

-- Supabase novim tablicama više ne daje ovlasti sam (iskustvo iz Outfit Trackera).
grant select, insert, update, delete on
  public.profiles, public.topics, public.threads,
  public.messages, public.resources, public.user_interests
  to authenticated;
