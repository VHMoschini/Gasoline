-- Ranking online do Gasoline. Mora no projeto Supabase "jogo-de-perguntas", num schema só dele:
-- nada aqui toca no schema quiz. Aplicado direto (sem migration) para não entrar no histórico do outro jogo.
-- O jogo só chama as três funções public.gasoline_*; as tabelas não ficam na API.

create schema if not exists gasoline;
revoke all on schema gasoline from public;
grant usage on schema gasoline to anon, authenticated;

-- Pista nova no jogo precisa de uma linha aqui. Tempo mínimo = comprimento do traçado x 7 ms/m (barra só o impossível).
create table if not exists gasoline.tracks (
  track_id text primary key,
  laps int not null check (laps > 0),
  point_to_point boolean not null default false,
  min_lap_ms int not null check (min_lap_ms > 0)
);

create table if not exists gasoline.players (
  player_id uuid primary key,
  secret_hash bytea not null,
  name text not null check (name ~ '^[[:alnum:]_ -]{3,14}$'),
  created_at timestamptz not null default now()
);

-- Uma linha por jogador e pista, com os melhores tempos e o carro de cada um.
create table if not exists gasoline.records (
  track_id text not null references gasoline.tracks on delete cascade,
  player_id uuid not null references gasoline.players on delete cascade,
  race_ms int, race_car text, race_at timestamptz,
  lap_ms int, lap_car text, lap_at timestamptz,
  primary key (track_id, player_id)
);
create index if not exists records_race_idx on gasoline.records (track_id, race_ms, race_at) where race_ms is not null;
create index if not exists records_lap_idx on gasoline.records (track_id, lap_ms, lap_at) where lap_ms is not null;
create index if not exists records_player_idx on gasoline.records (player_id);

alter table gasoline.tracks enable row level security;
alter table gasoline.players enable row level security;
alter table gasoline.records enable row level security;
revoke all on all tables in schema gasoline from public, anon, authenticated;

-- Cria o jogador no primeiro uso; depois só aceita quem tem o segredo guardado no aparelho.
create or replace function gasoline.sign_in(p_player uuid, p_secret text, p_name text)
returns void language plpgsql security definer set search_path = '' as $$
declare v_name text := btrim(regexp_replace(p_name, '\s+', ' ', 'g'));
begin
  if p_player is null or coalesce(length(p_secret), 0) not between 32 and 128 then
    raise exception 'jogador inválido' using errcode = '22023';
  end if;
  if v_name is null or v_name !~ '^[[:alnum:]_ -]{3,14}$' then
    raise exception 'apelido inválido' using errcode = '22023';
  end if;
  insert into gasoline.players as p (player_id, secret_hash, name)
  values (p_player, sha256(convert_to(p_secret, 'UTF8')), v_name)
  on conflict (player_id) do update set name = excluded.name
    where p.secret_hash = excluded.secret_hash;
  if not found then
    raise exception 'jogador não confere' using errcode = '28000';
  end if;
end $$;

-- mode: 'race' ou 'lap'. Devolve a posição do jogador e os 10 primeiros.
create or replace function gasoline.board(p_track text, p_mode text, p_player uuid)
returns jsonb language sql stable security definer set search_path = '' as $$
  with r as (
    select r.player_id, p.name,
           case when p_mode = 'lap' then r.lap_ms else r.race_ms end as ms,
           case when p_mode = 'lap' then r.lap_car else r.race_car end as car,
           case when p_mode = 'lap' then r.lap_at else r.race_at end as at
    from gasoline.records r join gasoline.players p using (player_id)
    where r.track_id = p_track
  ), ranked as (
    select *, row_number() over (order by ms, at) as place from r where ms is not null
  )
  select jsonb_build_object(
    'total', (select count(*) from ranked),
    'place', coalesce((select place from ranked where player_id = p_player), 0),
    'ms', coalesce((select ms from ranked where player_id = p_player), 0),
    'car', coalesce((select car from ranked where player_id = p_player), ''),
    'rows', coalesce((select jsonb_agg(jsonb_build_object('place', place, 'name', name, 'car', car, 'ms', ms,
              'me', player_id is not distinct from p_player) order by place) from ranked where place <= 10), '[]'::jsonb))
$$;

