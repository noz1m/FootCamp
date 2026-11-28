// Защита от open redirect: returnUrl допускаем только как внутренний путь приложения
export function safeInternalPath(value: string | null | undefined, fallback = '/'): string {
  if (!value) return fallback;
  // "//evil.com" и "/\\evil.com" браузер трактует как внешний адрес
  if (!value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return fallback;
  try {
    const url = new URL(value, window.location.origin);
    return url.origin === window.location.origin ? url.pathname + url.search + url.hash : fallback;
  } catch {
    return fallback;
  }
}

const STREAM_HOSTS = ['twitch.tv', 'www.twitch.tv', 'm.twitch.tv', 'youtube.com', 'www.youtube.com', 'm.youtube.com', 'youtu.be'];
const CHECKOUT_HOSTS = ['checkout.stripe.com'];

function isHttpsOn(value: string | null | undefined, hosts: string[]) {
  if (!value) return false;
  try {
    const url = new URL(value);
    return url.protocol === 'https:' && hosts.includes(url.hostname.toLowerCase());
  } catch {
    return false;
  }
}

/** Ссылка на трансляцию — только https Twitch/YouTube (сервер проверяет то же самое) */
export const isSafeStreamUrl = (value: string | null | undefined) => isHttpsOn(value, STREAM_HOSTS);

/** Переход на оплату — только на страницу платёжного шлюза */
export const isSafeCheckoutUrl = (value: string | null | undefined) => isHttpsOn(value, CHECKOUT_HOSTS);

/** URL загруженного файла: свой origin (/uploads/...) или https (S3/CDN) */
export function safeMediaUrl(value: string | null | undefined): string | undefined {
  if (!value) return undefined;
  if (value.startsWith('/uploads/')) return value;
  try {
    return new URL(value).protocol === 'https:' ? value : undefined;
  } catch {
    return undefined;
  }
}
