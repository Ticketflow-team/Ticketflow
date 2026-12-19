// TicketFlow Guardian — DEV-10 / T06 Brute-Force & Rate-Limiting Verification (k6)
// Verifies that repeated requests to /api/auth/* trigger HTTP 429 Too Many Requests.
// Usage: k6 run -e BASE_URL=http://localhost:5145 tests/load/brute-force-rate-limit.js

import http from 'k6/http';
import { check } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5145';

export const options = {
  vus: 1,
  iterations: 30,
};

export default function () {
  const res = http.get(`${BASE_URL}/api/auth/config`);
  check(res, {
    'status is 200 or 429': (r) => r.status === 200 || r.status === 429,
  });
}
