import { Link, useNavigate } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calendar, Gamepad2, MapPin, Users } from 'lucide-react';
import { cybersportApi, meetingsApi, type MatchFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatDateTime, formatMoney } from '@/shared/lib/format';
import { labelOf, meetingStatus, skillLevels, tournamentFormats } from '@/shared/lib/labels';
import {
  Badge,
  Button,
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

  const filter: MatchFilter = {
    pageNumber: Number(url.page) || 1,
    pageSize: 12,
    isPublic: true,
    excludeCancelled: true,
    venueType: url.venueType || undefined,
    game: url.game.trim() || undefined,
    tournamentFormat: url.tournamentFormat || undefined,
    skillLevel: url.skillLevel || undefined,
  };

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.publicMeetings(filter),
    queryFn: () =>
      url.venueType === 'computer_club' ? cybersportApi.publicMeetings(filter) : meetingsApi.list(filter),
  });

  const joinMutation = useMutation({
    mutationFn: ({ id, isCybersport }: { id: string; isCybersport: boolean }) =>
      isCybersport ? cybersportApi.join(id) : meetingsApi.requestToJoin(id),
    onSuccess: (_data, vars) => {
      toast.success('Вы присоединились к встрече!');
      queryClient.invalidateQueries({ queryKey: ['public', 'meetings'] });
      navigate(`/meetings/${vars.id}`);
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader
        title="Открытые встречи и игры"
        subtitle="Присоединяйтесь к матчам на стадионах и киберспортивным играм в клубах"
      />

      <Card className="mb-6">
        <CardBody className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <Select aria-label="Тип площадки" value={url.venueType} onChange={(e) => setUrl({ venueType: e.target.value })}>
            <option value="">Все площадки</option>
            <option value="stadium">Спортивные площадки</option>
            <option value="computer_club">Компьютерные клубы</option>
          </Select>
          <Input placeholder="Игра (CS2, Dota 2...)" value={url.game} onChange={(e) => setUrl({ game: e.target.value })} />
          <Select aria-label="Формат" value={url.tournamentFormat} onChange={(e) => setUrl({ tournamentFormat: e.target.value })}>
            <option value="">Любой формат</option>
            {Object.entries(tournamentFormats).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </Select>
          <Select aria-label="Уровень" value={url.skillLevel} onChange={(e) => setUrl({ skillLevel: e.target.value })}>
            <option value="">Любой уровень</option>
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
        <EmptyState title="Открытых встреч пока нет" description="Создайте встречу на основе своего бронирования в разделе «Мои бронирования»." />
      ) : (
        <div className="space-y-6">
          <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            {data.items.map((m) => {
              const isCybersport = Boolean(m.gameId || m.gameName || m.tournamentFormat);
              return (
                <Card key={m.id} className="flex flex-col">
                  <CardBody className="flex flex-1 flex-col gap-3">
                    <div className="flex flex-wrap items-center gap-1.5">
                      <StatusBadge label={labelOf(meetingStatus, m.status)} />
                      {m.gameName && (
                        <Badge tone="info">
                          <Gamepad2 className="mr-1 size-3" />
                          {m.gameName}
                        </Badge>
                      )}
                      {m.tournamentFormat && <Badge tone="neutral">{tournamentFormats[m.tournamentFormat] ?? m.tournamentFormat}</Badge>}
                      {m.skillLevel && <Badge tone="warning">{skillLevels[m.skillLevel] ?? m.skillLevel}</Badge>}
                    </div>

                    <Link to={`/meetings/${m.id}`} className="text-base font-semibold text-ink-900 hover:text-brand-600">
                      {m.title || `Игра в ${m.stadiumName}`}
                    </Link>

                    {m.description && <p className="line-clamp-2 text-sm text-ink-600">{m.description}</p>}

                    <div className="space-y-1 text-xs text-ink-500">
                      <p className="flex items-center gap-1.5">
                        <MapPin className="size-3.5" />
                        {m.stadiumName}
                      </p>
                      <p className="flex items-center gap-1.5">
                        <Calendar className="size-3.5" />
                        {formatDateTime(m.matchTime)}
                      </p>
                      <p className="flex items-center gap-1.5">
                        <Users className="size-3.5" />
                        Игроков: {m.currentPlayers} / {m.maxPlayers}
                        {m.pricePerPlayer > 0 && ` • Взнос: ${formatMoney(m.pricePerPlayer)}`}
                      </p>
                    </div>

                    <div className="mt-auto flex items-center justify-between gap-2 border-t border-ink-100 pt-3">
                      <Link to={`/meetings/${m.id}`} className="text-sm font-medium text-brand-600 hover:underline">
                        Подробнее
                      </Link>
                      {m.status === 'open' && (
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
                          Присоединиться
                        </Button>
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
