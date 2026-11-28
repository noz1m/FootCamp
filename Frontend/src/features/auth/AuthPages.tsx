import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { authApi, ApiError } from '@/shared/api';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { safeInternalPath } from '@/shared/lib/url';
import { Button, Card, CardBody, Container, Field, InlineError, Input, Select, useToast } from '@/shared/ui';

function AuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: React.ReactNode }) {
  useDocumentTitle(title);
  return (
    <Container className="flex min-h-[75vh] items-center justify-center py-10">
      <div className="w-full max-w-md space-y-6">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-ink-900">{title}</h1>
          {subtitle && <p className="mt-1 text-sm text-ink-500">{subtitle}</p>}
        </div>
        <Card>
          <CardBody>{children}</CardBody>
        </Card>
      </div>
    </Container>
  );
}

const loginSchema = z.object({
  email: z.string().email('Введите корректный email'),
  password: z.string().min(1, 'Введите пароль'),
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
    <AuthShell title="Вход в StadiumHub" subtitle="Войдите, чтобы бронировать площадки и участвовать во встречах">
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" autoComplete="email" placeholder="you@example.com" {...form.register('email')} />
        </Field>
        <Field label="Пароль" required error={form.formState.errors.password?.message}>
          <Input type="password" autoComplete="current-password" {...form.register('password')} />
        </Field>
        <div className="flex justify-end">
          <Link to="/forgot-password" className="text-xs font-medium text-brand-600 hover:underline">
            Забыли пароль?
          </Link>
        </div>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          Войти
        </Button>
        <p className="text-center text-sm text-ink-500">
          Нет аккаунта?{' '}
          <Link to="/register" className="font-medium text-brand-600 hover:underline">
            Зарегистрироваться
          </Link>
        </p>
      </form>
    </AuthShell>
  );
}

const registerSchema = z.object({
  fullName: z.string().min(2, 'Минимум 2 символа').max(100),
  email: z.string().email('Введите корректный email'),
  phoneNumber: z.string().min(7, 'Введите номер телефона'),
  password: z.string().min(6, 'Минимум 6 символов'),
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
      toast.success('Регистрация прошла успешно! Подтвердите email или войдите.');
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
    <AuthShell title="Регистрация" subtitle="Создайте аккаунт игрока или владельца площадки">
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label="Имя и фамилия" required error={form.formState.errors.fullName?.message}>
          <Input autoComplete="name" placeholder="Иван Иванов" {...form.register('fullName')} />
        </Field>
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" autoComplete="email" placeholder="you@example.com" {...form.register('email')} />
        </Field>
        <Field label="Телефон" required error={form.formState.errors.phoneNumber?.message}>
          <Input type="tel" autoComplete="tel" placeholder="+998 90 123 45 67" {...form.register('phoneNumber')} />
        </Field>
        <Field label="Роль" required error={form.formState.errors.role?.message}>
          <Select {...form.register('role')}>
            <option value="User">Пользователь (бронирование и игры)</option>
            <option value="Manager">Владелец стадиона / компьютерного клуба</option>
          </Select>
        </Field>
        <Field label="Пароль" required hint="Минимум 6 символов, заглавная буква и цифра" error={form.formState.errors.password?.message}>
          <Input type="password" autoComplete="new-password" {...form.register('password')} />
        </Field>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          Создать аккаунт
        </Button>
        <p className="text-center text-sm text-ink-500">
          Уже есть аккаунт?{' '}
          <Link to="/login" className="font-medium text-brand-600 hover:underline">
            Войти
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
    <AuthShell title="Восстановление пароля" subtitle="Мы отправим инструкции на указанный email">
      {sent ? (
        <div className="space-y-4 text-center">
          <p className="text-sm text-ink-700">
            Если аккаунт с адресом <strong>{email}</strong> существует, мы отправили письмо с кодом для сброса пароля.
          </p>
          <Link to={`/reset-password?email=${encodeURIComponent(email)}`} className="block text-sm font-medium text-brand-600 hover:underline">
            Ввести код и задать новый пароль →
          </Link>
        </div>
      ) : (
        <form onSubmit={onSubmit} className="space-y-4">
          <InlineError error={error} />
          <Field label="Email" required>
            <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} placeholder="you@example.com" />
          </Field>
          <Button type="submit" className="w-full" loading={loading}>
            Отправить письмо
          </Button>
          <p className="text-center text-sm">
            <Link to="/login" className="text-brand-600 hover:underline">
              Вернуться ко входу
            </Link>
          </p>
        </form>
      )}
    </AuthShell>
  );
}

const resetSchema = z.object({
  email: z.string().email('Введите корректный email'),
  token: z.string().min(1, 'Введите токен из письма'),
  newPassword: z.string().min(6, 'Минимум 6 символов'),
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
      toast.success('Пароль успешно изменён');
      navigate('/login', { replace: true });
    } catch (err) {
      setServerError(err);
    }
  });

  return (
    <AuthShell title="Новый пароль">
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <InlineError error={serverError} />
        <Field label="Email" required error={form.formState.errors.email?.message}>
          <Input type="email" {...form.register('email')} />
        </Field>
        <Field label="Токен из письма" required error={form.formState.errors.token?.message}>
          <Input {...form.register('token')} />
        </Field>
        <Field label="Новый пароль" required error={form.formState.errors.newPassword?.message}>
          <Input type="password" autoComplete="new-password" {...form.register('newPassword')} />
        </Field>
        <Button type="submit" className="w-full" loading={form.formState.isSubmitting}>
          Сохранить пароль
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
      toast.success('Email подтверждён! Теперь можно войти.');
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
      toast.success('Письмо с подтверждением отправлено повторно');
    } catch (err) {
      toast.error(err);
    } finally {
      setResending(false);
    }
  };

  return (
    <AuthShell title="Подтверждение email">
      <form onSubmit={onConfirm} className="space-y-4">
        <InlineError error={error} />
        <Field label="Email" required>
          <Input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
        </Field>
        <Field label="Код подтверждения" required>
          <Input required value={token} onChange={(e) => setToken(e.target.value)} />
        </Field>
        <Button type="submit" className="w-full" loading={loading}>
          Подтвердить
        </Button>
        <Button type="button" variant="outline" className="w-full" loading={resending} onClick={onResend}>
          Отправить письмо повторно
        </Button>
      </form>
    </AuthShell>
  );
}
