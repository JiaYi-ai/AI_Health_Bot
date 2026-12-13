begin;
create table public.choices(game text, version text, node text, choice text, primary key(game,version,node,choice));
create table public.choice_events(
 event uuid primary key, session uuid not null, player uuid not null default auth.uid() references auth.users on delete cascade,
 game text not null, version text not null, node text not null, choice text not null,
 unique(player,game,version,node),
 foreign key(game,version,node,choice) references public.choices);
alter table public.choices enable row level security;
alter table public.choice_events enable row level security;
revoke all on public.choices,public.choice_events from public,anon,authenticated;
grant insert on public.choice_events to authenticated;
create policy own_event on public.choice_events for insert to authenticated with check(player=(select auth.uid()));
create function public.stats(g text,v text,n text) returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object('rows',coalesce(jsonb_agg(t order by choice),'[]'::jsonb))
 from (select c.choice,count(e.event) votes,
 coalesce(round(100.0*count(e.event)/nullif(sum(count(e.event)) over(),0),1),0) pct
 from public.choices c left join public.choice_events e using(game,version,node,choice)
 where c.game=g and c.version=v and c.node=n group by c.choice) t
$$;
revoke all on function public.stats(text,text,text) from public;
grant execute on function public.stats(text,text,text) to anon,authenticated;
insert into public.choices values
('detective','1.0','N01','C1'),
('detective','1.0','N01','C2'),
('detective','1.0','N02','C1'),
('detective','1.0','N02','C2'),
('detective','1.0','N03','C1'),
('detective','1.0','N03','C2'),
('detective','1.0','N04','C1'),
('detective','1.0','N04','C2'),
('detective','1.0','N04','C3'),
('detective','1.0','N05','C1'),
('detective','1.0','N05','C2'),
('detective','1.0','N06','C1'),
('detective','1.0','N06','C2'),
('detective','1.0','N07','C1'),
('detective','1.0','N07','C2'),
('detective','1.0','N08','C1'),
('detective','1.0','N08','C2'),
('romance','1.0','N01','C1'),
('romance','1.0','N01','C2'),
('romance','1.0','N02','C1'),
('romance','1.0','N02','C2'),
('romance','1.0','N03','C1'),
('romance','1.0','N03','C2'),
('adventure','1.0','N01','C1'),
('adventure','1.0','N01','C2'),
('adventure','1.0','N02','C1'),
('adventure','1.0','N02','C2'),
('adventure','1.0','N03','C1'),
('adventure','1.0','N03','C2');
commit;

