import { expect, test } from '@playwright/test';

// Учётные данные — только из окружения, не из репозитория: E2E_EMAIL=… E2E_PASSWORD=… npx playwright test
const E2E_EMAIL = process.env.E2E_EMAIL ?? '';
const E2E_PASSWORD = process.env.E2E_PASSWORD ?? '';

test.describe('Live Full-Stack E2E (Frontend + .NET API + PostgreSQL)', () => {
  test('navigates all public & authenticated pages with zero console or 5xx errors', async ({ page }) => {
    test.skip(!E2E_EMAIL || !E2E_PASSWORD, 'Set E2E_EMAIL and E2E_PASSWORD (admin account) to run the live test');
    const pageErrors: string[] = [];
    const serverErrors: string[] = [];

    page.on('pageerror', (err) => pageErrors.push(err.message));
    page.on('response', (res) => {
      const url = res.url();
      if (res.status() >= 500) {
        serverErrors.push(`${res.status()} ${url}`);
      }
      // 401 на /api/auth/refresh-token при первом заходе анонима — штатно
      if (res.status() >= 400 && res.status() < 500 && !url.includes('/api/auth/refresh-token')) {
        serverErrors.push(`${res.status()} ${url}`);
      }
    });

    // 1. Gate → Спорт → площадки + переключение на карту
    await page.goto('/');
    await page.getByRole('link', { name: /Войти в Спорт/ }).click();
    const nav = page.getByRole('navigation', { name: 'Основная навигация' });
    await nav.getByRole('link', { name: 'Площадки' }).click();
    await expect(page.getByRole('heading', { name: 'Спортивные площадки' })).toBeVisible();
    await page.getByRole('button', { name: 'Карта' }).click();
    await page.waitForTimeout(400);
    await page.getByRole('button', { name: 'Список' }).click();

    await nav.getByRole('link', { name: 'Встречи', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Открытые встречи и игры' })).toBeVisible();

    // 2. Переключатель вселенной → Киберспорт: клубы, лобби, рейтинг
    await page.getByRole('tab', { name: 'Киберспорт' }).click();
    await expect(page.locator('html')).toHaveAttribute('data-universe', 'esports');
    await nav.getByRole('link', { name: 'Клубы' }).click();
    await expect(page.getByRole('heading', { name: 'Компьютерные клубы' })).toBeVisible();

    await nav.getByRole('link', { name: 'Лобби', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Открытые встречи и игры' })).toBeVisible();

    await nav.getByRole('link', { name: 'ELO и ранги', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Рейтинг киберспортсменов' })).toBeVisible();

    // 3. Реальный вход через API + httpOnly refresh cookie
    await page.getByRole('link', { name: 'Войти' }).click();
    await expect(page.getByRole('heading', { name: 'Вход в StadiumHub' })).toBeVisible();
    await page.getByLabel(/Email/i).fill(E2E_EMAIL);
    await page.getByLabel(/Пароль/i).fill(E2E_PASSWORD);
    await page.getByRole('button', { name: 'Войти' }).click();

    // после входа — обратно на страницу, откуда пришли (returnUrl)
    await expect(page).toHaveURL(/\/esports\/cs2\/rankings/);
    await expect(page.getByRole('link', { name: /Уведомления/i })).toBeVisible({ timeout: 10_000 });

    // 4. Перезагрузка страницы — проверка восстановления сессии по httpOnly cookie
    await page.reload();
    await expect(page.getByRole('link', { name: /Уведомления/i })).toBeVisible({ timeout: 10_000 });

    // 5. Админ-панель и вкладки
    await page.goto('/admin');
    await expect(page.getByRole('heading', { name: 'Админ-панель' })).toBeVisible();
    await page.getByRole('tab', { name: 'Пользователи' }).click();
    await page.getByRole('tab', { name: 'Площадки' }).click();
    await page.getByRole('tab', { name: 'Жалобы' }).click();
    await page.getByRole('tab', { name: 'Логи' }).click();

    // 6. Панель владельца и личный кабинет
    await page.goto('/owner');
    await expect(page.getByRole('heading', { name: 'Панель владельца' })).toBeVisible();

    await page.goto('/me/bookings');
    await expect(page.getByRole('heading', { name: 'Мои бронирования' })).toBeVisible();

    await page.goto('/me/notifications');
    await expect(page.getByRole('heading', { name: 'Уведомления' })).toBeVisible();

    await page.goto('/me/profile');
    await expect(page.getByRole('heading', { name: 'Настройки профиля' })).toBeVisible();

    expect(pageErrors, `Page runtime errors: ${pageErrors.join('; ')}`).toEqual([]);
    expect(serverErrors, `Unexpected HTTP errors: ${serverErrors.join('; ')}`).toEqual([]);
  });
});
