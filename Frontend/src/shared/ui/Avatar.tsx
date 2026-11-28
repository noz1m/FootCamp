import { initials } from '../lib/format';
import { cn } from '../lib/cn';
import { safeMediaUrl } from '../lib/url';

const sizes = { sm: 'size-8 text-xs', md: 'size-10 text-sm', lg: 'size-16 text-lg', xl: 'size-24 text-2xl' };

export function Avatar({ name, url, size = 'md', className }: { name?: string | null; url?: string | null; size?: keyof typeof sizes; className?: string }) {
  const src = safeMediaUrl(url);
  return src ? (
    <img src={src} alt={name ?? ''} loading="lazy" className={cn('shrink-0 rounded-full object-cover', sizes[size], className)} />
  ) : (
    <span aria-hidden className={cn('flex shrink-0 items-center justify-center rounded-full bg-brand-100 font-semibold text-brand-800', sizes[size], className)}>
      {initials(name)}
    </span>
  );
}
