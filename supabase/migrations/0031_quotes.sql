-- 0031: quotes (spec: stories 124 to 127; docs/quotes.md; GM-125, M11-01).
--
-- A quote is a line of words the owner keeps to motivate themselves ("Free time is not wasted
-- time"), with who said it or where it is from if they like. Quotes are the owner's own list: the
-- Quotes place shows them on both apps and the phone's Motivation widget picks one of them. Before
-- 0031 the widget's words lived only on the phone, in the widget's own setup, and went when the
-- widget was removed; the phone now copies them into this table once (docs/quotes.md).

create table public.quotes (
  id uuid primary key,
  owner_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  text text not null check (char_length(btrim(text)) between 1 and 400),
  author text check (char_length(author) <= 200),
  position double precision not null default 0,
  made_by text not null check (made_by in ('owner', 'claude')),
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  deleted_at timestamptz,
  unique (id, owner_id)
);

comment on table public.quotes is 'Words the owner keeps to motivate themselves; the Motivation widget shows one.';
comment on column public.quotes.text is 'The words, 1 to 400 characters, the same limit the widget had for its own words.';
comment on column public.quotes.author is 'Who said it or where it is from; optional.';
comment on column public.quotes.position is 'The owner''s order, set with Move up and Move down.';
comment on column public.quotes.made_by is 'Who added the quote, owner or claude; set once, like a task''s.';

-- Who added a quote is history, like a task's maker: the same rule, the same function (0015).
create trigger quotes_made_by before insert or update on public.quotes
  for each row execute function public.stamp_task_maker();

-- The same wiring as every synced table. Undo (0009) finds the table by its log trigger.
do $$
declare
  synced text;
begin
  foreach synced in array array['quotes'] loop
    execute format(
      'create trigger %1$s_stamp before insert or update on public.%1$I
         for each row execute function public.stamp_synced_row()', synced);
    execute format(
      'create index %1$s_sync_idx on public.%1$I (owner_id, updated_at, id)', synced);
    execute format('alter table public.%I enable row level security', synced);
    execute format(
      'create policy "%1$s: owner reads" on public.%1$I for select to authenticated
         using ((select auth.uid()) = owner_id)', synced);
    execute format(
      'create policy "%1$s: owner inserts" on public.%1$I for insert to authenticated
         with check ((select auth.uid()) = owner_id)', synced);
    execute format(
      'create policy "%1$s: owner updates" on public.%1$I for update to authenticated
         using ((select auth.uid()) = owner_id) with check ((select auth.uid()) = owner_id)', synced);
    execute format('revoke all on public.%I from anon, authenticated', synced);
    execute format('grant select, insert, update on public.%I to authenticated', synced);
    execute format('alter publication supabase_realtime add table public.%I', synced);
    execute format(
      'create trigger %1$s_log after insert or update on public.%1$I
         for each row execute function public.log_activity()', synced);
  end loop;
end;
$$;

-- The nightly purge (0005 to 0026) also clears old quote tombstones.
create or replace function public.purge_tombstones(keep interval default interval '90 days')
returns integer
language plpgsql
security definer
set search_path = ''
as $$
declare
  cutoff timestamptz := now() - keep;
  removed integer := 0;
  step integer;
begin
  -- Children first; the cascades would catch them anyway, but this keeps the count honest.
  delete from public.task_tags where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.task_steps where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.reminders where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.tasks where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.tally_days where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.tally_rules where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.tally_categories where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.project_milestones where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.projects where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.habit_checkins where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.habit_pauses where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.habits where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.goal_entries where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.goals where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.life_goal_pictures where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.life_goals where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.events where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.quotes where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.wants where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.want_cooldowns where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.tags where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.areas where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.ritual_runs where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.reviews where deleted_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  delete from public.activity_log where created_at < cutoff;
  get diagnostics step = row_count; removed := removed + step;
  return removed;
end;
$$;

revoke execute on function public.purge_tombstones(interval) from public, anon, authenticated;
