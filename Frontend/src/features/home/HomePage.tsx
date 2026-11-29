import { useState } from 'react';
import { Link } from 'react-router';
import { useQueries, useQuery } from '@tanstack/react-query';
import { CalendarCheck, Gamepad2, Map as MapIcon, Monitor, Search, Swords, Trophy, Users } from 'lucide-react';
import { clubsApi, cybersportApi, meetingsApi, playersApi, stadiumsApi, type GetMatchDTOs, type MatchFilter, type StadiumFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { useI18n } from '@/shared/i18n/I18nProvider';
import type { DictKey } from '@/shared/i18n/dict';
import { dayOf, formatLongDay, formatTime, toLocalDateParam } from '@/shared/lib/format';
import { sportTypeNames, tournamentFormats } from '@/shared/lib/labels';
import { heroPhoto, themePhoto, venueCover } from '@/shared/lib/photos';
import { tr } from '@/shared/i18n/tr';
import { GAME_NAME, SPORT_NAME, slugOf, surfaceOf, themePath, universeOf, type Theme } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';
import { slotPath } from '@/app/shell/nav';
import { ButtonLink, EmptyState } from '@/shared/ui';
import { GameCard, LeagueCard, NextGameCard, QuickActions, SectionHeader, TopPlayers, VenueCard, type QuickAction } from './HomeBlocks';

// Главная по макету StadiumHub: фото-hero на всю ширину → быстрые действия → открытые игры → площадки → турнир + топ.
export function HomePage() {
  const theme = useRouteTheme();
  const universe = universeOf(theme);
  const { t } = useI18n();
  useDocumentTitle(`StadiumHub — ${t(universe === 'sport' ? 'universe.sport' : 'universe.esports')}`);
  return universe === 'sport' ? <SportHome key={theme} theme={theme} /> : <EsportsHome key={theme} theme={theme} />;
}

/** Ключ словаря с подстановкой подтемы: tennis-clay → home.tennis-clay.h1a */
const heroKey = (theme: Theme, part: 'h1a' | 'h1b' | 'lead' | 'kicker'): DictKey => {
  if (theme === 'tennis-clay' && (part === 'h1a' || part === 'h1b')) return `home.tennis-clay.${part}` as DictKey;
  return `home.${slugOf(theme)}.${part}` as DictKey;
};

function Hero({ theme, pill, primary, secondary, aside }: { theme: Theme; pill: string; primary: [string, string]; secondary: [string, string]; aside: React.ReactNode }) {
  const { t } = useI18n();
  const photo = heroPhoto(theme);
  const surface = surfaceOf(theme);
  const sport = universeOf(theme) === 'sport';
  return (
    <section className="sh-hero" aria-labelledby="hero-title">
      <img className="sh-hero-img" src={photo.src} alt="" style={{ objectPosition: photo.position }} fetchPriority="high" />
      <div className="sh-hero-inner">
        <div className="sh-hero-copy">
          <span className="sh-hero-pill">{pill}</span>
          <h1 id="hero-title" className="display sh-hero-title">
            {t(heroKey(theme, 'h1a'))}
            <br />
            <em>{t(heroKey(theme, 'h1b'))}</em>
          </h1>
          <p className="sh-hero-lead">{t(heroKey(theme, 'lead'))}</p>
          {surface && (
            <div className="surface-switch" role="tablist" aria-label={t('surface.label')}>
              {(['grass', 'clay'] as const).map((s) => (
                <Link key={s} role="tab" aria-selected={surface === s} to={themePath(s === 'clay' ? 'tennis-clay' : 'tennis-grass')}>
                  {t(s === 'clay' ? 'surface.clay' : 'surface.grass')}
                </Link>
              ))}
            </div>
          )}
          <div className="flex flex-wrap gap-2.5">
            <ButtonLink to={primary[0]} variant={sport ? 'hero' : 'primary'} size="lg">
              {primary[1]}
              <span aria-hidden>→</span>
            </ButtonLink>
            <ButtonLink to={secondary[0]} variant="hero-secondary" size="lg">
              {secondary[1]}
            </ButtonLink>
          </div>
        </div>
        {aside}
      </div>
    </section>
  );
}

type Day = 'all' | 'today' | 'tomorrow';

/** Открытые игры: фильтры «Все / Сегодня / Завтра» и форматы, найденные в данных */
function OpenGames({ matches, loading, kicker, title, allLink, allLabel, emptyText }: { matches: GetMatchDTOs[]; loading: boolean; kicker: string; title: string; allLink: string; allLabel: string; emptyText: string }) {
  const { t } = useI18n();
  const [day, setDay] = useState<Day>('all');
  const [fmt, setFmt] = useState<string>('all');
  const formats = [...new Set(matches.map((m) => m.tournamentFormat).filter((f): f is string => !!f))];
  const shown = matches.filter((m) => (day === 'all' || dayOf(m.matchTime) === day) && (fmt === 'all' || m.tournamentFormat === fmt)).slice(0, 6);

  return (
    <section id="games" className="flex flex-col gap-5">
      <SectionHeader kicker={kicker} title={title} link={allLink} linkLabel={allLabel} />
      <div className="flex flex-wrap items-center gap-2">
        {(['all', 'today', 'tomorrow'] as const).map((d) => (
          <button key={d} type="button" className="chip" aria-pressed={day === d} onClick={() => setDay(d)}>
            {t(`filter.${d}`)}
          </button>
        ))}
        {formats.length > 1 && (
          <>
            <span aria-hidden className="mx-1.5 h-6 w-px bg-rule" />
            <button type="button" className="chip" aria-pressed={fmt === 'all'} onClick={() => setFmt('all')}>
              {t('filter.all')}
            </button>
            {formats.map((f) => (
              <button key={f} type="button" className="chip" aria-pressed={fmt === f} onClick={() => setFmt(f)}>
                {tournamentFormats[f] ?? f}
              </button>
            ))}
          </>
        )}
      </div>
      {shown.length === 0 ? (
        <EmptyState title={loading ? '…' : emptyText} />
      ) : (
        <div className="stagger grid gap-3.5 [grid-template-columns:repeat(auto-fill,minmax(300px,1fr))]">
          {shown.map((m) => (
            <GameCard key={m.id} match={m} />
          ))}
        </div>
      )}
    </section>
  );
}

const fromNow = () => new Date(new Date().setMinutes(0, 0, 0)).toISOString();
const venueGrid = 'stagger grid gap-3.5 [grid-template-columns:repeat(auto-fill,minmax(300px,1fr))]';
const sportSlug = (theme: Theme) => (theme.startsWith('tennis') ? 'tennis' : slugOf(theme));

// ======================= SPORT =======================
function SportHome({ theme }: { theme: Theme }) {
  const { t } = useI18n();
  const sportName = SPORT_NAME[theme];
  const today = toLocalDateParam(new Date());
  const slug = sportSlug(theme);

  const sportTypesQuery = useQuery({ queryKey: queryKeys.sportTypes, queryFn: stadiumsApi.sportTypes, staleTime: 10 * 60_000 });
  const sportTypeId = sportTypesQuery.data?.find((s) => s.name.toLowerCase() === sportName)?.id;

  const stadiumFilter: StadiumFilter = { pageNumber: 1, pageSize: 6, sportTypeId, sortBy: 'rating', sortDescending: true };
  const stadiumsQuery = useQuery({
    queryKey: queryKeys.stadiums(stadiumFilter),
    queryFn: () => stadiumsApi.list(stadiumFilter),
    enabled: !sportTypesQuery.isLoading,
  });
  const stadiums = stadiumsQuery.data?.items ?? [];

  const slotQueries = useQueries({
    queries: stadiums.map((s) => ({
      queryKey: queryKeys.slots(s.id, today),
      queryFn: () => stadiumsApi.availableSlots(s.id, today),
      staleTime: 60_000,
    })),
  });
  const now = Date.now();
  const freeByStadium = new Map(
    stadiums.map((s, i) => [s.id, (slotQueries[i]?.data ?? []).filter((slot) => slot.isAvailable && new Date(slot.startTime).getTime() >= now)]),
  );

  const meetingFilter: MatchFilter = { pageNumber: 1, pageSize: 24, isPublic: true, excludeCancelled: true, venueType: 'stadium', from: fromNow() };
  const meetingsQuery = useQuery({ queryKey: queryKeys.publicMeetings(meetingFilter), queryFn: () => meetingsApi.list(meetingFilter) });
  const bySport = (m: GetMatchDTOs) => !m.sportTypeName || m.sportTypeName.toLowerCase() === sportName;
  const matches = (meetingsQuery.data?.items ?? []).filter(bySport);
  const next = matches.find((m) => m.currentPlayers < m.maxPlayers) ?? matches[0];

  const cupFilter: MatchFilter = { ...meetingFilter, pageSize: 6, tournamentFormat: 'tournament' };
  const cupQuery = useQuery({ queryKey: queryKeys.publicMeetings(cupFilter), queryFn: () => meetingsApi.list(cupFilter) });
  const cup = (cupQuery.data?.items ?? []).find(bySport);

  const actions: QuickAction[] = [
    { to: slotPath(theme, '/meetings'), title: t('qa.find'), text: t('qa.find.t'), icon: Search },
    { to: slotPath(theme, '/venues'), title: t('qa.book'), text: t('qa.book.t'), icon: CalendarCheck },
    { to: slotPath(theme, '/map'), title: t('qa.map'), text: t('qa.map.t'), icon: MapIcon },
    { to: slotPath(theme, '/rankings'), title: tr('Рейтинг команд'), text: tr('Таблица команд и лиги месяца'), icon: Trophy },
  ];
  const tag = (name?: string | null) => (name ? (sportTypeNames[name.toLowerCase()] ?? name) : t('nav.sport.find'));

  return (
    <>
      <Hero
        theme={theme}
        pill={`${formatLongDay(new Date())} · ${tr('Душанбе')}`}
        primary={[slotPath(theme, '/meetings'), t(slug === 'tennis' ? 'home.cta.partner' : 'home.cta.find')]}
        secondary={[slotPath(theme, '/venues'), t('home.cta.book')]}
        aside={<NextGameCard match={next} label={t('home.next')} emptyText={t('home.next.none')} emptyLink={slotPath(theme, '/venues')} emptyLinkLabel={t('home.cta.book')} />}
      />
      <div className="sh-container flex flex-col gap-[72px] pb-4 pt-2">
        <QuickActions items={actions} label={t('home.cta.find')} />

        <OpenGames
          matches={matches}
          loading={meetingsQuery.isLoading}
          kicker={t('home.open')}
          title={t(`home.games.${slug}` as DictKey)}
          allLink={slotPath(theme, '/meetings')}
          allLabel={t('home.matches.all')}
          emptyText={t('home.matches.empty')}
        />

        <section className="flex flex-col gap-5">
          <SectionHeader kicker={t('home.venuesK')} title={t(`home.venues.${slug}` as DictKey)} link={slotPath(theme, '/map')} linkLabel={t('home.openMap')} />
          {stadiums.length === 0 ? (
            <EmptyState
              title={stadiumsQuery.isLoading ? '…' : t('home.venues.empty')}
              image={stadiumsQuery.isLoading ? undefined : themePhoto(theme)}
              description={stadiumsQuery.isLoading ? undefined : tr('Площадки этого вида спорта скоро появятся. Пока можно посмотреть все объекты на карте.')}
              action={stadiumsQuery.isLoading ? undefined : <ButtonLink to={slotPath(theme, '/map')} variant="secondary">{tr('Открыть карту')}</ButtonLink>}
            />
          ) : (
            <div className={venueGrid}>
              {stadiums.map((s) => {
                const free = freeByStadium.get(s.id) ?? [];
                return (
                  <VenueCard
                    key={s.id}
                    to={`/stadiums/${s.id}`}
                    name={s.name}
                    rating={s.averageRating}
                    address={s.address}
                    price={s.pricePerHour}
                    cover={venueCover(s)}
                    tag={tag(s.sportTypeName)}
                    slots={free.slice(0, 3).map((slot) => formatTime(slot.startTime))}
                    extra={free.length > 0 ? `${free.length} ${t('home.venues.slots')}` : null}
                  />
                );
              })}
            </div>
          )}
        </section>

        <div className="flex flex-wrap items-stretch gap-3.5">
          <LeagueCard match={cup} photo={themePhoto(theme)} allLink={slotPath(theme, '/leagues')} />
          <div className="card flex min-w-[280px] flex-1 flex-col justify-between gap-4 p-6">
            <div>
              <p className="label text-accent-ink">{tr('Командный зачёт')}</p>
              <h3 className="display mt-1 text-2xl text-ink">{tr('Рейтинг команд')}</h3>
              <p className="mt-2 text-sm text-muted">
                {tr('Очки, сыгранные матчи и позиции спортивных команд в турнирах и лигах StadiumHub.')}
              </p>
            </div>
            <div>
              <ButtonLink to={slotPath(theme, '/rankings')} variant="secondary">
                {tr('Смотреть рейтинг команд')} →
              </ButtonLink>
            </div>
          </div>
        </div>
      </div>
    </>
  );
}

// ======================= ESPORTS =======================
function EsportsHome({ theme }: { theme: Theme }) {
  const { t } = useI18n();
  const { user } = useAuth();
  const game = GAME_NAME[theme];

  const clubFilter: StadiumFilter = { pageNumber: 1, pageSize: 6, game, sortBy: 'rating', sortDescending: true };
  const clubsQuery = useQuery({ queryKey: queryKeys.clubs(clubFilter), queryFn: () => clubsApi.list(clubFilter) });
  const clubs = clubsQuery.data?.items ?? [];

  const lobbyFilter: MatchFilter = { pageNumber: 1, pageSize: 24, isPublic: true, excludeCancelled: true, venueType: 'computer_club', game, from: fromNow() };
  const lobbiesQuery = useQuery({ queryKey: queryKeys.publicMeetings(lobbyFilter), queryFn: () => cybersportApi.publicMeetings(lobbyFilter) });
  const lobbies = lobbiesQuery.data?.items ?? [];
  const next = lobbies.find((m) => m.currentPlayers < m.maxPlayers) ?? lobbies[0];

  const cupFilter: MatchFilter = { ...lobbyFilter, pageSize: 1, tournamentFormat: 'tournament' };
  const cupQuery = useQuery({ queryKey: queryKeys.publicMeetings(cupFilter), queryFn: () => cybersportApi.publicMeetings(cupFilter) });

  const rankingsQuery = useQuery({ queryKey: [...queryKeys.rankings(game), 6], queryFn: () => playersApi.rankings(game, 6) });

  const actions: QuickAction[] = [
    { to: slotPath(theme, '/clubs'), title: t('qa.club'), text: t('qa.club.t'), icon: Monitor },
    { to: slotPath(theme, '/lobbies'), title: t('qa.lobby'), text: t('qa.lobby.t'), icon: Users },
    { to: slotPath(theme, '/tournaments'), title: t('qa.cup'), text: t('qa.cup.t'), icon: Swords },
    { to: slotPath(theme, '/rankings'), title: t('qa.rank'), text: t('qa.rank.t'), icon: Gamepad2 },
  ];

  return (
    <>
      <Hero
        theme={theme}
        pill={t(heroKey(theme, 'kicker'))}
        primary={[slotPath(theme, '/lobbies'), t('home.cta.party')]}
        secondary={[slotPath(theme, '/clubs'), t('home.cta.pc')]}
        aside={<NextGameCard match={next} label={t('home.next.lobby')} emptyText={t('home.lobby.empty.cta')} emptyLink={slotPath(theme, '/clubs')} emptyLinkLabel={t('home.cta.pc')} />}
      />
      <div className="sh-container flex flex-col gap-[72px] pb-4 pt-2">
        <QuickActions items={actions} label={t('home.cta.party')} />

        <OpenGames
          matches={lobbies}
          loading={lobbiesQuery.isLoading}
          kicker={t('home.open.esports')}
          title={t('home.games.esports')}
          allLink={slotPath(theme, '/lobbies')}
          allLabel={t('home.lobby.all')}
          emptyText={t('home.lobby.empty')}
        />

        <section className="flex flex-col gap-5">
          <SectionHeader kicker={t('home.venuesK.esports')} title={t('home.venues.titleEsports')} link={slotPath(theme, '/clubs')} linkLabel={t('home.venues.all')} />
          {clubs.length === 0 ? (
            <EmptyState
              title={clubsQuery.isLoading ? '…' : t('home.venues.empty')}
              image={clubsQuery.isLoading ? undefined : themePhoto(theme)}
              action={clubsQuery.isLoading ? undefined : <ButtonLink to={slotPath(theme, '/map')} variant="secondary">{tr('Открыть карту')}</ButtonLink>}
            />
          ) : (
            <div className={venueGrid}>
              {clubs.map((c) => (
                <VenueCard
                  key={c.id}
                  to={`/clubs/${c.id}`}
                  name={c.name}
                  rating={c.averageRating}
                  address={c.address}
                  price={c.pricePerHour}
                  cover={venueCover({ ...c, venueType: 'computer_club' })}
                  tag={`PC · ${c.totalPCs}`}
                  extra={`${c.availablePCs} ${t('home.venues.pcs')}`}
                />
              ))}
            </div>
          )}
        </section>

        <div className="flex flex-wrap items-stretch gap-3.5">
          <LeagueCard match={cupQuery.data?.items[0]} photo={themePhoto(theme)} allLink={slotPath(theme, '/tournaments')} />
          <TopPlayers rows={rankingsQuery.data ?? []} currentUserId={user?.id} allLink={slotPath(theme, '/rankings')} title={t('home.top')} />
        </div>
      </div>
    </>
  );
}
