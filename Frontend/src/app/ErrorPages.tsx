import { Component, type ErrorInfo, type ReactNode } from 'react';
import { Compass, ShieldAlert, TriangleAlert } from 'lucide-react';
import { ButtonLink, Button } from '@/shared/ui/Button';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';

function ErrorScreen({ icon, title, text, action }: { icon: ReactNode; title: string; text: string; action?: ReactNode }) {
  useDocumentTitle(title);
  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center gap-4 px-4 text-center">
      <div className="rounded-full bg-ink-100 p-4 text-ink-500">{icon}</div>
      <h1 className="text-2xl font-bold text-ink-900">{title}</h1>
      <p className="max-w-md text-ink-500">{text}</p>
      {action ?? <ButtonLink to="/">На главную</ButtonLink>}
    </div>
  );
}

export const NotFoundPage = () => (
  <ErrorScreen icon={<Compass className="size-8" />} title="Страница не найдена" text="Возможно, ссылка устарела или объект был удалён." />
);

export const ForbiddenPage = () => (
  <ErrorScreen icon={<ShieldAlert className="size-8" />} title="Нет доступа" text="Этот раздел доступен только пользователям с соответствующей ролью." />
);

// Ошибка рендера не должна превращать всё приложение в белый экран
export class ErrorBoundary extends Component<{ children: ReactNode }, { error: Error | null }> {
  override state = { error: null as Error | null };

  static getDerivedStateFromError(error: Error) {
    return { error };
  }

  override componentDidCatch(error: Error, info: ErrorInfo) {
    console.error('UI error', error, info.componentStack);
  }

  override render() {
    if (!this.state.error) return this.props.children;
    return (
      <ErrorScreen
        icon={<TriangleAlert className="size-8" />}
        title="Что-то пошло не так"
        text="Мы не смогли показать эту страницу. Обновите её — если ошибка повторится, попробуйте позже."
        action={<Button onClick={() => window.location.reload()}>Обновить страницу</Button>}
      />
    );
  }
}
