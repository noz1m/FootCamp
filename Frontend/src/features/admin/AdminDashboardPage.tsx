import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { Ban, Check, CheckCircle2, Plus, RotateCcw, Trash2, X } from 'lucide-react';
import { adminApi, bookingsApi, paymentsApi, reportsApi, stadiumsApi, usersApi, type GetReportDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { formatDateTime, formatMoney } from '@/shared/lib/format';
import { bookingStatus, labelOf, paymentStatus, reportReasons, reportStatus } from '@/shared/lib/labels';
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
  Field,
  Input,
  Modal,
  PageHeader,
  Pagination,
  Select,
  Spinner,
  Stat,
  StatusBadge,
  Tabs,
  Textarea,
  useConfirm,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

type AdminTab = 'overview' | 'users' | 'stadiums' | 'reports' | 'bookings' | 'payments' | 'sports' | 'logs';

export function AdminDashboardPage() {
  const [tab, setTab] = useState<AdminTab>('overview');

  return (
    <Container className="pb-16">
      <PageHeader variant="compact" title={tr('Админ-панель')} subtitle={tr('Модерация площадок, жалоб, управление пользователями и аналитика платформы')} />

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { value: 'overview', label: tr('Обзор') },
          { value: 'users', label: tr('Пользователи') },
          { value: 'stadiums', label: tr('Площадки') },
          { value: 'reports', label: tr('Жалобы') },
          { value: 'bookings', label: tr('Бронирования') },
          { value: 'payments', label: tr('Платежи') },
          { value: 'sports', label: tr('Виды спорта') },
          { value: 'logs', label: tr('Логи') },
        ]}
        className="mb-6"
      />

      {tab === 'overview' && <OverviewTab />}
      {tab === 'users' && <UsersTab />}
      {tab === 'stadiums' && <StadiumsTab />}
      {tab === 'reports' && <ReportsTab />}
      {tab === 'bookings' && <BookingsTab />}
      {tab === 'payments' && <PaymentsTab />}
      {tab === 'sports' && <SportTypesTab />}
      {tab === 'logs' && <LogsTab />}
    </Container>
  );
}

function OverviewTab() {
  const { data: stats, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.adminStats,
    queryFn: adminApi.statistics,
  });

  if (isLoading) return <Spinner />;
  if (error || !stats) return <ErrorState error={error ?? new Error('Нет данных')} onRetry={refetch} />;

  const statusData = Object.entries(stats.bookingsByStatus).map(([status, count]) => ({
    status: labelOf(bookingStatus, status).text,
    count,
  }));

  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label={tr('Пользователи')} value={stats.totalUsers} hint={tr('+{0} за 30 дн. • Активных: {1}', stats.newUsersLast30Days, stats.activeUsersLast7Days)} />
        <Stat label={tr('Площадки и клубы')} value={stats.totalStadiums + stats.totalComputerClubs} hint={tr('Клубов: {0} • На модерации: {1}', stats.totalComputerClubs, stats.pendingStadiums)} />
        <Stat label={tr('Бронирования')} value={stats.totalBookings} hint={tr('За 30 дн.: {0}', stats.bookingsLast30Days)} />
        <Stat label={tr('Общий доход')} value={formatMoney(stats.totalRevenue)} hint={tr('За 30 дн.: {0}', formatMoney(stats.revenueLast30Days))} />
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <Stat label={tr('Открытые жалобы')} value={stats.pendingReports} />
        <Stat label={tr('Всего отзывов')} value={stats.totalReviews} />
        <Stat label={tr('Всего встреч')} value={stats.totalMatches} hint={tr('Заблокировано юзеров: {0}', stats.blockedUsers)} />
      </div>

      {statusData.length > 0 && (
        <Card>
          <CardHeader title={tr('Бронирования по статусам')} />
          <CardBody className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={statusData}>
                <CartesianGrid strokeDasharray="3 3" stroke="var(--rule-soft)" />
                <XAxis dataKey="status" tick={{ fontSize: 12, fill: 'var(--muted)', fontFamily: 'var(--font-mono)' }} />
                <YAxis tick={{ fontSize: 12, fill: 'var(--muted)', fontFamily: 'var(--font-mono)' }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', border: '1px solid var(--rule)', color: 'var(--ink)' }} cursor={{ fill: 'var(--surface-2)' }} />
                <Bar dataKey="count" fill="var(--primary)" radius={0} name={tr('Количество')} />
              </BarChart>
            </ResponsiveContainer>
          </CardBody>
        </Card>
      )}
    </div>
  );
}

