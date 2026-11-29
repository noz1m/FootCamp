import { useEffect } from 'react';
import { RouterProvider } from 'react-router';
import { QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from '@/shared/auth/AuthProvider';
import { I18nProvider } from '@/shared/i18n/I18nProvider';
import { ThemeProvider } from '@/shared/theme/ThemeProvider';
import { ConfirmProvider, ToastProvider, useToast } from '@/shared/ui';
import { ErrorBoundary } from './ErrorPages';
import { queryClient, setMutationErrorHandler } from './queryClient';
import { router } from './router';

function MutationErrorBridge() {
  const toast = useToast();
  useEffect(() => {
    setMutationErrorHandler((error) => toast.error(error));
    return () => setMutationErrorHandler(() => {});
  }, [toast]);
  return null;
}

export function App() {
  return (
    <ErrorBoundary>
      <I18nProvider>
        <ThemeProvider>
          <QueryClientProvider client={queryClient}>
            <ToastProvider>
              <MutationErrorBridge />
              <ConfirmProvider>
                <AuthProvider>
                  <RouterProvider router={router} />
                </AuthProvider>
              </ConfirmProvider>
            </ToastProvider>
          </QueryClientProvider>
        </ThemeProvider>
      </I18nProvider>
    </ErrorBoundary>
  );
}
