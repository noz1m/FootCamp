import { useState } from 'react';
import { Link } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, CheckCheck, HeartOff, Trash2, X } from 'lucide-react';
import { favoritesApi, meetingsApi, notificationsApi, paymentsApi, reportsApi, reviewsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { formatDateTime, formatMoney, formatRelative } from '@/shared/lib/format';
import {
  labelOf,
  meetingStatus,
  notificationTypes,
  paymentStatus,
  reportReasons,
  reportStatus,
  requestStatus,
} from '@/shared/lib/labels';
import { safeMediaUrl } from '@/shared/lib/url';
import {
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  Checkbox,
  Container,
  EmptyState,
  ErrorState,
  PageHeader,
  Pagination,
  Spinner,
  Stars,
  StatusBadge,
  Tabs,
  useConfirm,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function MyPaymentsPage() {
  const [page, setPage] = useState(1);
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.myPayments(page),
    queryFn: () => paymentsApi.mine({ pageNumber: page, pageSize: 15 }),
  });

  return (
    <Container className="pb-12">
      <PageHeader title={tr('История платежей')} subtitle={tr('Все операции оплаты и возвраты')} />
      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState title={tr('Платежей пока нет')} />
      ) : (
        <Card>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                <tr>
                  <th className="px-4 py-3">{tr('Дата')}</th>
                  <th className="px-4 py-3">{tr('Сумма')}</th>
                  <th className="px-4 py-3">{tr('Способ')}</th>
                  <th className="px-4 py-3">{tr('Статус')}</th>
                  <th className="px-4 py-3">{tr('Транзакция')}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-ink-100">
                {data.items.map((p) => (
                  <tr key={p.id} className="hover:bg-ink-50/50">
                    <td className="px-4 py-3 text-ink-700">{formatDateTime(p.createdAt)}</td>
                    <td className="px-4 py-3 font-medium text-ink-900">
                      {formatMoney(p.amount)}
                      {p.refundedAmount ? <span className="block text-xs text-sky-700">{tr('Возврат:')}{' '}{formatMoney(p.refundedAmount)}</span> : null}
                    </td>
                    <td className="px-4 py-3 text-ink-600">{p.paymentMethod}</td>
                    <td className="px-4 py-3">
                      <StatusBadge label={labelOf(paymentStatus, p.status)} />
                    </td>
                    <td className="px-4 py-3 font-mono text-xs text-ink-500">{p.transactionId ?? '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <CardBody className="border-t border-ink-100">
            <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
          </CardBody>
        </Card>
      )}
    </Container>
  );
}

export function MyFavoritesPage() {
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.favorites(page),
    queryFn: () => favoritesApi.mine({ pageNumber: page, pageSize: 12 }),
  });

  const remove = useMutation({
    mutationFn: (stadiumId: string) => favoritesApi.remove(stadiumId),
    onSuccess: () => {
      toast.success(tr('Удалено из избранного'));
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.favoriteIds });
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader title={tr('Избранное')} subtitle={tr('Сохранённые спортивные площадки и компьютерные клубы')} />
      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState title={tr('В избранном пусто')} description={tr('Нажмите на сердечко на странице площадки, чтобы сохранить её.')} />
      ) : (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((fav) => {
              const href = fav.venueType === 'computer_club' ? `/clubs/${fav.stadiumId}` : `/stadiums/${fav.stadiumId}`;
              const img = safeMediaUrl(fav.photoUrl);
              return (
                <Card key={fav.stadiumId} className="overflow-hidden">
                  <Link to={href} className="block aspect-[16/10] bg-ink-100">
                    {img && <img src={img} alt={fav.stadiumName} className="h-full w-full object-cover" loading="lazy" />}
                  </Link>
                  <CardBody className="space-y-2">
                    <div className="flex items-start justify-between gap-2">
                      <Link to={href} className="font-semibold text-ink-900 hover:text-accent-ink">
                        {fav.stadiumName}
                      </Link>
                      <Button
                        variant="ghost"
                        size="sm"
                        aria-label={tr('Удалить из избранного')}
                        onClick={() => remove.mutate(fav.stadiumId)}
                      >
                        <HeartOff className="size-4 text-ink-500" />
                      </Button>
                    </div>
                    <p className="truncate text-sm text-ink-500">{fav.address}</p>
                    <p className="text-sm font-semibold text-brand-700">{formatMoney(fav.pricePerHour)}{tr('/ч')}</p>
                  </CardBody>
                </Card>
              );
            })}
          </div>
          <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
        </div>
      )}
    </Container>
  );
}

