// Smoke test of the Web app through a real browser. Needs the app running (dotnet run --project HitlSendReply.AppHost),
// which seeds the demo inbox when no model key is set. First the screenshots, on the demo emails, at 1440
// and 390 px, light and dark, to docs/images/. Then the flows on emails of its own, written in the
// customer's mail (another web: it sends through Mailpit, where the Inbox service polls). One is sent, waits
// for a person (kept in email_replies), is opened from the "To review" category and approved in the reply
// composer; a second one is edited, opened with the e key; a third is rejected with a reason (the r key)
// and its rewrite waits for a person. The approved reply shows as delivered ("Entregado" in Spanish)
// and its email is in Mailpit, to the ticket's address with "Re: <subject>". Last, Spanish is picked
// and kept across a reload. Then the simulator menu: a customer and an order with two products are
// created, and an email written as that customer is answered about that order.
// The reply also shows up in the customer's mail. The order then arrives (its status is changed),
// the customer asks again with an email ready to send and the answer says so. Last, the demo is
// reset: what this run created is gone. Before it, the metrics screen counts what the flows did.
// Usage: node tests/e2e/smoke.mjs [baseUrl] [mailpitUrl] [customerUrl]   (defaults: the AppHost's fixed ports)
// Playwright, from the experiment folder: npm install --no-save playwright && npx playwright install chromium
import { createRequire } from 'node:module';
import { mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const baseUrl = process.argv[2] ?? 'http://localhost:5090';
const mailpitUrl = process.argv[3] ?? process.env.MAILPIT_URL ?? 'http://localhost:8025';
const customerUrl = process.argv[4] ?? 'http://localhost:5110';
const out = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', '..', 'docs', 'images');
mkdirSync(out, { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
// The customer's mail, in its own tab: where emails to support are written and replies read.
const customer = await browser.newPage({ viewport: { width: 1440, height: 900 } });
await customer.goto(customerUrl);
const ours = (id) => customer.locator(`[data-testid="${id}"]`);
const byId = (id) => page.locator(`[data-testid="${id}"]`);
// The short wait lets MudBlazor's color transitions finish before the picture.
const shot = async (name) => { await page.waitForTimeout(500); await page.screenshot({ path: path.join(out, `${name}.png`), fullPage: true }); };
const fail = (message) => { console.error(`FAIL ${message}`); process.exitCode = 1; };

async function setDark(dark) {
  // Dark when the page background is dark: its average channel is under half.
  const isDark = await page.evaluate(() => {
    const [r, g, b] = getComputedStyle(document.body).backgroundColor.match(/\d+/g).map(Number);
    return (r + g + b) / 3 < 128;
  });
  if (isDark !== dark) {
    await byId('theme').click();
    await page.waitForTimeout(300);
  }
}

// A customer writes to support from their own mail; the support inbox shows the email by itself
// (the Inbox service polls Mailpit, the list reloads), and its reply waits for a person there.
async function writeAsCustomer(subject, body = 'The package arrived damaged. I want my money back.', from = 'li.wang@example.com') {
  await ours('customer-address').fill(from);
  await ours('customer-address').press('Tab');
  await ours('customer-write').click();
  await ours('customer-subject').fill(subject);
  await ours('customer-body').fill(body);
}
async function sendAsCustomer(subject, body) {
  await writeAsCustomer(subject, body);
  await ours('customer-send').click();
  await customer.locator(`[data-testid="customer-row"][data-direction="sent"][data-subject="${subject}"]`).waitFor({ timeout: 15000 })
    .catch(() => fail(`the customer's mail should list "${subject}" as sent`));
}

// Categories filter the list by where each email stands; the open email stays open across them.
async function openCategory(folder) {
  await byId('categories').locator('button').first().click();
  await page.locator(`[data-testid="category"][data-folder="${folder}"]`).first().click();
  await page.waitForURL(folder === 'All' ? /\/inbox$/ : new RegExp(`folder=${folder}`));
}

const rowOf = (subject) => page.locator(`[data-testid="mail-row"][data-subject="${subject}"]`);
const attached = { state: 'attached' };
// The demo emails are older than the ones each smoke adds: past the first page, find them by search.
async function openRow(subject) {
  if (!(await rowOf(subject).isVisible())) {
    await page.locator('[data-testid="inbox-search"] input, input[data-testid="inbox-search"]').first().fill(subject);
    await rowOf(subject).waitFor({ timeout: 10000 });
  }
  await rowOf(subject).click();
}
const status = (row, kind, value, timeout) =>
  row.locator(`[data-testid="${kind}"][data-status="${value}"]`).waitFor({ ...attached, timeout });

// 1. Screenshots on the demo inbox, before this run adds emails of its own.
await page.goto(`${baseUrl}/inbox`);
await byId('inbox').waitFor();
const demo = rowOf('Package arrived damaged');
const seeded = await status(demo, 'reply-status', 'Pending', 60000).then(() => true, () => false);
if (!seeded) {
  console.log('smoke: no demo inbox (Mailbox:DemoSeed is off), screenshots skipped');
} else {
  await writeAsCustomer('Change of delivery address',
    'Hi,\n\nI moved last week. Could you send order A-1042 to my new address?\n\nThanks,\nAna', 'ana.perez@example.com');
  await customer.waitForTimeout(500);
  await customer.screenshot({ path: path.join(out, 'customer-compose-1440-light.png'), fullPage: true });

  await openCategory('Review');
  await demo.click();
  await byId('approve').waitFor({ timeout: 30000 });
  // The email opened before (another review) may still be on screen for a moment: wait for this one's.
  await page.locator('[data-testid="composer-to"]', { hasText: 'li.wang@example.com' }).waitFor({ timeout: 15000 })
    .catch(async () => fail(`the composer should show the ticket's address, not "${(await byId('composer-to').innerText()).trim()}"`));
  if (!/approval/.test(await byId('summary').innerText())) { fail('the reply should say on top that it needs approval'); }
  await shot('inbox-awaiting-1440-light');
  await setDark(true);
  await shot('inbox-awaiting-1440-dark');
  await page.setViewportSize({ width: 390, height: 844 });
  await shot('inbox-awaiting-390-dark');
  await setDark(false);
  await shot('inbox-awaiting-390-light');
  await page.goto(`${baseUrl}/inbox`);
  await byId('inbox').waitFor();
  await demo.waitFor();
  await shot('inbox-list-390-light');
  await page.setViewportSize({ width: 1440, height: 1000 });

  await demo.click();
  await byId('edit').waitFor({ timeout: 30000 });
  await byId('why-toggle').click();
  await byId('why').waitFor();
  // What the reply cost is under the audit; a designed case calls no model.
  if (!(await byId('model-use').innerText()).includes('No model was called'))
    throw new Error('The details do not show the model use of a designed case');
  await shot('inbox-details-1440-light');
  await byId('why-toggle').click();
  await byId('edit').click();
  await shot('inbox-edit-1440-light');
  await byId('cancel-edit').click();

  await openRow('Where is my order?');
  await byId('sent-message').waitFor({ timeout: 30000 });
  await page.locator('[data-testid="delivery-status"][data-status="Delivered"]').waitFor({ timeout: 30000 })
    .catch(() => fail('the demo reply should show as delivered'));
  await shot('inbox-sent-1440-light');

  await byId('lang').locator('button', { hasText: 'ES' }).click();
  await openRow('Mi pedido llegó dañado');
  await byId('approve').waitFor({ timeout: 30000 });
  await shot('inbox-awaiting-1440-light-es');
  await byId('lang').locator('button', { hasText: 'EN' }).click();
}

// 2. Approve: an email of this run waits for a person and is approved from "To review".
const subject = `Damaged package ${Date.now()}`;
await page.goto(`${baseUrl}/inbox`);
await byId('inbox').waitFor();
await sendAsCustomer(subject);
const row = rowOf(subject);
await status(row, 'email-status', 'AwaitingReview', 90000);
await status(row, 'reply-status', 'Pending', 10000).catch(() => fail('the row should show the reply waiting for a person'));
await openCategory('Review');
await row.click();
await byId('approve').waitFor({ timeout: 30000 });
await page.locator('.mud-snackbar').waitFor({ state: 'detached', timeout: 10000 }).catch(() => {});
if ((await byId('composer-to').innerText()).trim() !== 'li.wang@example.com') { fail('the composer should show the ticket\'s address'); }
await byId('approve').click();
await byId('result').waitFor(attached);
await openCategory('All');
await status(row, 'reply-status', 'Approved', 15000).catch(() => fail('the row should show the reply as approved'));
await status(row, 'email-status', 'Sent', 15000).catch(() => fail('the row should show Sent after the approval'));
// The reply leaves Queued once Notifications hands the email to Mailpit; in Spanish it says "Entregado".
// Approved, the email left "To review" and closed: open it again.
const delivered = page.locator('[data-testid="delivery-status"][data-status="Delivered"]');
await row.click();
await delivered.waitFor({ timeout: 30000 }).catch(() => fail('the approved reply should show as delivered'));
await byId('lang').locator('button', { hasText: 'ES' }).click();
await page.locator('[data-testid="delivery-status"]', { hasText: 'Entregado' }).waitFor({ timeout: 5000 })
  .catch(() => fail('the delivered reply should say "Entregado" in Spanish'));
await byId('lang').locator('button', { hasText: 'EN' }).click();
if (!mailpitUrl) {
  console.log('smoke: no Mailpit URL (argument or MAILPIT_URL), the email check is skipped');
} else {
  // The customer's email came in through Mailpit: to support, read by the Inbox service's poller.
  const inbound = await fetch(`${mailpitUrl}/api/v1/search?query=${encodeURIComponent(`subject:"${subject}" to:support@example.com`)}`)
    .then((r) => r.json());
  const written = inbound.messages?.find((m) => m.Subject === subject);
  if (!written) { fail(`Mailpit should have the customer's email "${subject}" to support@example.com`); }
  else {
    if (written.From?.Address !== 'li.wang@example.com') { fail(`the customer's email should come from li.wang@example.com, not ${written.From?.Address}`); }
    if (!written.Read) { fail('the Inbox service should have marked the customer\'s email read once it received it'); }
  }

  // The customer reads the reply in their own mail.
  const reply = customer.locator(`[data-testid="customer-row"][data-direction="reply"][data-subject="Re: ${subject}"]`);
  await reply.waitFor({ timeout: 15000 }).catch(() => fail('the reply should show up in the customer\'s mail'));
  if (await reply.isVisible()) {
    await reply.click();
    await ours('customer-text').waitFor();
    if (!(await ours('customer-text').innerText()).trim()) { fail('the reply should open with its text in the customer\'s mail'); }
    await customer.screenshot({ path: path.join(out, 'customer-reply-1440-light.png'), fullPage: true });
  }

  // Mailpit's API: the reply to the ticket's address, with the run's subject.
  const query = encodeURIComponent(`subject:"Re: ${subject}"`);
  const found = await fetch(`${mailpitUrl}/api/v1/search?query=${query}`).then((r) => r.json());
  const mail = found.messages?.[0];
  if (!mail) { fail(`Mailpit should have the email "Re: ${subject}"`); }
  else {
    if (mail.Subject !== `Re: ${subject}`) { fail(`the email's subject should be "Re: ${subject}", not "${mail.Subject}"`); }
    if (!mail.To?.some((to) => to.Address === 'li.wang@example.com')) { fail('the email should go to li.wang@example.com'); }
    if (mail.From?.Address !== 'support@example.com') { fail(`the email should come from support@example.com, not ${mail.From?.Address}`); }
  }
}

// 3. Edit, opened with the e key: the person sends their own version; it passes the rules again and is marked as edited.
const edited = `Edited ${Date.now()}`;
await sendAsCustomer(edited);
const editedRow = rowOf(edited);
await status(editedRow, 'reply-status', 'Pending', 90000);
await editedRow.click();
await byId('approve').waitFor({ timeout: 30000 });
await page.locator('.mud-snackbar').waitFor({ state: 'detached', timeout: 10000 }).catch(() => {});
await page.locator('body').click({ position: { x: 5, y: 895 } });
await page.keyboard.press('e');
await byId('edit-input').waitFor({ timeout: 5000 }).catch(() => fail('the e key should open the edit'));
const mine = 'Your order #A-1077 was delivered on November 7. A teammate will review the damage report and write back.';
await page.locator('[data-testid="edit-input"] textarea, textarea[data-testid="edit-input"]').first().fill(mine);
await byId('send-edit').click();
await byId('result').waitFor(attached);
if (!(await byId('draft').innerText()).includes(mine)) { fail('the edited text should be what was sent'); }
await editedRow.locator('[data-testid="reply-status"][data-status="Approved"][data-edited="true"]').waitFor({ ...attached, timeout: 15000 })
  .catch(() => fail('the row should mark the reply as edited'));

// 4. Reject, opened with the r key: the reason is required, the agent rewrites and the rewrite waits for a person too.
const rejected = `Rejected ${Date.now()}`;
await sendAsCustomer(rejected);
await status(rowOf(rejected), 'reply-status', 'Pending', 90000);
await rowOf(rejected).click();
await byId('approve').waitFor({ timeout: 30000 });
await page.locator('.mud-snackbar').waitFor({ state: 'detached', timeout: 10000 }).catch(() => {});
await page.locator('body').click({ position: { x: 5, y: 895 } });
await page.keyboard.press('r');
await byId('reason-input').waitFor({ timeout: 5000 }).catch(() => fail('the r key should open the reason'));
if (await byId('reject').isEnabled()) { fail('Reject should need a reason'); }
await page.locator('[data-testid="reason-input"] textarea, textarea[data-testid="reason-input"]').first()
  .fill('Do not admit fault or promise a refund. Say what the order record shows.');
await byId('reject').click();
await page.locator('[data-testid="draft"]', { hasText: 'was delivered on November 7' }).waitFor({ timeout: 60000 })
  .catch(() => fail('the agent should rewrite after a rejection, and the rewrite should wait for a person'));
await byId('approve').waitFor({ timeout: 10000 }).catch(() => fail('the rewrite should wait for a person'));

// 5. Two languages: Spanish is chosen once and kept across a reload; the page says which language it is in.
await byId('lang').locator('button', { hasText: 'ES' }).click();
await page.locator('[data-testid="side-folder"][data-folder="Review"]', { hasText: 'Por revisar' }).waitFor({ timeout: 5000 })
  .catch(() => fail('the sidebar should switch to Spanish'));
await page.reload();
await page.locator('[data-testid="side-folder"][data-folder="Review"]', { hasText: 'Por revisar' }).waitFor({ timeout: 15000 })
  .catch(() => fail('Spanish should be kept after a reload'));
if (await page.evaluate(() => document.documentElement.lang) !== 'es') { fail('<html lang> should follow the chosen language'); }
await byId('lang').locator('button', { hasText: 'EN' }).click();

// 6. The simulator menu sets a whole case up: a customer, what they bought (an order with two
// products) and the email they write, all from the support screen. The email is answered from the
// record (no model key: the scripted reply states the order's status, and the policy sends it by
// itself), and the customer's own mail shows the order and the reply.
const field = (id) => page.locator(`[data-testid="${id}"] input, input[data-testid="${id}"]`).first();
const area = (id) => page.locator(`[data-testid="${id}"] textarea, textarea[data-testid="${id}"]`).first();
const newAddress = `smoke.${Date.now()}@example.com`;
await page.goto(`${baseUrl}/inbox`);
await byId('side-customers').waitFor({ timeout: 30000 }).catch(() => fail('the sidebar should have the simulator menu'));
for (const screen of ['customers', 'orders', 'write']) {
  if (await byId(`side-${screen}`).count() !== 1) { fail(`the simulator menu should have the "${screen}" item`); }
}
await byId('side-customers').click();
await byId('customer-row').first().waitFor({ timeout: 30000 }).catch(() => fail('the customers screen should list the sample customers'));

await byId('new-customer').click();
await byId('customer-dialog').waitFor();
await field('customer-name').fill('Smoke Customer');
await field('customer-address').fill(newAddress);
await byId('dialog-create').click();
await byId('customer-dialog').waitFor({ state: 'detached', timeout: 10000 }).catch(() => fail('the customer should be created'));
await page.locator('[data-testid="customer-email"]', { hasText: newAddress }).waitFor({ timeout: 10000 })
  .catch(() => fail('the created customer should open'));
await byId('customer-no-orders').waitFor({ timeout: 5000 }).catch(() => fail('a new customer should have no orders'));

await byId('customer-new-order').click();
await byId('order-dialog').waitFor();
if (!(await byId('dialog-create').isDisabled())) { fail('an order without products should not be creatable'); }
await field('line-name').fill('Standing desk');
await field('line-price').fill('220');
await byId('order-add-line').click();
const secondLine = byId('order-line').nth(1).locator('input');
await secondLine.nth(0).fill('Cable tray');
await secondLine.nth(1).fill('2');
await secondLine.nth(2).fill('15');
await secondLine.nth(2).press('Tab');
await page.locator('[data-testid="order-total"]', { hasText: '250.00 USD' }).waitFor({ timeout: 5000 })
  .catch(() => fail('the total should add up as products are written'));
await shot('orders-create-1440-light');
await byId('dialog-create').click();
await byId('customer-order-row').waitFor({ timeout: 10000 }).catch(() => fail('the customer should show the order created for them'));
const orderNumber = await byId('customer-order-row').getAttribute('data-number');
await shot('customers-1440-light');

await byId('customer-order-row').locator('a').click();
await page.locator('[data-testid="order-total-value"]', { hasText: '250.00 USD' }).waitFor({ timeout: 10000 })
  .catch(() => fail('the created order should open with its total'));
if (await byId('order-line-row').count() !== 2) { fail('the created order should show its two products'); }
await shot('orders-list-1440-light');

await byId('order-customer-name').locator('a').click();
await byId('customer-write-as').click();
await page.locator('[data-testid="write-from"]', { hasText: newAddress }).waitFor({ timeout: 10000 })
  .catch(() => fail('writing as a customer should start from the customer picked'));
await page.locator(`[data-testid="write-order"][data-number="${orderNumber}"]`).waitFor({ timeout: 10000 })
  .catch(() => fail('the composer should show what the customer bought'));
const orderSubject = `Where is my order ${Date.now()}`;
await field('write-subject').fill(orderSubject);
await area('write-body').fill('Hi, where is my order?');
await shot('write-as-customer-1440-light');
await byId('write-send').click();
await page.locator(`[data-testid="write-email-row"][data-subject="${orderSubject}"]`).waitFor({ timeout: 30000 })
  .catch(() => fail('the email written as the customer should reach the support inbox'));
await page.locator(`[data-testid="write-email-row"][data-subject="${orderSubject}"][data-status="Sent"]`).waitFor({ timeout: 90000 })
  .catch(() => fail('the email written as the customer should be answered'));

await ours('customer-address').fill(newAddress);
await ours('customer-address').press('Tab');
await customer.locator(`[data-testid="customer-order-one"][data-order="${orderNumber}"]`).waitFor({ timeout: 10000 })
  .catch(() => fail('the customer\'s mail should show the order support created for them'));
if (await ours('customer-order-line').count() !== 2) { fail('the customer should see the two products of their order'); }
const orderReply = customer.locator(`[data-testid="customer-row"][data-direction="reply"][data-subject="Re: ${orderSubject}"]`);
if (await orderReply.waitFor({ timeout: 30000 }).then(() => true, () => false)) {
  await orderReply.click();
  await customer.locator('[data-testid="customer-text"]', { hasText: `#${orderNumber}` }).waitFor({ timeout: 10000 })
    .catch(() => fail('the reply should name the order the customer has'));
} else {
  fail('the reply to the email written in the simulator should reach the customer\'s mail');
}

// 7. The case goes on with the same customer: the order arrives (its status is changed on its
// screen), the customer asks again with an email ready to send, and the answer says so. An answered
// email can be followed up: its reply keeps the subject.
await page.goto(`${baseUrl}/customers`);
await page.locator('[data-testid="customer-row"]', { hasText: newAddress }).first().click();
await byId('customer-order-row').locator('a').click();
await byId('order-change-status').waitFor({ timeout: 10000 }).catch(() => fail('the open order should offer to change its status'));
if (!(await byId('order-save-status').isDisabled())) { fail('there should be nothing to save until the status changes'); }
await byId('order-new-status').locator('..').click();
await page.locator('.mud-popover-open .mud-list-item', { hasText: 'Delivered' }).click();
await field('order-new-shipped').fill('2026-12-18');
await field('order-new-delivery').fill('2026-12-22');
await field('order-new-delivery').press('Tab');
await byId('order-save-status').click();
await page.locator('[data-testid="order-status-name"]', { hasText: 'Delivered' }).waitFor({ timeout: 10000 })
  .catch(() => fail('the order should show its new status'));
await shot('orders-change-status-1440-light');

await byId('order-customer-name').locator('a').click();
await byId('customer-write-as').click();
await page.locator('[data-testid="write-from"]', { hasText: newAddress }).waitFor({ timeout: 10000 });
if (await byId('write-template').count() !== 4) { fail('writing as a customer should offer four emails ready to send'); }
await page.locator('[data-testid="write-template"][data-template="where"]').click();
if ((await field('write-subject').inputValue()) !== 'Where is my order?') { fail('the email ready to send should fill the subject'); }
if (!(await area('write-body').inputValue()).includes(`#${orderNumber}`)) { fail('the email ready to send should name the customer\'s order'); }
await shot('write-templates-1440-light');
await byId('write-send').click();
await page.locator('[data-testid="write-email-row"][data-subject="Where is my order?"][data-status="Sent"]').waitFor({ timeout: 90000 })
  .catch(() => fail('the second email of the customer should be answered'));
const secondReply = customer.locator('[data-testid="customer-row"][data-direction="reply"][data-subject="Re: Where is my order?"]');
if (await secondReply.waitFor({ timeout: 30000 }).then(() => true, () => false)) {
  await secondReply.click();
  await customer.locator('[data-testid="customer-text"]', { hasText: 'was delivered on December 22' }).waitFor({ timeout: 10000 })
    .catch(() => fail('the second reply should say the order was delivered, as its status now says'));
} else {
  fail('the second reply should reach the customer\'s mail');
}
if ((await ours('customer-name').innerText()).trim() !== 'Smoke Customer') { fail('the customer\'s mail should show the name the customer was created with'); }
await page.locator('[data-testid="write-reply"]').first().click();
if (!(await field('write-subject').inputValue()).startsWith('Re: ')) { fail('following up on an answered email should keep its subject'); }

// The simulator on a phone: the menu folds into one icon per screen.
await page.setViewportSize({ width: 390, height: 844 });
await page.goto(`${baseUrl}/customers`);
await byId('customer-row').first().waitFor({ timeout: 30000 });
if (await page.locator('[data-testid="side-switch"]:visible').count() !== 4) { fail('on a phone the sidebar should offer the other four screens'); }
await shot('customers-390-light');
await page.locator('[data-testid="side-switch"][data-screen="write"]').click();
await byId('write-customer').waitFor({ timeout: 10000 }).catch(() => fail('the phone menu should open "write as a customer"'));
await shot('write-as-customer-390-light');

// The agent's numbers: after the flows above some drafts went out alone and a person decided others.
await page.setViewportSize({ width: 1440, height: 1000 });
await page.goto(`${baseUrl}/inbox`);
await byId('side-metrics').click();
await byId('metric-drafts').waitFor({ timeout: 30000 }).catch(() => fail('the sidebar should open the metrics'));
const metric = async (id) => Number((await byId(`metric-${id}`).locator('.metric-value').innerText()).replace(/[^0-9]/g, ''));
if (await metric('drafts') < 3) { fail('the metrics should count the drafts of this run'); }
if (await metric('approved') < 1) { fail('the metrics should count the reply approved as written'); }
if (await metric('edited') < 1) { fail('the metrics should count the reply the reviewer edited'); }
if (await metric('rejected') < 1) { fail('the metrics should count the rejected draft'); }
if (await metric('runs') < 3) { fail('the metrics should count the runs'); }
await shot('metrics-1440-light');

// 8. Back to the sample data: what this run created is gone and the demo emails arrive again.
await page.goto(`${baseUrl}/customers`);
await byId('side-reset').click();
await page.locator('.mud-message-box button', { hasText: 'Reset' }).click();
await page.waitForURL(/\/inbox$/, { timeout: 30000 }).catch(() => fail('a demo reset should come back to the inbox'));
await page.goto(`${baseUrl}/customers`);
await byId('customer-row').first().waitFor({ timeout: 30000 });
if (await page.locator('[data-testid="customer-row"]', { hasText: newAddress }).count() !== 0) { fail('a demo reset should remove the customers created'); }
if (await byId('customer-row').count() !== 9) { fail('a demo reset should leave the nine sample customers'); }
if (seeded) {
  await page.goto(`${baseUrl}/inbox`);
  await status(rowOf('Package arrived damaged'), 'reply-status', 'Pending', 120000)
    .catch(() => fail('after a demo reset the demo emails should arrive again'));
  if (await page.locator('[data-testid="mail-row"]').count() > 10) { fail('after a demo reset the inbox should hold only the demo emails'); }
}

await browser.close();
console.log(process.exitCode ? 'smoke: FAILED' : `smoke: OK (screenshots in ${path.relative(process.cwd(), out)})`);
