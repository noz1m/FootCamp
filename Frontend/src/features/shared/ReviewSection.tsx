import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Flag, ImagePlus, MessageSquareReply, Pencil, Trash2 } from 'lucide-react';
import { bookingsApi, reviewsApi, type GetReviewDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { formatDate } from '@/shared/lib/format';
import { safeMediaUrl } from '@/shared/lib/url';
import {
  Avatar,
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  EmptyState,
  ErrorState,
  Field,
  Modal,
  Pagination,
  Select,
  Spinner,
  StarInput,
  Stars,
  Textarea,
  useConfirm,
  useToast,
} from '@/shared/ui';
import { ReportModal } from './ReportModal';
import { tr } from '@/shared/i18n/tr';

export function ReviewSection({
  stadiumId,
  ownerId,
  isClub = false,
}: {
  stadiumId: string;
  ownerId: string;
  isClub?: boolean;
}) {
  const { status, user, hasRole } = useAuth();
  const queryClient = useQueryClient();
  const toast = useToast();
  const confirm = useConfirm();

  const [page, setPage] = useState(1);
  const [minRating, setMinRating] = useState<string>('');
  const [sortBy, setSortBy] = useState<'date' | 'rating'>('date');
  const [createOpen, setCreateOpen] = useState(false);
  const [editing, setEditing] = useState<GetReviewDTOs | null>(null);
  const [respondingTo, setRespondingTo] = useState<GetReviewDTOs | null>(null);
  const [reportingId, setReportingId] = useState<string | null>(null);

  const isOwner = user?.id === ownerId || hasRole('Admin');

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: [...queryKeys.stadiumReviews(stadiumId, page), minRating, sortBy],
    queryFn: () =>
      reviewsApi.forStadium(stadiumId, {
        pageNumber: page,
        pageSize: 10,
        minRating: minRating ? Number(minRating) : undefined,
        sortBy,
        sortDescending: true,
      }),
  });

  // Завершённые бронирования пользователя для привязки отзыва
  const { data: pastBookings } = useQuery({
    queryKey: ['my-bookings', 'past-for-review', stadiumId],
    queryFn: () => bookingsApi.past({ pageNumber: 1, pageSize: 50 }),
    enabled: status === 'authenticated' && createOpen,
  });

  const stadiumBookings = (pastBookings?.items ?? []).filter((b) => b.stadiumId === stadiumId && b.status !== 'cancelled');

  const removeMutation = useMutation({
    mutationFn: (id: string) => reviewsApi.remove(id),
    onSuccess: () => {
      toast.success(tr('Отзыв удалён'));
      queryClient.invalidateQueries({ queryKey: ['public', 'stadium-reviews', stadiumId] });
      queryClient.invalidateQueries({ queryKey: queryKeys.stadium(stadiumId) });
      queryClient.invalidateQueries({ queryKey: queryKeys.club(stadiumId) });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Отзывы')}
        subtitle={data ? tr('Всего: {0}', data.totalRecords) : undefined}
        action={
          status === 'authenticated' && (
            <Button size="sm" onClick={() => setCreateOpen(true)}>
              {tr('Написать отзыв')}
            </Button>
          )
        }
      />
      <CardBody className="space-y-4">
        <div className="flex flex-wrap gap-3">
          <Select
            aria-label={tr('Фильтр по рейтингу')}
            className="w-44"
            value={minRating}
            onChange={(e) => {
              setMinRating(e.target.value);
              setPage(1);
            }}
          >
            <option value="">{tr('Любая оценка')}</option>
            <option value="5">{tr('Только 5 звёзд')}</option>
            <option value="4">{tr('От 4 звёзд')}</option>
            <option value="3">{tr('От 3 звёзд')}</option>
          </Select>
          <Select
            aria-label={tr('Сортировка отзывов')}
            className="w-48"
            value={sortBy}
            onChange={(e) => {
              setSortBy(e.target.value as 'date' | 'rating');
              setPage(1);
            }}
          >
            <option value="date">{tr('Сначала новые')}</option>
            <option value="rating">{tr('Сначала с высоким рейтингом')}</option>
          </Select>
        </div>

        {isLoading ? (
          <div className="flex justify-center py-8">
            <Spinner />
          </div>
        ) : error ? (
          <ErrorState error={error} onRetry={refetch} />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title={tr('Отзывов пока нет')} description={tr('Станьте первым, кто поделится впечатлениями после посещения.')} />
        ) : (
          <div className="divide-y divide-ink-100">
            {data.items.map((review) => {
              const isAuthor = user?.id === review.userId;
              return (
                <article key={review.id} className="space-y-3 py-4 first:pt-0 last:pb-0">
                  <div className="flex items-start justify-between gap-3">
                    <div className="flex items-center gap-3">
                      <Avatar name={review.userFullName} size="sm" />
                      <div>
                        <p className="text-sm font-medium text-ink-900">{review.userFullName}</p>
                        <div className="flex flex-wrap items-center gap-2">
                          <Stars value={review.rating} />
                          <span className="text-xs text-ink-500">{formatDate(review.createdAt)}</span>
                        </div>
                      </div>
                    </div>
                    <div className="flex items-center gap-1">
                      {isAuthor && (
                        <>
                          <Button variant="ghost" size="sm" onClick={() => setEditing(review)} aria-label={tr('Редактировать отзыв')}>
                            <Pencil className="size-4" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="sm"
                            aria-label={tr('Удалить отзыв')}
                            onClick={async () => {
                              const ok = await confirm({ title: tr('Удалить отзыв?'), danger: true, confirmText: tr('Удалить') });
                              if (ok) removeMutation.mutate(review.id);
                            }}
                          >
                            <Trash2 className="size-4 text-red-600" />
                          </Button>
                        </>
                      )}
                      {isOwner && !review.ownerResponse && (
                        <Button variant="outline" size="sm" onClick={() => setRespondingTo(review)} icon={<MessageSquareReply className="size-3.5" />}>
                          {tr('Ответить')}
                        </Button>
                      )}
                      {status === 'authenticated' && !isAuthor && (
                        <Button variant="ghost" size="sm" onClick={() => setReportingId(review.id)} aria-label={tr('Пожаловаться на отзыв')}>
                          <Flag className="size-4 text-ink-500" />
                        </Button>
                      )}
                    </div>
                  </div>

                  {(review.pcQualityRating || review.atmosphereRating) && (
                    <div className="flex flex-wrap gap-2">
                      {review.pcQualityRating && <Badge tone="info">{tr('Качество ПК:')}{' '}{review.pcQualityRating}/5</Badge>}
                      {review.atmosphereRating && <Badge tone="info">{tr('Атмосфера:')}{' '}{review.atmosphereRating}/5</Badge>}
                    </div>
                  )}

                  {review.comment && <p className="whitespace-pre-line text-sm text-ink-700">{review.comment}</p>}

                  {review.photoUrls.length > 0 && (
                    <div className="flex flex-wrap gap-2">
                      {review.photoUrls.map((u, idx) => {
                        const safe = safeMediaUrl(u);
                        return safe ? (
                          <a key={idx} href={safe} target="_blank" rel="noreferrer" className="overflow-hidden rounded-lg border border-ink-100">
                            <img src={safe} alt={tr('Фото к отзыву')} loading="lazy" className="h-20 w-24 object-cover" />
                          </a>
                        ) : null;
                      })}
                    </div>
                  )}

                  {review.ownerResponse && (
                    <div className="rounded-lg border border-brand-100 bg-brand-50/50 p-3 text-sm">
                      <p className="text-xs font-semibold text-brand-800">{tr('Ответ владельца')}</p>
                      <p className="mt-1 text-ink-700">{review.ownerResponse}</p>
                    </div>
                  )}
                </article>
              );
            })}
          </div>
        )}

        {data && <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />}
      </CardBody>

      <ReviewFormModal
        open={createOpen || editing !== null}
        onClose={() => {
          setCreateOpen(false);
          setEditing(null);
        }}
        stadiumId={stadiumId}
        isClub={isClub}
        editing={editing}
        bookings={stadiumBookings}
      />

      {respondingTo && (
        <OwnerResponseModal
          review={respondingTo}
          stadiumId={stadiumId}
          onClose={() => setRespondingTo(null)}
        />
      )}

      {reportingId && (
        <ReportModal
          open
          onClose={() => setReportingId(null)}
          entityType="review"
          entityId={reportingId}
          title={tr('Пожаловаться на отзыв')}
        />
      )}
    </Card>
  );
}

function ReviewFormModal({
  open,
  onClose,
  stadiumId,
  isClub,
  editing,
  bookings,
}: {
  open: boolean;
  onClose: () => void;
  stadiumId: string;
  isClub: boolean;
  editing: GetReviewDTOs | null;
  bookings: { id: string; startTime: string }[];
}) {
  const [rating, setRating] = useState(editing?.rating ?? 5);
  const [pcQualityRating, setPcQualityRating] = useState(editing?.pcQualityRating ?? 5);
  const [atmosphereRating, setAtmosphereRating] = useState(editing?.atmosphereRating ?? 5);
  const [comment, setComment] = useState(editing?.comment ?? '');
  const [bookingId, setBookingId] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const toast = useToast();
  const queryClient = useQueryClient();

  const save = useMutation({
    mutationFn: async () => {
      if (editing) {
        return reviewsApi.update(editing.id, {
          rating,
          comment: comment.trim() || null,
          pcQualityRating: isClub ? pcQualityRating : null,
          atmosphereRating: isClub ? atmosphereRating : null,
        });
      }
      const created = await reviewsApi.create({
        stadiumId,
        bookingId: bookingId || bookings[0]?.id || null,
        rating,
        comment: comment.trim() || null,
        pcQualityRating: isClub ? pcQualityRating : null,
        atmosphereRating: isClub ? atmosphereRating : null,
      });
      if (files.length > 0) {
        await reviewsApi.uploadPhotos(created.id, files);
      }
      return created;
    },
    onSuccess: () => {
      toast.success(editing ? tr('Отзыв обновлён') : tr('Отзыв опубликован'));
      queryClient.invalidateQueries({ queryKey: ['public', 'stadium-reviews', stadiumId] });
      queryClient.invalidateQueries({ queryKey: queryKeys.stadium(stadiumId) });
      queryClient.invalidateQueries({ queryKey: queryKeys.club(stadiumId) });
      queryClient.invalidateQueries({ queryKey: ['my-reviews'] });
      setFiles([]);
      onClose();
    },
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={editing ? tr('Редактировать отзыв') : tr('Новый отзыв')}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tr('Отмена')}
          </Button>
          <Button loading={save.isPending} onClick={() => save.mutate()}>
            {editing ? tr('Сохранить') : tr('Опубликовать')}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        {!editing && bookings.length > 0 && (
          <Field label={tr('Бронирование')}>
            <Select value={bookingId || bookings[0]?.id || ''} onChange={(e) => setBookingId(e.target.value)}>
              {bookings.map((b) => (
                <option key={b.id} value={b.id}>
                  {tr('Посещение от')}{' '}{formatDate(b.startTime)}
                </option>
              ))}
            </Select>
          </Field>
        )}
        <div className="space-y-1.5">
          <span className="block text-sm font-medium text-ink-700">{tr('Общая оценка')}</span>
          <StarInput value={rating} onChange={setRating} label={tr('Общая оценка')} />
        </div>
        {isClub && (
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <span className="block text-sm font-medium text-ink-700">{tr('Качество ПК')}</span>
              <StarInput value={pcQualityRating} onChange={setPcQualityRating} label={tr('Качество ПК')} />
            </div>
            <div className="space-y-1.5">
              <span className="block text-sm font-medium text-ink-700">{tr('Атмосфера')}</span>
              <StarInput value={atmosphereRating} onChange={setAtmosphereRating} label={tr('Атмосфера')} />
            </div>
          </div>
        )}
        <Field label={tr('Комментарий')}>
          <Textarea value={comment} onChange={(e) => setComment(e.target.value)} placeholder={tr('Поделитесь впечатлениями...')} />
        </Field>
        {!editing && (
          <div className="space-y-1.5">
            <label className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-ink-300 px-3 py-2 text-sm text-ink-700 hover:bg-ink-50">
              <ImagePlus className="size-4" />
              {tr('Прикрепить фото (')}{files.length})
              <input
                type="file"
                accept="image/*"
                multiple
                className="hidden"
                onChange={(e) => setFiles(Array.from(e.target.files ?? []).slice(0, 5))}
              />
            </label>
          </div>
        )}
      </div>
    </Modal>
  );
}

function OwnerResponseModal({
  review,
  stadiumId,
  onClose,
}: {
  review: GetReviewDTOs;
  stadiumId: string;
  onClose: () => void;
}) {
  const [response, setResponse] = useState('');
  const toast = useToast();
  const queryClient = useQueryClient();

  const submit = useMutation({
    mutationFn: () => reviewsApi.respond(review.id, { response: response.trim() }),
    onSuccess: () => {
      toast.success(tr('Ответ опубликован'));
      queryClient.invalidateQueries({ queryKey: ['public', 'stadium-reviews', stadiumId] });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title={tr('Ответ владельца на отзыв')}
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tr('Отмена')}
          </Button>
          <Button loading={submit.isPending} disabled={!response.trim()} onClick={() => submit.mutate()}>
            {tr('Опубликовать ответ')}
          </Button>
        </>
      }
    >
      <Field label={tr('Ваш ответ')} required>
        <Textarea value={response} onChange={(e) => setResponse(e.target.value)} placeholder={tr('Поблагодарите гостя или поясните ситуацию...')} />
      </Field>
    </Modal>
  );
}
