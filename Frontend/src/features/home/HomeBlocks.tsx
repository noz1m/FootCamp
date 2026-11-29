import type { ReactNode } from 'react';
import { Link } from 'react-router';
import type { LucideIcon } from 'lucide-react';
import { ArrowRight, MapPin } from 'lucide-react';
import type { GetMatchDTOs, PlayerRatingDTOs } from '@/shared/api';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { cn } from '@/shared/lib/cn';
import { dayOf, formatMoney, formatNumber, formatShortDate, formatTime, initials } from '@/shared/lib/format';
import { skillLevels, tournamentFormats } from '@/shared/lib/labels';
import type { Cover } from '@/shared/lib/photos';
import { VenueMedia } from '@/features/shared/VenueMedia';

// Блоки главной по макету StadiumHub (канвас «Футбол — главная», «CS2 — главная»).

// ---------- Заголовок секции: надзаголовок + крупный h2 + ссылка ----------
export function SectionHeader({ kicker, title, link, linkLabel, id }: { kicker?: string; title: string; link?: string; linkLabel?: string; id?: string }) {
  return (
    <div className="section-header">
      <div>
        {kicker && <span className="kicker">{kicker}</span>}
        <h2 id={id} className="display text-ink">
          {title}
        </h2>
      </div>
      {link && linkLabel && (
        <Link to={link} className="link-accent">
          {linkLabel}
        </Link>
      )}
    </div>
  );
}

// ---------- Быстрые действия под hero ----------
export interface QuickAction {
  to: string;
  title: string;
  text: string;
  icon: LucideIcon;
}

export function QuickActions({ items, label }: { items: QuickAction[]; label: string }) {
  return (
    <section aria-label={label} className="grid gap-3 [grid-template-columns:repeat(auto-fit,minmax(240px,1fr))]">
      {items.map((a) => (
        <Link key={a.to + a.title} to={a.to} className="card lift quick-action">
          <span className="qa-icon">
            <a.icon className="size-[22px]" aria-hidden />
          </span>
          <span className="flex flex-col gap-1">
            <strong className="text-base">{a.title}</strong>
            <span className="text-[13px] leading-snug text-muted">{a.text}</span>
          </span>
        </Link>
      ))}
    </section>
  );
}

// ---------- Стеклянная карточка «Ближайшая игра» в hero ----------
export function NextGameCard({ match, label, emptyText, emptyLink, emptyLinkLabel }: { match?: GetMatchDTOs; label: string; emptyText: string; emptyLink: string; emptyLinkLabel: string }) {
  const { t } = useI18n();
  if (!match) {
    return (
      <aside className="glass-card" aria-label={label}>
        <span className="text-xs font-bold uppercase tracking-[0.08em] text-hero-accent">{label}</span>
        <p className="muted m-0 text-sm leading-relaxed">{emptyText}</p>
        <Link to={emptyLink} className="glass-cta">
          {emptyLinkLabel}
        </Link>
      </aside>
    );
  }
  const approved = match.participants.filter((p) => p.status === 'approved');
  const need = Math.max(0, match.maxPlayers - match.currentPlayers);
  const shown = approved.slice(0, 3);
  const rest = Math.max(0, match.currentPlayers - shown.length);
  return (
    <aside className="glass-card" aria-label={label}>
      <div className="flex items-center justify-between">
        <span className="text-xs font-bold uppercase tracking-[0.08em] text-hero-accent">{label}</span>
        <span className="mono text-[13px]">
          {formatShortDate(match.matchTime)} · {formatTime(match.matchTime)}
        </span>
      </div>
      <strong className="text-lg leading-snug">{match.title || match.stadiumName}</strong>
      <span className="muted text-sm">{match.stadiumName}</span>
      <div className="flex items-center gap-3">
        <div className="flex" aria-hidden>
          {shown.map((p, i) => (
            <span key={p.id} className={cn('grid size-8 place-items-center rounded-full border-2 border-[#141816] bg-[#2F3833] text-[11px] font-bold', i > 0 && '-ml-2')}>
              {initials(p.userFullName)}
            </span>
          ))}
          {rest > 0 && (
            <span className={cn('grid size-8 place-items-center rounded-full border-2 border-[#141816] bg-primary text-[11px] font-bold text-on-primary', shown.length > 0 && '-ml-2')}>
              +{rest}
            </span>
          )}
        </div>
        {need > 0 && (
          <span className="muted text-[13px]">
            {t('home.next.need')} <strong className="text-hero-fg">{need}</strong>
          </span>
        )}
      </div>
      <Link to={`/meetings/${match.id}`} className="glass-cta">
        {t('home.next.in')}
        {match.pricePerPlayer > 0 && <span className="mono ml-1.5">· {formatMoney(match.pricePerPlayer)}</span>}
      </Link>
    </aside>
  );
}

