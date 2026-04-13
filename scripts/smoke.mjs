import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { parseEnv } from 'node:util';

const env = parseEnv(readFileSync('.env', 'utf8'));
const port = process.argv[2] || env.API_PORT || '7001';
assert.match(port, /^\d{1,5}$/);
const base = 'http://127.0.0.1:' + port;
const password = randomUUID();

async function call(method, path, expected, token, body) {
  const headers = { 'Content-Type': 'application/json' };
  if (token) headers.Authorization = 'Bearer ' + token;
  const response = await fetch(base + path, {
    method, headers, body: JSON.stringify(body), redirect: 'error', signal: AbortSignal.timeout(15000)
  });
  console.log(method, path, response.status);
  assert.equal(response.status, expected);
  if (expected !== 204 && expected !== 401) return response.json();
}

const spec = await call('GET', '/swagger/v1/swagger.json', 200);
assert.equal(Object.values(spec.paths).flatMap(x => Object.keys(x)).length, 24);
const { accessToken: admin } = await call('POST', '/api/auth/login', 200, null, {
  email: env.BOOTSTRAP_EMAIL, password: env.BOOTSTRAP_PASSWORD
});
const register = name => call('POST', '/api/auth/register', 201, null, {
  name, email: randomUUID() + '@example.test', password
});
const reporterEmail = randomUUID() + '@example.test';
const reporter = await call('POST', '/api/auth/register', 201, null, {
  name: 'QA Tester', email: reporterEmail, password
});
const dev = await register('QA Developer');
await call('PUT', '/api/users/' + reporter.userId + '/role', 204, admin, { role: 'Tester' });
await call('GET', '/api/auth/me', 401, reporter.accessToken);
const { accessToken: tester } = await call('POST', '/api/auth/login', 200, null, { email: reporterEmail, password });
const project = await call('POST', '/api/projects', 201, admin, { name: 'QA ' + randomUUID() });
const bug = await call('POST', '/api/bugs', 201, tester, { projectId: project.id, title: 'Verify local workflow' });
const path = '/api/bugs/' + bug.id;
await call('PATCH', path + '/assign', 200, admin, dev.userId);
const notices = await call('GET', '/api/notifications', 200, dev.accessToken);
assert.equal(notices[0].bugId, bug.id);
await call('POST', path + '/comments', 201, dev.accessToken, { text: 'Checked locally' });
for (const status of [1, 2, 3]) {
  await call('PATCH', path + '/status', 200, status === 3 ? tester : dev.accessToken, { status });
}
assert.equal((await call('GET', path, 200, tester)).status, 'Closed');
assert.equal((await call('GET', path + '/activity', 200, tester)).length, 6);
await call('DELETE', path, 204, admin);
await call('DELETE', '/api/projects/' + project.id, 204, admin);
for (const token of [tester, dev.accessToken, admin]) {
  await call('POST', '/api/auth/logout', 204, token);
  await call('GET', '/api/auth/me', 401, token);
}
console.log('Team workflow passed');
