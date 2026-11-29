import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { authApi, ApiError } from '@/shared/api';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { safeInternalPath } from '@/shared/lib/url';
import { Button, Container, Field, InlineError, Input, Select, useToast } from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';
import { themePhoto } from '@/shared/lib/photos';
import { universeOf } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';

function AuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: React.ReactNode }) {
  useDocumentTitle(title);
  const theme = useRouteTheme();
  const sport = universeOf(theme) === 'sport';
  return (
    <Container className="py-8 lg:py-12">
      <div className="card grid overflow-hidden lg:min-h-[620px] lg:grid-cols-2">
        {/* фото-панель в цветах hero текущей темы */}
        <div className="page-banner !m-0 hidden !min-h-0 !rounded-none !border-0 ![clip-path:none] lg:flex">
          <img src={themePhoto(theme)} alt="" aria-hidden className="page-banner-img" />
          <div className="relative max-w-md">
            <p className="label mb-4 text-hero-accent">StadiumHub</p>
            <p className="display text-[clamp(40px,4vw,60px)] leading-[0.95]">
              {sport ? tr('Играй чаще. Бронируй быстрее.') : tr('Твой ПК уже ждёт.')}
            </p>
            <ul className="mt-6 space-y-2 text-[15px] opacity-90">
              <li>✓ {sport ? tr('Свободные слоты на сегодня — в один клик') : tr('Выбор конкретного места на схеме зала')}</li>
              <li>✓ {tr('Онлайн-оплата и бесплатная отмена')}</li>
              <li>✓ {sport ? tr('Открытые встречи и команды рядом') : tr('Лобби 5×5, турниры и ELO-рейтинг')}</li>
            </ul>
          </div>
        </div>
        <div className="flex items-center justify-center px-5 py-10 sm:px-10">
          <div className="w-full max-w-md space-y-6">
            <div>
              <h1 className="display page-title text-ink">{title}</h1>
              {subtitle && <p className="mt-3 text-[15px] text-muted">{subtitle}</p>}
            </div>
            {children}
          </div>
        </div>
      </div>
    </Container>
  );
}

const loginSchema = z.object({
  email: z.string().email(tr('Введите корректный email')),
  password: z.string().min(1, tr('Введите пароль')),
});

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [serverError, setServerError] = useState<unknown>(null);

  const form = useForm<z.infer<typeof loginSchema>>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    try {
      await login(values);
      navigate(safeInternalPath(params.get('returnUrl'), '/'), { replace: true });
    } catch (err) {
      setServerError(err);
    }
  });

  return (
    <AuthShell title={tr('Вход в StadiumHub')} subtitle={tr('Войдите, чтобы бронировать площадки и участвовать во встречах')}>
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" autoComplete="email" placeholder="you@example.com" {...form.register('email')} />
        </Field>
        <Field label={tr('Пароль')} required error={form.formState.errors.password?.message}>
          <Input type="password" autoComplete="current-password" {...form.register('password')} />
        </Field>
        <div className="flex justify-end">
          <Link to="/forgot-password" className="text-xs font-medium text-accent-ink hover:underline">
            {tr('Забыли пароль?')}
          </Link>
        </div>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          {tr('Войти')}
        </Button>
        <p className="text-center text-sm text-ink-500">
          {tr('Нет аккаунта?')}{' '}
          <Link to="/register" className="font-medium text-accent-ink hover:underline">
            {tr('Зарегистрироваться')}
          </Link>
        </p>
      </form>
    </AuthShell>
  );
}

const registerSchema = z.object({
  fullName: z.string().min(2, tr('Минимум 2 символа')).max(100),
  email: z.string().email(tr('Введите корректный email')),
  phoneNumber: z.string().min(7, tr('Введите номер телефона')),
  password: z.string().min(6, tr('Минимум 6 символов')),
  role: z.enum(['User', 'Manager']),
});