// ---------- Карточка открытой игры / лобби ----------
export function GameCard({ match }: { match: GetMatchDTOs }) {
  const { t } = useI18n();
  const day = dayOf(match.matchTime);
  const when = `${day === 'today' ? t('filter.today') : day === 'tomorrow' ? t('filter.tomorrow') : formatShortDate(match.matchTime)} · ${formatTime(match.matchTime)}`;
  const format = match.tournamentFormat ? (tournamentFormats[match.tournamentFormat] ?? match.tournamentFormat) : null;
  const level = match.skillLevel ? (skillLevels[match.skillLevel] ?? match.skillLevel) : null;
  const need = Math.max(0, match.maxPlayers - match.currentPlayers);
  const cells = Math.min(Math.max(match.maxPlayers, 1), 24);
  const live = match.status === 'in_progress';

  return (
    <article className="card card-match-top lift flex flex-col gap-4 p-5" data-live={live}>
      <div className="flex items-center justify-between gap-2">
        {live ? <span className="live">LIVE</span> : <span className="pill-mono" data-tone={day === 'today' ? 'accent' : undefined}>{when}</span>}
        {format && <span className="pill-mono">{format}</span>}
      </div>
      <div className="flex flex-col gap-1.5">
        <Link to={`/meetings/${match.id}`} className="text-lg font-bold leading-snug text-ink hover:underline">
          {match.title || match.stadiumName}
        </Link>
        <span className="inline-flex items-center gap-1.5 text-[13px] text-muted">
          <MapPin className="size-3.5 shrink-0" aria-hidden />
          <span className="truncate">{match.stadiumName}</span>
        </span>
      </div>
      <div className="flex flex-col gap-2">
        <div className="flex justify-between gap-2 text-[13px]">
          <span className="text-ink-2">
            {[level, need > 0 ? `${t('home.need')}: ${need}` : null].filter(Boolean).join(' · ') || match.creatorFullName}
          </span>
          <span className="mono">
            {match.currentPlayers}/{match.maxPlayers}
          </span>
        </div>
        <div className="roster" aria-hidden>
          {Array.from({ length: cells }, (_, i) => (
            <span key={i} data-on={i < Math.round((match.currentPlayers / Math.max(match.maxPlayers, 1)) * cells)} />
          ))}
        </div>
      </div>
      <div className="mt-auto flex items-center justify-between gap-3 pt-1">
        <span>
          <span className="mono text-lg font-bold">{match.pricePerPlayer > 0 ? formatMoney(match.pricePerPlayer) : '—'}</span>
          {match.pricePerPlayer > 0 && <span className="text-[13px] text-muted"> {t('home.perPlayer')}</span>}
        </span>
        <Link to={`/meetings/${match.id}`} className="btn btn-invert btn-sm">
          {t('home.join')}
        </Link>
      </div>
    </article>
  );
}

// ---------- Карточка площадки / клуба ----------
export function VenueCard({
  to,
  name,
  rating,
  address,
  price,
  cover,
  tag,
  slots,
  extra,
}: {
  to: string;
  name: string;
  rating: number;
  address: string;
  price: number;
  cover: Cover;
  tag: string;
  slots?: string[];
  extra?: ReactNode;
}) {
  const { t } = useI18n();
  return (
    <Link to={to} className="card lift group flex flex-col overflow-hidden text-ink">
      <VenueMedia cover={cover} className="h-[200px]">
        <span className="photo-badge left-3">{tag}</span>
        <span className="photo-badge mono right-3">★ {rating > 0 ? formatNumber(rating, 1) : '—'}</span>
      </VenueMedia>
      <div className="flex flex-1 flex-col gap-3 px-[18px] pb-[18px] pt-4">
        <div className="flex flex-col gap-1">
          <strong className="truncate text-[17px]">{name}</strong>
          <span className="truncate text-[13px] text-muted">{address}</span>
        </div>
        {slots && slots.length > 0 && (
          <div className="flex flex-wrap gap-1.5">
            {slots.map((s) => (
              <span key={s} className="slot-pill">
                {s}
              </span>
            ))}
          </div>
        )}
        <div className="mt-auto flex items-baseline justify-between gap-3 border-t border-rule-soft pt-2.5">
          <span className="truncate text-[13px] text-muted">{extra}</span>
          <span className="shrink-0">
            <strong className="mono text-[17px]">{formatMoney(price)}</strong>
            <span className="text-[13px] text-muted">{t('home.perHour')}</span>
          </span>
        </div>
      </div>
    </Link>
  );
}