export function MyMeetingsPage() {
  const [tab, setTab] = useState<'meetings' | 'requests'>('meetings');
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();

  const meetingsQuery = useQuery({
    queryKey: queryKeys.myMeetings(page),
    queryFn: () => meetingsApi.mine({ pageNumber: page, pageSize: 12 }),
    enabled: tab === 'meetings',
  });

  const requestsQuery = useQuery({
    queryKey: queryKeys.myRequests(page),
    queryFn: () => meetingsApi.myRequests({ pageNumber: page, pageSize: 12 }),
    enabled: tab === 'requests',
  });

  const accept = useMutation({
    mutationFn: (id: string) => meetingsApi.acceptInvitation(id),
    onSuccess: () => {
      toast.success(tr('Приглашение принято'));
      queryClient.invalidateQueries({ queryKey: ['my-requests'] });
      queryClient.invalidateQueries({ queryKey: ['my-meetings'] });
    },
  });

  const decline = useMutation({
    mutationFn: (id: string) => meetingsApi.declineInvitation(id),
    onSuccess: () => {
      toast.info(tr('Приглашение отклонено'));
      queryClient.invalidateQueries({ queryKey: ['my-requests'] });
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader title={tr('Мои встречи')} subtitle={tr('Игры, в которых вы участвуете, и входящие приглашения')} />
      <Tabs
        value={tab}
        onChange={(v) => {
          setTab(v);
          setPage(1);
        }}
        items={[
          { value: 'meetings', label: tr('Мои встречи') },
          { value: 'requests', label: tr('Приглашения и заявки') },
        ]}
        className="mb-6"
      />

      {tab === 'meetings' ? (
        meetingsQuery.isLoading ? (
          <div className="flex justify-center py-12">
            <Spinner />
          </div>
        ) : meetingsQuery.error ? (
          <ErrorState error={meetingsQuery.error} onRetry={meetingsQuery.refetch} />
        ) : !meetingsQuery.data || meetingsQuery.data.items.length === 0 ? (
          <EmptyState title={tr('Вы пока не участвуете во встречах')} description={tr('Присоединитесь к открытой игре или создайте встречу из бронирования.')} />
        ) : (
          <div className="space-y-3">
            {meetingsQuery.data.items.map((m) => (
              <Card key={m.id}>
                <CardBody className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <Link to={`/meetings/${m.id}`} className="font-semibold text-ink-900 hover:text-accent-ink">
                        {m.title || m.stadiumName}
                      </Link>
                      <StatusBadge label={labelOf(meetingStatus, m.status)} />
                      {m.gameName && <Badge tone="info">{m.gameName}</Badge>}
                    </div>
                    <p className="mt-1 text-sm text-ink-500">
                      {m.stadiumName} • {formatDateTime(m.matchTime)} {tr('• Игроки:')}{' '}{m.currentPlayers}/{m.maxPlayers}
                    </p>
                  </div>
                  <Link to={`/meetings/${m.id}`} className="text-sm font-medium text-accent-ink hover:underline">
                    {tr('Открыть →')}
                  </Link>
                </CardBody>
              </Card>
            ))}
            <Pagination page={page} totalPages={meetingsQuery.data.totalPages} onChange={setPage} />
          </div>
        )
      ) : requestsQuery.isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : requestsQuery.error ? (
        <ErrorState error={requestsQuery.error} onRetry={requestsQuery.refetch} />
      ) : !requestsQuery.data || requestsQuery.data.items.length === 0 ? (
        <EmptyState title={tr('Приглашений и заявок нет')} />
      ) : (
        <div className="space-y-3">
          {requestsQuery.data.items.map((r) => (
            <Card key={r.id}>
              <CardBody className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <Link to={`/meetings/${r.matchId}`} className="font-semibold text-ink-900 hover:text-accent-ink">
                      {r.matchTitle || tr('Встреча')}
                    </Link>
                    <Badge tone="neutral">{r.type === 'invitation' ? tr('Приглашение') : tr('Заявка')}</Badge>
                    <StatusBadge label={labelOf(requestStatus, r.status)} />
                  </div>
                  <p className="mt-1 text-sm text-ink-500">{formatDateTime(r.matchTime)}</p>
                </div>
                {r.type === 'invitation' && r.status === 'invited' && (
                  <div className="flex gap-2">
                    <Button size="sm" icon={<Check className="size-4" />} loading={accept.isPending} onClick={() => accept.mutate(r.id)}>
                      {tr('Принять')}
                    </Button>
                    <Button size="sm" variant="outline" icon={<X className="size-4" />} loading={decline.isPending} onClick={() => decline.mutate(r.id)}>
                      {tr('Отклонить')}
                    </Button>
                  </div>
                )}
              </CardBody>
            </Card>
          ))}
          <Pagination page={page} totalPages={requestsQuery.data.totalPages} onChange={setPage} />
        </div>
      )}
    </Container>
  );
}

export function MyReviewsPage() {
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();
  const confirm = useConfirm();

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.myReviews(page),
    queryFn: () => reviewsApi.mine({ pageNumber: page, pageSize: 10 }),
  });

  const remove = useMutation({
    mutationFn: (id: string) => reviewsApi.remove(id),
    onSuccess: () => {
      toast.success(tr('Отзыв удалён'));
      queryClient.invalidateQueries({ queryKey: ['my-reviews'] });
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader title={tr('Мои отзывы')} />
      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState title={tr('Вы ещё не оставляли отзывов')} />
      ) : (
        <div className="space-y-4">
          {data.items.map((r) => (
            <Card key={r.id}>
              <CardBody className="space-y-2">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <Link to={`/stadiums/${r.stadiumId}`} className="font-semibold text-ink-900 hover:text-accent-ink">
                      {r.stadiumName}
                    </Link>
                    <div className="mt-1 flex items-center gap-2">
                      <Stars value={r.rating} />
                      <span className="text-xs text-ink-500">{formatDateTime(r.createdAt)}</span>
                    </div>
                  </div>
                  <Button
                    variant="ghost"
                    size="sm"
                    aria-label={tr('Удалить отзыв')}
                    onClick={async () => {
                      const ok = await confirm({ title: tr('Удалить отзыв?'), danger: true, confirmText: tr('Удалить') });
                      if (ok) remove.mutate(r.id);
                    }}
                  >
                    <Trash2 className="size-4 text-red-600" />
                  </Button>
                </div>
                {r.comment && <p className="text-sm text-ink-700">{r.comment}</p>}
                {r.ownerResponse && (
                  <div className="rounded-lg bg-brand-50/60 p-3 text-sm text-ink-700">
                    <span className="font-medium text-brand-800">{tr('Ответ владельца:')}{' '}</span>
                    {r.ownerResponse}
                  </div>
                )}
              </CardBody>
            </Card>
          ))}
          <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
        </div>
      )}
    </Container>
  );
}

