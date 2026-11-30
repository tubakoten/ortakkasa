// OrtakKasa C# API (ASP.NET Core) ile konuşan yardımcılar.
//
// Geliştirme modunda (npm run dev) API http://localhost:5080 adresinde aranır;
// istenirse VITE_API_URL ile başka bir adres verilebilir.
// Yayındaki sürümde (Netlify) API adresi yoksa ya da API kapalıysa,
// uygulama hesaplamaları tarayıcıda yapmaya devam eder; yani API çökse bile uygulama çalışır.

const env = import.meta.env || {};
const API_URL = (env.VITE_API_URL || (env.DEV ? 'http://localhost:5080' : '')).replace(/\/$/, '');
const TIMEOUT_MS = 3000;

export const apiEnabled = Boolean(API_URL);

/** API'ye ulaşılamadı (kapalı, zaman aşımı, ağ hatası) */
export class ApiUnavailableError extends Error {}

/** API isteği reddetti (ör. geçersiz harcama); message kullanıcıya gösterilebilir */
export class ApiRejectedError extends Error {}

async function call(path, options = {}) {
  if (!apiEnabled) throw new ApiUnavailableError('API ayarlı değil');

  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), TIMEOUT_MS);
  let res;
  try {
    res = await fetch(`${API_URL}${path}`, {
      ...options,
      headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
      signal: controller.signal,
    });
  } catch {
    throw new ApiUnavailableError('API\'ye ulaşılamadı');
  } finally {
    clearTimeout(timer);
  }

  const data = await res.json().catch(() => ({}));
  if (res.status === 400) throw new ApiRejectedError(data.error || 'İstek reddedildi');
  if (!res.ok) throw new ApiUnavailableError(data.error || `API hatası (${res.status})`);
  return data;
}

/** GET /api/rates/{code} → { code, rate, date, fromCache, source } */
export function apiRate(code) {
  return call(`/api/rates/${encodeURIComponent(code)}`);
}

/** POST /api/settlement → { balances, transfers, calculatedBy } */
export function apiSettlement(memberIds, expenses, settlements) {
  return call('/api/settlement', {
    method: 'POST',
    body: JSON.stringify({
      memberIds,
      expenses: expenses.map((e) => ({ paidBy: e.paidBy, amount: e.amount, shares: e.shares || {} })),
      settlements: settlements.map((s) => ({ from: s.from, to: s.to, amount: s.amount })),
    }),
  });
}

/** POST /api/expenses/validate → geçersizse ApiRejectedError fırlatır */
export function apiValidateExpense({ description, amount, paidBy, memberIds, shares }) {
  return call('/api/expenses/validate', {
    method: 'POST',
    body: JSON.stringify({ description, amount, paidBy, memberIds, shares }),
  });
}
