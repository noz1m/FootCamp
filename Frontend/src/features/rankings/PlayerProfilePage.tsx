import { useState } from 'react';
import { useParams } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Award, Clock, Crosshair, Gamepad2, Trophy } from 'lucide-react';
import { playersApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { formatDateTime, formatNumber, formatPercent } from '@/shared/lib/format';
import {
  Avatar,
  Badge,
  Card,
  CardBody,
  CardHeader,
  Container,
  EmptyState,
  ErrorState,
  PageLoader,
  Pagination,
  Stat,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function PlayerProfilePage() {
  const { userId = '' } = useParams();
  const [page, setPage] = useState(1);

  const statsQuery = useQuery({
    queryKey: queryKeys.player(userId),
    queryFn: () => playersApi.stats(userId),
    enabled: Boolean(userId),
  });

  const achievementsQuery = useQuery({
    queryKey: ['public', 'player-achievements', userId],
    queryFn: () => playersApi.achievements(userId),
    enabled: Boolean(userId),
  });

  const historyQuery = useQuery({
    queryKey: ['public', 'player-history', userId, page],
    queryFn: () => playersApi.history(userId, { pageNumber: page, pageSize: 10 }),
    enabled: Boolean(userId),
  });

  useDocumentTitle(statsQuery.data?.fullName ?? tr('Профиль игрока'));

  if (statsQuery.isLoading) return <PageLoader />;
  if (statsQuery.error || !statsQuery.data) {
    return (
      <Container className="py-12">
        <ErrorState error={statsQuery.error ?? new Error('Игрок не найден')} onRetry={statsQuery.refetch} />
      </Container>
    );
  }

  const stats = statsQuery.data;
  const achievements = achievementsQuery.data ?? [];

  return (
    <Container className="space-y-6 py-6 pb-16">
      <Card>
        <CardBody className="flex flex-col items-center gap-4 sm:flex-row">
          <Avatar name={stats.fullName} url={stats.avatarUrl} size="lg" />
          <div className="text-center sm:text-left">
            <div className="flex flex-wrap items-center justify-center gap-2 sm:justify-start">
              <h1 className="text-2xl font-bold text-ink-900">{stats.fullName}</h1>
              <Badge tone="success">{stats.rank}</Badge>
              <Badge tone="info">ELO {Math.round(stats.eloRating)}</Badge>
            </div>
            <p className="mt-1 text-sm text-ink-500">
              {tr('Турниров выиграно:')}{' '}{stats.tournamentsWon} {tr('• Встреч посещено:')}{' '}{stats.meetingsJoined}
            </p>
          </div>
        </CardBody>
      </Card>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label="Win Rate" value={formatPercent(stats.winRate)} hint={tr('{0} побед / {1} поражений', stats.wins, stats.losses)} icon={<Trophy className="size-4 text-amber-500" />} />
        <Stat label={tr('Средний KDA')} value={stats.averageKda !== null && stats.averageKda !== undefined ? formatNumber(stats.averageKda, 2) : '—'} hint={tr('Учтено матчей: {0}', stats.kdaMatches)} icon={<Crosshair className="size-4 text-accent-ink" />} />
        <Stat label={tr('Часы игры')} value={tr('{0} ч', formatNumber(stats.hoursPlayed, 1))} icon={<Clock className="size-4 text-sky-600" />} />
        <Stat label={tr('Сыграно матчей')} value={stats.matchesPlayed} icon={<Gamepad2 className="size-4 text-ink-500" />} />
      </div>

      {stats.favoriteGames.length > 0 && (
        <Card>
          <CardHeader title={tr('Любимые игры')} />
          <CardBody className="flex flex-wrap gap-2">
            {stats.favoriteGames.map((g) => (
              <Badge key={g.gameName} tone="info">
                {g.gameName} ({g.timesPlayed})
              </Badge>
            ))}
          </CardBody>
        </Card>
      )}

      {achievements.length > 0 && (
        <Card>
          <CardHeader title={tr('Достижения и бейджи')} />
          <CardBody className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {achievements.map((a) => {
              const pct = Math.min(100, Math.round((a.progress / Math.max(1, a.target)) * 100));
              return (
                <div
                  key={a.code}
                  className={`rounded-xl border p-3.5 ${a.isEarned ? 'border-brand-200 bg-brand-50/40' : 'border-ink-100 bg-white'}`}
                >
                  <div className="flex items-start justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <Award className={`size-5 ${a.isEarned ? 'text-accent-ink' : 'text-ink-400'}`} />
                      <p className="text-sm font-semibold text-ink-900">{a.title}</p>
                    </div>
                    {a.isEarned && <Badge tone="success">{tr('Получено')}</Badge>}
                  </div>
                  <p className="mt-1 text-xs text-ink-600">{a.description}</p>
                  <div className="mt-3 h-1.5 w-full overflow-hidden rounded-full bg-ink-100">
                    <div className="h-full rounded-full bg-brand-600" style={{ width: `${pct}%` }} />
                  </div>
                  <p className="mt-1 text-right text-[11px] text-ink-500">
                    {a.progress} / {a.target}
                  </p>
                </div>
              );
            })}
          </CardBody>
        </Card>
      )}

      <Card>
        <CardHeader title={tr('История турнирных матчей')} />
        <CardBody>
          {!historyQuery.data || historyQuery.data.items.length === 0 ? (
            <EmptyState title={tr('Матчей пока нет')} />
          ) : (
            <div className="space-y-4">
              <div className="divide-y divide-ink-100">
                {historyQuery.data.items.map((h) => (
                  <div key={h.tournamentMatchId} className="flex flex-wrap items-center justify-between gap-2 py-3 first:pt-0 last:pb-0">
                    <div>
                      <p className="text-sm font-medium text-ink-900">
                        {h.tournamentName} {h.gameName ? `(${h.gameName})` : ''} {tr('— Раунд')}{' '}{h.round}
                      </p>
                      <p className="text-xs text-ink-500">
                        {tr('Против')}{' '}{h.opponentFullName ?? tr('Соперник')} • {formatDateTime(h.playedAt)}
                      </p>
                    </div>
                    <div className="flex items-center gap-2">
                      <span className="text-sm font-bold text-ink-900">
                        {h.playerScore ?? 0} : {h.opponentScore ?? 0}
                      </span>
                      <Badge tone={h.result === 'win' ? 'success' : 'danger'}>{h.result === 'win' ? tr('Победа') : tr('Поражение')}</Badge>
                    </div>
                  </div>
                ))}
              </div>
              <Pagination page={page} totalPages={historyQuery.data.totalPages} onChange={setPage} />
            </div>
          )}
        </CardBody>
      </Card>
    </Container>
  );
}
