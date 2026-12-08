import { expect, test } from '@playwright/test';

test.describe('OpsFlow AI Frontend E2E', () => {
  test('renders landing page, toggles light/dark theme, and navigates to login', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByRole('link', { name: 'OpsFlow AI' })).toBeVisible();

    const themeBtn = page.getByRole('button', { name: 'Toggle color theme' });
    await expect(themeBtn).toBeVisible();
    await themeBtn.click();
    await expect(page.locator('html')).toHaveClass(/dark/);
    await themeBtn.click();
    await expect(page.locator('html')).not.toHaveClass(/dark/);

    await page.goto('/login');
    await expect(page.getByRole('heading', { name: /Sign in/i })).toBeVisible();
    await expect(page.getByRole('button', { name: /Sign in/i })).toBeVisible();
  });

  test('supports responsive mobile navigation menu', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/');

    const menuButton = page.getByRole('button', { name: 'Toggle navigation menu' });
    await expect(menuButton).toBeVisible();
    await menuButton.click();
    await expect(page.getByRole('navigation', { name: 'Primary navigation' })).toBeVisible();
  });
});