create or replace function gasoline.submit(p_player uuid, p_secret text, p_name text, p_track text, p_laps int,
  p_race_ms int, p_race_car text, p_lap_ms int, p_lap_car text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
  t gasoline.tracks;
  v_race int := nullif(p_race_ms, 0);
  v_lap int := nullif(p_lap_ms, 0);
begin
  select * into t from gasoline.tracks where track_id = p_track;
  if not found then raise exception 'pista fora do ranking' using errcode = '22023'; end if;
  if t.point_to_point then v_lap := null; end if;
  if p_laps is distinct from t.laps
     or v_race not between t.min_lap_ms * t.laps and 3600000
     or v_lap not between t.min_lap_ms and 3600000
     or v_lap::bigint * t.laps > v_race + 50
     or (v_race is null and v_lap is null)
     or coalesce(p_race_car, '') !~ '^[A-Za-z0-9_]{0,40}$' or coalesce(p_lap_car, '') !~ '^[A-Za-z0-9_]{0,40}$' then
    raise exception 'tempo inválido' using errcode = '22023';
  end if;
  perform gasoline.sign_in(p_player, p_secret, p_name);
  insert into gasoline.records as r (track_id, player_id, race_ms, race_car, race_at, lap_ms, lap_car, lap_at)
  values (p_track, p_player, v_race, case when v_race is not null then p_race_car end, case when v_race is not null then now() end,
          v_lap, case when v_lap is not null then p_lap_car end, case when v_lap is not null then now() end)
  on conflict (track_id, player_id) do update set
    race_car = case when excluded.race_ms < coalesce(r.race_ms, 2147483647) then excluded.race_car else r.race_car end,
    race_at  = case when excluded.race_ms < coalesce(r.race_ms, 2147483647) then excluded.race_at else r.race_at end,
    race_ms  = least(r.race_ms, excluded.race_ms),
    lap_car  = case when excluded.lap_ms < coalesce(r.lap_ms, 2147483647) then excluded.lap_car else r.lap_car end,
    lap_at   = case when excluded.lap_ms < coalesce(r.lap_ms, 2147483647) then excluded.lap_at else r.lap_at end,
    lap_ms   = least(r.lap_ms, excluded.lap_ms);
  return jsonb_build_object('race', gasoline.board(p_track, 'race', p_player), 'lap', gasoline.board(p_track, 'lap', p_player));
end $$;

revoke all on all functions in schema gasoline from public;
grant execute on function gasoline.sign_in(uuid, text, text), gasoline.board(text, text, uuid),
  gasoline.submit(uuid, text, text, text, int, int, text, int, text) to anon, authenticated;

-- portas de entrada da API
create or replace function public.gasoline_submit(p_player uuid, p_secret text, p_name text, p_track text, p_laps int,
  p_race_ms int, p_race_car text, p_lap_ms int, p_lap_car text)
returns jsonb language sql security invoker set search_path = '' as
$$ select gasoline.submit(p_player, p_secret, p_name, p_track, p_laps, p_race_ms, p_race_car, p_lap_ms, p_lap_car) $$;

create or replace function public.gasoline_board(p_track text, p_player uuid)
returns jsonb language sql stable security invoker set search_path = '' as
$$ select jsonb_build_object('race', gasoline.board(p_track, 'race', p_player), 'lap', gasoline.board(p_track, 'lap', p_player)) $$;

create or replace function public.gasoline_rename(p_player uuid, p_secret text, p_name text)
returns void language sql security invoker set search_path = '' as
$$ select gasoline.sign_in(p_player, p_secret, p_name) $$;

insert into gasoline.tracks (track_id, laps, point_to_point, min_lap_ms) values
  ('neontouge', 3, false, 10381), ('neonkaiju', 3, false, 15995), ('avalanche', 1, true, 21833),
  ('ferrovelho', 5, false, 4998), ('cozinha', 3, false, 7966), ('saopaulo', 3, false, 9695),
  ('riviera', 2, false, 13496), ('atlantida', 3, false, 10395), ('lua', 3, false, 8449), ('pinball', 3, false, 10178)
on conflict (track_id) do update set laps = excluded.laps, point_to_point = excluded.point_to_point, min_lap_ms = excluded.min_lap_ms;
