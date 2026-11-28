import { describe, expect, it } from 'vitest';
import { isSafeCheckoutUrl, isSafeStreamUrl, safeInternalPath, safeMediaUrl } from '@/shared/lib/url';
import { parseFieldErrors } from '@/shared/api/errors';
import { formatMoney, plural } from '@/shared/lib/format';
import { clearSession, getAccessToken, getSession, setSession, userFromToken } from '@/shared/auth/session';

function fakeJwt(payload: Record<string, unknown>) {
  const encode = (obj: object) => btoa(JSON.stringify(obj)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.signature`;
}

describe('Security URL helpers', () => {
  it('blocks open redirects in safeInternalPath', () => {
    expect(safeInternalPath('/me/bookings?tab=past')).toBe('/me/bookings?tab=past');
    expect(safeInternalPath('https://evil.com')).toBe('/');
    expect(safeInternalPath('//evil.com/phish')).toBe('/');
    expect(safeInternalPath('/\\evil.com')).toBe('/');
    expect(safeInternalPath(null)).toBe('/');
  });

  it('validates stream, checkout, and media URLs strictly', () => {
    expect(isSafeStreamUrl('https://www.twitch.tv/esl_cs')).toBe(true);
    expect(isSafeStreamUrl('https://youtu.be/abc123')).toBe(true);
    expect(isSafeStreamUrl('http://twitch.tv/insecure')).toBe(false);
    expect(isSafeStreamUrl('javascript:alert(1)')).toBe(false);

    expect(isSafeCheckoutUrl('https://checkout.stripe.com/c/pay/123')).toBe(true);
    expect(isSafeCheckoutUrl('https://evil.com/pay')).toBe(false);

    expect(safeMediaUrl('/uploads/stadiums/a.jpg')).toBe('/uploads/stadiums/a.jpg');
    expect(safeMediaUrl('https://cdn.example.com/img.png')).toBe('https://cdn.example.com/img.png');
    expect(safeMediaUrl('javascript:alert(1)')).toBeUndefined();
    expect(safeMediaUrl('http://insecure.local/a.jpg')).toBeUndefined();
  });
});

describe('Auth session in-memory store', () => {
  it('decodes JWT claims and manages session lifecycle', () => {
    const token = fakeJwt({
      nameid: 'user-123',
      email: 'player@stadiumhub.uz',
      role: ['User', 'Manager'],
    });
    const parsed = userFromToken(token);
    expect(parsed).toEqual({
      id: 'user-123',
      email: 'player@stadiumhub.uz',
      roles: ['User', 'Manager'],
    });

    setSession(token, new Date(Date.now() + 600_000).toISOString());
    expect(getAccessToken()).toBe(token);
    expect(getSession()?.user.id).toBe('user-123');

    clearSession();
    expect(getAccessToken()).toBeNull();
    expect(getSession()).toBeNull();
  });
});

describe('API error & formatting utilities', () => {
  it('normalizes ASP.NET validation field errors to camelCase', () => {
    const result = parseFieldErrors({
      errors: {
        Email: ['Invalid email'],
        '$.amenityIds[0]': ['Invalid id'],
      },
    });
    expect(result).toEqual({
      email: 'Invalid email',
      amenityIds: 'Invalid id',
    });
  });

  it('formats money and Russian plurals accurately', () => {
    expect(formatMoney(150000)).toContain('150');
    expect(formatMoney(150000)).toContain('сум');
    expect(plural(1, ['отзыв', 'отзыва', 'отзывов'])).toBe('отзыв');
    expect(plural(3, ['отзыв', 'отзыва', 'отзывов'])).toBe('отзыва');
    expect(plural(11, ['отзыв', 'отзыва', 'отзывов'])).toBe('отзывов');
  });
});
