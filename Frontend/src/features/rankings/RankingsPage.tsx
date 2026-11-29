import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Shield, Trophy, Users } from 'lucide-react';
import { meetingsApi, playersApi, type PlayerRatingDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { formatPercent } from '@/shared/lib/format';
import { sportTypeNames } from '@/shared/lib/labels';
import {
  Avatar,
  Badge,
  ButtonLink,
  Card,
  CardBody,
  Container,
  EmptyState,
  ErrorState,
  Input,
  PageHeader,
  Spinner,
  Tabs,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';
import { cn } from '@/shared/lib/cn';
import { SPORT_NAME, universeOf, type Theme } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';
import { slotPath } from '@/app/shell/nav';

const RANK_TONES: Record<string, 'neutral' | 'info' | 'warning' | 'success'> = {
  Bronze: 'neutral',
  Silver: 'neutral',
  Gold: 'warning',
  Platinum: 'info',
  Diamond: 'success',
};

export function RankingsPage() {
  const theme = useRouteTheme();
  const universe = universeOf(theme);

  if (universe === 'sport') {
    return <SportTeamRankings theme={theme} />;
  }
  return <EsportsRankings />;
}

interface TeamStanding {
  id: string;
  name: string;
  sport: string;
  captain: string;
  members: number;
  matches: number;
  completed: number;
  points: number;
  winRate: number;
}

/** Рейтинг команд — только для вселенной «Спорт» */
function SportTeamRankings({ theme }: { theme: Theme }) {
  const [tab, setTab] = useState<'points' | 'active'>('points');
  const [search, setSearch] = useState('');
  const debounced = useDebounce(search, 250).trim().toLowerCase();
  const sportKey = SPORT_NAME[theme];

  const filter = { pageNumber: 1, pageSize: 100, venueType: 'stadium', excludeCancelled: true };
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: [...queryKeys.publicMeetings(filter), 'team-rankings'],
    queryFn: () => meetingsApi.list(filter),
  });

  const teams = useMemo<TeamStanding[]>(() => {
    const items = data?.items ?? [];
    const byTeam = new Map<string, TeamStanding>();

    for (const m of items) {
      if (sportKey && m.sportTypeName && m.sportTypeName.toLowerCase() !== sportKey) continue;
      const teamName = (m.title?.trim() || `${tr('Команда')} ${m.creatorFullName}`).slice(0, 60);
      const key = `${m.creatorId}:${m.sportTypeName ?? 'sport'}`;
      const existing = byTeam.get(key);
      const isCompleted = m.status === 'completed';
      const pts = isCompleted ? 3 : 1;

      if (existing) {
        existing.matches += 1;
        existing.completed += isCompleted ? 1 : 0;
        existing.members = Math.max(existing.members, m.currentPlayers);
        existing.points += pts;
        existing.winRate = existing.matches > 0 ? (existing.completed / existing.matches) * 100 : 0;
      } else {
        byTeam.set(key, {
          id: key,
          name: teamName,
          sport: m.sportTypeName ? (sportTypeNames[m.sportTypeName.toLowerCase()] ?? m.sportTypeName) : tr('Спорт'),
          captain: m.creatorFullName,
          members: Math.max(1, m.currentPlayers),
          matches: 1,
          completed: isCompleted ? 1 : 0,
          points: pts,
          winRate: isCompleted ? 100 : 0,
        });
      }
    }

    const list = Array.from(byTeam.values()).filter(
      (t) => !debounced || t.name.toLowerCase().includes(debounced) || t.captain.toLowerCase().includes(debounced) || t.sport.toLowerCase().includes(debounced),
    );

    list.sort((a, b) =>
      tab === 'points'
        ? b.points - a.points || b.completed - a.completed || b.members - a.members
        : b.matches - a.matches || b.members - a.members,
    );

    return list;
  }, [data, sportKey, debounced, tab]);

  return (
    <Container className="pb-12">
      <PageHeader
        title={tr('Рейтинг команд')}
        eyebrow={tr('Командный зачёт · Лиги и матчи')}
        subtitle={tr('Рейтинг спортивных команд по проведённым матчам, очкам и активности в StadiumHub')}
      />

      <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <Tabs
          value={tab}
          onChange={setTab}
          items={[
            { value: 'points', label: tr('Общий зачёт') },
            { value: 'active', label: tr('По активности') },
          ]}
        />
        <Input
          className="sm:w-64"
          placeholder={tr('Поиск команды или капитана...')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </div>

      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : teams.length === 0 ? (
        <EmptyState
          title={tr('Рейтинг команд пока пуст')}
          description={tr('Создайте командную встречу или заявите команду в лигу — результаты появятся в таблице.')}
          icon={<Shield className="size-6" />}
          action={
            <ButtonLink to={slotPath(theme, '/meetings')} variant="primary">
              {tr('Открыть встречи')}
            </ButtonLink>
          }
        />
      ) : (
        <div className="space-y-6">
          {teams.length >= 3 && <TeamPodium teams={teams.slice(0, 3)} />}
          <Card>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="label border-b border-rule-soft bg-surface-2 text-muted">
                  <tr>
                    <th className="px-4 py-3">#</th>
                    <th className="px-4 py-3">{tr('Команда')}</th>
                    <th className="px-4 py-3">{tr('Вид спорта')}</th>
                    <th className="px-4 py-3">{tr('Состав')}</th>
                    <th className="px-4 py-3">{tr('Матчи')}</th>
                    <th className="px-4 py-3">{tr('Очки')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-rule-soft">
                  {teams.map((team, idx) => {
                    const pos = idx + 1;
                    return (
                      <tr key={team.id} className="hover:bg-surface-2">
                        <td className={cn('mono px-4 py-3', pos <= 3 ? 'text-accent-ink' : 'text-muted')}>{pos}</td>
                        <td className="px-4 py-3">
                          <div className="flex items-center gap-2.5">
                            <span className="grid size-8 shrink-0 place-items-center rounded-full bg-accent-soft text-accent-ink">
                              <Shield className="size-4" aria-hidden />
                            </span>
                            <div>
                              <p className="font-semibold text-ink">{team.name}</p>
                              <p className="text-xs text-muted">
                                {tr('Капитан')}: {team.captain}
                              </p>
                            </div>
                          </div>
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone="success">{team.sport}</Badge>
                        </td>
                        <td className="px-4 py-3 text-ink-2">
                          <span className="inline-flex items-center gap-1">
                            <Users className="size-3.5 text-muted" aria-hidden />
                            {team.members}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-ink-2">{team.matches}</td>
                        <td className="mono px-4 py-3 font-bold text-ink">{team.points}</td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </Card>
        </div>
      )}
    </Container>
  );
}

/** Пьедестал топ-3 команд: 2 · 1 · 3 */
function TeamPodium({ teams }: { teams: TeamStanding[] }) {
  const [first, second, third] = teams;
  if (!first || !second || !third) return null;
  const order = [
    { team: second, pos: 2 },
    { team: first, pos: 1 },
    { team: third, pos: 3 },
  ];
  return (
    <div className="grid grid-cols-3 items-end gap-3 sm:gap-6">
      {order.map(({ team, pos }) => {
        const top = pos === 1;
        return (
          <div
            key={team.id}
            className={cn('card flex flex-col items-center gap-2 px-3 text-center', top ? 'podium-first pb-8 pt-8' : 'pb-6 pt-6')}
          >
            <span className={cn('display leading-none', top ? 'text-[56px] text-hero-accent' : 'text-[40px] text-accent-ink')}>{pos}</span>
            <span className="grid size-12 place-items-center rounded-full bg-accent-soft text-accent-ink">
              <Shield className="size-6" aria-hidden />
            </span>
            <span className="line-clamp-1 font-extrabold">{team.name}</span>
            <span className="mono text-lg">{team.points} PTS</span>
            <Badge tone="success">{team.sport}</Badge>
          </div>
        );
      })}
    </div>
  );
}

/** Рейтинг киберспортсменов (ELO и таблица побед) — без изменений */
function EsportsRankings() {
  const [tab, setTab] = useState<'elo' | 'leaderboard'>('elo');
  const [params] = useSearchParams();
  const [game, setGame] = useState(() => params.get('game') ?? '');
  const debouncedGame = useDebounce(game, 300);

  const rankingsQuery = useQuery({
    queryKey: queryKeys.rankings(debouncedGame || undefined),
    queryFn: () => playersApi.rankings(debouncedGame || undefined, 50),
    enabled: tab === 'elo',
  });

  const leaderboardQuery = useQuery({
    queryKey: queryKeys.leaderboard(debouncedGame || undefined),
    queryFn: () => playersApi.leaderboard(debouncedGame || undefined, 50),
    enabled: tab === 'leaderboard',
  });

  return (
    <Container className="pb-12">
      <PageHeader
        title={tr('Рейтинг киберспортсменов')}
        eyebrow={tr('ELO · Bronze → Diamond')}
        subtitle={tr('ELO-рейтинг, ранги от Bronze до Diamond и таблица лидеров по играм')}
      />

      <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <Tabs
          value={tab}
          onChange={setTab}
          items={[
            { value: 'elo', label: tr('ELO-рейтинг') },
            { value: 'leaderboard', label: tr('Таблица побед') },
          ]}
        />
        <Input
          className="sm:w-64"
          placeholder={tr('Фильтр по игре (CS2, Dota 2...)')}
          value={game}
          onChange={(e) => setGame(e.target.value)}
        />
      </div>

      {tab === 'elo' ? (
        rankingsQuery.isLoading ? (
          <div className="flex justify-center py-12">
            <Spinner />
          </div>
        ) : rankingsQuery.error ? (
          <ErrorState error={rankingsQuery.error} onRetry={rankingsQuery.refetch} />
        ) : !rankingsQuery.data || rankingsQuery.data.length === 0 ? (
          <EmptyState title={tr('Рейтинг пока пуст')} icon={<Trophy className="size-6" />} />
        ) : (
          <div className="space-y-6">
            <Podium rows={rankingsQuery.data.slice(0, 3)} />
            <Card>
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="label border-b border-rule-soft bg-surface-2 text-muted">
                    <tr>
                      <th className="px-4 py-3">#</th>
                      <th className="px-4 py-3">{tr('Игрок')}</th>
                      <th className="px-4 py-3">{tr('Ранг')}</th>
                      <th className="px-4 py-3">ELO</th>
                      <th className="px-4 py-3">{tr('Матчи')}</th>
                      <th className="px-4 py-3">W / L</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-rule-soft">
                    {rankingsQuery.data.map((r) => (
                      <tr key={`${r.userId}-${r.gameName}`} className="hover:bg-surface-2">
                        <td className={cn('mono px-4 py-3', r.position <= 3 ? 'text-accent-ink' : 'text-muted')}>{r.position}</td>
                        <td className="px-4 py-3">
                          <Link to={`/players/${r.userId}`} className="flex items-center gap-2.5 font-medium text-ink-900 hover:text-accent-ink">
                            <Avatar name={r.fullName} url={r.avatarUrl} size="sm" />
                            {r.fullName}
                          </Link>
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone={RANK_TONES[r.rank] ?? 'neutral'}>{r.rank}</Badge>
                        </td>
                        <td className="mono px-4 py-3 text-ink">{Math.round(r.rating)}</td>
                        <td className="px-4 py-3 text-ink-600">{r.matchesPlayed}</td>
                        <td className="px-4 py-3 text-ink-600">
                          {r.wins} / {r.losses}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </Card>
          </div>
        )
      ) : leaderboardQuery.isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : leaderboardQuery.error ? (
        <ErrorState error={leaderboardQuery.error} onRetry={leaderboardQuery.refetch} />
      ) : !leaderboardQuery.data || leaderboardQuery.data.length === 0 ? (
        <EmptyState title={tr('Лидеров пока нет')} />
      ) : (
        <Card>
          <CardBody className="p-0">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="label border-b border-rule-soft bg-surface-2 text-muted">
                  <tr>
                    <th className="px-4 py-3">#</th>
                    <th className="px-4 py-3">{tr('Игрок')}</th>
                    <th className="px-4 py-3">{tr('Матчи')}</th>
                    <th className="px-4 py-3">{tr('Победы')}</th>
                    <th className="px-4 py-3">Win Rate</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-rule-soft">
                  {leaderboardQuery.data.map((entry) => (
                    <tr key={entry.userId} className="hover:bg-surface-2">
                      <td className={cn('mono px-4 py-3', entry.rank <= 3 ? 'text-accent-ink' : 'text-muted')}>{entry.rank}</td>
                      <td className="px-4 py-3">
                        <Link to={`/players/${entry.userId}`} className="flex items-center gap-2.5 font-medium text-ink-900 hover:text-accent-ink">
                          <Avatar name={entry.fullName} url={entry.avatarUrl} size="sm" />
                          {entry.fullName}
                        </Link>
                      </td>
                      <td className="px-4 py-3">{entry.matchesPlayed}</td>
                      <td className="px-4 py-3 font-medium text-brand-700">{entry.wins}</td>
                      <td className="px-4 py-3">{formatPercent(entry.winRate)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </CardBody>
        </Card>
      )}
    </Container>
  );
}

/** Пьедестал топ-3: 2 · 1 · 3 */
function Podium({ rows }: { rows: PlayerRatingDTOs[] }) {
  const [first, second, third] = rows;
  if (!first || !second || !third) return null;
  const order = [second, first, third];
  return (
    <div className="grid grid-cols-3 items-end gap-3 sm:gap-6">
      {order.map((r) => {
        const top = r.position === 1;
        return (
          <Link
            key={r.userId}
            to={`/players/${r.userId}`}
            className={cn('card lift flex flex-col items-center gap-2 px-3 text-center', top ? 'podium-first pb-8 pt-8' : 'pb-6 pt-6')}
          >
            <span className={cn('display leading-none', top ? 'text-[56px] text-hero-accent' : 'text-[40px] text-accent-ink')}>{r.position}</span>
            <Avatar name={r.fullName} url={r.avatarUrl} size={top ? 'lg' : 'md'} />
            <span className="line-clamp-1 font-extrabold">{r.fullName}</span>
            <span className="mono text-lg">{Math.round(r.rating)} ELO</span>
            <Badge tone={RANK_TONES[r.rank] ?? 'neutral'}>{r.rank}</Badge>
          </Link>
        );
      })}
    </div>
  );
}
