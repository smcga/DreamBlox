import Fastify from 'fastify';
import cors from '@fastify/cors';
import { FakeCodeAgent } from './services/agent.js';
import { Orchestrator } from './services/orchestrator.js';
import { readSettings, readTaskHistory, writeSettings } from './services/store.js';
import { templates } from './templates.js';

const app = Fastify({ logger: false });
const orchestrator = new Orchestrator();
const agent = new FakeCodeAgent();

await app.register(cors, { origin: true });

app.get('/api/templates', async () => templates);

app.post('/api/tasks', async (request, reply) => {
  const body = request.body as { prompt: string; templateId: string };
  if (orchestrator.getActiveTaskId()) {
    return reply.code(409).send({ message: 'A task is already running.' });
  }
  const template = templates.find((item) => item.templateId === body.templateId);
  if (!template) {
    return reply.code(404).send({ message: 'Template not found.' });
  }
  const task = await orchestrator.startTask(body.prompt, template, agent);
  return reply.send(task);
});

app.post('/api/tasks/:id/cancel', async (request, reply) => {
  const { id } = request.params as { id: string };
  if (!orchestrator.cancelTask(id)) {
    return reply.code(404).send({ message: 'Task not running.' });
  }
  return { ok: true };
});

app.get('/api/tasks', async () => readTaskHistory());

app.get('/api/tasks/:id', async (request, reply) => {
  const { id } = request.params as { id: string };
  const task = readTaskHistory().find((item) => item.taskRunId === id);
  if (!task) {
    return reply.code(404).send({ message: 'Task not found.' });
  }
  return task;
});

app.get('/api/tasks/:id/logs', async (request, reply) => {
  const { id } = request.params as { id: string };
  const task = readTaskHistory().find((item) => item.taskRunId === id);
  if (!task) {
    return reply.code(404).send({ message: 'Task not found.' });
  }
  return { transcriptPath: task.transcriptPath, attempts: task.attempts };
});

app.get('/api/settings', async () => readSettings());
app.post('/api/settings', async (request) => {
  writeSettings(request.body as ReturnType<typeof readSettings>);
  return { ok: true };
});

app.listen({ port: 3001, host: '0.0.0.0' });
