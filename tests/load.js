import http from 'k6/http';
import { check } from 'k6';
export const options = { scenarios: { consolidacao: { executor: 'constant-arrival-rate', rate: 50, timeUnit: '1s', duration: '30s', preAllocatedVUs: 20, maxVUs: 100 } }, thresholds: { http_req_failed: ['rate<0.05'] } };
export default function () { const response = http.get('http://localhost:8082/api/consolidacao/2026-01-01'); check(response, { 'status is 200 or 404': r => r.status === 200 || r.status === 404 }); }
