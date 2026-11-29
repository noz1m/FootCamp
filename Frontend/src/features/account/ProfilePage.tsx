import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Camera } from 'lucide-react';
import { authApi, usersApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { formatDate } from '@/shared/lib/format';
import {
  Avatar,
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  Container,
  Field,
  InlineError,
  Input,
  PageHeader,
  useToast,
} from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function ProfilePage() {
  const { profile } = useAuth();
  const queryClient = useQueryClient();
  const toast = useToast();

  const [fullName, setFullName] = useState(profile?.fullName ?? '');
  const [phoneNumber, setPhoneNumber] = useState(profile?.phoneNumber ?? '');
  const [email, setEmail] = useState(profile?.email ?? '');

  const [oldPassword, setOldPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [pwError, setPwError] = useState<string | null>(null);

  useEffect(() => {
    if (!profile) return;
    setFullName(profile.fullName);
    setPhoneNumber(profile.phoneNumber ?? '');
    setEmail(profile.email);
  }, [profile]);

  const updateProfile = useMutation({
    mutationFn: () =>
      usersApi.updateMe({
        fullName: fullName.trim() || null,
        phoneNumber: phoneNumber.trim() || null,
        email: email.trim() || null,
      }),
    onSuccess: (updated) => {
      queryClient.setQueryData(queryKeys.me, updated);
      toast.success(tr('Профиль обновлён'));
    },
  });

  const uploadAvatar = useMutation({
    mutationFn: (file: File) => usersApi.uploadAvatar(file),
    onSuccess: (updated) => {
      queryClient.setQueryData(queryKeys.me, updated);
      toast.success(tr('Аватар обновлён'));
    },
  });

  const changePassword = useMutation({
    mutationFn: () => authApi.changePassword({ oldPassword, newPassword, confirmPassword }),
    onSuccess: () => {
      toast.success(tr('Пароль успешно изменён'));
      setOldPassword('');
      setNewPassword('');
      setConfirmPassword('');
      setPwError(null);
    },
  });

  const onPasswordSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (newPassword !== confirmPassword) {
      setPwError(tr('Пароли не совпадают'));
      return;
    }
    setPwError(null);
    changePassword.mutate();
  };

  return (
    <Container className="pb-12">
      <PageHeader variant="compact" title={tr('Настройки профиля')} subtitle={tr('Управляйте личными данными, аватаром и безопасностью')} />

      <div className="grid gap-6 lg:grid-cols-3">
        <Card>
          <CardBody className="flex flex-col items-center gap-4 text-center">
            <Avatar name={profile?.fullName} url={profile?.avatarUrl} size="lg" />
            <div>
              <p className="font-semibold text-ink-900">{profile?.fullName ?? '…'}</p>
              <p className="text-sm text-ink-500">{profile?.email}</p>
              <div className="mt-2 flex flex-wrap justify-center gap-1.5">
                <Badge tone="info">{profile?.role}</Badge>
                <Badge tone={profile?.emailConfirmed ? 'success' : 'warning'}>
                  {profile?.emailConfirmed ? tr('Email подтверждён') : tr('Email не подтверждён')}
                </Badge>
              </div>
              {profile?.createdAt && <p className="mt-2 text-xs text-ink-500">{tr('В системе с')}{' '}{formatDate(profile.createdAt)}</p>}
            </div>
            <label className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-ink-300 px-3 py-2 text-sm font-medium text-ink-700 hover:bg-ink-50">
              <Camera className="size-4" />
              {uploadAvatar.isPending ? tr('Загрузка…') : tr('Сменить аватар')}
              <input
                type="file"
                accept="image/*"
                className="hidden"
                disabled={uploadAvatar.isPending}
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) uploadAvatar.mutate(file);
                }}
              />
            </label>
          </CardBody>
        </Card>

        <div className="space-y-6 lg:col-span-2">
          <Card>
            <CardHeader title={tr('Личные данные')} />
            <CardBody>
              <form
                onSubmit={(e) => {
                  e.preventDefault();
                  updateProfile.mutate();
                }}
                className="space-y-4"
              >
                <Field label={tr('Имя и фамилия')} required>
                  <Input required value={fullName} onChange={(e) => setFullName(e.target.value)} />
                </Field>
                <div className="grid gap-4 sm:grid-cols-2">
                  <Field label="Email" required>
                    <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
                  </Field>
                  <Field label={tr('Телефон')}>
                    <Input type="tel" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} />
                  </Field>
                </div>
                <div className="flex justify-end">
                  <Button type="submit" loading={updateProfile.isPending}>
                    {tr('Сохранить изменения')}
                  </Button>
                </div>
              </form>
            </CardBody>
          </Card>

          <Card>
            <CardHeader title={tr('Смена пароля')} />
            <CardBody>
              <form onSubmit={onPasswordSubmit} className="space-y-4">
                {pwError && <InlineError error={new Error(pwError)} />}
                <Field label={tr('Текущий пароль')} required>
                  <Input type="password" required value={oldPassword} onChange={(e) => setOldPassword(e.target.value)} />
                </Field>
                <div className="grid gap-4 sm:grid-cols-2">
                  <Field label={tr('Новый пароль')} required>
                    <Input type="password" required minLength={6} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
                  </Field>
                  <Field label={tr('Повторите новый пароль')} required>
                    <Input
                      type="password"
                      required
                      minLength={6}
                      value={confirmPassword}
                      onChange={(e) => setConfirmPassword(e.target.value)}
                    />
                  </Field>
                </div>
                <div className="flex justify-end">
                  <Button type="submit" loading={changePassword.isPending}>
                    {tr('Обновить пароль')}
                  </Button>
                </div>
              </form>
            </CardBody>
          </Card>
        </div>
      </div>
    </Container>
  );
}
