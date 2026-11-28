import { expect, test } from '@playwright/test';

test.describe('StadiumHub smoke navigation', () => {
  test('renders main catalog, navigation links, and auth pages', async ({ page }) => {
    await page.route('**/api/auth/refresh-token', (route) => route.fulfill({ status: 401, body: '' }));
    await page.route('**/api/sport-types', (route) =>
      route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ isSuccess: true, statusCode: 200, data: [] }) }),
    );
    await page.route('**/api/stadiums*', (route) =>
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ isSuccess: true, statusCode: 200, data: [], totalRecords: 0, totalPages: 1, pageNumber: 1, pageSize: 12 }),
      }),
    );

    await page.goto('/');
    await expect(page.getByRole('heading', { name: 'Спортивные площадки' })).toBeVisible();
    const nav = page.getByRole('navigation', { name: 'Основная навигация' });
    await expect(nav.getByRole('link', { name: 'Компьютерные клубы' })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Встречи', exact: true })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Рейтинг', exact: true })).toBeVisible();

    await page.getByRole('link', { name: 'Войти' }).click();
    await expect(page.getByRole('heading', { name: 'Вход в StadiumHub' })).toBeVisible();

    await page.getByRole('link', { name: 'Зарегистрироваться' }).click();
    await expect(page.getByRole('heading', { name: 'Регистрация' })).toBeVisible();
  });

  test('redirects anonymous user from protected route to login with returnUrl', async ({ page }) => {
    await page.route('**/api/auth/refresh-token', (route) => route.fulfill({ status: 401, body: '' }));

    await page.goto('/me/bookings');
    await expect(page).toHaveURL(/\/login\?returnUrl=%2Fme%2Fbookings/);
  });
});
