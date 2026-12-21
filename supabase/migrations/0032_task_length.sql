-- 0032: how long a task takes (docs/day-dial.md; replica migration 0024).
--
-- The Day Dial draws a task with a time as an arc, and the composer reads lengths such as 45m.
-- Null means the owner never said; the apps then draw and count 30 minutes without saving it.

alter table public.tasks add column duration_minutes integer
  check (duration_minutes between 5 and 1440);

comment on column public.tasks.duration_minutes is 'How long the task takes, 5 to 1440 minutes; null when the owner never said.';
