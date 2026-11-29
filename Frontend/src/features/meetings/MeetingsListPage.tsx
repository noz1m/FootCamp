import { Link, useLocation, useNavigate } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Gamepad2, MapPin, Users } from 'lucide-react';
import { cybersportApi, meetingsApi, type MatchFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatDay, formatMoney, formatMonthShort, formatTime } from '@/shared/lib/format';
import { photoKindOf, placeholderPhoto, themePhoto } from '@/shared/lib/photos';
import { universeOf } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';
import { VenueMedia } from '@/features/shared/VenueMedia';
import { labelOf, meetingStatus, skillLevels, tournamentFormats } from '@/shared/lib/labels';
import {
  Badge,
  Button,
  ButtonLink,
  Card,
  CardBody,
  Container,
  EmptyState,
  ErrorState,
  Input,
  PageHeader,
  Pagination,
  Select,
  Spinner,
  StatusBadge,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';
import { cn } from '@/shared/lib/cn';

const DEFAULTS = {
  venueType: '',
  game: '',
  tournamentFormat: '',
  skillLevel: '',
  page: '1',
};

export function MeetingsListPage() {
  const [url, setUrl] = useUrlState(DEFAULTS);
  const { status } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();

  const theme = useRouteTheme();
  const { pathname } = useLocation();
  const universe = universeOf(theme);
  // раздел вселенной задаёт тип площадок по умолчанию: «Встречи» — стадионы, «Лобби/Турниры» — клубы
  const venueType = url.venueType || (universe === 'sport' ? 'stadium' : 'computer_club');
  const isTournaments = pathname.endsWith('/tournaments') || pathname.endsWith('/leagues');

  const filter: MatchFilter = {
    pageNumber: Number(url.page) || 1,
    pageSize: 12,
    isPublic: true,
    excludeCancelled: true,
    venueType,
    game: url.game.trim() || undefined,
    tournamentFormat: url.tournamentFormat || undefined,
    skillLevel: url.skillLevel || undefined,
  };

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.publicMeetings(filter),
    queryFn: () =>
      venueType === 'computer_club' ? cybersportApi.publicMeetings(filter) : meetingsApi.list(filter),
  });

  const joinMutation = useMutation({
    mutationFn: ({ id, isCybersport }: { id: string; isCybersport: boolean }) =>
      isCybersport ? cybersportApi.join(id) : meetingsApi.requestToJoin(id),
    onSuccess: (_data, vars) => {
      toast.success(tr('Вы присоединились к встрече!'));
      queryClient.invalidateQueries({ queryKey: ['public', 'meetings'] });
      navigate(`/meetings/${vars.id}`);
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader
        title={
          universe === 'sport'
            ? isTournaments
              ? tr('Лиги и турниры')
              : tr('Открытые встречи')
            : isTournaments
              ? tr('Турниры')
              : tr('Лобби')
        }
        eyebrow={data ? tr('{0} открытых игр', data.totalRecords) : undefined}
        subtitle={
          universe === 'sport'
            ? tr('Присоединяйтесь к матчам на стадионах: найдите команду, займите место и оплатите взнос онлайн')
            : tr('Займите слот в лобби 5×5, соберите команду и поднимайте ELO в турнирах клубов')
        }
      />

      <Card className="mb-6">
        <CardBody className={cn('grid gap-3 sm:grid-cols-2', venueType === 'computer_club' ? 'lg:grid-cols-4' : 'lg:grid-cols-3')}>
          <Select aria-label={tr('Тип площадки')} value={venueType} onChange={(e) => setUrl({ venueType: e.target.value })}>
            <option value="stadium">{tr('Спортивные площадки')}</option>
            <option value="computer_club">{tr('Компьютерные клубы')}</option>
          </Select>
          {venueType === 'computer_club' && (
            <Input placeholder={tr('Игра (CS2, Dota 2...)')} value={url.game} onChange={(e) => setUrl({ game: e.target.value })} />
          )}
          <Select aria-label={tr('Формат')} value={url.tournamentFormat} onChange={(e) => setUrl({ tournamentFormat: e.target.value })}>
            <option value="">{tr('Любой формат')}</option>
            {Object.entries(tournamentFormats).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </Select>
          <Select aria-label={tr('Уровень')} value={url.skillLevel} onChange={(e) => setUrl({ skillLevel: e.target.value })}>
            <option value="">{tr('Любой уровень')}</option>
            {Object.entries(skillLevels).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </Select>
        </CardBody>
      </Card>

      {isLoading ? (
        <div className="flex justify-center py-16">
          <Spinner size="lg" />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          title={tr('Открытых встреч пока нет')}
          description={tr('Создайте встречу на основе своего бронирования в разделе «Мои бронирования».')}
          image={themePhoto(theme)}
          action={<ButtonLink to="/me/bookings" variant="secondary">{tr('Мои бронирования')}</ButtonLink>}
        />
      ) : (
        <div className="space-y-6">
          <div className="stagger grid gap-6 md:grid-cols-2 lg:grid-cols-3">
            {data.items.map((m) => {
              const isCybersport = Boolean(m.gameId || m.gameName || m.tournamentFormat);
              const fill = m.maxPlayers > 0 ? Math.min(1, m.currentPlayers / m.maxPlayers) : 0;
              const kind = photoKindOf({ gameName: m.gameName, sportTypeName: m.sportTypeName, venueType: isCybersport ? 'computer_club' : 'stadium' });
              return (
                <Card key={m.id} className="lift group flex flex-col overflow-hidden">
                  <Link to={`/meetings/${m.id}`} className="block" tabIndex={-1} aria-hidden>
                    <VenueMedia cover={{ src: placeholderPhoto(kind, m.stadiumId), sample: false }} className="h-36">
                      <div className="date-block absolute left-3 top-3">
                        <span className="d">{formatDay(m.matchTime)}</span>
                        <span className="m">{formatMonthShort(m.matchTime)}</span>
                      </div>
                      <span className="photo-chip mono absolute bottom-3 left-3">{formatTime(m.matchTime)}</span>
                      <div className="absolute right-3 top-3">
                        <StatusBadge label={labelOf(meetingStatus, m.status)} />
                      </div>
                    </VenueMedia>
                  </Link>
                  <CardBody className="flex flex-1 flex-col gap-3">
                    {(m.gameName || m.tournamentFormat || m.skillLevel) && (
                      <div className="flex flex-wrap items-center gap-1.5">
                        {m.gameName && (
                          <Badge tone="info">
                            <Gamepad2 className="mr-1 size-3" />
                            {m.gameName}
                          </Badge>
                        )}
                        {m.tournamentFormat && <Badge tone="neutral">{tournamentFormats[m.tournamentFormat] ?? m.tournamentFormat}</Badge>}
                        {m.skillLevel && <Badge tone="warning">{skillLevels[m.skillLevel] ?? m.skillLevel}</Badge>}
                      </div>
                    )}

                    <Link to={`/meetings/${m.id}`} className="text-lg font-extrabold leading-tight text-ink hover:text-accent-ink">
                      {m.title || tr('Игра в {0}', m.stadiumName)}
                    </Link>
                    <p className="flex items-center gap-1.5 text-sm text-muted">
                      <MapPin className="size-4 shrink-0" aria-hidden />
                      <span className="truncate">{m.stadiumName}</span>
                    </p>
                    {m.description && <p className="line-clamp-2 text-sm text-ink-2">{m.description}</p>}

                    <div className="space-y-1.5">
                      <div className="flex items-center justify-between text-sm">
                        <span className="inline-flex items-center gap-1.5 text-muted">
                          <Users className="size-4" aria-hidden />
                          {tr('Игроков:')}
                        </span>
                        <span className="mono text-ink">
                          {m.currentPlayers}/{m.maxPlayers}
                        </span>
                      </div>
                      <div className="meter" aria-hidden>
                        <span style={{ width: `${Math.round(fill * 100)}%` }} />
                      </div>
                    </div>

                    <div className="mt-auto flex items-center justify-between gap-2 border-t border-rule-soft pt-3">
                      <span className="mono text-sm text-ink">{m.pricePerPlayer > 0 ? formatMoney(m.pricePerPlayer) : tr('Бесплатно')}</span>
                      {m.status === 'open' ? (
                        <Button
                          size="sm"
                          loading={joinMutation.isPending}
                          onClick={() => {
                            if (status !== 'authenticated') {
                              navigate(`/login?returnUrl=${encodeURIComponent(`/meetings/${m.id}`)}`);
                              return;
                            }
                            joinMutation.mutate({ id: m.id, isCybersport });
                          }}
                        >
                          {tr('Присоединиться')}
                        </Button>
                      ) : (
                        <Link to={`/meetings/${m.id}`} className="link-accent inline-flex min-h-11 items-center text-sm">
                          {tr('Подробнее')}
                        </Link>
                      )}
                    </div>
                  </CardBody>
                </Card>
              );
            })}
          </div>
          <Pagination
            page={Number(url.page) || 1}
            totalPages={data.totalPages}
            onChange={(p) => setUrl({ page: String(p) }, { resetPage: false })}
          />
        </div>
      )}
    </Container>
  );
}
