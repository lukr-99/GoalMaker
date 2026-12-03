-- After 0031: what was there is untouched, a quote can be added with or without an author, Claude's
-- quote says so, blank words are refused and adding quotes is in the activity log.
do $$
begin
  if (select count(*) from public.life_goals where id = 'aaaaaaaa-3100-0000-0000-000000000001') <> 1 then
    raise exception 'the life goal from before is still there';
  end if;
  if exists (select 1 from public.quotes) then
    raise exception 'there are no quotes until the owner adds one';
  end if;

  insert into public.quotes (id, owner_id, text, author)
  values ('aaaaaaaa-3100-0000-0000-000000000002', '11111111-1111-1111-1111-111111111111',
          'Free time is not wasted time', null);
  if (select made_by from public.quotes where id = 'aaaaaaaa-3100-0000-0000-000000000002') <> 'owner' then
    raise exception 'a quote the owner adds is the owner''s';
  end if;

  perform set_config('request.headers', '{"x-goalmaker-actor": "claude"}', true);
  insert into public.quotes (id, owner_id, text, author)
  values ('aaaaaaaa-3100-0000-0000-000000000003', '11111111-1111-1111-1111-111111111111',
          'Well done is better than well said', 'Benjamin Franklin');
  perform set_config('request.headers', '{}', true);
  if (select made_by from public.quotes where id = 'aaaaaaaa-3100-0000-0000-000000000003') <> 'claude' then
    raise exception 'a quote Claude adds is Claude''s';
  end if;

  begin
    insert into public.quotes (id, owner_id, text)
    values ('aaaaaaaa-3100-0000-0000-000000000004', '11111111-1111-1111-1111-111111111111', '   ');
    raise exception 'a quote of only spaces was let in';
  exception when check_violation then
    null;
  end;

  if (select count(*) from public.activity_log where entity = 'quotes') <> 2 then
    raise exception 'adding quotes is in the activity log';
  end if;
end;
$$;
