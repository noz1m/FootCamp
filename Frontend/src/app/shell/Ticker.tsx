import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { cybersportApi, meetingsApi, type MatchFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { formatTime } from '@/shared/lib/format';
import { labelOf, meetingStatus } from '@/shared/lib/labels';
import { GAME_NAME, universeOf } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';

function todayRange() {
  const start = new Date();
  start.setHours(0, 0, 0, 0);
  const end = new Date(start);
  end.setDate(end.getDate() + 1);
  return { from: start.toISOString(), to: end.toISOString() };
}

// 3.12 Ticker — «Сегодня в городе» / «Идёт сейчас»: встречи на сегодня, горизонтальный скролл
export function Ticker() {
  const theme = useRouteTheme();
  const universe = universeOf(theme);
  const { t } = useI18n();
  const { from, to } = todayRange();

  const filter: MatchFilter = {
    pageNumber: 1,
    pageSize: 12,
    isPublic: true,
    excludeCancelled: true,
    from,
    to,
    venueType: universe === 'esports' ? 'computer_club' : 'stadium',
    game: GAME_NAME[theme],
  };

  const { data } = useQuery({
    queryKey: [...queryKeys.publicMeetings(filter), 'ticker'],
    queryFn: () => (universe === 'esports' ? cybersportApi.publicMeetings(filter) : meetingsApi.list(filter)),
    staleTime: 60_000,
    refetchInterval: 60_000,
    refetchIntervalInBackground: false,
  });
  const items = data?.items ?? [];

  return (
    <div className="ticker" role="region" aria-label={t('ticker.label')}>
      <div className="sh-container ticker-inner">
        <span className="label ticker-label shrink-0">{t(universe === 'sport' ? 'ticker.sport' : 'ticker.esports')}</span>
        {items.length === 0 ? (
          <span className="opacity-80">{t('ticker.empty')}</span>
        ) : (
          items.map((m) => {
            const live = m.status === 'in_progress';
            const status = labelOf(meetingStatus, m.status);
            return (
              <Link key={m.id} to={`/meetings/${m.id}`} className="inline-flex shrink-0 items-center gap-2.5 hover:underline">
                <span className="font-semibold">{m.title || m.gameName || m.stadiumName}</span>
                <span className="mono">{formatTime(m.matchTime)}</span>
                <span className="opacity-80">{m.stadiumName}</span>
                {live ? <span className="live">LIVE</span> : <span className="label opacity-70">{status.text}</span>}
                <span className="mono opacity-70">
                  {m.currentPlayers}/{m.maxPlayers}
                </span>
              </Link>
            );
          })
        )}
      </div>
    </div>
  );
}