export function NotificationsPage() {
  const [tab, setTab] = useState<'list' | 'settings'>('list');
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();

  const listQuery = useQuery({
    queryKey: queryKeys.notifications(page, unreadOnly),
    queryFn: () => notificationsApi.mine({ pageNumber: page, pageSize: 15, isRead: unreadOnly ? false : undefined }),
    enabled: tab === 'list',
  });

  const settingsQuery = useQuery({
    queryKey: queryKeys.notificationSettings,
    queryFn: notificationsApi.settings,
    enabled: tab === 'settings',
  });

  const markRead = useMutation({
    mutationFn: (id: string) => notificationsApi.markRead(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.unreadCount });
    },
  });

  const markAllRead = useMutation({
    mutationFn: notificationsApi.markAllRead,
    onSuccess: () => {
      toast.success(tr('Все уведомления отмечены прочитанными'));
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.unreadCount });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => notificationsApi.remove(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.unreadCount });
    },
  });

  const updateSetting = useMutation({
    mutationFn: notificationsApi.updateSetting,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.notificationSettings });
      toast.success(tr('Настройка сохранена'));
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader
        title={tr('Уведомления')}
        actions={
          tab === 'list' && (
            <Button variant="outline" size="sm" icon={<CheckCheck className="size-4" />} loading={markAllRead.isPending} onClick={() => markAllRead.mutate()}>
              {tr('Прочитать все')}
            </Button>
          )
        }
      />

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { value: 'list', label: tr('Лента уведомлений') },
          { value: 'settings', label: tr('Настройки каналов') },
        ]}
        className="mb-6"
      />

      {tab === 'list' ? (
        <div className="space-y-4">
          <Checkbox
            label={tr('Только непрочитанные')}
            checked={unreadOnly}
            onChange={(e) => {
              setUnreadOnly(e.target.checked);
              setPage(1);
            }}
          />
          {listQuery.isLoading ? (
            <div className="flex justify-center py-12">
              <Spinner />
            </div>
          ) : listQuery.error ? (
            <ErrorState error={listQuery.error} onRetry={listQuery.refetch} />
          ) : !listQuery.data || listQuery.data.items.length === 0 ? (
            <EmptyState title={tr('Уведомлений нет')} />
          ) : (
            <div className="space-y-2">
              {listQuery.data.items.map((n) => (
                <Card key={n.id} className={!n.isRead ? 'border-brand-200 bg-brand-50/30' : undefined}>
                  <CardBody className="flex items-start justify-between gap-4 py-4">
                    <div className="space-y-1">
                      <div className="flex items-center gap-2">
                        <p className="text-sm font-semibold text-ink-900">{n.title}</p>
                        {!n.isRead && <Badge tone="success">{tr('Новое')}</Badge>}
                      </div>
                      <p className="text-sm text-ink-700">{n.message}</p>
                      <p className="text-xs text-ink-500">{formatRelative(n.createdAt)}</p>
                    </div>
                    <div className="flex shrink-0 gap-1">
                      {!n.isRead && (
                        <Button variant="ghost" size="sm" aria-label={tr('Отметить прочитанным')} onClick={() => markRead.mutate(n.id)}>
                          <Check className="size-4" />
                        </Button>
                      )}
                      <Button variant="ghost" size="sm" aria-label={tr('Удалить уведомление')} onClick={() => remove.mutate(n.id)}>
                        <Trash2 className="size-4 text-ink-500" />
                      </Button>
                    </div>
                  </CardBody>
                </Card>
              ))}
              <Pagination page={page} totalPages={listQuery.data.totalPages} onChange={setPage} />
            </div>
          )}
        </div>
      ) : settingsQuery.isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : settingsQuery.error ? (
        <ErrorState error={settingsQuery.error} onRetry={settingsQuery.refetch} />
      ) : (
        <Card>
          <CardHeader title={tr('Каналы уведомлений')} subtitle={tr('Выберите, какие уведомления получать в приложении и по email')} />
          <CardBody className="divide-y divide-ink-100">
            {(settingsQuery.data ?? []).map((s) => (
              <div key={s.type} className="flex flex-col gap-2 py-3 first:pt-0 last:pb-0 sm:flex-row sm:items-center sm:justify-between">
                <span className="text-sm font-medium text-ink-900">{notificationTypes[s.type] ?? s.type}</span>
                <div className="flex gap-6">
                  <Checkbox
                    label={tr('В приложении')}
                    checked={s.isInAppEnabled}
                    onChange={(e) => updateSetting.mutate({ ...s, isInAppEnabled: e.target.checked })}
                  />
                  <Checkbox
                    label="Email"
                    checked={s.isEmailEnabled}
                    onChange={(e) => updateSetting.mutate({ ...s, isEmailEnabled: e.target.checked })}
                  />
                </div>
              </div>
            ))}
          </CardBody>
        </Card>
      )}
    </Container>
  );
}