export function RegisterPage() {
  const navigate = useNavigate();
  const toast = useToast();
  const [serverError, setServerError] = useState<unknown>(null);

  const form = useForm<z.infer<typeof registerSchema>>({
    resolver: zodResolver(registerSchema),
    defaultValues: { fullName: '', email: '', phoneNumber: '', password: '', role: 'User' },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    try {
      await authApi.register(values);
      toast.success(tr('Регистрация прошла успешно! Подтвердите email или войдите.'));
      navigate(`/login`, { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        for (const [field, msg] of Object.entries(err.fieldErrors)) {
          if (field in values) {
            form.setError(field as keyof z.infer<typeof registerSchema>, { message: msg });
          }
        }
      }
      setServerError(err);
    }
  });

  return (
    <AuthShell title={tr('Регистрация')} subtitle={tr('Создайте аккаунт игрока или владельца площадки')}>
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label={tr('Имя и фамилия')} required error={form.formState.errors.fullName?.message}>
          <Input autoComplete="name" placeholder={tr('Иван Иванов')} {...form.register('fullName')} />
        </Field>
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" autoComplete="email" placeholder="you@example.com" {...form.register('email')} />
        </Field>
        <Field label={tr('Телефон')} required error={form.formState.errors.phoneNumber?.message}>
          <Input type="tel" autoComplete="tel" placeholder="+998 90 123 45 67" {...form.register('phoneNumber')} />
        </Field>
        <Field label={tr('Роль')} required error={form.formState.errors.role?.message}>
          <Select {...form.register('role')}>
            <option value="User">{tr('Пользователь (бронирование и игры)')}</option>
            <option value="Manager">{tr('Владелец стадиона / компьютерного клуба')}</option>
          </Select>
        </Field>
        <Field label={tr('Пароль')} required hint={tr('Минимум 6 символов, заглавная буква и цифра')} error={form.formState.errors.password?.message}>
          <Input type="password" autoComplete="new-password" {...form.register('password')} />
        </Field>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          {tr('Создать аккаунт')}
        </Button>
        <p className="text-center text-sm text-ink-500">
          {tr('Уже есть аккаунт?')}{' '}
          <Link to="/login" className="font-medium text-accent-ink hover:underline">
            {tr('Войти')}
          </Link>
        </p>
      </form>
    </AuthShell>
  );
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('');
  const [sent, setSent] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<unknown>(null);

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      await authApi.forgotPassword(email.trim());
      setSent(true);
    } catch (err) {
      setError(err);
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthShell title={tr('Восстановление пароля')} subtitle={tr('Мы отправим инструкции на указанный email')}>
      {sent ? (
        <div className="space-y-4 text-center">
          <p className="text-sm text-ink-700">
            {tr('Если аккаунт с адресом')}{' '}<strong>{email}</strong> {tr('существует, мы отправили письмо с кодом для сброса пароля.')}
          </p>
          <Link to={`/reset-password?email=${encodeURIComponent(email)}`} className="block text-sm font-medium text-accent-ink hover:underline">
            {tr('Ввести код и задать новый пароль →')}
          </Link>
        </div>
      ) : (
        <form onSubmit={onSubmit} className="space-y-4">
          <InlineError error={error} />
          <Field label="Email" required>
            <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} placeholder="you@example.com" />
          </Field>
          <Button type="submit" className="w-full" loading={loading}>
            {tr('Отправить письмо')}
          </Button>
          <p className="text-center text-sm">
            <Link to="/login" className="text-accent-ink hover:underline">
              {tr('Вернуться ко входу')}
            </Link>
          </p>
        </form>
      )}
    </AuthShell>
  );
}

const resetSchema = z.object({
  email: z.string().email(tr('Введите корректный email')),
  token: z.string().min(1, tr('Введите токен из письма')),
  newPassword: z.string().min(6, tr('Минимум 6 символов')),
});

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const toast = useToast();
  const [serverError, setServerError] = useState<unknown>(null);

  const form = useForm<z.infer<typeof resetSchema>>({
    resolver: zodResolver(resetSchema),
    defaultValues: {
      email: params.get('email') ?? '',
      token: params.get('token') ?? '',
      newPassword: '',
    },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setServerError(null);
    try {
      await authApi.resetPassword(values);
      toast.success(tr('Пароль успешно изменён'));
      navigate('/login', { replace: true });
    } catch (err) {
      setServerError(err);
    }
  });

  return (
    <AuthShell title={tr('Новый пароль')}>
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" {...form.register('email')} />
        </Field>
        <Field label={tr('Токен из письма')} required error={form.formState.errors.token?.message}>
          <Input {...form.register('token')} />
        </Field>
        <Field label={tr('Новый пароль')} required error={form.formState.errors.newPassword?.message}>
          <Input type="password" autoComplete="new-password" {...form.register('newPassword')} />
        </Field>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          {tr('Сохранить пароль')}
        </Button>
      </form>
    </AuthShell>
  );
}

export function ConfirmEmailPage() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const toast = useToast();
  const [email, setEmail] = useState(params.get('email') ?? '');
  const [token, setToken] = useState(params.get('token') ?? '');
  const [loading, setLoading] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState<unknown>(null);

  const onConfirm = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      await authApi.confirmEmail({ email: email.trim(), token: token.trim() });
      toast.success(tr('Email подтверждён! Теперь можно войти.'));
      navigate('/login', { replace: true });
    } catch (err) {
      setError(err);
    } finally {
      setLoading(false);
    }
  };

  const onResend = async () => {
    if (!email.trim()) return;
    setResending(true);
    try {
      await authApi.resendConfirmation(email.trim());
      toast.success(tr('Письмо с подтверждением отправлено повторно'));
    } catch (err) {
      toast.error(err);
    } finally {
      setResending(false);
    }
  };

  return (
    <AuthShell title={tr('Подтверждение email')}>
      <form onSubmit={onConfirm} className="space-y-4">
        <InlineError error={error} />
        <Field label="Email" required>
          <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
        </Field>
        <Field label={tr('Код подтверждения')} required>
          <Input required value={token} onChange={(e) => setToken(e.target.value)} />
        </Field>
        <Button type="submit" className="w-full" loading={loading}>
          {tr('Подтвердить')}
        </Button>
        <Button type="button" variant="outline" className="w-full" loading={resending} onClick={onResend}>
          {tr('Отправить письмо повторно')}
        </Button>
      </form>
    </AuthShell>
  );
}
