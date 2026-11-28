import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Trophy } from 'lucide-react';
import { playersApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { formatPercent } from '@/shared/lib/format';
import {
  Avatar,
  Badge,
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

const RANK_TONES: Record<string, 'neutral' | 'info' | 'warning' | 'success'> = {
  Bronze: 'neutral',
  Silver: 'neutral',
  Gold: 'warning',
  Platinum: 'info',
  Diamond: 'success',
};

export function RankingsPage() {
  const [tab, setTab] = useState<'elo' | 'leaderboard'>('elo');
  const [game, setGame] = useState('');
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
        title="Рейтинг киберспортсменов"
        subtitle="ELO-рейтинг, ранги от Bronze до Diamond и таблица лидеров по играм"
      />

      <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <Tabs
          value={tab}
          onChange={setTab}
          items={[
            { value: 'elo', label: 'ELO-рейтинг' },
            { value: 'leaderboard', label: 'Таблица побед' },
          ]}
        />
        <Input
          className="sm:w-64"
          placeholder="Фильтр по игре (CS2, Dota 2...)"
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
          <EmptyState title="Рейтинг пока пуст" icon={<Trophy className="size-6" />} />
        ) : (
          <Card>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">#</th>
                    <th className="px-4 py-3">Игрок</th>
                    <th className="px-4 py-3">Ранг</th>
                    <th className="px-4 py-3">ELO</th>
                    <th className="px-4 py-3">Матчи</th>
                    <th className="px-4 py-3">W / L</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {rankingsQuery.data.map((r) => (
                    <tr key={`${r.userId}-${r.gameName}`} className="hover:bg-ink-50/50">
                      <td className="px-4 py-3 font-bold text-ink-700">{r.position}</td>
                      <td className="px-4 py-3">
                        <Link to={`/players/${r.userId}`} className="flex items-center gap-2.5 font-medium text-ink-900 hover:text-brand-600">
                          <Avatar name={r.fullName} url={r.avatarUrl} size="sm" />
                          {r.fullName}
                        </Link>
                      </td>
                      <td className="px-4 py-3">
                        <Badge tone={RANK_TONES[r.rank] ?? 'neutral'}>{r.rank}</Badge>
                      </td>
                      <td className="px-4 py-3 font-semibold text-brand-700">{Math.round(r.rating)}</td>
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
        )
      ) : leaderboardQuery.isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : leaderboardQuery.error ? (
        <ErrorState error={leaderboardQuery.error} onRetry={leaderboardQuery.refetch} />
      ) : !leaderboardQuery.data || leaderboardQuery.data.length === 0 ? (
        <EmptyState title="Лидеров пока нет" />
      ) : (
        <Card>
          <CardBody className="p-0">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">#</th>
                    <th className="px-4 py-3">Игрок</th>
                    <th className="px-4 py-3">Матчи</th>
                    <th className="px-4 py-3">Победы</th>
                    <th className="px-4 py-3">Win Rate</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {leaderboardQuery.data.map((entry) => (
                    <tr key={entry.userId} className="hover:bg-ink-50/50">
                      <td className="px-4 py-3 font-bold text-ink-700">{entry.rank}</td>
                      <td className="px-4 py-3">
                        <Link to={`/players/${entry.userId}`} className="flex items-center gap-2.5 font-medium text-ink-900 hover:text-brand-600">
                          <Avatar name={entry.fullName} url={entry.avatarUrl} size="sm" />
                          {entry.fullName}
                        </Link>
                      </td>
                      <td className="px-4 py-3">{entry.matchesPlayed}</td>
                      <td className="px-4 py-3 text-brand-700 font-medium">{entry.wins}</td>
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
