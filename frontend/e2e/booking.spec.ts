import { test, expect } from '@playwright/test';

test('browse events and book an available seat', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Upcoming events' })).toBeVisible();
  await page.getByRole('button', { name: 'Find seats' }).first().click();
  const seat = page.getByRole('button', { name: /Seat .*available/ }).first();
  await expect(seat).toBeEnabled();
  await seat.click();
  await page.getByRole('button', { name: 'Reserve seats' }).click();
  await expect(page.getByRole('timer')).toBeVisible();
  await page.getByRole('button', { name: 'Confirm demo booking' }).click();
  await expect(page.getByText('BOOKING CONFIRMED')).toBeVisible();
});
