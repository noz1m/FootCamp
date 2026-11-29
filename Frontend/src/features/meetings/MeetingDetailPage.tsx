import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import {
  Calendar,
  Check,
  ExternalLink,
  MapPin,
  QrCode,
  Send,
  Trash2,
  Trophy,
  UserPlus,
  Users,
  Video,
  X,
} from 'lucide-react';
import {
  cybersportApi,
  meetingsApi,
  usersApi,
  type GetMeetingMessageDTOs,
  type GetTournamentMatchDTOs,
} from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { getAccessToken } from '@/shared/auth/session';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { formatDateTime, formatMoney, formatTime } from '@/shared/lib/format';
import { photoKindOf, placeholderPhoto } from '@/shared/lib/photos';
import { VenueHero } from '@/features/shared/VenueHero';
import {
  bracketFormats,
  labelOf,
  meetingStatus,
  requestStatus,
  skillLevels,
  tournamentFormats,
  tournamentStatus,
} from '@/shared/lib/labels';
import { isSafeStreamUrl } from '@/shared/lib/url';
import {
  Avatar,
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  Container,
  ErrorState,
  Field,
  Input,
  Modal,
  PageLoader,
  Select,
  Spinner,
  StatusBadge,
  useConfirm,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function MeetingDetailPage() {
  const { id = '' } = useParams();
  const { status, user, hasRole } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();
  const confirm = useConfirm();
  const queryClient = useQueryClient();

  const [inviteOpen, setInviteOpen] = useState(false);
  const [streamOpen, setStreamOpen] = useState(false);
  const [qrOpen, setQrOpen] = useState(false);
  const [tournamentOpen, setTournamentOpen] = useState(false);
  const [scoringMatch, setScoringMatch] = useState<GetTournamentMatchDTOs | null>(null);

  const { data: meeting, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.meeting(id),
    queryFn: () => meetingsApi.get(id),
    enabled: Boolean(id),
  });

  useDocumentTitle(meeting?.title ?? tr('Встреча'));

  const isCreator = Boolean(user && meeting && (meeting.creatorId === user.id || hasRole('Admin')));
  const isParticipant = Boolean(
    user &&
      meeting &&
      (isCreator ||
        meeting.participants.some((p) => p.userId === user.id && (p.status === 'approved' || p.status === 'accepted'))),
  );

  const tournamentQuery = useQuery({
    queryKey: queryKeys.meetingTournament(id),
    queryFn: () => cybersportApi.tournamentForMeeting(id).catch(() => null),
    enabled: Boolean(id && meeting),
  });

  const joinMutation = useMutation({
    mutationFn: () => (meeting?.gameId ? cybersportApi.join(id) : meetingsApi.requestToJoin(id)),
    onSuccess: () => {
      toast.success(tr('Заявка отправлена!'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(id) });
    },
  });

  const cancelMutation = useMutation({
    mutationFn: () => meetingsApi.cancel(id),
    onSuccess: () => {
      toast.success(tr('Встреча отменена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(id) });
    },
  });

  const approveReq = useMutation({
    mutationFn: (reqId: string) => meetingsApi.approveRequest(reqId),
    onSuccess: () => {
      toast.success(tr('Участник принят'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(id) });
    },
  });

  const rejectReq = useMutation({
    mutationFn: (reqId: string) => meetingsApi.rejectRequest(reqId),
    onSuccess: () => {
      toast.info(tr('Заявка отклонена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(id) });
    },
  });

  const setRoleMutation = useMutation({
    mutationFn: ({ participantId, role, team }: { participantId: string; role?: string | null; team?: number | null }) =>
      meetingsApi.setParticipantRole(id, participantId, { role, team }),
    onSuccess: () => {
      toast.success(tr('Роль участника обновлена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(id) });
    },
  });

  if (isLoading) return <PageLoader />;
  if (error || !meeting) {
    return (
      <Container className="py-12">
        <ErrorState error={error ?? new Error('Встреча не найдена')} onRetry={refetch} />
      </Container>
    );
  }

  const tournament = tournamentQuery.data;

  return (
    <Container className="space-y-6 pt-6 pb-16">
      <VenueHero
        cover={{
          src: placeholderPhoto(
            photoKindOf({ gameName: meeting.gameName, sportTypeName: meeting.sportTypeName, venueType: meeting.gameName ? 'computer_club' : 'stadium' }),
            meeting.stadiumId,
          ),
          sample: false,
        }}
        title={meeting.title || meeting.stadiumName}
        eyebrow={
          <>
            <StatusBadge label={labelOf(meetingStatus, meeting.status)} />
            {meeting.gameName && <span className="photo-chip">{meeting.gameName}</span>}
            {meeting.tournamentFormat && <span className="photo-chip">{tournamentFormats[meeting.tournamentFormat] ?? meeting.tournamentFormat}</span>}
            {meeting.skillLevel && <span className="photo-chip">{skillLevels[meeting.skillLevel] ?? meeting.skillLevel}</span>}
            <span className="photo-chip">{meeting.isPublic ? tr('Публичная') : tr('Приватная')}</span>
          </>
        }
        facts={
          <>
            <span className="inline-flex items-center gap-1.5">
              <MapPin className="size-4" aria-hidden />
              {meeting.stadiumName}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Calendar className="size-4" aria-hidden />
              {formatDateTime(meeting.matchTime)}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Users className="size-4" aria-hidden />
              {meeting.currentPlayers} / {meeting.maxPlayers} {tr('игроков')}
            </span>
            {meeting.pricePerPlayer > 0 && (
              <span className="price-tag">
                {tr('Взнос:')} {formatMoney(meeting.pricePerPlayer)}
              </span>
            )}
          </>
        }
      />

      <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
        <div className="flex flex-wrap gap-2">
          {!isParticipant && meeting.status === 'open' && (
            <Button
              loading={joinMutation.isPending}
              onClick={() => {
                if (status !== 'authenticated') {
                  navigate(`/login?returnUrl=${encodeURIComponent(`/meetings/${id}`)}`);
                  return;
                }
                joinMutation.mutate();
              }}
            >
              {tr('Присоединиться')}
            </Button>
          )}
          {isCreator && meeting.status !== 'cancelled' && (
            <>
              <Button variant="secondary" icon={<UserPlus className="size-4" />} onClick={() => setInviteOpen(true)}>
                {tr('Пригласить')}
              </Button>
              <Button variant="outline" icon={<Video className="size-4" />} onClick={() => setStreamOpen(true)}>
                {tr('Трансляция')}
              </Button>
              {!tournament && (
                <Button variant="outline" icon={<Trophy className="size-4" />} onClick={() => setTournamentOpen(true)}>
                  {tr('Создать турнир')}
                </Button>
              )}
              <Button
                variant="danger"
                onClick={async () => {
                  const ok = await confirm({ title: tr('Отменить встречу?'), danger: true, confirmText: tr('Отменить встречу') });
                  if (ok) cancelMutation.mutate();
                }}
              >
                {tr('Отменить')}
              </Button>
            </>
          )}
        </div>
      </div>

      {meeting.streamUrl && isSafeStreamUrl(meeting.streamUrl) && (
        <Card className="border-brand-200 bg-brand-50/40">
          <CardBody className="flex flex-wrap items-center justify-between gap-3 py-3">
            <div className="flex items-center gap-2 text-sm font-medium text-brand-800">
              <Video className="size-4" />
              {tr('Прямая трансляция встречи доступна онлайн')}
            </div>
            <div className="flex gap-2">
              <a
                href={meeting.streamUrl}
                target="_blank"
                rel="noreferrer"
                className="btn btn-primary btn-sm"
              >
                {tr('Смотреть стрим')}{' '}<ExternalLink className="size-3.5" />
              </a>
              <Button size="sm" variant="outline" icon={<QrCode className="size-4" />} onClick={() => setQrOpen(true)}>
                {tr('QR-код')}
              </Button>
            </div>
          </CardBody>
        </Card>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          {meeting.description && (
            <Card>
              <CardHeader title={tr('Описание встречи')} />
              <CardBody>
                <p className="whitespace-pre-line text-sm text-ink-700">{meeting.description}</p>
              </CardBody>
            </Card>
          )}

          {/* Участники */}
          <Card>
            <CardHeader title={tr('Участники ({0})', meeting.participants.length)} subtitle={tr('Организатор: {0}', meeting.creatorFullName)} />
            <CardBody className="divide-y divide-ink-100">
              {meeting.participants.length === 0 ? (
                <p className="text-sm text-ink-500">{tr('Пока нет участников.')}</p>
              ) : (
                meeting.participants.map((p) => (
                  <div key={p.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="flex items-center gap-3">
                      <Avatar name={p.userFullName} url={p.userAvatarUrl} size="sm" />
                      <div>
                        <Link to={`/players/${p.userId}`} className="text-sm font-medium text-ink-900 hover:text-accent-ink">
                          {p.userFullName}
                        </Link>
                        <div className="mt-0.5 flex flex-wrap gap-1.5">
                          <StatusBadge label={labelOf(requestStatus, p.status)} />
                          {p.team && <Badge tone="info">{tr('Команда')}{' '}{p.team}</Badge>}
                          {p.role && <Badge tone="neutral">{p.role}</Badge>}
                        </div>
                      </div>
                    </div>

                    <div className="flex items-center gap-2">
                      {isCreator && p.status === 'pending' && (
                        <>
                          <Button size="sm" icon={<Check className="size-4" />} onClick={() => approveReq.mutate(p.id)}>
                            {tr('Принять')}
                          </Button>
                          <Button size="sm" variant="outline" icon={<X className="size-4" />} onClick={() => rejectReq.mutate(p.id)}>
                            {tr('Отклонить')}
                          </Button>
                        </>
                      )}
                      {isCreator && (p.status === 'approved' || p.status === 'accepted') && (
                        <>
                          <Select
                            aria-label={tr('Команда')}
                            className="h-8 w-28 text-xs"
                            value={p.team ? String(p.team) : ''}
                            onChange={(e) =>
                              setRoleMutation.mutate({
                                participantId: p.id,
                                team: e.target.value ? Number(e.target.value) : null,
                                role: p.role,
                              })
                            }
                          >
                            <option value="">{tr('Без ком.')}</option>
                            <option value="1">{tr('Команда 1')}</option>
                            <option value="2">{tr('Команда 2')}</option>
                          </Select>
                          <Select
                            aria-label={tr('Роль участника')}
                            className="h-8 w-28 text-xs"
                            value={p.role ?? ''}
                            onChange={(e) =>
                              setRoleMutation.mutate({
                                participantId: p.id,
                                team: p.team,
                                role: e.target.value || null,
                              })
                            }
                          >
                            <option value="">{tr('Роль')}</option>
                            <option value="Captain">Captain</option>
                            <option value="IGL">IGL</option>
                            <option value="Entry">Entry</option>
                            <option value="Sniper">Sniper</option>
                            <option value="Support">Support</option>
                            <option value="Lurker">Lurker</option>
                          </Select>
                        </>
                      )}
                    </div>
                  </div>
                ))
              )}
            </CardBody>
          </Card>

          {/* Турнирная сетка (ТЗ 3.11.3) */}
          {tournament && (
            <Card>
              <CardHeader
                title={
                  <span className="inline-flex items-center gap-2">
                    <Trophy className="size-5 text-amber-500" />
                    {tournament.name}
                  </span>
                }
                subtitle={`${bracketFormats[tournament.format] ?? tournament.format}${tournament.winnerFullName ? tr(' • Победитель: {0}', tournament.winnerFullName) : ''}`}
                action={<StatusBadge label={labelOf(tournamentStatus, tournament.status)} />}
              />
              <CardBody className="space-y-6">
                <div className="grid gap-3 md:grid-cols-2">
                  {tournament.matches.map((tm) => (
                    <div key={tm.id} className="rounded-xl border border-ink-200 p-3 text-sm">
                      <div className="mb-2 flex items-center justify-between text-xs text-ink-500">
                        <span>
                          {tr('Раунд')}{' '}{tm.round} ({tm.bracket})
                        </span>
                        {isCreator && tm.player1Id && tm.player2Id && tm.status !== 'completed' && (
                          <Button size="sm" variant="ghost" onClick={() => setScoringMatch(tm)}>
                            {tr('Записать счёт')}
                          </Button>
                        )}
                      </div>
                      <div className="space-y-1.5">
                        <div
                          className={`flex items-center justify-between rounded-lg px-2.5 py-1.5 ${
                            tm.winnerId && tm.winnerId === tm.player1Id ? 'bg-brand-50 font-semibold text-brand-800' : 'bg-ink-50'
                          }`}
                        >
                          <span>{tm.player1FullName ?? 'TBD'}</span>
                          <span>{tm.score1 ?? '—'}</span>
                        </div>
                        <div
                          className={`flex items-center justify-between rounded-lg px-2.5 py-1.5 ${
                            tm.winnerId && tm.winnerId === tm.player2Id ? 'bg-brand-50 font-semibold text-brand-800' : 'bg-ink-50'
                          }`}
                        >
                          <span>{tm.player2FullName ?? 'TBD'}</span>
                          <span>{tm.score2 ?? '—'}</span>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>

                {tournament.standings.length > 0 && (
                  <div>
                    <h3 className="mb-2 text-sm font-semibold text-ink-900">{tr('Таблица лидеров турнира')}</h3>
                    <div className="overflow-x-auto rounded-lg border border-ink-100">
                      <table className="w-full text-left text-xs">
                        <thead className="bg-ink-50 text-ink-500">
                          <tr>
                            <th className="px-3 py-2">#</th>
                            <th className="px-3 py-2">{tr('Игрок')}</th>
                            <th className="px-3 py-2">{tr('Матчи')}</th>
                            <th className="px-3 py-2">{tr('Победы')}</th>
                            <th className="px-3 py-2">Win Rate</th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-ink-100">
                          {tournament.standings.map((s) => (
                            <tr key={s.userId}>
                              <td className="px-3 py-2 font-semibold">{s.rank}</td>
                              <td className="px-3 py-2">
                                <Link to={`/players/${s.userId}`} className="font-medium hover:text-accent-ink">
                                  {s.fullName}
                                </Link>
                              </td>
                              <td className="px-3 py-2">{s.matchesPlayed}</td>
                              <td className="px-3 py-2">{s.wins}</td>
                              <td className="px-3 py-2">{s.winRate.toFixed(0)}%</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </div>
                )}
              </CardBody>
            </Card>
          )}
        </div>

        {/* Чат участников (SignalR в реальном времени) */}
        <div className="lg:col-span-1">
          {isParticipant ? (
            <MeetingChatCard meetingId={id} />
          ) : (
            <Card>
              <CardHeader title={tr('Чат участников')} />
              <CardBody>
                <p className="text-sm text-ink-500">{tr('Чат доступен только подтверждённым участникам встречи.')}</p>
              </CardBody>
            </Card>
          )}
        </div>
      </div>

      {inviteOpen && <InviteModal meetingId={id} onClose={() => setInviteOpen(false)} />}
      {streamOpen && <StreamModal meetingId={id} currentUrl={meeting.streamUrl} onClose={() => setStreamOpen(false)} />}
      {qrOpen && <StreamQrModal meetingId={id} onClose={() => setQrOpen(false)} />}
      {tournamentOpen && <CreateTournamentModal meetingId={id} defaultName={meeting.title ?? tr('Турнир')} onClose={() => setTournamentOpen(false)} />}
      {scoringMatch && <RecordScoreModal match={scoringMatch} meetingId={id} onClose={() => setScoringMatch(null)} />}
    </Container>
  );
}

function MeetingChatCard({ meetingId }: { meetingId: string }) {
  const { user, hasRole } = useAuth();
  const [messages, setMessages] = useState<GetMeetingMessageDTOs[]>([]);
  const [text, setText] = useState('');
  const [connected, setConnected] = useState(false);
  const bottomRef = useRef<HTMLDivElement>(null);

  const historyQuery = useQuery({
    queryKey: queryKeys.meetingMessages(meetingId),
    queryFn: () => meetingsApi.messages(meetingId, undefined, 50),
  });

  useEffect(() => {
    if (historyQuery.data) {
      setMessages(historyQuery.data.slice().reverse());
    }
  }, [historyQuery.data]);

  useEffect(() => {
    const token = getAccessToken();
    if (!token) return;
    const hubUrl = (import.meta.env.VITE_HUB_URL as string | undefined) || '/hubs/meeting-chat';
    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl, { accessTokenFactory: () => getAccessToken() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('MessageSent', (msg: GetMeetingMessageDTOs) => {
      setMessages((prev) => (prev.some((m) => m.id === msg.id) ? prev : [...prev, msg]));
    });
    connection.on('MessageDeleted', (payload: { messageId: string }) => {
      setMessages((prev) => prev.filter((m) => m.id !== payload.messageId));
    });

    let active = true;
    connection
      .start()
      .then(() => connection.invoke<boolean>('JoinMeeting', meetingId))
      .then((ok) => {
        if (active) setConnected(Boolean(ok));
      })
      .catch(() => {
        if (active) setConnected(false);
      });

    return () => {
      active = false;
      void connection.invoke('LeaveMeeting', meetingId).catch(() => {});
      void connection.stop();
    };
  }, [meetingId]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages.length]);

  const sendMutation = useMutation({
    mutationFn: (msgText: string) => meetingsApi.sendMessage(meetingId, { text: msgText }),
    onSuccess: (created) => {
      setMessages((prev) => (prev.some((m) => m.id === created.id) ? prev : [...prev, created]));
      setText('');
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (messageId: string) => meetingsApi.deleteMessage(meetingId, messageId),
    onSuccess: (_res, messageId) => {
      setMessages((prev) => prev.filter((m) => m.id !== messageId));
    },
  });

  return (
    <Card className="flex h-[520px] flex-col">
      <CardHeader
        title={tr('Чат участников')}
        action={<Badge tone={connected ? 'success' : 'neutral'}>{connected ? 'Live' : tr('Офлайн')}</Badge>}
      />
      <div className="flex-1 space-y-3 overflow-y-auto p-4">
        {historyQuery.isLoading ? (
          <div className="flex justify-center py-8">
            <Spinner />
          </div>
        ) : messages.length === 0 ? (
          <p className="text-center text-xs text-ink-500">{tr('Сообщений пока нет. Напишите первым!')}</p>
        ) : (
          messages.map((m) => {
            const mine = user?.id === m.userId;
            return (
              <div key={m.id} className={`flex flex-col ${mine ? 'items-end' : 'items-start'}`}>
                <div className={`max-w-[85%] rounded-2xl px-3 py-2 text-sm ${mine ? 'bg-primary text-on-primary' : 'bg-ink-100 text-ink-900'}`}>
                  {!mine && <p className="mb-0.5 text-[11px] font-semibold opacity-75">{m.userFullName}</p>}
                  <p className="break-words">{m.text}</p>
                </div>
                <div className="mt-0.5 flex items-center gap-1.5 text-[10px] text-ink-400">
                  <span>{formatTime(m.createdAt)}</span>
                  {(mine || hasRole('Admin')) && (
                    <button type="button" onClick={() => deleteMutation.mutate(m.id)} aria-label={tr('Удалить сообщение')} className="hover:text-red-600">
                      <Trash2 className="size-3" />
                    </button>
                  )}
                </div>
              </div>
            );
          })
        )}
        <div ref={bottomRef} />
      </div>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          if (text.trim()) sendMutation.mutate(text.trim());
        }}
        className="flex gap-2 border-t border-ink-100 p-3"
      >
        <Input value={text} onChange={(e) => setText(e.target.value)} placeholder={tr('Сообщение...')} />
        <Button type="submit" size="sm" loading={sendMutation.isPending} disabled={!text.trim()} aria-label={tr('Отправить')}>
          <Send className="size-4" />
        </Button>
      </form>
    </Card>
  );
}

function InviteModal({ meetingId, onClose }: { meetingId: string; onClose: () => void }) {
  const [query, setQuery] = useState('');
  const [email, setEmail] = useState('');
  const debounced = useDebounce(query, 300);
  const toast = useToast();
  const queryClient = useQueryClient();

  const searchQuery = useQuery({
    queryKey: ['user-search', debounced],
    queryFn: () => usersApi.search(debounced),
    enabled: debounced.trim().length >= 2,
  });

  const invite = useMutation({
    mutationFn: (dto: { email?: string; userId?: string }) => meetingsApi.invite(meetingId, dto),
    onSuccess: () => {
      toast.success(tr('Приглашение отправлено'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(meetingId) });
      setEmail('');
    },
  });

  return (
    <Modal open onClose={onClose} title={tr('Пригласить игроков')}>
      <div className="space-y-5">
        <div className="space-y-2">
          <Field label={tr('Поиск пользователя по имени')}>
            <Input value={query} onChange={(e) => setQuery(e.target.value)} placeholder={tr('Введите минимум 2 символа...')} />
          </Field>
          {searchQuery.data && searchQuery.data.length > 0 && (
            <div className="divide-y divide-ink-100 rounded-lg border border-ink-100">
              {searchQuery.data.map((u) => (
                <div key={u.id} className="flex items-center justify-between p-2.5">
                  <div className="flex items-center gap-2">
                    <Avatar name={u.fullName} url={u.avatarUrl} size="sm" />
                    <span className="text-sm font-medium text-ink-900">{u.fullName}</span>
                  </div>
                  <Button size="sm" variant="secondary" loading={invite.isPending} onClick={() => invite.mutate({ userId: u.id })}>
                    {tr('Пригласить')}
                  </Button>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="space-y-2 border-t border-ink-100 pt-4">
          <Field label={tr('Или пригласить по email')}>
            <div className="flex gap-2">
              <Input type="email" value={email} onChange={(e) => setEmail(e.target.value)} placeholder="player@example.com" />
              <Button disabled={!email.trim()} loading={invite.isPending} onClick={() => invite.mutate({ email: email.trim() })}>
                {tr('Отправить')}
              </Button>
            </div>
          </Field>
        </div>
      </div>
    </Modal>
  );
}

function StreamModal({ meetingId, currentUrl, onClose }: { meetingId: string; currentUrl?: string | null; onClose: () => void }) {
  const [url, setUrl] = useState(currentUrl ?? '');
  const toast = useToast();
  const queryClient = useQueryClient();

  const save = useMutation({
    mutationFn: () => meetingsApi.setStream(meetingId, { streamUrl: url.trim() || null }),
    onSuccess: () => {
      toast.success(tr('Ссылка на трансляцию сохранена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meeting(meetingId) });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title={tr('Трансляция (Twitch / YouTube)')}
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tr('Отмена')}
          </Button>
          <Button loading={save.isPending} onClick={() => save.mutate()}>
            {tr('Сохранить')}
          </Button>
        </>
      }
    >
      <Field label={tr('URL трансляции')} hint={tr('Только https://twitch.tv/... или https://youtube.com/...')}>
        <Input type="url" value={url} onChange={(e) => setUrl(e.target.value)} placeholder="https://twitch.tv/channel" />
      </Field>
    </Modal>
  );
}

function StreamQrModal({ meetingId, onClose }: { meetingId: string; onClose: () => void }) {
  const [qrUrl, setQrUrl] = useState<string | null>(null);

  useEffect(() => {
    let objectUrl: string | null = null;
    meetingsApi
      .streamQr(meetingId)
      .then((blob) => {
        objectUrl = URL.createObjectURL(blob);
        setQrUrl(objectUrl);
      })
      .catch(() => {});
    return () => {
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [meetingId]);

  return (
    <Modal open onClose={onClose} title={tr('QR-код трансляции')} size="sm">
      <div className="flex flex-col items-center gap-3 py-4">
        {qrUrl ? <img src={qrUrl} alt={tr('QR-код стрима')} className="size-56 rounded-xl border border-ink-100" /> : <Spinner />}
        <p className="text-center text-xs text-ink-500">{tr('Отсканируйте QR-код на телефоне, чтобы открыть трансляцию матча.')}</p>
      </div>
    </Modal>
  );
}

function CreateTournamentModal({ meetingId, defaultName, onClose }: { meetingId: string; defaultName: string; onClose: () => void }) {
  const [name, setName] = useState(defaultName);
  const [format, setFormat] = useState('single_elimination');
  const toast = useToast();
  const queryClient = useQueryClient();

  const create = useMutation({
    mutationFn: () => cybersportApi.createTournament({ matchId: meetingId, name: name.trim(), format }),
    onSuccess: () => {
      toast.success(tr('Турнирная сетка сформирована!'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meetingTournament(meetingId) });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title={tr('Создать турнирную сетку')}
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tr('Отмена')}
          </Button>
          <Button loading={create.isPending} disabled={!name.trim()} onClick={() => create.mutate()}>
            {tr('Создать')}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label={tr('Название турнира')} required>
          <Input value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field label={tr('Формат сетки')} required>
          <Select value={format} onChange={(e) => setFormat(e.target.value)}>
            {Object.entries(bracketFormats).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </Select>
        </Field>
      </div>
    </Modal>
  );
}

function RecordScoreModal({
  match,
  meetingId,
  onClose,
}: {
  match: GetTournamentMatchDTOs;
  meetingId: string;
  onClose: () => void;
}) {
  const [score1, setScore1] = useState('0');
  const [score2, setScore2] = useState('0');
  const [p1k, setP1k] = useState('');
  const [p1d, setP1d] = useState('');
  const [p1a, setP1a] = useState('');
  const [p2k, setP2k] = useState('');
  const [p2d, setP2d] = useState('');
  const [p2a, setP2a] = useState('');
  const toast = useToast();
  const queryClient = useQueryClient();

  const num = (v: string) => (v === '' ? null : Number(v));

  const save = useMutation({
    mutationFn: () =>
      cybersportApi.recordScore(match.id, {
        score1: Number(score1),
        score2: Number(score2),
        player1Kills: num(p1k),
        player1Deaths: num(p1d),
        player1Assists: num(p1a),
        player2Kills: num(p2k),
        player2Deaths: num(p2d),
        player2Assists: num(p2a),
      }),
    onSuccess: () => {
      toast.success(tr('Результат матча записан'));
      queryClient.invalidateQueries({ queryKey: queryKeys.meetingTournament(meetingId) });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title={tr('Записать счёт матча')}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tr('Отмена')}
          </Button>
          <Button loading={save.isPending} onClick={() => save.mutate()}>
            {tr('Сохранить результат')}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <div className="grid grid-cols-2 gap-4">
          <Field label={match.player1FullName ?? tr('Игрок 1')} required>
            <Input type="number" min={0} value={score1} onChange={(e) => setScore1(e.target.value)} />
          </Field>
          <Field label={match.player2FullName ?? tr('Игрок 2')} required>
            <Input type="number" min={0} value={score2} onChange={(e) => setScore2(e.target.value)} />
          </Field>
        </div>
        <p className="text-xs font-medium text-ink-500">{tr('K / D / A (необязательно, для статистики шутеров)')}</p>
        <div className="grid grid-cols-3 gap-2">
          <Input type="number" min={0} placeholder={tr('И1 Kills')} value={p1k} onChange={(e) => setP1k(e.target.value)} />
          <Input type="number" min={0} placeholder={tr('И1 Deaths')} value={p1d} onChange={(e) => setP1d(e.target.value)} />
          <Input type="number" min={0} placeholder={tr('И1 Assists')} value={p1a} onChange={(e) => setP1a(e.target.value)} />
        </div>
        <div className="grid grid-cols-3 gap-2">
          <Input type="number" min={0} placeholder={tr('И2 Kills')} value={p2k} onChange={(e) => setP2k(e.target.value)} />
          <Input type="number" min={0} placeholder={tr('И2 Deaths')} value={p2d} onChange={(e) => setP2d(e.target.value)} />
          <Input type="number" min={0} placeholder={tr('И2 Assists')} value={p2a} onChange={(e) => setP2a(e.target.value)} />
        </div>
      </div>
    </Modal>
  );
}
