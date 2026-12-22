-- After 0032: the task from before is untouched and has no length, a length from 5 minutes to a
-- whole day can be set and taken off again, and anything outside that is refused.
do $$
begin
  if (select duration_minutes from public.tasks where id = 'aaaaaaaa-3200-0000-0000-000000000001') is not null then
    raise exception 'a task that was there before has no length';
  end if;

  update public.tasks set duration_minutes = 5 where id = 'aaaaaaaa-3200-0000-0000-000000000001';
  update public.tasks set duration_minutes = 1440 where id = 'aaaaaaaa-3200-0000-0000-000000000001';
  update public.tasks set duration_minutes = null where id = 'aaaaaaaa-3200-0000-0000-000000000001';

  begin
    update public.tasks set duration_minutes = 4 where id = 'aaaaaaaa-3200-0000-0000-000000000001';
    raise exception 'a length under 5 minutes was let in';
  exception when check_violation then
    null;
  end;

  begin
    update public.tasks set duration_minutes = 1441 where id = 'aaaaaaaa-3200-0000-0000-000000000001';
    raise exception 'a length over a day was let in';
  exception when check_violation then
    null;
  end;
end;
$$;
