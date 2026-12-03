-- State before 0031: an owner with a life goal, the nearest thing to a quote there was.
insert into auth.users (id, instance_id, aud, role, email)
values ('11111111-1111-1111-1111-111111111111', '00000000-0000-0000-0000-000000000000',
        'authenticated', 'authenticated', 'owner@example.test');
insert into public.life_goals (id, owner_id, title, why, made_by)
values ('aaaaaaaa-3100-0000-0000-000000000001', '11111111-1111-1111-1111-111111111111', 'Run a marathon',
        'To know I can', 'owner');
