import { MutationCache, QueryClient } from '@tanstack/react-query';
import { ApiError } from '@/shared/api/errors';

type ErrorHandler = (error: unknown) => void;
let onMutationError: ErrorHandler = () => {};
export const setMutationErrorHandler = (handler: ErrorHandler) => {
  onMutationError = handler;
};

declare module '@tanstack/react-query' {
  interface Register {
    mutationMeta: { silent?: boolean };
  }
}

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      gcTime: 5 * 60_000,
      refetchOnWindowFocus: false,
      // повтор имеет смысл только для сетевых сбоев и 5xx, не для 4xx
      retry: (failureCount, error) =>
        failureCount < 2 && (!(error instanceof ApiError) || error.isNetwork || error.status >= 500),
    },
    mutations: { retry: false },
  },
  // ошибки мутаций показываем тостом, если форма не обработала их сама (meta.silent)
  mutationCache: new MutationCache({
    onError: (error, _vars, _ctx, mutation) => {
      if (!mutation.meta?.silent) onMutationError(error);
    },
  }),
});
