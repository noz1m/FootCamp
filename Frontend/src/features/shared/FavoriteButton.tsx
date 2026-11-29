import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Heart } from 'lucide-react';
import { useNavigate } from 'react-router';
import { favoritesApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { cn } from '@/shared/lib/cn';
import { Button, useToast } from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function FavoriteButton({ stadiumId, compact = false }: { stadiumId: string; compact?: boolean }) {
  const { status } = useAuth();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();

  const { data: favoriteIds } = useQuery({
    queryKey: queryKeys.favoriteIds,
    queryFn: async () => {
      const page = await favoritesApi.mine({ pageNumber: 1, pageSize: 200 });
      return page.items.map((f) => f.stadiumId);
    },
    enabled: status === 'authenticated',
    staleTime: 60_000,
  });

  const isFavorite = favoriteIds?.includes(stadiumId) ?? false;

  const toggle = useMutation({
    mutationFn: () => (isFavorite ? favoritesApi.remove(stadiumId) : favoritesApi.add(stadiumId)),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.favoriteIds });
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
      toast.success(isFavorite ? tr('Удалено из избранного') : tr('Добавлено в избранное'));
    },
  });

  const onClick = (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    if (status !== 'authenticated') {
      navigate('/login');
      return;
    }
    toggle.mutate();
  };

  if (compact) {
    return (
      <button
        type="button"
        onClick={onClick}
        disabled={toggle.isPending}
        aria-label={isFavorite ? tr('Удалить из избранного') : tr('Добавить в избранное')}
        className="rounded-full bg-white/90 p-2 text-ink-700 shadow-card transition-colors hover:bg-white"
      >
        <Heart className={cn('size-4', isFavorite && 'fill-red-500 text-red-500')} />
      </button>
    );
  }

  return (
    <Button
      variant={isFavorite ? 'secondary' : 'outline'}
      onClick={onClick}
      loading={toggle.isPending}
      icon={<Heart className={cn('size-4', isFavorite && 'fill-red-500 text-red-500')} />}
    >
      {isFavorite ? tr('В избранном') : tr('В избранное')}
    </Button>
  );
}
