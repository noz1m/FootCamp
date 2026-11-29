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

    await page.route('**/api/meetings*', (route) =>
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ isSuccess: true, statusCode: 200, data: [], totalRecords: 0, totalPages: 1, pageNumber: 1, pageSize: 12 }),
      }),
    );

    // экран-развилка → вселенная «Спорт» (выбор сохраняется в cookie)
    await page.goto('/');
    await page.getByRole('link', { name: /Войти в Спорт/ }).click();
    await expect(page).toHaveURL(/\/sport\/football$/);
    await expect(page.locator('html')).toHaveAttribute('data-universe', 'sport');
    await expect(page.getByRole('tab', { name: 'Спорт', exact: true })).toHaveAttribute('aria-selected', 'true');

    const nav = page.getByRole('navigation', { name: 'Основная навигация' });
    await nav.getByRole('link', { name: 'Площадки' }).click();
    await expect(page.getByRole('heading', { name: 'Спортивные площадки' })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Встречи', exact: true })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Рейтинг', exact: true })).toBeVisible();

    // повторный визит на / — сразу последняя вселенная, без Gate
    await page.goto('/');
    await expect(page).toHaveURL(/\/sport\/football$/);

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
