-- Row security and integrity for quotes (migration 0031).
begin;
create extension if not exists pgtap with schema extensions;
select plan(14);

insert into auth.users (id, instance_id, aud, role, email)
values
  ('11111111-1111-1111-1111-111111111111', '00000000-0000-0000-0000-000000000000',
   'authenticated', 'authenticated', 'owner@example.test'),
  ('22222222-2222-2222-2222-222222222222', '00000000-0000-0000-0000-000000000000',
   'authenticated', 'authenticated', 'stranger@example.test');

-- The stranger's quote, made as the test runner.
insert into public.quotes (id, owner_id, text, made_by)
values ('99999999-0000-0000-0000-000000000001', '22222222-2222-2222-2222-222222222222', 'Their words', 'owner');

set local role authenticated;
select set_config('request.jwt.claims',
  '{"sub": "11111111-1111-1111-1111-111111111111", "role": "authenticated"}', true);

select lives_ok(
  $$ insert into public.quotes (id, text, author)
     values ('aaaaaaaa-0000-0000-0000-000000000001', 'Free time is not wasted time', 'A friend') $$,
  'a quote needs only its words');
select is(
  (select owner_id from public.quotes where id = 'aaaaaaaa-0000-0000-0000-000000000001'),
  '11111111-1111-1111-1111-111111111111'::uuid,
  'the quote belongs to the signed-in user');
select is(
  (select made_by from public.quotes where id = 'aaaaaaaa-0000-0000-0000-000000000001'),
  'owner',
  'and is the owner''s');
select lives_ok(
  $$ update public.quotes set text = 'Rest is part of the work', made_by = 'claude'
     where id = 'aaaaaaaa-0000-0000-0000-000000000001' $$,
  'the owner edits the words');
select is(
  (select text || ' / ' || made_by from public.quotes where id = 'aaaaaaaa-0000-0000-0000-000000000001'),
  'Rest is part of the work / owner',
  'and who added it stays as it was');
select lives_ok(
  $$ insert into public.quotes (id, text) values ('aaaaaaaa-0000-0000-0000-000000000002', repeat('x', 400)) $$,
  'a quote may be 400 characters long');

select throws_ok(
  $$ insert into public.quotes (id, text) values ('aaaaaaaa-0000-0000-0000-000000000009', ' ') $$,
  '23514', null,
  'a quote of only spaces is refused');
select throws_ok(
  $$ insert into public.quotes (id, text) values ('aaaaaaaa-0000-0000-0000-000000000008', repeat('x', 401)) $$,
  '23514', null,
  'and so is one of 401 characters');
select throws_ok(
  $$ insert into public.quotes (id, text, author)
     values ('aaaaaaaa-0000-0000-0000-000000000007', 'Short', repeat('x', 201)) $$,
  '23514', null,
  'and an author of 201 characters');

select is(
  (select count(*)::integer from public.quotes where id = '99999999-0000-0000-0000-000000000001'),
  0,
  'a stranger''s quote is invisible');
select is_empty(
  $$ update public.quotes set text = 'Mine now' where id = '99999999-0000-0000-0000-000000000001' returning id $$,
  'and can''t be changed');
select throws_ok(
  $$ insert into public.quotes (id, owner_id, text)
     values ('aaaaaaaa-0000-0000-0000-000000000006', '22222222-2222-2222-2222-222222222222', 'Planted') $$,
  '42501', null,
  'nor added for them');

reset role;
select set_config('request.jwt.claims', '', true);
set local role anon;
select throws_ok(
  $$ select count(*) from public.quotes $$,
  '42501', null,
  'nobody signed out reads quotes');
select throws_ok(
  $$ insert into public.quotes (id, text) values ('aaaaaaaa-0000-0000-0000-000000000005', 'Anon') $$,
  '42501', null,
  'or adds one');

select * from finish();
rollback;