export function MyReportsPage() {
  const [page, setPage] = useState(1);
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.myReports(page),
    queryFn: () => reportsApi.mine({ pageNumber: page, pageSize: 15 }),
  });

  return (
    <Container className="pb-12">
      <PageHeader title={tr('Мои жалобы')} subtitle={tr('Статус отправленных обращений модераторам')} />
      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState title={tr('Вы не отправляли жалоб')} />
      ) : (
        <div className="space-y-3">
          {data.items.map((r) => (
            <Card key={r.id}>
              <CardBody className="space-y-2">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <Badge tone="neutral">{r.entityType}</Badge>
                    <span className="font-medium text-ink-900">{reportReasons[r.reason] ?? r.reason}</span>
                  </div>
                  <StatusBadge label={labelOf(reportStatus, r.status)} />
                </div>
                {r.description && <p className="text-sm text-ink-700">{r.description}</p>}
                {r.adminResponse && (
                  <p className="rounded-lg bg-ink-50 p-2.5 text-sm text-ink-700">
                    <strong>{tr('Ответ модератора:')}</strong> {r.adminResponse}
                  </p>
                )}
                <p className="text-xs text-ink-500">{tr('Отправлено')}{' '}{formatDateTime(r.createdAt)}</p>
              </CardBody>
            </Card>
          ))}
          <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
        </div>
      )}
    </Container>
  );
}
