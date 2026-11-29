import { Link } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, Gamepad2, Plus, Power, Settings, Trash2 } from 'lucide-react';
import { stadiumsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { formatMoney } from '@/shared/lib/format';
import { venueCover } from '@/shared/lib/photos';
import { VenueMedia } from '@/features/shared/VenueMedia';
import {
  Badge,
  Button,
  ButtonLink,
  Card,
  CardBody,
  Container,
  EmptyState,
  ErrorState,
  PageHeader,
  Spinner,
  Stars,
  useConfirm,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function OwnerDashboardPage() {
  const queryClient = useQueryClient();
  const toast = useToast();
  const confirm = useConfirm();

  const { data: venues, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.myStadiums,
    queryFn: stadiumsApi.mine,
  });

  const toggleActive = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      isActive ? stadiumsApi.deactivate(id) : stadiumsApi.activate(id),
    onSuccess: () => {
      toast.success(tr('Статус объекта обновлён'));
      queryClient.invalidateQueries({ queryKey: queryKeys.myStadiums });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => stadiumsApi.remove(id),
    onSuccess: () => {
      toast.success(tr('Объект удалён'));
      queryClient.invalidateQueries({ queryKey: queryKeys.myStadiums });
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader
        title={tr('Панель владельца')}
        subtitle={tr('Управляйте своими стадионами, компьютерными клубами, бронированиями и доходами')}
        actions={
          <>
            <ButtonLink to="/owner/stadiums/new" icon={<Plus className="size-4" />}>
              {tr('Добавить стадион')}
            </ButtonLink>
            <ButtonLink to="/owner/clubs/new" variant="secondary" icon={<Gamepad2 className="size-4" />}>
              {tr('Добавить ПК-клуб')}
            </ButtonLink>
          </>
        }
      />

      {isLoading ? (
        <div className="flex justify-center py-16">
          <Spinner size="lg" />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !venues || venues.length === 0 ? (
        <EmptyState
          title={tr('У вас пока нет объектов')}
          description={tr('Добавьте свой первый стадион или компьютерный клуб, чтобы принимать онлайн-бронирования.')}
          icon={<Building2 className="size-6" />}
        />
      ) : (
        <div className="grid gap-5 md:grid-cols-2 lg:grid-cols-3">
          {venues.map((v) => {
            const isClub = v.venueType === 'computer_club';
            return (
              <Card key={v.id} className="lift group flex flex-col overflow-hidden">
                <VenueMedia cover={venueCover(v)} className="aspect-[16/9]">
                  <div className="absolute left-3 top-3 flex flex-wrap gap-1.5">
                    <Badge tone={isClub ? 'info' : 'success'}>{isClub ? tr('ПК-клуб') : tr('Стадион')}</Badge>
                    <Badge tone={v.isApproved ? 'success' : 'warning'}>{v.isApproved ? tr('Одобрен') : tr('На модерации')}</Badge>
                    {!v.isActive && <Badge tone="danger">{tr('Отключён')}</Badge>}
                  </div>
                </VenueMedia>
                <CardBody className="flex flex-1 flex-col gap-3">
                  <div>
                    <Link to={`/owner/venues/${v.id}`} className="text-base font-semibold text-ink-900 hover:text-accent-ink">
                      {v.name}
                    </Link>
                    <p className="truncate text-xs text-ink-500">
                      {v.city}, {v.address}
                    </p>
                  </div>
                  {v.moderationComment && (
                    <p className="rounded-lg bg-amber-50 p-2 text-xs text-amber-800">
                      {tr('Модерация:')}{' '}{v.moderationComment}
                    </p>
                  )}
                  <div className="flex items-center justify-between text-sm">
                    <Stars value={v.averageRating} />
                    <span className="font-semibold text-brand-700">{formatMoney(v.pricePerHour)}{tr('/ч')}</span>
                  </div>
                  <div className="mt-auto flex flex-wrap gap-2 border-t border-ink-100 pt-3">
                    <ButtonLink to={`/owner/venues/${v.id}`} size="sm" icon={<Settings className="size-3.5" />} className="flex-1">
                      {tr('Управлять')}
                    </ButtonLink>
                    <Button
                      size="sm"
                      variant="outline"
                      aria-label={v.isActive ? tr('Отключить') : tr('Включить')}
                      onClick={() => toggleActive.mutate({ id: v.id, isActive: v.isActive })}
                    >
                      <Power className="size-4" />
                    </Button>
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label={tr('Удалить объект')}
                      onClick={async () => {
                        const ok = await confirm({ title: tr('Удалить «{0}»?', v.name), danger: true, confirmText: tr('Удалить') });
                        if (ok) remove.mutate(v.id);
                      }}
                    >
                      <Trash2 className="size-4 text-red-600" />
                    </Button>
                  </div>
                </CardBody>
              </Card>
            );
          })}
        </div>
      )}
    </Container>
  );
}