// ---------- Турнир (большая фото-карточка) ----------
export function LeagueCard({ match, photo, allLink }: { match?: GetMatchDTOs; photo: string; allLink: string }) {
  const { t } = useI18n();
  return (
    <section aria-labelledby="home-league" className="league-card min-w-0 [flex:999_1_560px]">
      <img src={photo} alt="" loading="lazy" decoding="async" />
      <div className="flex w-full flex-col gap-4 p-7">
        <span className="self-start rounded-full bg-hero-accent px-3 py-1.5 text-xs font-bold uppercase tracking-[0.06em] text-[#0B0D0C] [[data-universe=esports]_&]:rounded-none">
          {t('home.leagueK')}
        </span>
        <h2 id="home-league" className="display m-0 text-[clamp(26px,3vw,40px)] leading-[1.05] !tracking-[-0.03em]">
          {match ? match.title || match.stadiumName : t('home.league.empty')}
        </h2>
        {match ? (
          <div className="flex flex-wrap gap-x-6 gap-y-2 text-sm text-[#C3CAC6]">
            <span>
              {formatShortDate(match.matchTime)} · <strong className="mono text-hero-fg">{formatTime(match.matchTime)}</strong>
            </span>
            <span>
              {match.stadiumName}
            </span>
            <span>
              <strong className="mono text-hero-fg">
                {match.currentPlayers}/{match.maxPlayers}
              </strong>
            </span>
            {match.pricePerPlayer > 0 && <strong className="mono text-hero-fg">{formatMoney(match.pricePerPlayer)}</strong>}
          </div>
        ) : (
          <p className="m-0 max-w-[520px] text-sm text-[#C3CAC6]">{t('home.league.lead')}</p>
        )}
        <div className="flex flex-wrap gap-2.5">
          {match && (
            <Link to={`/meetings/${match.id}`} className="btn btn-invert">
              {t('home.join')}
            </Link>
          )}
          <Link to={allLink} className="btn btn-hero-secondary">
            {t('home.league.all')}
            <ArrowRight className="size-4" aria-hidden />
          </Link>
        </div>
      </div>
    </section>
  );
}

// ---------- Топ игроков ----------
export function TopPlayers({ rows, currentUserId, allLink, title }: { rows: PlayerRatingDTOs[]; currentUserId?: string; allLink: string; title: string }) {
  const { t } = useI18n();
  return (
    <section aria-labelledby="home-top" className="card flex min-w-0 flex-col gap-4 p-6 [flex:1_1_380px]">
      <div className="flex items-baseline justify-between gap-3">
        <h2 id="home-top" className="display m-0 text-[22px] !font-extrabold !tracking-[-0.02em]">
          {title}
        </h2>
        <span className="mono text-[11px] text-muted">ELO · W/L</span>
      </div>
      {rows.length === 0 ? (
        <p className="py-6 text-sm text-muted">{t('home.rank.empty')}</p>
      ) : (
        <ol className="m-0 flex list-none flex-col p-0">
          {rows.map((r, i) => (
            <li key={r.userId} className={cn('flex items-center gap-3 py-2.5', i > 0 && 'border-t border-rule-soft', r.userId === currentUserId && 'rounded-xl bg-surface-2 px-2')}>
              <span className={cn('mono w-6 text-[13px]', r.position <= 3 ? 'text-accent-ink' : 'text-muted')}>{String(r.position).padStart(2, '0')}</span>
              <span aria-hidden className="grid size-9 shrink-0 place-items-center rounded-full bg-surface-2 text-xs font-bold [[data-universe=esports]_&]:rounded-none">
                {initials(r.fullName)}
              </span>
              <Link to={`/players/${r.userId}`} className="min-w-0 flex-1 truncate text-sm font-bold text-ink hover:underline">
                {r.fullName}
              </Link>
              <span className="mono text-[13px] text-ink-2">
                {r.wins}/{r.losses}
              </span>
              <strong className="mono w-12 text-right text-[15px]">{formatNumber(r.rating)}</strong>
            </li>
          ))}
        </ol>
      )}
      <Link to={allLink} className="link-accent mt-auto inline-flex min-h-11 items-center">
        {t('home.rank.all')}
      </Link>
    </section>
  );
}
