-- 0024: how long a task takes, for the Day Dial (Supabase migration 0032).

ALTER TABLE tasks ADD COLUMN duration_minutes INTEGER;
