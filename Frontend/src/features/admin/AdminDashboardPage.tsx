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

type AdminTab = 'overview' | 'users' | 'stadiums' | 'reports' | 'bookings' | 'payments' | 'sports' | 'logs';

export function AdminDashboardPage() {
  const [tab, setTab] = useState<AdminTab>('overview');

  return (
    <Container className="pb-16">
      <PageHeader title="Админ-панель" subtitle="Модерация площадок, жалоб, управление пользователями и аналитика платформы" />

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { value: 'overview', label: 'Обзор' },
          { value: 'users', label: 'Пользователи' },
          { value: 'stadiums', label: 'Площадки' },
          { value: 'reports', label: 'Жалобы' },
          { value: 'bookings', label: 'Бронирования' },
          { value: 'payments', label: 'Платежи' },
          { value: 'sports', label: 'Виды спорта' },
          { value: 'logs', label: 'Логи' },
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
        <Stat label="Пользователи" value={stats.totalUsers} hint={`+${stats.newUsersLast30Days} за 30 дн. • Активных: ${stats.activeUsersLast7Days}`} />
        <Stat label="Площадки и клубы" value={stats.totalStadiums + stats.totalComputerClubs} hint={`Клубов: ${stats.totalComputerClubs} • На модерации: ${stats.pendingStadiums}`} />
        <Stat label="Бронирования" value={stats.totalBookings} hint={`За 30 дн.: ${stats.bookingsLast30Days}`} />
        <Stat label="Общий доход" value={formatMoney(stats.totalRevenue)} hint={`За 30 дн.: ${formatMoney(stats.revenueLast30Days)}`} />
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <Stat label="Открытые жалобы" value={stats.pendingReports} />
        <Stat label="Всего отзывов" value={stats.totalReviews} />
        <Stat label="Всего встреч" value={stats.totalMatches} hint={`Заблокировано юзеров: ${stats.blockedUsers}`} />
      </div>

      {statusData.length > 0 && (
        <Card>
          <CardHeader title="Бронирования по статусам" />
          <CardBody className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={statusData}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e4e7ec" />
                <XAxis dataKey="status" tick={{ fontSize: 12 }} />
                <YAxis tick={{ fontSize: 12 }} />
                <Tooltip />
                <Bar dataKey="count" fill="#039855" radius={[6, 6, 0, 0]} name="Количество" />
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
      toast.success('Статус пользователя обновлён');
      queryClient.invalidateQueries({ queryKey: ['admin', 'users'] });
    },
  });

  const changeRole = useMutation({
    mutationFn: ({ id, newRole }: { id: string; newRole: string }) => usersApi.changeRole(id, newRole),
    onSuccess: () => {
      toast.success('Роль обновлена');
      queryClient.invalidateQueries({ queryKey: ['admin', 'users'] });
    },
  });

  return (
    <Card>
      <CardHeader
        title="Пользователи"
        action={
          <div className="flex flex-wrap gap-2">
            <Input className="w-48" placeholder="Поиск по email..." value={email} onChange={(e) => { setEmail(e.target.value); setPage(1); }} />
            <Select className="w-36" value={role} onChange={(e) => { setRole(e.target.value); setPage(1); }}>
              <option value="">Все роли</option>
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
            <EmptyState title="Пользователи не найдены" />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">Имя</th>
                    <th className="px-4 py-3">Email</th>
                    <th className="px-4 py-3">Роль</th>
                    <th className="px-4 py-3">Статус</th>
                    <th className="px-4 py-3">Действия</th>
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
                        <Badge tone={u.isBlocked ? 'danger' : 'success'}>{u.isBlocked ? 'Заблокирован' : 'Активен'}</Badge>
                      </td>
                      <td className="px-4 py-3">
                        <Button
                          size="sm"
                          variant={u.isBlocked ? 'secondary' : 'outline'}
                          icon={u.isBlocked ? <CheckCircle2 className="size-3.5" /> : <Ban className="size-3.5" />}
                          onClick={() => blockToggle.mutate({ id: u.id, isBlocked: u.isBlocked })}
                        >
                          {u.isBlocked ? 'Разблокировать' : 'Заблокировать'}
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
      toast.success('Площадка одобрена');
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
      toast.info('Площадка отклонена');
      setRejectingId(null);
      setRejectReason('');
      queryClient.invalidateQueries({ queryKey: ['admin', 'stadiums'] });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => adminApi.removeStadium(id),
    onSuccess: () => {
      toast.success('Объект удалён');
      queryClient.invalidateQueries({ queryKey: ['admin', 'stadiums'] });
    },
  });

  return (
    <Card>
      <CardHeader
        title="Модерация площадок и клубов"
        action={
          <Select className="w-44" value={approvedFilter} onChange={(e) => { setApprovedFilter(e.target.value as 'all' | 'pending' | 'approved'); setPage(1); }}>
            <option value="pending">На модерации</option>
            <option value="approved">Одобренные</option>
            <option value="all">Все объекты</option>
          </Select>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title="Объектов нет" />
        ) : (
          <div className="space-y-4">
            <div className="divide-y divide-ink-100">
              {data.items.map((s) => (
                <div key={s.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-semibold text-ink-900">{s.name}</span>
                      <Badge tone={s.venueType === 'computer_club' ? 'info' : 'neutral'}>{s.venueType === 'computer_club' ? 'ПК-клуб' : 'Стадион'}</Badge>
                      <Badge tone={s.isApproved ? 'success' : 'warning'}>{s.isApproved ? 'Одобрен' : 'Ожидает'}</Badge>
                    </div>
                    <p className="text-xs text-ink-500">
                      {s.city}, {s.address} • Владелец: {s.ownerFullName} • {formatMoney(s.pricePerHour)}/ч
                    </p>
                  </div>
                  <div className="flex gap-2">
                    {!s.isApproved && (
                      <>
                        <Button size="sm" icon={<Check className="size-4" />} onClick={() => approve.mutate(s.id)}>
                          Одобрить
                        </Button>
                        <Button size="sm" variant="outline" icon={<X className="size-4" />} onClick={() => setRejectingId(s.id)}>
                          Отклонить
                        </Button>
                      </>
                    )}
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label="Удалить"
                      onClick={async () => {
                        const ok = await confirm({ title: `Удалить «${s.name}»?`, danger: true, confirmText: 'Удалить' });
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
        title="Отклонить объект"
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setRejectingId(null)}>
              Отмена
            </Button>
            <Button variant="danger" disabled={!rejectReason.trim()} loading={reject.isPending} onClick={() => reject.mutate()}>
              Отклонить
            </Button>
          </>
        }
      >
        <Field label="Причина отклонения" required>
          <Textarea value={rejectReason} onChange={(e) => setRejectReason(e.target.value)} placeholder="Укажите, что нужно исправить владельцу..." />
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
      toast.success('Жалоба обработана');
      setResolving(null);
      setAdminResponse('');
      queryClient.invalidateQueries({ queryKey: ['admin', 'reports'] });
      queryClient.invalidateQueries({ queryKey: queryKeys.adminStats });
    },
  });

  return (
    <Card>
      <CardHeader
        title="Жалобы пользователей"
        action={
          <Select className="w-40" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
            <option value="pending">Новые</option>
            <option value="resolved">Решённые</option>
            <option value="rejected">Отклонённые</option>
            <option value="">Все</option>
          </Select>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title="Жалоб нет" />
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
                    <p className="mt-1 text-xs text-ink-600">{r.description || 'Без комментария'}</p>
                    <p className="text-xs text-ink-500">
                      От: {r.reporterFullName} • {formatDateTime(r.createdAt)}
                    </p>
                  </div>
                  {r.status === 'pending' && (
                    <Button size="sm" onClick={() => setResolving(r)}>
                      Обработать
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
        title="Решение по жалобе"
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setResolving(null)}>
              Отмена
            </Button>
            <Button loading={resolve.isPending} onClick={() => resolve.mutate()}>
              Применить
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          <Field label="Действие">
            <Select value={action} onChange={(e) => setAction(e.target.value)}>
              <option value="delete_content">Удалить контент</option>
              <option value="block_user">Заблокировать пользователя</option>
              <option value="reject">Отклонить жалобу</option>
            </Select>
          </Field>
          <Field label="Комментарий администратора">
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
        title="Все бронирования платформы"
        action={
          <Select className="w-40" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
            <option value="">Все статусы</option>
            <option value="pending">Ожидает</option>
            <option value="confirmed">Оплачено</option>
            <option value="completed">Завершено</option>
            <option value="cancelled">Отменено</option>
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
            <EmptyState title="Бронирований нет" />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">Объект</th>
                    <th className="px-4 py-3">Клиент</th>
                    <th className="px-4 py-3">Время</th>
                    <th className="px-4 py-3">Сумма</th>
                    <th className="px-4 py-3">Статус</th>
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
      toast.success('Возврат выполнен');
      queryClient.invalidateQueries({ queryKey: ['admin', 'payments'] });
    },
  });

  return (
    <Card>
      <CardHeader title="Платежи платформы" />
      <CardBody className="p-0">
        {isLoading ? (
          <div className="p-8 text-center">
            <Spinner />
          </div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-6">
            <EmptyState title="Платежей нет" />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-3">Дата</th>
                    <th className="px-4 py-3">Клиент</th>
                    <th className="px-4 py-3">Сумма</th>
                    <th className="px-4 py-3">Статус</th>
                    <th className="px-4 py-3">Действия</th>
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
                              const ok = await confirm({ title: 'Выполнить возврат платежа?', danger: true, confirmText: 'Вернуть' });
                              if (ok) refund.mutate(p.id);
                            }}
                          >
                            Возврат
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
      toast.success('Вид спорта добавлен');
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
        <CardHeader title="Добавить вид спорта" />
        <CardBody className="space-y-4">
          <Field label="Название" required>
            <Input value={name} onChange={(e) => setName(e.target.value)} placeholder="Бадминтон, Падел..." />
          </Field>
          <Checkbox label="Физический вид спорта (не киберспорт)" checked={isPhysical} onChange={(e) => setIsPhysical(e.target.checked)} />
          <Button icon={<Plus className="size-4" />} disabled={!name.trim()} loading={add.isPending} onClick={() => add.mutate()}>
            Добавить
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={`Виды спорта (${sports.length})`} />
        <CardBody className="divide-y divide-ink-100">
          {sports.map((s) => (
            <div key={s.id} className="flex items-center justify-between py-2.5 first:pt-0 last:pb-0">
              <div className="flex items-center gap-2">
                <span className="font-medium text-ink-900">{s.name}</span>
                <Badge tone={s.isPhysical ? 'success' : 'info'}>{s.isPhysical ? 'Спорт' : 'Киберспорт'}</Badge>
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
        title="Системные логи API"
        action={
          <div className="flex gap-2">
            <Select className="w-28" value={method} onChange={(e) => { setMethod(e.target.value); setPage(1); }}>
              <option value="">Метод</option>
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
            <EmptyState title="Логов нет" />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left font-mono text-xs">
                <thead className="border-b border-ink-100 bg-ink-50 text-ink-500">
                  <tr>
                    <th className="px-4 py-2.5">Время</th>
                    <th className="px-4 py-2.5">Метод</th>
                    <th className="px-4 py-2.5">Путь</th>
                    <th className="px-4 py-2.5">Статус</th>
                    <th className="px-4 py-2.5">Длит.</th>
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