function UsersTab() {
  const [page, setPage] = useState(1);
  const [role, setRole] = useState('');
  const [email, setEmail] = useState('');
  const queryClient = useQueryClient();
  const toast = useToast();

  const filter = { pageNumber: page, pageSize: 15, role: role || undefined, email: email.trim() || undefined };
  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminUsers(filter),
    queryFn: () => usersApi.list(filter),
  });

  const blockToggle = useMutation({
    mutationFn: ({ id, isBlocked }: { id: string; isBlocked: boolean }) => (isBlocked ? usersApi.unblock(id) : usersApi.block(id)),
    onSuccess: () => {
      toast.success(tr('Статус пользователя обновлён'));
      queryClient.invalidateQueries({ queryKey: ['admin', 'users'] });
    },
  });

  const changeRole = useMutation({
    mutationFn: ({ id, newRole }: { id: string; newRole: string }) => usersApi.changeRole(id, newRole),
    onSuccess: () => {
      toast.success(tr('Роль обновлена'));
      queryClient.invalidateQueries({ queryKey: ['admin', 'users'] });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Пользователи')}
        action={
          <div className="flex flex-wrap gap-2">
            <Input className="w-48" placeholder={tr('Поиск по email...')} value={email} onChange={(e) => { setEmail(e.target.value); setPage(1); }} />
            <Select className="w-36" value={role} onChange={(e) => { setRole(e.target.value); setPage(1); }}>
              <option value="">{tr('Все роли')}</option>
              <option value="User">User</option>
              <option value="Manager">Manager</option>
              <option value="Admin">Admin</option>
            </Select>
          </div>
        }
      />
      <CardBody className="p-0">
        {isLoading ? (
          <div className="p-8 text-center">
            <Spinner />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-6">
            <EmptyState title={tr('Пользователи не найдены')} />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">{tr('Имя')}</th>
                    <th className="px-4 py-3">Email</th>
                    <th className="px-4 py-3">{tr('Роль')}</th>
                    <th className="px-4 py-3">{tr('Статус')}</th>
                    <th className="px-4 py-3">{tr('Действия')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {data.items.map((u) => (
                    <tr key={u.id}>
                      <td className="px-4 py-3 font-medium text-ink-900">{u.fullName}</td>
                      <td className="px-4 py-3 text-ink-600">{u.email}</td>
                      <td className="px-4 py-3">
                        <Select
                          className="h-8 w-28 text-xs"
                          value={u.role}
                          onChange={(e) => changeRole.mutate({ id: u.id, newRole: e.target.value })}
                        >
                          <option value="User">User</option>
                          <option value="Manager">Manager</option>
                          <option value="Admin">Admin</option>
                        </Select>
                      </td>
                      <td className="px-4 py-3">
                        <Badge tone={u.isBlocked ? 'danger' : 'success'}>{u.isBlocked ? tr('Заблокирован') : tr('Активен')}</Badge>
                      </td>
                      <td className="px-4 py-3">
                        <Button
                          size="sm"
                          variant={u.isBlocked ? 'secondary' : 'outline'}
                          icon={u.isBlocked ? <CheckCircle2 className="size-3.5" /> : <Ban className="size-3.5" />}
                          onClick={() => blockToggle.mutate({ id: u.id, isBlocked: u.isBlocked })}
                        >
                          {u.isBlocked ? tr('Разблокировать') : tr('Заблокировать')}
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="border-t border-ink-100 p-4">
              <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
            </div>
          </>
        )}
      </CardBody>
    </Card>
  );
}

function StadiumsTab() {
  const [page, setPage] = useState(1);
  const [approvedFilter, setApprovedFilter] = useState<'all' | 'pending' | 'approved'>('pending');
  const [rejectingId, setRejectingId] = useState<string | null>(null);
  const [rejectReason, setRejectReason] = useState('');
  const queryClient = useQueryClient();
  const toast = useToast();
  const confirm = useConfirm();

  const filter = {
    pageNumber: page,
    pageSize: 15,
    isApproved: approvedFilter === 'all' ? undefined : approvedFilter === 'approved',
  };

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminStadiums(filter),
    queryFn: () => adminApi.stadiums(filter),
  });

  const approve = useMutation({
    mutationFn: (id: string) => adminApi.approve(id),
    onSuccess: () => {
      toast.success(tr('Площадка одобрена'));
      queryClient.invalidateQueries({ queryKey: ['admin', 'stadiums'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.adminStats });
    },
  });

  const reject = useMutation({
    mutationFn: () => {
      if (!rejectingId) return Promise.reject(new Error('No stadium selected'));
      return adminApi.reject(rejectingId, rejectReason.trim());
    },
    onSuccess: () => {
      toast.info(tr('Площадка отклонена'));
      setRejectingId(null);
      setRejectReason('');
      queryClient.invalidateQueries({ queryKey: ['admin', 'stadiums'] });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => adminApi.removeStadium(id),
    onSuccess: () => {
      toast.success(tr('Объект удалён'));
      queryClient.invalidateQueries({ queryKey: ['admin', 'stadiums'] });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Модерация площадок и клубов')}
        action={
          <Select className="w-44" value={approvedFilter} onChange={(e) => { setApprovedFilter(e.target.value as 'all' | 'pending' | 'approved'); setPage(1); }}>
            <option value="pending">{tr('На модерации')}</option>
            <option value="approved">{tr('Одобренные')}</option>
            <option value="all">{tr('Все объекты')}</option>
          </Select>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title={tr('Объектов нет')} />
        ) : (
          <div className="space-y-4">
            <div className="divide-y divide-ink-100">
              {data.items.map((s) => (
                <div key={s.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-semibold text-ink-900">{s.name}</span>
                      <Badge tone={s.venueType === 'computer_club' ? 'info' : 'neutral'}>{s.venueType === 'computer_club' ? tr('ПК-клуб') : tr('Стадион')}</Badge>
                      <Badge tone={s.isApproved ? 'success' : 'warning'}>{s.isApproved ? tr('Одобрен') : tr('Ожидает')}</Badge>
                    </div>
                    <p className="text-xs text-ink-500">
                      {s.city}, {s.address} {tr('• Владелец:')}{' '}{s.ownerFullName} • {formatMoney(s.pricePerHour)}{tr('/ч')}
                    </p>
                  </div>
                  <div className="flex gap-2">
                    {!s.isApproved && (
                      <>
                        <Button size="sm" icon={<Check className="size-4" />} onClick={() => approve.mutate(s.id)}>
                          {tr('Одобрить')}
                        </Button>
                        <Button size="sm" variant="outline" icon={<X className="size-4" />} onClick={() => setRejectingId(s.id)}>
                          {tr('Отклонить')}
                        </Button>
                      </>
                    )}
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label={tr('Удалить')}
                      onClick={async () => {
                        const ok = await confirm({ title: tr('Удалить «{0}»?', s.name), danger: true, confirmText: tr('Удалить') });
                        if (ok) remove.mutate(s.id);
                      }}
                    >
                      <Trash2 className="size-4 text-red-600" />
                    </Button>
                  </div>
                </div>
              ))}
            </div>
            <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
          </div>
        )}
      </CardBody>

      <Modal
        open={rejectingId !== null}
        onClose={() => setRejectingId(null)}
        title={tr('Отклонить объект')}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setRejectingId(null)}>
              {tr('Отмена')}
            </Button>
            <Button variant="danger" disabled={!rejectReason.trim()} loading={reject.isPending} onClick={() => reject.mutate()}>
              {tr('Отклонить')}
            </Button>
          </>
        }
      >
        <Field label={tr('Причина отклонения')} required>
          <Textarea value={rejectReason} onChange={(e) => setRejectReason(e.target.value)} placeholder={tr('Укажите, что нужно исправить владельцу...')} />
        </Field>
      </Modal>
    </Card>
  );
}

function ReportsTab() {
  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState('pending');
  const [resolving, setResolving] = useState<GetReportDTOs | null>(null);
  const [action, setAction] = useState('delete_content');
  const [adminResponse, setAdminResponse] = useState('');
  const queryClient = useQueryClient();
  const toast = useToast();

  const filter = { pageNumber: page, pageSize: 15, status: statusFilter || undefined };
  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminReports(filter),
    queryFn: () => reportsApi.all(filter),
  });

  const resolve = useMutation({
    mutationFn: () => {
      if (!resolving) return Promise.reject(new Error('No report selected'));
      return reportsApi.resolve(resolving.id, { action, adminResponse: adminResponse.trim() || null });
    },
    onSuccess: () => {
      toast.success(tr('Жалоба обработана'));
      setResolving(null);
      setAdminResponse('');
      queryClient.invalidateQueries({ queryKey: ['admin', 'reports'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.adminStats });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Жалобы пользователей')}
        action={
          <Select className="w-40" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
            <option value="pending">{tr('Новые')}</option>
            <option value="resolved">{tr('Решённые')}</option>
            <option value="rejected">{tr('Отклонённые')}</option>
            <option value="">{tr('Все')}</option>
          </Select>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title={tr('Жалоб нет')} />
        ) : (
          <div className="space-y-4">
            <div className="divide-y divide-ink-100">
              {data.items.map((r) => (
                <div key={r.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <Badge tone="neutral">{r.entityType}</Badge>
                      <span className="font-medium text-ink-900">{reportReasons[r.reason] ?? r.reason}</span>
                      <StatusBadge label={labelOf(reportStatus, r.status)} />
                    </div>
                    <p className="mt-1 text-xs text-ink-600">{r.description || tr('Без комментария')}</p>
                    <p className="text-xs text-ink-500">
                      {tr('От:')}{' '}{r.reporterFullName} • {formatDateTime(r.createdAt)}
                    </p>
                  </div>
                  {r.status === 'pending' && (
                    <Button size="sm" onClick={() => setResolving(r)}>
                      {tr('Обработать')}
                    </Button>
                  )}
                </div>
              ))}
            </div>
            <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
          </div>
        )}
      </CardBody>

      <Modal
        open={resolving !== null}
        onClose={() => setResolving(null)}
        title={tr('Решение по жалобе')}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setResolving(null)}>
              {tr('Отмена')}
            </Button>
            <Button loading={resolve.isPending} onClick={() => resolve.mutate()}>
              {tr('Применить')}
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          <Field label={tr('Действие')}>
            <Select value={action} onChange={(e) => setAction(e.target.value)}>
              <option value="delete_content">{tr('Удалить контент')}</option>
              <option value="block_user">{tr('Заблокировать пользователя')}</option>
              <option value="reject">{tr('Отклонить жалобу')}</option>
            </Select>
          </Field>
          <Field label={tr('Комментарий администратора')}>
            <Textarea value={adminResponse} onChange={(e) => setAdminResponse(e.target.value)} />
          </Field>
        </div>
      </Modal>
    </Card>
  );
}

function BookingsTab() {
  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState('');
  const filter = { pageNumber: page, pageSize: 15, status: statusFilter || undefined };
  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminBookings(filter),
    queryFn: () => bookingsApi.all(filter),
  });

  return (
    <Card>
      <CardHeader
        title={tr('Все бронирования платформы')}
        action={
          <Select className="w-40" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
            <option value="">{tr('Все статусы')}</option>
            <option value="pending">{tr('Ожидает')}</option>
            <option value="confirmed">{tr('Оплачено')}</option>
            <option value="completed">{tr('Завершено')}</option>
            <option value="cancelled">{tr('Отменено')}</option>
          </Select>
        }
      />
      <CardBody className="p-0">
        {isLoading ? (
          <div className="p-8 text-center">
            <Spinner />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-6">
            <EmptyState title={tr('Бронирований нет')} />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">{tr('Объект')}</th>
                    <th className="px-4 py-3">{tr('Клиент')}</th>
                    <th className="px-4 py-3">{tr('Время')}</th>
                    <th className="px-4 py-3">{tr('Сумма')}</th>
                    <th className="px-4 py-3">{tr('Статус')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {data.items.map((b) => (
                    <tr key={b.id}>
                      <td className="px-4 py-3 font-medium text-ink-900">{b.stadiumName}</td>
                      <td className="px-4 py-3 text-ink-600">{b.userFullName}</td>
                      <td className="px-4 py-3 text-ink-600">{formatDateTime(b.startTime)}</td>
                      <td className="px-4 py-3 font-medium">{formatMoney(b.totalPrice)}</td>
                      <td className="px-4 py-3">
                        <StatusBadge label={labelOf(bookingStatus, b.status)} />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="border-t border-ink-100 p-4">
              <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
            </div>
          </>
        )}
      </CardBody>
    </Card>
  );
}

function PaymentsTab() {
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();
  const confirm = useConfirm();

  const filter = { pageNumber: page, pageSize: 15 };
  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminPayments(filter),
    queryFn: () => paymentsApi.all(filter),
  });

  const refund = useMutation({
    mutationFn: (id: string) => paymentsApi.refund(id),
    onSuccess: () => {
      toast.success(tr('Возврат выполнен'));
      queryClient.invalidateQueries({ queryKey: ['admin', 'payments'] });
    },
  });

  return (
    <Card>
      <CardHeader title={tr('Платежи платформы')} />
      <CardBody className="p-0">
        {isLoading ? (
          <div className="p-8 text-center">
            <Spinner />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-6">
            <EmptyState title={tr('Платежей нет')} />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">{tr('Дата')}</th>
                    <th className="px-4 py-3">{tr('Клиент')}</th>
                    <th className="px-4 py-3">{tr('Сумма')}</th>
                    <th className="px-4 py-3">{tr('Статус')}</th>
                    <th className="px-4 py-3">{tr('Действия')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {data.items.map((p) => (
                    <tr key={p.id}>
                      <td className="px-4 py-3 text-ink-600">{formatDateTime(p.createdAt)}</td>
                      <td className="px-4 py-3 font-medium text-ink-900">{p.userFullName}</td>
                      <td className="px-4 py-3 font-medium">{formatMoney(p.amount)}</td>
                      <td className="px-4 py-3">
                        <StatusBadge label={labelOf(paymentStatus, p.status)} />
                      </td>
                      <td className="px-4 py-3">
                        {p.status === 'completed' && (
                          <Button
                            size="sm"
                            variant="outline"
                            icon={<RotateCcw className="size-3.5" />}
                            onClick={async () => {
                              const ok = await confirm({ title: tr('Выполнить возврат платежа?'), danger: true, confirmText: tr('Вернуть') });
                              if (ok) refund.mutate(p.id);
                            }}
                          >
                            {tr('Возврат')}
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="border-t border-ink-100 p-4">
              <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
            </div>
          </>
        )}
      </CardBody>
    </Card>
  );
}

function SportTypesTab() {
  const [name, setName] = useState('');
  const [isPhysical, setIsPhysical] = useState(true);
  const queryClient = useQueryClient();
  const toast = useToast();

  const { data: sports = [] } = useQuery({
    queryKey: queryKeys.sportTypes,
    queryFn: stadiumsApi.sportTypes,
  });

  const add = useMutation({
    mutationFn: () => adminApi.createSportType({ name: name.trim(), isPhysical }),
    onSuccess: () => {
      toast.success(tr('Вид спорта добавлен'));
      setName('');
      queryClient.invalidateQueries({ queryKey: queryKeys.sportTypes });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => adminApi.removeSportType(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.sportTypes }),
  });

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Card>
        <CardHeader title={tr('Добавить вид спорта')} />
        <CardBody className="space-y-4">
          <Field label={tr('Название')} required>
            <Input value={name} onChange={(e) => setName(e.target.value)} placeholder={tr('Бадминтон, Падел...')} />
          </Field>
          <Checkbox label={tr('Физический вид спорта (не киберспорт)')} checked={isPhysical} onChange={(e) => setIsPhysical(e.target.checked)} />
          <Button icon={<Plus className="size-4" />} disabled={!name.trim()} loading={add.isPending} onClick={() => add.mutate()}>
            {tr('Добавить')}
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={tr('Виды спорта ({0})', sports.length)} />
        <CardBody className="divide-y divide-ink-100">
          {sports.map((s) => (
            <div key={s.id} className="flex items-center justify-between py-2.5 first:pt-0 last:pb-0">
              <div className="flex items-center gap-2">
                <span className="font-medium text-ink-900">{s.name}</span>
                <Badge tone={s.isPhysical ? 'success' : 'info'}>{s.isPhysical ? tr('Спорт') : tr('Киберспорт')}</Badge>
              </div>
              <Button size="sm" variant="ghost" onClick={() => remove.mutate(s.id)}>
                <Trash2 className="size-4 text-red-600" />
              </Button>
            </div>
          ))}
        </CardBody>
      </Card>
    </div>
  );
}

function LogsTab() {
  const [page, setPage] = useState(1);
  const [method, setMethod] = useState('');
  const [path, setPath] = useState('');
  const filter = { pageNumber: page, pageSize: 25, method: method || undefined, path: path.trim() || undefined };

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.adminLogs(filter),
    queryFn: () => adminApi.logs(filter),
  });

  return (
    <Card>
      <CardHeader
        title={tr('Системные логи API')}
        action={
          <div className="flex gap-2">
            <Select className="w-28" value={method} onChange={(e) => { setMethod(e.target.value); setPage(1); }}>
              <option value="">{tr('Метод')}</option>
              <option value="GET">GET</option>
              <option value="POST">POST</option>
              <option value="PUT">PUT</option>
              <option value="DELETE">DELETE</option>
            </Select>
            <Input className="w-48" placeholder="/api/..." value={path} onChange={(e) => { setPath(e.target.value); setPage(1); }} />
          </div>
        }
      />
      <CardBody className="p-0">
        {isLoading ? (
          <div className="p-8 text-center">
            <Spinner />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-6">
            <EmptyState title={tr('Логов нет')} />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left font-mono text-xs">
                <thead className="border-b border-ink-100 bg-ink-50 text-ink-500">
                  <tr>
                    <th className="px-4 py-2.5">{tr('Время')}</th>
                    <th className="px-4 py-2.5">{tr('Метод')}</th>
                    <th className="px-4 py-2.5">{tr('Путь')}</th>
                    <th className="px-4 py-2.5">{tr('Статус')}</th>
                    <th className="px-4 py-2.5">{tr('Длит.')}</th>
                    <th className="px-4 py-2.5">IP</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {data.items.map((log) => (
                    <tr key={log.id}>
                      <td className="px-4 py-2 text-ink-500">{formatDateTime(log.createdAt)}</td>
                      <td className="px-4 py-2 font-semibold">{log.method}</td>
                      <td className="px-4 py-2 text-ink-800">{log.path}</td>
                      <td className="px-4 py-2">
                        <Badge tone={log.statusCode >= 500 ? 'danger' : log.statusCode >= 400 ? 'warning' : 'success'}>
                          {log.statusCode}
                        </Badge>
                      </td>
                      <td className="px-4 py-2 text-ink-600">{log.durationMs} ms</td>
                      <td className="px-4 py-2 text-ink-500">{log.ipAddress ?? '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="border-t border-ink-100 p-4">
              <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
            </div>
          </>
        )}
      </CardBody>
    </Card>
  );
}
