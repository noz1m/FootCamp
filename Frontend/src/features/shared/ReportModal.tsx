import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { reportsApi } from '@/shared/api';
import { reportReasons } from '@/shared/lib/labels';
import { Button, Field, Modal, Select, Textarea, useToast } from '@/shared/ui';

export function ReportModal({
  open,
  onClose,
  entityType,
  entityId,
  title = 'Пожаловаться',
}: {
  open: boolean;
  onClose: () => void;
  entityType: 'stadium' | 'review' | 'user';
  entityId: string;
  title?: string;
}) {
  const [reason, setReason] = useState('spam');
  const [description, setDescription] = useState('');
  const toast = useToast();
  const queryClient = useQueryClient();

  const submit = useMutation({
    mutationFn: () => reportsApi.create({ entityType, entityId, reason, description: description.trim() || null }),
    onSuccess: () => {
      toast.success('Жалоба отправлена на рассмотрение модераторам');
      queryClient.invalidateQueries({ queryKey: ['my-reports'] });
      setDescription('');
      onClose();
    },
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={title}
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            Отмена
          </Button>
          <Button variant="danger" loading={submit.isPending} onClick={() => submit.mutate()}>
            Отправить жалобу
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label="Причина жалобы" required>
          <Select value={reason} onChange={(e) => setReason(e.target.value)}>
            {Object.entries(reportReasons).map(([k, label]) => (
              <option key={k} value={k}>
                {label}
              </option>
            ))}
          </Select>
        </Field>
        <Field label="Комментарий" hint="Опишите проблему подробнее (необязательно)">
          <Textarea value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Что именно нарушено?" />
        </Field>
      </div>
    </Modal>
  );
}
